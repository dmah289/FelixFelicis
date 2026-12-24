using System;
using System.Collections.Generic;
using System.Diagnostics;
using FelixFelicis.Prototype.ParticleRendering;
using FelixFelicis.Prototype.RoundSandSim;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace FelixFelicis.Prototype.SandCompare
{
    /// <summary>
    /// The same board twice: grid sand on the left (top in portrait), round-grain sand on the other. Popping a block pops it on
    /// both sides with the same grains, so only the simulation differs.
    /// </summary>
    public sealed class SandCompareRig : MonoBehaviour
    {
        public enum View { Both, Grid, Round }

        [Serializable]
        private struct Block
        {
            public float2 center;
            public int colorIndex;
            public SpriteRenderer gridSprite;
            public SpriteRenderer roundSprite;
        }

        private const uint WallId = 1;
        private const uint PlugId = 2;
        private const uint FirstBlockId = 3;
        private const float NotPopped = -1f;

        [Header("Board (local space of one pane)")]
        [SerializeField] private float2 boundsMin = new(-3.2f, -4.2f);
        [SerializeField] private float2 boundsMax = new(3.2f, 4.2f);
        [SerializeField] private float wallRadius = 0.06f;
        [SerializeField] private WallSegment[] walls;
        [Tooltip("Closes the spout, toggled by the on-screen button.")]
        [SerializeField] private WallSegment plug;
        [Tooltip("Listed from the bottom row up; auto play pops them in this order.")]
        [SerializeField] private Block[] blocks;
        [SerializeField] private float blockHalfDiagonal = 0.5f;
        [SerializeField] private Color[] colors;

        [Header("Sand")]
        [SerializeField] private float grainSpacing = 0.045f;
        [Tooltip("Drawn size over grain spacing: above 1 the grains overlap into one solid mass with a grainy edge.")]
        [SerializeField] private float drawScale = 1.5f;
        [Tooltip("Drawn size of a round grain over its real size: above about 1.1 neighbours cover each other into slivers.")]
        [SerializeField] private float roundGrainScale = 1.05f;
        [Tooltip("Brightness of the dot behind each round grain, which fills the gaps between grains: 1 hides the gaps.")]
        [Range(0f, 1f)] [SerializeField] private float gapShade = 0.8f;
        [SerializeField] private float popSeconds = 0.1f;
        [SerializeField] private float popScale = 1.2f;
        [SerializeField] private SandRelease release = new()
            { riseSpeed = 2.2f, spreadSpeed = 1.4f, scatterSpeed = 0.5f, burstShare = 0.06f, burstSpeed = 3f };

        [Header("Simulation")]
        [SerializeField] private float stepsPerSecond = 60f;
        [Tooltip("Slow frames drop simulated time instead of piling up more steps.")]
        [SerializeField] private int maxStepsPerFrame = 2;
        [SerializeField] private GridSandSettings gridSettings = new()
            { gravity = 16f, maxSpeed = 9f, packedSpeed = 2.2f, rollChance = 0.35f, landingSlide = 0.35f };
        [SerializeField] private RoundSandSettings roundSettings = new()
        {
            gravity = 16f, friction = 0.2f, wallFriction = 0.15f
        };

        [Header("Display")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform gridPane;
        [SerializeField] private Transform roundPane;
        [Tooltip("One line per wall for the grid pane, then one per wall for the round pane.")]
        [SerializeField] private LineRenderer[] wallLines;
        [SerializeField] private LineRenderer[] plugLines;
        [SerializeField] private float autoPopSeconds = 0.6f;

        private readonly List<WallSegment> solidList = new();
        private NativeArray<WallSegment> solids;
        private float[] popClocks;
        private Random random;
        private float pendingTime;
        private float autoPopClock;
        private float smoothedFrameTime;
        private float timeScale = 1f;
        private bool isAutoPopping;

        public GridSand Grid { get; private set; }
        public RoundSand Round { get; private set; }
        public int RejectedCount { get; private set; }
        public int BlockCount => blocks.Length;
        public bool IsPlugged { get; private set; }
        public View CurrentView { get; private set; }
        public float GridMilliseconds { get; private set; }
        public float RoundMilliseconds { get; private set; }

        private void Awake()
        {
            popClocks = new float[blocks.Length];
            for (int i = 0; i < wallLines.Length; i++) PlaceLine(wallLines[i], walls[i % walls.Length]);
            foreach (LineRenderer line in plugLines) PlaceLine(line, plug);
            Restart();
        }

        private void OnDestroy()
        {
            Grid?.Dispose();
            Round?.Dispose();
            if (solids.IsCreated) solids.Dispose();
        }

        private void Update()
        {
            smoothedFrameTime = Mathf.Lerp(smoothedFrameTime, Time.unscaledDeltaTime, 0.05f);
            float stepTime = 1f / stepsPerSecond;
            pendingTime = Mathf.Min(pendingTime + Time.deltaTime * timeScale, stepTime * maxStepsPerFrame);
            while (pendingTime >= stepTime)
            {
                pendingTime -= stepTime;
                Step();
            }

            FrameCamera();
        }

        private void LateUpdate() => DrawSand();

        public void Restart()
        {
            Grid?.Dispose();
            Round?.Dispose();
            Grid = new GridSand(boundsMin, boundsMax, grainSpacing);
            foreach (WallSegment wall in walls) Grid.AddWall(wall, wallRadius, WallId);
            for (int i = 0; i < blocks.Length; i++) Grid.AddDiamond(blocks[i].center, blockHalfDiagonal, FirstBlockId + (uint)i);
            int grainsPerBlock = Mathf.CeilToInt(2f * blockHalfDiagonal * blockHalfDiagonal / (grainSpacing * grainSpacing) * 1.2f);
            Round = new RoundSand(boundsMin, boundsMax, grainSpacing * 0.5f, grainsPerBlock * blocks.Length);

            random = new Random(7);
            RejectedCount = 0;
            autoPopClock = 0f;
            for (int i = 0; i < blocks.Length; i++)
            {
                popClocks[i] = NotPopped;
                DrawBlock(i, 0f);
            }

            SetPlug(false);
        }

        public void SetPlug(bool isPlugged)
        {
            IsPlugged = isPlugged;
            if (isPlugged) Grid.AddWall(plug, wallRadius, PlugId);
            else Grid.RemoveSolid(PlugId);
            foreach (LineRenderer line in plugLines) line.enabled = isPlugged;
            RefreshSolids();
        }

        public void Pop(int index)
        {
            if (popClocks[index] == NotPopped) popClocks[index] = 0f;
        }

        /// <summary>Restarts too: the hidden side stands still, so the two would no longer match.</summary>
        public void Show(View view)
        {
            CurrentView = view;
            Restart();
        }

        public void Step()
        {
            float stepTime = 1f / stepsPerSecond;
            if (isAutoPopping) AutoPop(stepTime);
            AdvancePops(stepTime);

            if (CurrentView != View.Round)
            {
                long start = Stopwatch.GetTimestamp();
                Grid.Step(stepTime, gridSettings);
                GridMilliseconds = Mathf.Lerp(GridMilliseconds, MillisecondsSince(start), 0.05f);
            }

            if (CurrentView != View.Grid)
            {
                long start = Stopwatch.GetTimestamp();
                Round.Step(stepTime, solids, wallRadius, roundSettings);
                Round.RemoveBelow(boundsMin.y + grainSpacing);
                RoundMilliseconds = Mathf.Lerp(RoundMilliseconds, MillisecondsSince(start), 0.05f);
            }
        }

        private static float MillisecondsSince(long start) =>
            (Stopwatch.GetTimestamp() - start) * 1000f / Stopwatch.Frequency;

        private void AutoPop(float stepTime)
        {
            autoPopClock -= stepTime;
            if (autoPopClock > 0f) return;
            autoPopClock = autoPopSeconds;
            int next = Array.IndexOf(popClocks, NotPopped);
            if (next >= 0) Pop(next);
            else if ((CurrentView == View.Round || Grid.Count == 0) && (CurrentView == View.Grid || Round.Count == 0)) Restart();
        }

        private void AdvancePops(float stepTime)
        {
            for (int i = 0; i < blocks.Length; i++)
            {
                if (popClocks[i] < 0f || popClocks[i] >= popSeconds) continue;
                popClocks[i] += stepTime;
                DrawBlock(i, Mathf.Clamp01(popClocks[i] / popSeconds));
                if (popClocks[i] >= popSeconds) Crumble(i);
            }
        }

        private void Crumble(int index)
        {
            Block block = blocks[index];
            Grid.RemoveSolid(FirstBlockId + (uint)index);
            RefreshSolids();
            uint color = ParticleRenderData.PackColor(colors[block.colorIndex].linear);

            int reach = Mathf.CeilToInt(blockHalfDiagonal / grainSpacing);
            float2 middle = Grid.SnapToCell(block.center);
            for (int y = -reach; y <= reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                float2 position = middle + new float2(x, y) * grainSpacing;
                if (math.csum(math.abs(position - block.center)) > blockHalfDiagonal) continue;

                bool isBurst = random.NextFloat() < release.burstShare;
                float2 launch = isBurst ? release.BurstVelocity(ref random) : release.LooseVelocity((position.x - block.center.x) / blockHalfDiagonal, ref random);
                float hold = isBurst ? 0f : release.HoldTime(position.y - block.center.y + blockHalfDiagonal, ref random);
                int holdSteps = Mathf.RoundToInt(hold * stepsPerSecond);
                if (!Grid.TrySpawn(position, launch, holdSteps, color)) RejectedCount++;
                Round.Spawn(position, launch, holdSteps, grainSpacing * random.NextFloat(0.44f, 0.5f), color);
            }
        }

        private void RefreshSolids()
        {
            solidList.Clear();
            solidList.AddRange(walls);
            if (IsPlugged) solidList.Add(plug);
            float reach = blockHalfDiagonal - wallRadius;
            for (int i = 0; i < blocks.Length; i++)
            {
                if (popClocks[i] >= popSeconds) continue;
                float2 center = blocks[i].center;
                float2 top = center + new float2(0f, reach), bottom = center - new float2(0f, reach);
                float2 left = center - new float2(reach, 0f), right = center + new float2(reach, 0f);
                solidList.Add(new WallSegment { start = top, end = right });
                solidList.Add(new WallSegment { start = right, end = bottom });
                solidList.Add(new WallSegment { start = bottom, end = left });
                solidList.Add(new WallSegment { start = left, end = top });
            }

            if (solids.IsCreated) solids.Dispose();
            solids = new NativeArray<WallSegment>(solidList.ToArray(), Allocator.Persistent);
            Grid.RefreshSlides();
            Round.WakeAll();
        }

        private void DrawBlock(int index, float popProgress)
        {
            Block block = blocks[index];
            Color tint = Color.Lerp(colors[block.colorIndex], Color.white, popProgress);
            float size = blockHalfDiagonal * Mathf.Sqrt(2f) * Mathf.Lerp(1f, popScale, popProgress);
            PlaceBlock(block.gridSprite);
            PlaceBlock(block.roundSprite);

            void PlaceBlock(SpriteRenderer sprite)
            {
                sprite.enabled = popProgress < 1f;
                sprite.color = tint;
                sprite.size = new Vector2(size, size) * 0.94f;
                sprite.transform.localPosition = new Vector3(block.center.x, block.center.y, 0f);
            }
        }

        private void DrawSand()
        {
            IInstanceWriter<ParticleRenderData> writer = ParticleProvider.Writer;
            if (writer == null) return;
            int gridCount = Grid.Count;
            int roundDots = Round.Count * RoundSand.DotsPerGrain;
            int total = gridCount + roundDots;
            NativeArray<ParticleRenderData> target = writer.BeginFrame(total);
            if (!target.IsCreated) return;

            float drawRadius = grainSpacing * 0.5f * drawScale;
            Grid.WriteRenderData(new NativeSlice<ParticleRenderData>(target, 0, gridCount), PositionOf(gridPane), drawRadius);
            Round.WriteRenderData(new NativeSlice<ParticleRenderData>(target, gridCount, roundDots), PositionOf(roundPane),
                drawRadius, gapShade, roundGrainScale);
            writer.EndFrame(total);
        }

        private static float2 PositionOf(Transform pane) => ((float3)pane.localPosition).xy;

        private void PlaceLine(LineRenderer line, WallSegment wall)
        {
            line.positionCount = 2;
            line.widthMultiplier = wallRadius * 2f;
            line.SetPosition(0, new Vector3(wall.start.x, wall.start.y, 0f));
            line.SetPosition(1, new Vector3(wall.end.x, wall.end.y, 0f));
        }

        private void FrameCamera()
        {
            // Side by side in landscape, stacked in portrait.
            float2 size = boundsMax - boundsMin;
            float2 shift = viewCamera.aspect > 1f ? new float2(-size.x, 0f) : new float2(0f, size.y);
            gridPane.localPosition = new Vector3(shift.x, shift.y, 0f) * 0.5f;
            roundPane.localPosition = -gridPane.localPosition;

            if (CurrentView == View.Both) size += math.abs(shift);
            viewCamera.orthographicSize = Mathf.Max(size.y * 0.5f, size.x * 0.5f / viewCamera.aspect) * 1.02f;
            float2 middle = (boundsMin + boundsMax) * 0.5f;
            if (CurrentView != View.Both) middle += PositionOf(CurrentView == View.Grid ? gridPane : roundPane);
            viewCamera.transform.position = new Vector3(middle.x, middle.y, -10f);
        }

        /// <param name="screen">Pixels from the top left corner, as OnGUI counts them.</param>
        private void PopAt(Vector2 screen)
        {
            Vector3 world = viewCamera.ScreenToWorldPoint(new Vector3(screen.x, Screen.height - screen.y, 10f));
            var point = new float2(world.x, world.y);
            for (int i = 0; i < blocks.Length; i++)
            {
                float2 center = blocks[i].center;
                if (math.csum(math.abs(point - PositionOf(gridPane) - center)) <= blockHalfDiagonal ||
                    math.csum(math.abs(point - PositionOf(roundPane) - center)) <= blockHalfDiagonal) Pop(i);
            }
        }

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / 900f, Screen.height / 620f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUILayout.BeginArea(new Rect(8f, 8f, 140f, 420f));
            if (GUILayout.Button("Chơi lại", GUILayout.Height(34f))) Restart();
            isAutoPopping = GUILayout.Toggle(isAutoPopping, "Tự vỡ lần lượt", "Button", GUILayout.Height(34f));
            if (GUILayout.Button(IsPlugged ? "Mở cổ phễu" : "Đóng cổ phễu", GUILayout.Height(34f))) SetPlug(!IsPlugged);
            timeScale = GUILayout.Toggle(timeScale < 1f, "Chậm 4 lần", "Button", GUILayout.Height(28f)) ? 0.25f : 1f;
            if (GUILayout.Button("Xem cả hai", GUILayout.Height(28f))) Show(View.Both);
            if (GUILayout.Button("Chỉ lưới", GUILayout.Height(28f))) Show(View.Grid);
            if (GUILayout.Button("Chỉ hạt tròn", GUILayout.Height(28f))) Show(View.Round);
            GUILayout.Label($"Lưới: {Grid.Count} hạt, {GridMilliseconds:0.00} ms\n" +
                            $"Hạt tròn: {Round.Count} hạt, {RoundMilliseconds:0.00} ms\n" +
                            $"FPS: {1f / Mathf.Max(smoothedFrameTime, 1e-4f):0}");
            GUILayout.EndArea();
            if (Event.current.type == EventType.MouseDown) PopAt(Event.current.mousePosition * scale);
        }
    }
}
