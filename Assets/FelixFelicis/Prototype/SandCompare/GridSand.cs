using System;
using FelixFelicis.Prototype.ParticleRendering;
using FelixFelicis.Prototype.RoundSandSim;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace FelixFelicis.Prototype.SandCompare
{
    [Serializable]
    public struct GridSandSettings
    {
        public float gravity;
        public float maxSpeed;
        [UnityEngine.Tooltip("Speed of densely packed sand. This alone sets how fast a pile drains.")]
        public float packedSpeed;
        [UnityEngine.Tooltip("Chance per step that a grain on a gentle slope keeps rolling: higher gives rounder, quicker piles.")]
        public float rollChance;
        [UnityEngine.Tooltip("Share of the landing speed that turns into sideways sliding.")]
        public float landingSlide;
    }

    /// <summary>
    /// Sand as a grid holding at most one grain per cell, so grains can never overlap or push each other apart.
    /// Loose grains fly with a real velocity; supported grains slide, roll or rest by cell rules.
    /// </summary>
    public sealed class GridSand : IDisposable
    {
        public const uint Empty = 0;
        /// <summary>Values from 1 up to here are solid pieces, each with its own id; anything above is a grain's color.</summary>
        public const uint LastSolid = 0x00FFFFFF;
        private const int ChunkSize = 16;

        private struct Motion
        {
            public float2 velocity;
            public float2 offset; // position inside the cell, 0..1
            public float2 launch; // velocity taken when the hold ends
            public int hold; // steps left as part of a block that has not crumbled yet
            public int lastStep;
        }

        private readonly float2 origin;
        private readonly float cellSize;
        private readonly int2 chunkCount;
        private NativeArray<uint> cells;
        private NativeArray<Motion> motions;
        private NativeArray<sbyte> slides;
        private NativeArray<byte> activeNow;
        private NativeArray<byte> activeNext;
        private NativeReference<int> grainCount;
        private NativeReference<float> drainRate; // grains leaving the board per step, smoothed
        private int step;

        public int2 Size { get; }
        public int Count => grainCount.Value;
        public NativeArray<uint> Cells => cells;

        public GridSand(float2 min, float2 max, float cellSize)
        {
            origin = min;
            this.cellSize = cellSize;
            Size = (int2)math.ceil((max - min) / cellSize);
            chunkCount = (Size + ChunkSize - 1) / ChunkSize;
            int cellTotal = Size.x * Size.y;
            cells = new NativeArray<uint>(cellTotal, Allocator.Persistent);
            motions = new NativeArray<Motion>(cellTotal, Allocator.Persistent);
            slides = new NativeArray<sbyte>(cellTotal, Allocator.Persistent);
            activeNow = new NativeArray<byte>(chunkCount.x * chunkCount.y, Allocator.Persistent);
            activeNext = new NativeArray<byte>(chunkCount.x * chunkCount.y, Allocator.Persistent);
            grainCount = new NativeReference<int>(Allocator.Persistent);
            drainRate = new NativeReference<float>(Allocator.Persistent);
        }

        public float2 SnapToCell(float2 position) =>
            origin + (math.floor((position - origin) / cellSize) + 0.5f) * cellSize;

        /// <summary>Marks every cell the segment touches; the minimum thickness keeps slanted walls free of diagonal leaks.</summary>
        public void AddWall(WallSegment wall, float wallRadius, uint solidId)
        {
            float reach = math.max(wallRadius, cellSize * 0.71f);
            for (int i = 0; i < cells.Length; i++)
            {
                float2 center = CenterOf(i);
                if (cells[i] == Empty && math.distance(center, wall.ClosestPoint(center)) <= reach) cells[i] = solidId;
            }
        }

        public void AddDiamond(float2 center, float halfDiagonal, uint solidId)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] == Empty && math.csum(math.abs(CenterOf(i) - center)) <= halfDiagonal) cells[i] = solidId;
        }

        public void RemoveSolid(uint solidId)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] == solidId) cells[i] = Empty;
        }

        /// <summary>Call after any AddWall, AddDiamond or RemoveSolid.</summary>
        public void RefreshSlides()
        {
            new SlideJob { size = Size, cells = cells, slides = slides }.Run();
            for (int i = 0; i < activeNext.Length; i++) activeNext[i] = 1;
        }

        public bool TrySpawn(float2 position, float2 launch, int holdSteps, uint color)
        {
            int2 cell = (int2)math.floor((position - origin) / cellSize);
            if (math.any(cell < 0) || math.any(cell >= Size)) return false;
            int index = cell.y * Size.x + cell.x;
            if (cells[index] != Empty) return false;

            cells[index] = color;
            motions[index] = new Motion
                { offset = 0.5f, launch = launch, velocity = holdSteps > 0 ? 0f : launch, hold = holdSteps };
            grainCount.Value++;
            activeNext[cell.y / ChunkSize * chunkCount.x + cell.x / ChunkSize] = 1;
            return true;
        }

        public void Step(float deltaTime, in GridSandSettings settings)
        {
            (activeNow, activeNext) = (activeNext, activeNow);
            step++;
            new StepJob
            {
                size = Size, chunkCount = chunkCount, cells = cells, motions = motions, slides = slides,
                activeNow = activeNow, activeNext = activeNext, grainCount = grainCount, drainRate = drainRate,
                random = new Random((uint)step * 747796405u | 1u), step = step, settings = settings,
                speedGain = settings.gravity * deltaTime, cellsPerSpeed = deltaTime / cellSize
            }.Run();
        }

        public void WriteRenderData(NativeSlice<ParticleRenderData> target, float2 paneOffset, float drawRadius)
        {
            new DrawJob
            {
                size = Size, cells = cells, motions = motions, target = target,
                corner = origin + paneOffset, cellSize = cellSize, drawRadius = drawRadius
            }.Run();
        }

        public void Dispose()
        {
            cells.Dispose();
            motions.Dispose();
            slides.Dispose();
            activeNow.Dispose();
            activeNext.Dispose();
            grainCount.Dispose();
            drainRate.Dispose();
        }

        private float2 CenterOf(int index) =>
            origin + (new float2(index % Size.x, index / Size.x) + 0.5f) * cellSize;

        private static bool IsSolid(uint cell) => cell != Empty && cell <= LastSolid;

        /// <summary>
        /// Finds which way the solid under each cell drops: -1 or 1 right on that surface, -2 or 2 higher above it,
        /// 0 when it is level or there is none.
        /// </summary>
        [BurstCompile]
        private struct SlideJob : IJob
        {
            private const int Reach = 8; // finds slopes down to about 1 in 8

            public int2 size;
            [ReadOnly] public NativeArray<uint> cells;
            public NativeArray<sbyte> slides;

            public void Execute()
            {
                for (int y = 0; y < size.y; y++)
                for (int x = 0; x < size.x; x++)
                {
                    slides[y * size.x + x] = 0;
                    if (y == 0 || IsSolidAt(x, y)) continue;
                    if (!IsSolidAt(x, y - 1))
                    {
                        slides[y * size.x + x] = (sbyte)(math.sign(slides[(y - 1) * size.x + x]) * 2);
                        continue;
                    }

                    int left = DropDistance(x, y, -1);
                    int right = DropDistance(x, y, 1);
                    slides[y * size.x + x] = (sbyte)(left == right ? 0 : left < right ? -1 : 1);
                }
            }

            private int DropDistance(int x, int y, int side)
            {
                for (int k = 1; k <= Reach; k++)
                {
                    if (IsSolidAt(x + side * k, y)) break;
                    if (!IsSolidAt(x + side * k, y - 1)) return k;
                }

                return int.MaxValue;
            }

            private bool IsSolidAt(int x, int y) => x < 0 || x >= size.x || IsSolid(cells[y * size.x + x]);
        }

        [BurstCompile]
        private struct DrawJob : IJob
        {
            public int2 size;
            [ReadOnly] public NativeArray<uint> cells;
            [ReadOnly] public NativeArray<Motion> motions;
            public NativeSlice<ParticleRenderData> target;
            public float2 corner;
            public float cellSize;
            public float drawRadius;

            public void Execute()
            {
                int next = 0;
                for (int i = 0; i < cells.Length; i++)
                {
                    if (cells[i] <= LastSolid) continue;
                    target[next++] = new ParticleRenderData
                    {
                        center = corner + (new float2(i % size.x, i / size.x) + motions[i].offset) * cellSize,
                        radius = drawRadius, packedColor = cells[i]
                    };
                }
            }
        }

        [BurstCompile]
        private struct StepJob : IJob
        {
            private const float ImpactSpeed = 1.2f; // below this a grain is only settling, not landing
            private const float DrainingRate = 0.1f; // grains per step; above this the spout is running
            private const int RollReach = 2; // cells a grain rolls to go down one: piles rest at about 1 in 2

            public int2 size;
            public int2 chunkCount;
            public NativeArray<uint> cells;
            public NativeArray<Motion> motions;
            [ReadOnly] public NativeArray<sbyte> slides;
            public NativeArray<byte> activeNow;
            public NativeArray<byte> activeNext;
            public NativeReference<int> grainCount;
            public NativeReference<float> drainRate;
            public Random random;
            public int step;
            public GridSandSettings settings;
            public float speedGain;
            public float cellsPerSpeed;

            public void Execute()
            {
                for (int i = 0; i < activeNext.Length; i++) activeNext[i] = 0;

                int countBefore = grainCount.Value;
                bool isCreepStep = drainRate.Value > DrainingRate && random.NextFloat() < settings.packedSpeed * cellsPerSpeed;

                // Bottom-up: a column falls together, and a gap travels up through the pile within one step.
                for (int y = 0; y < size.y; y++)
                {
                    int chunkRow = y / ChunkSize * chunkCount.x;
                    if (isCreepStep) CreepRow(y);
                    bool leftToRight = random.NextBool();
                    for (int c = 0; c < chunkCount.x; c++)
                    {
                        int chunkX = leftToRight ? c : chunkCount.x - 1 - c;
                        if (activeNow[chunkRow + chunkX] == 0) continue;
                        int first = chunkX * ChunkSize;
                        int last = math.min(first + ChunkSize, size.x) - 1;
                        for (int k = first; k <= last; k++)
                            MoveGrain(new int2(leftToRight ? k : last - (k - first), y));
                    }
                }

                drainRate.Value = math.lerp(drainRate.Value, countBefore - grainCount.Value, 0.1f);
            }

            /// <summary>
            /// Shifts sand above a sloped floor one cell downhill, the whole row together, so a pile sinks as one mass.
            /// Moving grains one by one would leave gaps that the sand above fills, digging a crater. Runs only
            /// while the spout does, so a blocked pile keeps its shape.
            /// </summary>
            private void CreepRow(int y)
            {
                if (y == 0 || y + 1 >= size.y) return;
                for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < size.x; k++)
                {
                    var cell = new int2(side > 0 ? size.x - 1 - k : k, y);
                    int from = IndexOf(cell);
                    if (slides[from] * side <= 0 || cells[from] <= LastSolid || motions[from].hold > 0) continue;
                    int2 next = cell + new int2(side, 0);
                    int below = IndexOf(cell + new int2(0, -1));
                    // The support may have crept away a moment ago; a grain in free fall is not carried by anything.
                    bool isSupported = cells[below] != Empty || motions[below].lastStep == step;
                    if (!isSupported || !IsFree(next)) continue;

                    Motion grain = motions[from];
                    grain.velocity = new float2(side * settings.packedSpeed, 0f);
                    grain.lastStep = step;
                    cells[IndexOf(next)] = cells[from];
                    motions[IndexOf(next)] = grain;
                    motions[from] = grain; // tells the layer above that its support left, even if the cell stays empty
                    cells[from] = Empty;
                    KeepAwake(cell);
                    KeepAwake(next);
                }
            }

            private void MoveGrain(int2 start)
            {
                int from = IndexOf(start);
                uint color = cells[from];
                if (color <= LastSolid) return;
                Motion grain = motions[from];
                if (grain.lastStep == step) return; // already moved here from a cell visited earlier
                grain.lastStep = step;

                if (grain.hold > 0)
                {
                    if (--grain.hold == 0) grain.velocity = grain.launch;
                    motions[from] = grain;
                    KeepAwake(start);
                    return;
                }

                cells[from] = Empty;
                int2 cell = start;
                bool isPacked = IsPacked(start);
                bool isBlocked = grain.velocity.y <= 0f && !IsFree(start + new int2(0, -1));
                bool isAwake = isBlocked
                    ? TryStepDown(ref cell, ref grain, isPacked)
                    : Fly(ref cell, ref grain, isPacked);

                if (cell.y == 0)
                {
                    grainCount.Value--;
                    KeepAwake(start);
                    return;
                }

                int to = IndexOf(cell);
                cells[to] = color;
                motions[to] = grain;
                if (!isAwake && to == from) return;
                KeepAwake(start);
                KeepAwake(cell);
            }

            /// <summary>Moves along the velocity one cell at a time, so a fast grain cannot jump over anything.</summary>
            private bool Fly(ref int2 cell, ref Motion grain, bool isPacked)
            {
                // A resting grain that loses its support drops at pile speed at once. Starting from zero, a column
                // over the spout would keep bumping into itself and choke the flow.
                if (grain.velocity.y == 0f) grain.velocity.y = -settings.packedSpeed;
                grain.velocity.y = math.max(grain.velocity.y - speedGain, isPacked ? -settings.packedSpeed : -settings.maxSpeed);
                float2 travel = grain.velocity * cellsPerSpeed;
                int parts = math.max(1, (int)math.ceil(math.cmax(math.abs(travel))));
                travel /= parts;

                for (int i = 0; i < parts; i++)
                {
                    float2 moved = grain.offset + travel;
                    int2 shift = (int2)math.floor(moved);
                    if (shift.x != 0 && !IsFree(cell + new int2(shift.x, 0)))
                    {
                        // Hit something sideways: lose most of the sideways speed and keep falling.
                        grain.velocity.x *= -0.2f;
                        travel.x = 0f;
                        moved.x = grain.offset.x;
                        shift.x = 0;
                    }

                    if (shift.y != 0 && !IsFree(cell + shift))
                    {
                        if (shift.y > 0)
                        {
                            grain.velocity.y = 0f;
                            return true;
                        }

                        cell.x += shift.x;
                        grain.offset.x = moved.x - shift.x;
                        return IsFree(cell + new int2(0, -1)) || TryStepDown(ref cell, ref grain, isPacked);
                    }

                    cell += shift;
                    grain.offset = moved - shift;
                    if (cell.y == 0) return true;
                }

                return true;
            }

            /// <summary>A grain with something below it: slide along a solid, tumble diagonally, roll, or come to rest.</summary>
            private bool TryStepDown(ref int2 cell, ref Motion grain, bool isPacked)
            {
                int below = IndexOf(cell + new int2(0, -1));
                if (cells[below] > LastSolid && motions[below].velocity.y < 0f)
                {
                    // A falling grain is no support: follow it at its speed.
                    grain.velocity.y = math.max(grain.velocity.y, motions[below].velocity.y);
                    return true;
                }

                float impact = -grain.velocity.y;
                int slope = slides[IndexOf(cell)];
                int slide = math.abs(slope) == 1 ? slope : 0;
                int side = slope != 0 ? (int)math.sign(slope) :
                    math.abs(grain.velocity.x) > 0.2f ? (int)math.sign(grain.velocity.x) : random.NextBool() ? 1 : -1;
                if (impact > ImpactSpeed)
                    grain.velocity.x = side * (math.max(grain.velocity.x * side, 0f) +
                                               impact * settings.landingSlide * random.NextFloat(0.4f, 1f));
                grain.velocity.y = 0f;

                // Packed grains share one speed whichever way they give, or the pile would empty through a narrow pipe.
                if (isPacked && random.NextFloat() > settings.packedSpeed * cellsPerSpeed) return true;

                if (slide != 0 && TrySlide(ref cell, ref grain, slide)) return true;

                for (int attempt = 0; attempt < 2; attempt++, side = -side)
                {
                    if (!CanTumble(cell, side)) continue;
                    cell += new int2(side, -1);
                    grain.velocity = new float2(side * math.max(math.abs(grain.velocity.x) * 0.9f, 0.5f), 0f);
                    return true;
                }

                for (int attempt = 0; attempt < 2; attempt++, side = -side)
                {
                    if (!CanRoll(cell, side, RollReach)) continue;
                    if (random.NextFloat() >= settings.rollChance) return true;
                    cell.x += side;
                    grain.velocity = new float2(side * 0.5f, 0f);
                    return true;
                }

                grain.velocity = 0f;
                return false;
            }

            private bool TrySlide(ref int2 cell, ref Motion grain, int slide)
            {
                float speed = math.abs(grain.velocity.x);
                int reach = math.max(1, (int)(speed * cellsPerSpeed + random.NextFloat()));
                bool hasMoved = false;
                for (int i = 0; i < reach && cell.y > 0 && slides[IndexOf(cell)] == slide; i++)
                {
                    int2 beside = cell + new int2(slide, 0);
                    if (!IsFree(beside)) break;
                    int2 below = beside + new int2(0, -1);
                    cell = IsFree(below) ? below : beside;
                    hasMoved = true;
                }

                // Friction pulls the slide toward a steady speed, so a long slope does not keep adding momentum.
                if (hasMoved) grain.velocity.x = slide * math.lerp(speed, settings.packedSpeed * 2f, 0.1f);
                return hasMoved;
            }

            // Sand beside the grain does not block it, but a solid does: grains must not squeeze through wall corners.
            private bool CanTumble(int2 cell, int side) =>
                IsFree(cell + new int2(side, -1)) && !IsSolid(cells[IndexOf(cell + new int2(side, 0))]);

            /// <summary>Whether the way sideways is open and drops within reach.</summary>
            private bool CanRoll(int2 cell, int side, int reach)
            {
                for (int k = 1; k <= reach; k++)
                {
                    if (!IsFree(cell + new int2(side * k, 0))) return false;
                    if (IsFree(cell + new int2(side * k, -1))) return true;
                }

                return false;
            }

            /// <summary>Boxed in from the sides and above, as inside a pile or a full spout; a loose cloud never is.</summary>
            private bool IsPacked(int2 at) =>
                !IsFree(at + new int2(-1, 0)) && !IsFree(at + new int2(1, 0)) &&
                !IsFree(at + new int2(-1, 1)) && !IsFree(at + new int2(0, 1)) && !IsFree(at + new int2(1, 1));

            private int IndexOf(int2 at) => at.y * size.x + at.x;

            private bool IsFree(int2 at) => math.all(at >= 0) && math.all(at < size) && cells[IndexOf(at)] == Empty;

            private void KeepAwake(int2 at)
            {
                int2 low = math.max(at - new int2(2, 1), 0) / ChunkSize;
                int2 high = math.min(at + new int2(2, 1), size - 1) / ChunkSize;
                for (int y = low.y; y <= high.y; y++)
                for (int x = low.x; x <= high.x; x++)
                {
                    activeNow[y * chunkCount.x + x] = 1;
                    activeNext[y * chunkCount.x + x] = 1;
                }
            }
        }
    }
}
