using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using FelixFelicis.Prototype.RoundSandSim;
using Unity.Burst;
using UnityEditor;
using UnityEngine;

public static class BoardProbe
{
    private static string Stat(List<double> list)
    {
        if (list.Count == 0) return "-";
        list.Sort();
        double sum = 0;
        foreach (double x in list) sum += x;
        return $"{sum / list.Count:0.00}/{list[(int)(list.Count * 0.95)]:0.00}/{list[list.Count - 1]:0.00}";
    }

    // Steps the board by hand: blocks pop (all at once, or one every `stagger` steps), the gate opens at `gateStep`.
    public static string Run(string staggers, int gateStep, int last) { bool old = BurstCompiler.Options.EnableBurstSafetyChecks; BurstCompiler.Options.EnableBurstSafetyChecks = false; var all = new StringBuilder(); foreach (string s in staggers.Split(',')) all.Append(RunOne(int.Parse(s), gateStep, last)); BurstCompiler.Options.EnableBurstSafetyChecks = old; return all.ToString(); }
    private static string RunOne(int stagger, int gateStep, int last)
    {
        var board = UnityEngine.Object.FindFirstObjectByType<SandBoard>();
        var spout = UnityEngine.Object.FindFirstObjectByType<SandSpout>();
        var demoBlocks = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<FelixFelicis.Prototype.RoundSandSim.Demo.RoundSandDemo>()).FindProperty("blocks"); var blocks = new SandBlock[demoBlocks.arraySize]; for (int b = 0; b < blocks.Length; b++) blocks[b] = (SandBlock)demoBlocks.GetArrayElementAtIndex(b).objectReferenceValue;
        GameObject gate = GameObject.Find("Gate") ?? throw new Exception("Gate must be active when the probe starts");
        MethodInfo step = typeof(SandBoard).GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic);
        MethodInfo report = typeof(SandBoard).GetMethod("ReportDrainedSand", BindingFlags.Instance | BindingFlags.NonPublic);
        int colorCount = new SerializedObject(board).FindProperty("colors").arraySize;
        var blocksPerColor = new int[colorCount];
        foreach (SandBlock block in blocks) blocksPerColor[block.ColorIndex]++;

        board.enabled = false;
        board.Restart();
        var left = new int[colorCount];
        int eventCount = 0;
        Action<int, int> count = (color, grains) => { left[color] += grains; eventCount++; };
        spout.SandLeft += count;

        var fall = new List<double>();
        var pile = new List<double>();
        var drain = new List<double>();
        int fallEnd = stagger > 0 ? stagger * blocks.Length + 60 : 150;
        int most = 0, drainedAt = -1, leftBeforeGate = 0;
        var arguments = new object[] { 1f / 60f };
        if (stagger == 0)
            foreach (SandBlock block in blocks) block.Pop();
        for (int i = 1; i <= last; i++)
        {
            if (i == gateStep)
            {
                foreach (int grains in left) leftBeforeGate += grains;
                gate.SetActive(false);
            }

            if (stagger > 0 && (i - 1) % stagger == 0 && (i - 1) / stagger < blocks.Length) blocks[(i - 1) / stagger].Pop();
            long start = Stopwatch.GetTimestamp();
            step.Invoke(board, arguments);
            report.Invoke(board, null);
            double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            most = Math.Max(most, board.GrainCount);
            if (i < 10) continue;
            (i < fallEnd ? fall : i < gateStep ? pile : drain).Add(ms);
            if (i > gateStep && drainedAt < 0 && board.GrainCount <= 5) drainedAt = i - gateStep;
        }

        spout.SandLeft -= count;
        var o = new StringBuilder();
        o.AppendLine($"stagger={stagger}: n={most} fall={Stat(fall)} pile={Stat(pile)} drain={Stat(drain)} " +
                     $"drained={drainedAt / 60f:0.0}s onBoard={board.GrainCount} leakedBeforeGate={leftBeforeGate} events={eventCount}");
        int total = 0;
        for (int c = 0; c < colorCount; c++)
        {
            total += left[c];
            o.AppendLine($"   colour {c}: blocks={blocksPerColor[c]} expected={most / blocks.Length * blocksPerColor[c]} reported={left[c]}");
        }

        o.AppendLine($"   reported+onBoard={total + board.GrainCount} of {most}");
        board.Restart();
        gate.SetActive(true);
        board.enabled = true;
        return o.ToString();
    }
}
