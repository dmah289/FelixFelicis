using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FelixFelicis.Prototype.RoundSandSim;
using FelixFelicis.Prototype.RoundSandSim.Demo;
using Horcrux.Editor.Probe;
using Unity.Burst;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;

public static class CostProbe
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    // Cost around the simulation: drawing, GC of real frames, the step in which blocks crumble or a wall opens, memory held.
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT IN PLAY: nothing touched";
        Application.runInBackground = true;
        var board = UnityEngine.Object.FindFirstObjectByType<SandBoard>();
        var demo = UnityEngine.Object.FindFirstObjectByType<RoundSandDemo>();
        var so = new SerializedObject(demo);
        SerializedProperty list = so.FindProperty("blocks");
        var gate = (GameObject)so.FindProperty("gate").objectReferenceValue;
        var draw = (Action)Delegate.CreateDelegate(typeof(Action), board, typeof(SandBoard).GetMethod("LateUpdate", Hidden));
        var step = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), board, typeof(SandBoard).GetMethod("Step", Hidden));
        var report = (Action)Delegate.CreateDelegate(typeof(Action), board, typeof(SandBoard).GetMethod("ReportDrainedSand", Hidden));
        bool oldSafety = BurstCompiler.Options.EnableBurstSafetyChecks;
        BurstCompiler.Options.EnableBurstSafetyChecks = false;
        var o = new StringBuilder();
        for (int round = 0; round < 2; round++) // the first round pays for Burst starting up
        {
            o.AppendLine($"round {round}");
            board.enabled = false;
            board.Restart();
            gate.SetActive(true);
            await Task.Yield();
            for (int b = 0; b < list.arraySize; b++) ((SandBlock)list.GetArrayElementAtIndex(b).objectReferenceValue).Pop();
            double worst = 0;
            for (int i = 0; i < 12; i++) worst = Math.Max(worst, CostMeter.Ms(() => step(1f / 60f)));
            o.AppendLine($"  step in which all blocks crumble: {worst:0.00} ms");
            await Steps(60);
            await Drawing("falling", true);
            await Steps(700);
            await Drawing("asleep", false);
            await Garbage("asleep");
            gate.SetActive(false);
            o.AppendLine($"  step in which the gate opens: {CostMeter.Ms(() => step(1f / 60f)):0.00} ms");
            await Garbage("draining");
            board.enabled = false;
            demo.enabled = true;
            long with = await MedianGarbage();
            demo.enabled = false;
            o.AppendLine($"  GC demo panel: {(with - await MedianGarbage()) / 1024.0:0.0} KB/frame more than without it");
        }

        demo.enabled = true;
        o.AppendLine("sand " + CostMeter.HeldMemory(typeof(SandBoard).GetField("sand", Hidden).GetValue(board)));
        o.AppendLine("drawer " + CostMeter.HeldMemory(typeof(FelixFelicis.Prototype.ParticleRendering.ParticleProvider)
            .GetProperty("Writer", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)));
        board.Restart();
        gate.SetActive(true);
        board.enabled = true;
        BurstCompiler.Options.EnableBurstSafetyChecks = oldSafety;
        return o.ToString();

        async Task Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                step(1f / 60f);
                if (i % 2 == 0) await Task.Yield();
            }
        }

        async Task Drawing(string name, bool isMoving)
        {
            var times = new List<double>();
            for (int i = 0; i < 30; i++)
            {
                if (isMoving) step(1f / 60f);
                await Task.Yield();
                times.Add(CostMeter.Ms(draw));
            }

            times.Sort();
            o.AppendLine($"  draw {name} n={board.GrainCount}: median {times[15]:0.000} ms, max {times[29]:0.00}");
        }

        async Task Garbage(string name)
        {
            int stepping = 0, drawing = 0;
            for (int i = 0; i < 20; i++)
            {
                stepping += CostMeter.Allocations(() => step(1f / 60f)) + CostMeter.Allocations(report);
                await Task.Yield();
                drawing += CostMeter.Allocations(draw);
            }

            o.AppendLine($"  GC {name}: {stepping} allocations in 20 steps, {drawing} in 20 draws");
        }
    }

    private static async Task<long> MedianGarbage()
    {
        for (int i = 0; i < 3; i++) await Task.Yield();
        using ProfilerRecorder recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 60);
        for (int i = 0; i < 62; i++) await Task.Yield();
        var samples = new List<long>();
        for (int i = 0; i < recorder.Count; i++) samples.Add(recorder.GetSample(i).Value);
        samples.Sort();
        return samples[samples.Count / 2];
    }
}
