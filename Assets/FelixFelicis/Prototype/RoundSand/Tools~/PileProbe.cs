using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FelixFelicis.Prototype.RoundSandSim;
using FelixFelicis.Prototype.RoundSandSim.Demo;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

public static class PileProbe
{
    private static void Put(SerializedObject so, string path, float value)
    {
        SerializedProperty p = so.FindProperty(path);
        if (p.propertyType == SerializedPropertyType.Integer) p.intValue = (int)value;
        else p.floatValue = value;
    }

    // variants "a=1;b=2|c=3": serialized paths on SandBoard. pops "step:block,...". frames "150,400": steps to capture and measure.
    public static async Task<string> Run(string dir, string name, string variants, string pops, string frames, int gateStep, string box = "-")
    {
        if (!Application.isPlaying) return "NOT IN PLAY: nothing touched";
        Application.runInBackground = true;
        var board = UnityEngine.Object.FindFirstObjectByType<SandBoard>();
        var demo = UnityEngine.Object.FindFirstObjectByType<RoundSandDemo>();
        var demoBlocks = new SerializedObject(demo).FindProperty("blocks");
        var blocks = new SandBlock[demoBlocks.arraySize];
        for (int b = 0; b < blocks.Length; b++) blocks[b] = (SandBlock)demoBlocks.GetArrayElementAtIndex(b).objectReferenceValue;
        GameObject gate = (GameObject)new SerializedObject(demo).FindProperty("gate").objectReferenceValue;
        MethodInfo step = typeof(SandBoard).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo report = typeof(SandBoard).GetMethod("ReportDrainedSand", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo sandField = typeof(SandBoard).GetField("sand", BindingFlags.Instance | BindingFlags.NonPublic);
        var sand = (RoundSand)sandField.GetValue(board);
        var drained = (NativeList<uint>)typeof(SandBoard).GetField("drainedColors", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(board);
        bool oldSafety = BurstCompiler.Options.EnableBurstSafetyChecks;
        BurstCompiler.Options.EnableBurstSafetyChecks = false;
        board.enabled = false;

        var saved = new Dictionary<string, float>();
        var o = new StringBuilder();
        int[][] popList = Array.ConvertAll(pops.Split(','), s => Array.ConvertAll(s.Split(':'), int.Parse));
        int[] frameList = Array.ConvertAll(frames.Split(','), int.Parse);
        var arguments = new object[] { 1f / 60f };
        int v = 0;
        foreach (string variant in variants.Split('|'))
        {
            var so = new SerializedObject(board);
            foreach (KeyValuePair<string, float> kv in saved) Put(so, kv.Key, kv.Value);
            foreach (string kv in variant.Split(';'))
            {
                if (!kv.Contains("=")) continue;
                string[] a = kv.Split('=');
                SerializedProperty p = so.FindProperty(a[0]);
                if (!saved.ContainsKey(a[0])) saved[a[0]] = p.propertyType == SerializedPropertyType.Integer ? p.intValue : p.floatValue;
                Put(so, a[0], float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            float spacing = so.FindProperty("grainSpacing").floatValue;
            int sleepSteps = (int)typeof(RoundSand).GetField("SleepSteps", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
            board.Restart();
            Flow();
            gate.SetActive(true);
            o.Append(variant + "\n");
            int k = 0, last = frameList[frameList.Length - 1], drainedAt = -1;
            var times = new List<double>();
            int windowStart = 0;
            var partNames = new[] { "Sort", "GrainContacts", "Solve", "Move" };
            var parts = new Unity.Profiling.ProfilerRecorder[4];
            var partSums = new double[4];
            for (int i = 1; i <= last; i++)
            {
                if (i == gateStep) gate.SetActive(false);
                foreach (int[] pop in popList)
                    if (pop[0] == i - 1) blocks[pop[1]].Pop();
                for (int m = 0; m < 4; m++)
                    parts[m] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "RoundSand." + partNames[m], 1,
                        Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.StartImmediately |
                        Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
                long start = Stopwatch.GetTimestamp();
                step.Invoke(board, arguments);
                if (box == "-") report.Invoke(board, null);
                else drained.Clear(); // layers painted in the box are no board colour, so the board cannot count them
                if (i > 10) times.Add((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
                for (int m = 0; m < 4; m++)
                {
                    partSums[m] += parts[m].CurrentValue / 1e6;
                    parts[m].Dispose();
                }
                if (box != "-") AddFlow(sand.Grains, sand.Count, spacing, box);
                if (gateStep > 0 && i > gateStep && drainedAt < 0 && board.GrainCount <= 5) drainedAt = i - gateStep;
                if (k >= frameList.Length || i != frameList[k]) continue;

                double windowSum = 0;
                for (int t = windowStart; t < times.Count; t++) windowSum += times[t];
                int windowSteps = Math.Max(times.Count - windowStart, 1);
                o.Append($"  ms={windowSum / windowSteps:0.00} [sort {partSums[0] / windowSteps:0.00} find {partSums[1] / windowSteps:0.00} solve {partSums[2] / windowSteps:0.00} move {partSums[3] / windowSteps:0.00}]");
                for (int m = 0; m < 4; m++) partSums[m] = 0;
                windowStart = times.Count;
                if (k == 0 && box != "-") PaintLayers(sand.Grains, sand.Count, box);
                o.Append($"  {i / 60f:0.0}s n={board.GrainCount}{High(sand.Grains, sand.Count, sleepSteps)} {Surface(sand.Grains, sand.Count, spacing, sleepSteps)}{Box(sand.Grains, sand.Count, spacing, box)}{Flow()}\n");
                board.SendMessage("LateUpdate");
                await Task.Yield();
                board.SendMessage("LateUpdate");
                await Task.Yield();
                board.SendMessage("LateUpdate");
                int now = Time.frameCount;
                ScreenCapture.CaptureScreenshot($"{dir}/P_{name}_{v}_{k:00}.png", 2);
                while (Time.frameCount < now + 2) await Task.Yield();
                k++;
            }

            times.Sort();
            double sum = 0;
            foreach (double t in times) sum += t;
            o.Append($"  ms mean/p95={sum / times.Count:0.00}/{times[(int)(times.Count * 0.95)]:0.00} drained={drainedAt / 60f:0.0}s left={board.GrainCount}\n");
            v++;
        }

        var end = new SerializedObject(board);
        foreach (KeyValuePair<string, float> kv in saved) Put(end, kv.Key, kv.Value);
        end.ApplyModifiedPropertiesWithoutUndo();
        board.Restart();
        gate.SetActive(true);
        board.enabled = true;
        BurstCompiler.Options.EnableBurstSafetyChecks = oldSafety;
        return o.ToString();
    }

    // Grains still up among the blocks: total, held in an uncrumbled block, asleep, and where the asleep ones are.
    private static string High(NativeArray<RoundGrain> grains, int count, int sleepSteps)
    {
        int high = 0, asleep = 0, held = 0, lowAwake = 0;
        float lowFastest = 0f;
        var where = new StringBuilder();
        for (int i = 0; i < count; i++)
        {
            RoundGrain g = grains[i];
            if (g.position.y < 0.5f)
            {
                if (g.stillSteps < sleepSteps)
                {
                    lowAwake++;
                    lowFastest = math.max(lowFastest, math.length(g.velocity));
                    if (lowAwake <= 40 && (math.length(g.velocity) > 0.1f))
                        where.Append($" [{g.position.x:0.000},{g.position.y:0.000} v={g.velocity.x:0.00},{g.velocity.y:0.00}]");
                }

                continue;
            }

            high++;
            if (g.hold > 0) { held++; continue; }
            if (g.stillSteps < sleepSteps) continue;
            asleep++;
            if (asleep <= 12) where.Append($" ({g.position.x:0.00},{g.position.y:0.00})");
        }

        return $"lowAwake={lowAwake} lowFastest={lowFastest:0.00} high={high} held={held} asleepHigh={asleep}{where}";
    }

    // Top of the pile in columns four grains wide; slope between columns two apart.
    private static string Surface(NativeArray<RoundGrain> grains, int count, float spacing, int sleepSteps)
    {
        if (count < 20) return "empty";
        float width = spacing * 4f;
        const float left = -3.2f;
        int bins = (int)(6.4f / width) + 1;
        var top = new float[bins];
        var filled = new int[bins];
        for (int b = 0; b < bins; b++) top[b] = float.MinValue;
        int awake = 0;
        float fastest = 0f;
        for (int i = 0; i < count; i++)
        {
            RoundGrain g = grains[i];
            if (g.hold > 0) continue;
            if (g.stillSteps < sleepSteps) awake++;
            float speed = math.length(g.velocity);
            fastest = math.max(fastest, speed);
            if (speed > 1f) continue;
            int b = math.clamp((int)((g.position.x - left) / width), 0, bins - 1);
            filled[b]++;
            top[b] = math.max(top[b], g.position.y);
        }

        var angles = new List<float>();
        float steepest = 0f, biggestStep = 0f;
        for (int b = 0; b + 2 < bins; b++)
        {
            if (filled[b] < 4 || filled[b + 1] < 4 || filled[b + 2] < 4) continue;
            float angle = math.degrees(math.atan(math.abs(top[b + 2] - top[b]) / (2f * width)));
            angles.Add(angle);
            steepest = math.max(steepest, angle);
            biggestStep = math.max(biggestStep, math.abs(top[b + 1] - top[b]) / spacing);
        }

        // How far grains are pressed into each other: 0 = just touching, 0.5 = half buried in the nearest neighbour.
        var squash = new List<float>();
        for (int i = 0; i < count; i += math.max(count / 300, 1))
        {
            float nearest = 0f;
            for (int j = 0; j < count; j++)
                if (j != i)
                    nearest = math.max(nearest, 1f - math.distance(grains[i].position, grains[j].position) / (grains[i].radius + grains[j].radius));
            squash.Add(nearest);
        }

        squash.Sort();
        string squashText = $"squash p50/p95={squash[squash.Count / 2]:0.00}/{squash[(int)(squash.Count * 0.95f)]:0.00}";
        if (angles.Count == 0) return "no pile " + squashText;
        angles.Sort();
        int steep = 0;
        float sum = 0f;
        foreach (float a in angles)
        {
            sum += a;
            if (a > 35f) steep++;
        }

        return $"slope mean={sum / angles.Count:0}° p90={angles[(int)(angles.Count * 0.9f)]:0}° max={steepest:0}° over35={100 * steep / angles.Count}% " +
               $"step={biggestStep:0.0}grains wide={angles.Count * width:0.0} awake={awake} fastest={fastest:0.00} {squashText}";
    }

    private static readonly uint[] LayerColors = { 0xFF3030E0, 0xFF30C030, 0xFFE06030 };
    private static readonly int[] LayerSizes = new int[3];

    private static bool IsInBox(in RoundGrain g, float[] r) =>
        g.hold == 0 && g.position.x >= r[0] && g.position.x <= r[2] && g.position.y >= r[1] && g.position.y <= r[3];

    // Paints the sand in the box by height in three equal layers, so the order in which they leave can be counted.
    private static void PaintLayers(NativeArray<RoundGrain> grains, int count, string box)
    {
        float[] r = Array.ConvertAll(box.Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
        var inside = new List<int>();
        for (int i = 0; i < count; i++)
            if (IsInBox(grains[i], r)) inside.Add(i);
        inside.Sort((a, b) => grains[a].position.y.CompareTo(grains[b].position.y));
        Array.Clear(LayerSizes, 0, 3);
        for (int i = 0; i < inside.Count; i++)
        {
            int layer = i * 3 / inside.Count;
            RoundGrain g = grains[inside[i]];
            g.color = LayerColors[layer];
            grains[inside[i]] = g;
            LayerSizes[layer]++;
        }
    }

    // Sums since the last measured frame, for the middle half of each row of the pile and for its two outer quarters.
    private static readonly double[] FlowDistance = new double[2];
    private static readonly int[] FlowSamples = new int[2];
    private static readonly int[] FlowStuck = new int[2];

    // Distance every grain in the box really moved in this step. Its last position is kept in "launch", unused once a grain is loose.
    private static void AddFlow(NativeArray<RoundGrain> grains, int count, float spacing, string box)
    {
        float[] r = Array.ConvertAll(box.Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
        float height = spacing * 2f;
        int rows = (int)((r[3] - r[1]) / height) + 1;
        var min = new float[rows];
        var max = new float[rows];
        var filled = new int[rows];
        for (int i = 0; i < count; i++)
        {
            RoundGrain g = grains[i];
            if (!IsInBox(g, r)) continue;
            int row = (int)((g.position.y - r[1]) / height);
            min[row] = filled[row] == 0 ? g.position.x : math.min(min[row], g.position.x);
            max[row] = filled[row]++ == 0 ? g.position.x : math.max(max[row], g.position.x);
        }

        for (int i = 0; i < count; i++)
        {
            RoundGrain g = grains[i];
            if (g.hold > 0) continue;
            float2 last = g.launch;
            g.launch = g.position;
            grains[i] = g;
            if (!IsInBox(g, r)) continue;
            int row = (int)((g.position.y - r[1]) / height);
            float moved = math.distance(last, g.position) * 60f;
            if (filled[row] < 12 || moved > 8f) continue; // too narrow to have a middle; or first seen this step
            float across = math.abs((g.position.x - min[row]) / (max[row] - min[row]) - 0.5f);
            int part = across < 0.25f ? 0 : 1;
            FlowDistance[part] += moved;
            FlowSamples[part]++;
            if (moved < 0.05f) FlowStuck[part]++;
        }
    }

    private static string Flow()
    {
        double middle = FlowDistance[0] / math.max(FlowSamples[0], 1), sides = FlowDistance[1] / math.max(FlowSamples[1], 1);
        string text = $" flow middle/sides={middle:0.00}/{sides:0.00} stuck={100 * FlowStuck[0] / math.max(FlowSamples[0], 1)}%/{100 * FlowStuck[1] / math.max(FlowSamples[1], 1)}%";
        bool isEmpty = FlowSamples[0] == 0;
        Array.Clear(FlowDistance, 0, 2);
        Array.Clear(FlowSamples, 0, 2);
        Array.Clear(FlowStuck, 0, 2);
        return isEmpty ? "" : text;
    }

    // Pile inside a box "x0,y0,x1,y1", e.g. a notch between blocks: columns two grains wide, slope between columns two apart.
    private static string Box(NativeArray<RoundGrain> grains, int count, float spacing, string box)
    {
        if (box == "-") return "";
        float[] r = Array.ConvertAll(box.Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
        float width = spacing * 2f;
        int bins = (int)((r[2] - r[0]) / width) + 1;
        var top = new float[bins];
        var filled = new int[bins];
        int n = 0, asleep = 0;
        float lowest = float.MaxValue, highest = float.MinValue;
        int sleepSteps = (int)typeof(RoundSand).GetField("SleepSteps", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
        for (int i = 0; i < count; i++)
        {
            RoundGrain g = grains[i];
            float2 p = g.position;
            if (g.hold > 0 || p.x < r[0] || p.x > r[2] || p.y < r[1] || p.y > r[3] || math.length(g.velocity) > 1f) continue;
            n++;
            if (g.stillSteps >= sleepSteps) asleep++;
            int b = math.clamp((int)((p.x - r[0]) / width), 0, bins - 1);
            top[b] = filled[b]++ == 0 ? p.y : math.max(top[b], p.y);
            lowest = math.min(lowest, p.y);
            highest = math.max(highest, p.y);
        }

        var left = new int[3];
        for (int i = 0; i < count; i++)
            if (IsInBox(grains[i], r))
                for (int layer = 0; layer < 3; layer++)
                    if (grains[i].color == LayerColors[layer]) left[layer]++;
        string layers = "left low/mid/top=";
        for (int layer = 0; layer < 3; layer++) layers += $"{100 * left[layer] / math.max(LayerSizes[layer], 1)}%" + (layer < 2 ? "/" : "");
        if (n < 20) return $"\n    box n={n} {layers}";
        float steepest = 0f, sum = 0f;
        int angles = 0, wide = 0;
        for (int b = 0; b < bins; b++)
        {
            if (filled[b] >= 3) wide++;
            if (b + 2 >= bins || filled[b] < 3 || filled[b + 1] < 3 || filled[b + 2] < 3) continue;
            float angle = math.degrees(math.atan(math.abs(top[b + 2] - top[b]) / (2f * width)));
            sum += angle;
            angles++;
            steepest = math.max(steepest, angle);
        }

        return $"\n    box n={n} asleep={asleep} wide={wide * width:0.00} tall={highest - lowest:0.00} slope mean={(angles > 0 ? sum / angles : 0f):0}° max={steepest:0}° {layers}";
    }
}
