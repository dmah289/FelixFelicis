using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FelixFelicis.Prototype.ParticleRendering;
using FelixFelicis.Prototype.RoundSandSim;
using FelixFelicis.Prototype.RoundSandSim.Demo;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

public static class TraceProbe
{
    // name; pops "step:block"; steps the gate changes state at (first one opens it); steps to run
    private static readonly (string name, string pops, int[] gate, int last)[] Scenarios =
    {
        ("notch", "0:7", new int[0], 320),
        ("funnel", "0:0,0:1,0:2,0:3,30:4,30:5,30:6,60:7,60:8,90:9", new[] { 400 }, 900),
        ("pile", "0:1,0:2,0:6,600:0,600:3,600:4,600:7,600:8", new int[0], 1200),
        ("together", "0:0,0:1,0:2,0:3,0:4,0:5,0:6,0:7,0:8,0:9", new[] { 500 }, 1000),
        ("stagger", "0:0,36:1,72:2,108:3,144:4,180:5,216:6,252:7,288:8,324:9", new[] { 500 }, 1000),
        // The gate shuts on flowing sand and opens again while blocks still crumble.
        ("gate", "0:4,0:5,0:6,150:7,150:8,260:9", new[] { 120, 170, 290, 330, 480 }, 700)
    };

    private static readonly string[] Parts = { "Sort", "GrainContacts", "Solve", "Move" };

    // Writes one line per step with a hash of every grain's bytes, in order; returns the cost table.
    public static async Task<string> Run(string file, int passes)
    {
        if (!Application.isPlaying) return "NOT IN PLAY: nothing touched";
        Application.runInBackground = true;
        int oldRate = Application.targetFrameRate, oldSync = QualitySettings.vSyncCount;
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 0;
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var board = UnityEngine.Object.FindFirstObjectByType<SandBoard>();
        var spout = UnityEngine.Object.FindFirstObjectByType<SandSpout>();
        var demo = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RoundSandDemo>());
        SerializedProperty list = demo.FindProperty("blocks");
        var blocks = new SandBlock[list.arraySize];
        for (int b = 0; b < blocks.Length; b++) blocks[b] = (SandBlock)list.GetArrayElementAtIndex(b).objectReferenceValue;
        var gate = (GameObject)demo.FindProperty("gate").objectReferenceValue;
        var step = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), board, typeof(SandBoard).GetMethod("Step", hidden));
        var report = (Action)Delegate.CreateDelegate(typeof(Action), board, typeof(SandBoard).GetMethod("ReportDrainedSand", hidden));
        var sand = (RoundSand)typeof(SandBoard).GetField("sand", hidden).GetValue(board);
        bool oldSafety = BurstCompiler.Options.EnableBurstSafetyChecks;
        BurstCompiler.Options.EnableBurstSafetyChecks = false;
        board.enabled = false;
        var left = new int[new SerializedObject(board).FindProperty("colors").arraySize];
        Action<int, int> count = (color, grains) => left[color] += grains;
        spout.SandLeft += count;
        var dots = new NativeArray<ParticleRenderData>(sand.Capacity * RoundSand.DotsPerGrain, Allocator.Persistent);
        var trace = new StringBuilder();
        var costs = new StringBuilder();

        for (int pass = 0; pass < passes; pass++)
            foreach (var scenario in Scenarios)
            {
                int[][] pops = Array.ConvertAll(scenario.pops.Split(','), s => Array.ConvertAll(s.Split(':'), int.Parse));
                Array.Clear(left, 0, left.Length);
                board.Restart();
                gate.SetActive(true);
                var times = new List<double>();
                var sums = new double[Parts.Length];
                for (int i = 1; i <= scenario.last; i++)
                {
                    if (Array.IndexOf(scenario.gate, i) >= 0) gate.SetActive(!gate.activeSelf);
                    foreach (int[] pop in pops)
                        if (pop[0] == i - 1) blocks[pop[1]].Pop();
                    var recorders = new ProfilerRecorder[Parts.Length];
                    for (int m = 0; m < Parts.Length; m++)
                        recorders[m] = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "RoundSand." + Parts[m], 1,
                            ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.StartImmediately |
                            ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
                    long start = Stopwatch.GetTimestamp();
                    step(1f / 60f);
                    report();
                    if (i > 10) times.Add((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
                    for (int m = 0; m < Parts.Length; m++)
                    {
                        if (i > 10) sums[m] += recorders[m].CurrentValue / 1e6;
                        recorders[m].Dispose();
                    }

                    trace.Append($"{pass} {scenario.name} {i} n={sand.Count} {(sand.Count > 0 ? Hash128.Compute(sand.Grains, 0, sand.Count) : default)}");
                    if (i % 20 == 0 && sand.Count > 0)
                    {
                        int dotCount = sand.Count * RoundSand.DotsPerGrain;
                        sand.WriteRenderData(new NativeSlice<ParticleRenderData>(dots, 0, dotCount), new float2(0.1f, -0.2f), 0.034f, 0.8f, 1.05f);
                        trace.Append($" dots {Hash128.Compute(dots, 0, dotCount)}");
                    }

                    trace.Append('\n');
                    // Job.Run() slows down with every call made in the same frame, which no real frame ever reaches.
                    if (i % 2 == 0) await Task.Yield();
                }

                int total = sand.Count;
                foreach (int grains in left) total += grains;
                trace.Append($"{pass} {scenario.name} left={string.Join(",", left)} total={total}\n");
                double sum = 0;
                foreach (double t in times) sum += t;
                times.Sort();
                costs.Append($"{pass} {scenario.name,-9} ms mean/p95/max={sum / times.Count:0.000}/{times[(int)(times.Count * 0.95)]:0.00}/{times[times.Count - 1]:0.00}" +
                             $" [sort {sums[0] / times.Count:0.000} find {sums[1] / times.Count:0.000} solve {sums[2] / times.Count:0.000} move {sums[3] / times.Count:0.000}]" +
                             $" grains {total}\n");
            }

        dots.Dispose();
        spout.SandLeft -= count;
        File.WriteAllText(file, trace.ToString());
        board.Restart();
        gate.SetActive(true);
        board.enabled = true;
        Application.targetFrameRate = oldRate;
        QualitySettings.vSyncCount = oldSync;
        BurstCompiler.Options.EnableBurstSafetyChecks = oldSafety;
        return costs.ToString();
    }
}
