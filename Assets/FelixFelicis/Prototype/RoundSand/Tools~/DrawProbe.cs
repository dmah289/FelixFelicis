using System;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using FelixFelicis.Prototype.ParticleRendering;
using FelixFelicis.Prototype.RoundSandSim;
using FelixFelicis.Prototype.RoundSandSim.Demo;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

public static class DrawProbe
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    // In real frames: what the drawer holds must equal what the grains are now, dot for dot.
    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "NOT IN PLAY: nothing touched";
        Application.runInBackground = true;
        var board = UnityEngine.Object.FindFirstObjectByType<SandBoard>();
        var demo = UnityEngine.Object.FindFirstObjectByType<RoundSandDemo>();
        var so = new SerializedObject(demo);
        SerializedProperty list = so.FindProperty("blocks");
        var gate = (GameObject)so.FindProperty("gate").objectReferenceValue;
        var sand = (RoundSand)typeof(SandBoard).GetField("sand", Hidden).GetValue(board);
        object drawer = typeof(ParticleProvider).GetProperty("Writer", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        object Of(string field) => typeof(ParticleDrawer).GetField(field, Hidden).GetValue(drawer);
        T Setting<T>(string field) => (T)typeof(SandBoard).GetField(field, Hidden).GetValue(board);
        var o = new StringBuilder();
        void Pop(int from, int to)
        {
            for (int b = from; b < to; b++) ((SandBlock)list.GetArrayElementAtIndex(b).objectReferenceValue).Pop();
        }

        async Task Watch(string name, int frames)
        {
            int wrong = 0, uploads = 0, last = (int)Of("lastUploadFrame");
            for (int i = 0; i < frames; i++)
            {
                await Task.Yield();
                int uploaded = (int)Of("lastUploadFrame");
                if (uploaded != last) uploads++;
                last = uploaded;
                // Task.Yield resumes after Update and before LateUpdate: redo what LateUpdate must have left at the last frame.
                typeof(SandBoard).GetMethod("LateUpdate", Hidden).Invoke(board, null);
                if ((int)Of("lastUploadFrame") != last) uploads++;
                last = (int)Of("lastUploadFrame");
                int dots = sand.Count * RoundSand.DotsPerGrain;
                bool isReady = (bool)Of("frameDataReady");
                if (dots == 0)
                {
                    if (isReady) wrong++;
                    continue;
                }

                using var expected = new NativeArray<ParticleRenderData>(dots, Allocator.TempJob);
                sand.WriteRenderData(new NativeSlice<ParticleRenderData>(expected), ((float3)board.transform.position).xy,
                    Setting<float>("grainSpacing") * 0.5f * Setting<float>("backingScale"), Setting<float>("gapShade"), Setting<float>("grainScale"));
                var held = (NativeArray<ParticleRenderData>)Of("cpuStaging");
                if (!isReady || Hash128.Compute(held, 0, dots) != Hash128.Compute(expected, 0, dots) || (int)Of("lastArgsInstanceCount") != dots) wrong++;
            }

            o.AppendLine($"{name,-34} n={sand.Count} frames={frames} uploads={uploads} WRONG={wrong}");
        }

        board.Restart();
        gate.SetActive(true);
        await Watch("empty board", 5);
        Pop(0, 3);
        await Watch("three blocks fall", 60);
        Pop(3, 10);
        await Watch("the rest falls", 60);
        Time.timeScale = 4f;
        for (int i = 0; i < 4000 && !(bool)typeof(RoundSand).GetField("isAllAsleep", Hidden).GetValue(sand); i++) await Task.Yield();
        Time.timeScale = 1f;
        await Watch("asleep", 30);
        var boardFields = new SerializedObject(board);
        float shade = boardFields.FindProperty("gapShade").floatValue;
        boardFields.FindProperty("gapShade").floatValue = 0.5f;
        boardFields.ApplyModifiedPropertiesWithoutUndo();
        await Watch("asleep, shade edited", 5);
        boardFields.FindProperty("gapShade").floatValue = shade;
        boardFields.ApplyModifiedPropertiesWithoutUndo();
        await Watch("asleep, shade back", 5);
        board.transform.position += Vector3.right * 0.1f;
        await Watch("asleep, board moved", 5);
        board.transform.position -= Vector3.right * 0.1f;
        board.SendMessage("OnApplicationPause", false);
        await Watch("asleep, back from pause", 5);
        gate.SetActive(false);
        await Watch("gate opens", 60);
        board.Restart();
        gate.SetActive(true);
        await Watch("restart", 5);
        Pop(0, 1);
        await Watch("one block after restart", 40);
        for (int i = 0; i < 4000 && !(bool)typeof(RoundSand).GetField("isAllAsleep", Hidden).GetValue(sand); i++) await Task.Yield();
        board.Restart();
        await Watch("restart while asleep", 5);
        return o.ToString();
    }
}
