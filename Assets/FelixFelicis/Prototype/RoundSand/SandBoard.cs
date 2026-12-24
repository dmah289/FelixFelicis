using System.Collections.Generic;
using FelixFelicis.Prototype.ParticleRendering;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>
    /// One board of round-grain sand: steps the simulation, draws the grains and turns popped blocks into sand.
    /// Walls, blocks and the spout are separate components that point at this board.
    /// Keep the board unrotated and unscaled: the simulation runs in its local space.
    /// </summary>
    public sealed class SandBoard : MonoBehaviour
    {
        private const int NotDrawn = -1;

        [Header("Board (local space)")]
        [Tooltip("Sand is only simulated inside this box. Shown as a yellow frame when the board is selected.")]
        [SerializeField] private float2 boundsMin = new(-3.2f, -4.2f);
        [SerializeField] private float2 boundsMax = new(3.2f, 4.2f);
        [Tooltip("Half the thickness of every wall. Wall lines are drawn at this width, so what you see is what sand hits.")]
        [SerializeField] private float wallRadius = 0.06f;
        [Tooltip("Blocks pick a colour by its index here, and the spout reports sand by the same index.")]
        [SerializeField] private Color[] colors;

        [Header("Sand")]
        [Tooltip("Distance between grains inside a block. Halving it makes four times as many grains.")]
        [SerializeField] private float grainSpacing = 0.045f;
        [Tooltip("Memory is reserved for this many grains. Sand from a block popped beyond it is dropped, with an error.")]
        [SerializeField] private int maxGrains = 12000;
        [Tooltip("Size of the dot behind each grain over the grain spacing: above 1 the pile reads as one solid mass.")]
        [SerializeField] private float backingScale = 1.5f;
        [Tooltip("Brightness of the dot behind each grain, which fills the gaps between grains: 1 hides the gaps.")]
        [Range(0f, 1f)] [SerializeField] private float gapShade = 0.8f;
        [Tooltip("Drawn size of a grain over its real size: above about 1.1 neighbours cover each other into slivers.")]
        [SerializeField] private float grainScale = 1.05f;

        [Header("Block pop")]
        [SerializeField] private float popSeconds = 0.1f;
        [SerializeField] private float popScale = 1.2f;
        [SerializeField] private SandRelease release = new()
            { riseSpeed = 2.2f, spreadSpeed = 1.4f, scatterSpeed = 0.5f, burstShare = 0.06f, burstSpeed = 3f };

        [Header("Simulation")]
        [SerializeField] private float stepsPerSecond = 60f;
        [Tooltip("Slow frames drop simulated time instead of piling up more steps.")]
        [SerializeField] private int maxStepsPerFrame = 2;
        [SerializeField] private RoundSandSettings settings = new()
        {
            gravity = 16f, friction = 0.25f, wallFriction = 0.1f
        };

        private readonly List<SandWall> walls = new();
        private readonly List<SandBlock> blocks = new();
        private RoundSand sand;
        private NativeList<WallSegment> solids;
        private NativeList<WallSegment> previousSolids;
        private NativeList<uint> drainedColors;
        private uint[] packedColors;
        private int[] drainedCounts;
        private SandSpout spout;
        private Random random = new(7);
        private float pendingTime;
        private bool areSolidsStale = true;
        // What is on screen now: resting sand is not written and uploaded again.
        private IInstanceWriter<ParticleRenderData> drawnWriter;
        private float2 drawnOffset;
        private int drawnRevision = NotDrawn;

        public float WallRadius => wallRadius;
        public int GrainCount => sand.Count;

        public Color ColorOf(int colorIndex) => colors[colorIndex];

        // Walls, blocks and the spout announce themselves, so a level can hold any number without a list to keep in sync.
        public void Register(SandWall wall)
        {
            walls.Add(wall);
            areSolidsStale = true;
        }

        public void Unregister(SandWall wall)
        {
            walls.Remove(wall);
            areSolidsStale = true;
        }

        public void Register(SandBlock block)
        {
            blocks.Add(block);
            areSolidsStale = true;
        }

        public void Unregister(SandBlock block)
        {
            blocks.Remove(block);
            areSolidsStale = true;
        }

        public void Register(SandSpout newSpout) => spout = newSpout;

        public void Unregister(SandSpout oldSpout)
        {
            if (spout == oldSpout) spout = null;
        }

        /// <summary>Removes all sand and makes every block whole again.</summary>
        public void Restart()
        {
            sand.Clear();
            drainedColors.Clear();
            random = new Random(7);
            foreach (SandBlock block in blocks) block.Restore();
            areSolidsStale = true;
        }

        private void Awake()
        {
            sand = new RoundSand(boundsMin, boundsMax, grainSpacing * 0.5f, maxGrains);
            solids = new NativeList<WallSegment>(Allocator.Persistent);
            previousSolids = new NativeList<WallSegment>(Allocator.Persistent);
            drainedColors = new NativeList<uint>(Allocator.Persistent);
            packedColors = new uint[colors.Length];
            drainedCounts = new int[colors.Length];
            for (int i = 0; i < colors.Length; i++) packedColors[i] = ParticleRenderData.PackColor(colors[i].linear);
        }

        private void OnValidate() => drawnRevision = NotDrawn;

        // The graphics device may come back from a pause without its buffers.
        private void OnApplicationPause(bool isPaused) => drawnRevision = NotDrawn;

        private void OnDestroy()
        {
            sand.Dispose();
            solids.Dispose();
            previousSolids.Dispose();
            drainedColors.Dispose();
        }

        private void Update()
        {
            float stepTime = 1f / stepsPerSecond;
            pendingTime = Mathf.Min(pendingTime + Time.deltaTime, stepTime * maxStepsPerFrame);
            while (pendingTime >= stepTime)
            {
                pendingTime -= stepTime;
                Step(stepTime);
            }

            ReportDrainedSand();
        }

        private void LateUpdate()
        {
            IInstanceWriter<ParticleRenderData> writer = ParticleProvider.Writer;
            if (writer == null) return;
            float2 offset = ((float3)transform.position).xy;
            if (writer == drawnWriter && sand.Revision == drawnRevision && math.all(offset == drawnOffset)) return;

            int dotCount = sand.Count * RoundSand.DotsPerGrain;
            // Room for a full board from the start: growing would make new GPU buffers at every pop.
            NativeArray<ParticleRenderData> target = writer.BeginFrame(dotCount > 0 ? sand.Capacity * RoundSand.DotsPerGrain : 0);
            if (!target.IsCreated) return;

            sand.WriteRenderData(new NativeSlice<ParticleRenderData>(target, 0, dotCount), offset,
                grainSpacing * 0.5f * backingScale, gapShade, grainScale);
            writer.EndFrame(dotCount);
            drawnWriter = writer;
            drawnOffset = offset;
            drawnRevision = sand.Revision;
        }

        private void Step(float stepTime)
        {
            foreach (SandBlock block in blocks)
                if (block.AdvancePop(stepTime, popSeconds, popScale)) Crumble(block);

            if (areSolidsStale) RebuildSolids();
            sand.Step(stepTime, solids.AsArray(), wallRadius, settings);
            float drainHeight = spout != null ? LocalPoint(spout.transform.position).y : boundsMin.y;
            sand.RemoveBelow(drainHeight, drainedColors);
        }

        private void Crumble(SandBlock block)
        {
            float2 center = LocalPoint(block.transform.position);
            float halfDiagonal = block.HalfDiagonal;
            uint color = packedColors[block.ColorIndex];
            int reach = Mathf.CeilToInt(halfDiagonal / grainSpacing);
            int droppedCount = 0;
            for (int y = -reach; y <= reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                float2 offset = new float2(x, y) * grainSpacing;
                if (math.csum(math.abs(offset)) > halfDiagonal) continue;
                if (sand.Count >= sand.Capacity)
                {
                    droppedCount++;
                    continue;
                }

                bool isBurst = random.NextFloat() < release.burstShare;
                float2 launch = isBurst
                    ? release.BurstVelocity(ref random)
                    : release.LooseVelocity(offset.x / halfDiagonal, ref random);
                float hold = isBurst ? 0f : release.HoldTime(offset.y + halfDiagonal, ref random);
                sand.Spawn(center + offset, launch, Mathf.RoundToInt(hold * stepsPerSecond),
                    grainSpacing * random.NextFloat(0.32f, 0.5f), color);
            }

            areSolidsStale = true;
            if (droppedCount > 0)
                Debug.LogError($"{name}: {droppedCount} grains dropped, the board is full. Raise Max Grains.", this);
        }

        private void RebuildSolids()
        {
            previousSolids.Clear();
            previousSolids.AddRange(solids.AsArray());
            solids.Clear();
            foreach (SandWall wall in walls) wall.AppendSegments(solids, transform);
            // Walls are wallRadius thick: the diamond is pulled in until its thick faces lie on the block's edges.
            foreach (SandBlock block in blocks)
                if (block.IsSolid)
                    AppendDiamond(LocalPoint(block.transform.position), block.SolidHalfDiagonal - wallRadius * math.SQRT2);
            areSolidsStale = false;

            // Only grains leaning on a piece that is now gone wake up: waking the whole board makes every pile heave.
            foreach (WallSegment old in previousSolids)
                if (!IsStillSolid(old)) sand.WakeAt(old, wallRadius);
        }

        private bool IsStillSolid(in WallSegment piece)
        {
            foreach (WallSegment solid in solids)
                if (math.all(solid.start == piece.start) && math.all(solid.end == piece.end)) return true;
            return false;
        }

        private void AppendDiamond(float2 center, float reach)
        {
            float2 top = center + new float2(0f, reach), bottom = center - new float2(0f, reach);
            float2 left = center - new float2(reach, 0f), right = center + new float2(reach, 0f);
            solids.Add(new WallSegment { start = top, end = right });
            solids.Add(new WallSegment { start = right, end = bottom });
            solids.Add(new WallSegment { start = bottom, end = left });
            solids.Add(new WallSegment { start = left, end = top });
        }

        private void ReportDrainedSand()
        {
            if (drainedColors.Length == 0) return;
            foreach (uint color in drainedColors) drainedCounts[System.Array.IndexOf(packedColors, color)]++;
            drainedColors.Clear();
            for (int i = 0; i < drainedCounts.Length; i++)
            {
                if (drainedCounts[i] == 0) continue;
                if (spout != null) spout.Report(i, drainedCounts[i]);
                drainedCounts[i] = 0;
            }
        }

        private float2 LocalPoint(Vector3 worldPoint) => ((float3)transform.InverseTransformPoint(worldPoint)).xy;

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            float2 middle = (boundsMin + boundsMax) * 0.5f, size = boundsMax - boundsMin;
            Gizmos.DrawWireCube(new Vector3(middle.x, middle.y, 0f), new Vector3(size.x, size.y, 0f));
        }
    }
}
