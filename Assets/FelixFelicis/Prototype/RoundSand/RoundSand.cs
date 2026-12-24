using System;
using FelixFelicis.Prototype.ParticleRendering;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;

namespace FelixFelicis.Prototype.RoundSandSim
{
    public struct RoundGrain
    {
        public float2 position;
        public float2 velocity;
        public float radius;
        public uint color;
        public int stillSteps;
        public float2 launch; // velocity taken when the hold ends
        public int hold; // steps left as part of a block that has not crumbled yet
        public int wakeReach; // grain layers around this grain that it still wakes
    }

    [Serializable]
    public struct RoundSandSettings
    {
        public float gravity;
        [UnityEngine.Tooltip("Grain against grain. Lower gives flatter piles that run further; higher gives steeper ones.")]
        public float friction;
        [UnityEngine.Tooltip("Kept below the grain friction so a pile slides off a shallow floor instead of sticking to it.")]
        public float wallFriction;
    }

    /// <summary>
    /// Sand as round grains with contact impulses. Velocity is stored explicitly and overlap is pushed apart
    /// by moving positions only, so separating a compressed pile adds no speed.
    /// The board is cut into vertical strips that are solved on separate cores.
    /// </summary>
    public sealed class RoundSand : IDisposable
    {
        // Fixed, not taken from the device: the result must not depend on how many cores run it.
        private const int StripCount = 8;
        private const int ContactsPerGrain = 12;
        // Side of a wall tile, in cells: smaller tiles hold fewer walls each but take longer to fill.
        private const int CellsPerWallTile = 8;
        // Below this many moving grains, handing work to other cores costs more than it saves.
        private const int ParallelGrainCount = 2000;

        private const int Substeps = 3;
        private const int Iterations = 8;
        // Fewer and grains at the bottom of a deep pile rest pressed into each other.
        private const int SeparatePasses = 5;
        // Share of a downward push the lower grain of a stacked pair takes: higher and deep piles get crushed,
        // lower and sand draining through a gap stands as a column.
        private const float LowerGrainShare = 0.3f;
        // A lower grain falling this fast rests on nothing, so it gives way fully: holding it back would pump the middle
        // of a draining pile upward while the sides flow in under it.
        private const float UnsupportedSpeed = 1f;
        // How much a hit from above counts against that: lower and falling blocks bury themselves in the pile,
        // higher and the middle bulges again.
        private const float ImpactWeight = 15f;
        // Faster grains would pass through each other between two steps.
        private const float MaxSpeed = 7f;
        // Anything faster also wakes the sand around it: were waking harder than falling asleep, sand draining slowly
        // would leave a sleeping clump hanging in the air.
        private const float SleepSpeed = 0.1f;
        private const int SleepSteps = 20;
        // Grain layers woken around moving sand: fewer and slopes freeze steeper than loose sand lies.
        private const int WakeLayers = 9;

        private static readonly ProfilerMarker SortMarker = new("RoundSand.Sort");
        private static readonly ProfilerMarker FindMarker = new("RoundSand.GrainContacts");
        private static readonly ProfilerMarker SolveMarker = new("RoundSand.Solve");
        private static readonly ProfilerMarker MoveMarker = new("RoundSand.Move");

        private readonly float2 origin;
        private readonly float cellSize;
        private readonly int2 size;
        private readonly int2 wallTiles;
        private readonly float wallTileSize;
        private readonly float maxRadius;
        private NativeArray<RoundGrain> grains;
        private NativeArray<RoundGrain> spareGrains;
        // What the solver reads and writes of each grain, copied out so that a sweep touches little memory.
        private NativeArray<Disc> discs;
        private NativeArray<float2> velocities;
        private NativeArray<bool> isFixed;
        private NativeArray<int> cells;
        private NativeArray<int> cellStarts;
        private NativeArray<int> columnAwake;
        private NativeArray<int> stripFirstGrain;
        private NativeArray<int> tileStarts;
        private NativeList<int> tileWalls;
        private NativeArray<Pair> pairs;
        private NativeArray<Contact> contacts;
        private NativeArray<int> contactCounts;
        private NativeArray<byte> wakeFlags;
        private NativeReference<int> awakeCount;
        private NativeReference<int> jobResult;
        // Nothing moves and nothing can start to: the whole step is skipped until something disturbs the sand.
        private bool isAllAsleep;

        public int Count { get; private set; }
        /// <summary>Changes whenever a grain may have moved, appeared or gone.</summary>
        public int Revision { get; private set; }
        public int Capacity => grains.Length;
        public NativeArray<RoundGrain> Grains => grains;

        public RoundSand(float2 min, float2 max, float maxRadius, int capacity)
        {
            origin = min;
            cellSize = maxRadius * 2.5f;
            size = (int2)math.ceil((max - min) / cellSize);
            wallTiles = (size + CellsPerWallTile - 1) / CellsPerWallTile;
            wallTileSize = cellSize * CellsPerWallTile;
            this.maxRadius = maxRadius;
            grains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent);
            spareGrains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            discs = new NativeArray<Disc>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            velocities = new NativeArray<float2>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            isFixed = new NativeArray<bool>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            cells = new NativeArray<int>(capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            cellStarts = new NativeArray<int>(size.x * size.y + 2, Allocator.Persistent);
            columnAwake = new NativeArray<int>(size.x, Allocator.Persistent);
            stripFirstGrain = new NativeArray<int>(StripCount + 1, Allocator.Persistent);
            tileStarts = new NativeArray<int>(wallTiles.x * wallTiles.y + 2, Allocator.Persistent);
            tileWalls = new NativeList<int>(Allocator.Persistent);
            // Left unwritten, the pages no contact ever reaches cost no memory.
            pairs = new NativeArray<Pair>(capacity * ContactsPerGrain, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            contacts = new NativeArray<Contact>(capacity * ContactsPerGrain, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            contactCounts = new NativeArray<int>(StripCount, Allocator.Persistent);
            wakeFlags = new NativeArray<byte>(capacity, Allocator.Persistent);
            awakeCount = new NativeReference<int>(Allocator.Persistent);
            jobResult = new NativeReference<int>(Allocator.Persistent);
        }

        public void Spawn(float2 position, float2 launch, int holdSteps, float radius, uint color)
        {
            isAllAsleep = false;
            Revision++;
            grains[Count++] = new RoundGrain
            {
                position = position, launch = launch, velocity = holdSteps > 0 ? 0f : launch, hold = holdSteps,
                radius = radius, color = color
            };
        }

        public void RemoveBelow(float height)
        {
            if (isAllAsleep) return;
            Revision++;
            for (int i = Count - 1; i >= 0; i--)
                if (grains[i].position.y < height) grains[i] = grains[--Count];
        }

        /// <summary>Removes the grains below a height and adds the colour of each one to the list.</summary>
        public void RemoveBelow(float height, NativeList<uint> removedColors)
        {
            // Resting sand crosses no line; the walk over every grain is most of a still board's cost.
            if (isAllAsleep) return;
            jobResult.Value = Count;
            new RemoveBelowJob { height = height, grains = grains, removedColors = removedColors, count = jobResult }.Run();
            Count = jobResult.Value;
            Revision++;
        }

        /// <summary>Number of drawn dots per grain: a shaded backing dot and the grain itself.</summary>
        public const int DotsPerGrain = 2;

        /// <summary>
        /// Writes every backing dot first, then every grain at its own size, into Count * DotsPerGrain entries.
        /// </summary>
        public void WriteRenderData(NativeSlice<ParticleRenderData> target, float2 paneOffset, float backingRadius,
            float backingShade, float grainScale)
        {
            new WriteDotsJob
            {
                count = Count, grains = grains, target = target, paneOffset = paneOffset,
                backingRadius = backingRadius, backingShade = backingShade, grainScale = grainScale
            }.Run();
        }

        public void Clear()
        {
            Count = 0;
            Revision++;
        }

        /// <summary>
        /// Wakes the resting grains that lean on a wall piece which is being taken away, and through them
        /// the sand that piece carried.
        /// </summary>
        public void WakeAt(in WallSegment wall, float wallRadius)
        {
            new WakeAtJob { count = Count, grains = grains, wall = wall, wallRadius = wallRadius, wokenCount = jobResult }.Run();
            if (jobResult.Value > 0) isAllAsleep = false;
        }

        public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
        {
            if (Count == 0 || isAllAsleep) return;
            Revision++;
            float h = deltaTime / Substeps;
            new SortWallsJob
            {
                origin = origin, tileSize = wallTileSize, tiles = wallTiles, walls = walls,
                // As far as a grain ever looks for a wall, and a little more to be safe from rounding.
                reach = (maxRadius * 2f + wallRadius + MaxSpeed * h) * 1.01f, tileStarts = tileStarts, tileWalls = tileWalls
            }.Run();
            for (int s = 0; s < Substeps; s++)
            {
                SortMarker.Begin();
                new SortJob
                {
                    origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, spareGrains = spareGrains,
                    areBodiesCurrent = s > 0, discs = discs, velocities = velocities, isFixed = isFixed, cells = cells,
                    cellStarts = cellStarts, columnAwake = columnAwake, stripFirstGrain = stripFirstGrain,
                    awakeCount = awakeCount, isReordered = jobResult, fallSpeed = settings.gravity * h
                }.Run();
                if (jobResult.Value != 0) (grains, spareGrains) = (spareGrains, grains);
                SortMarker.End();
                if (awakeCount.Value == 0) continue;
                bool isParallel = awakeCount.Value >= ParallelGrainCount;

                FindMarker.Begin();
                var find = new FindContactsJob
                {
                    origin = origin, cellSize = cellSize, size = size, discs = discs, velocities = velocities, isFixed = isFixed,
                    cellStarts = cellStarts, stripFirstGrain = stripFirstGrain, pairs = pairs, contacts = contacts,
                    contactCounts = contactCounts, walls = walls, tileSize = wallTileSize, tiles = wallTiles,
                    tileStarts = tileStarts, tileWalls = tileWalls.AsArray(), wallRadius = wallRadius, settings = settings, h = h
                };
                if (isParallel) find.Schedule(StripCount, 1).Complete();
                else find.Run(StripCount);
                FindMarker.End();

                SolveMarker.Begin();
                var solve = new SolveJob
                {
                    velocities = velocities, isFixed = isFixed, stripFirstGrain = stripFirstGrain, pairs = pairs,
                    contacts = contacts, contactCounts = contactCounts
                };
                if (isParallel) ScheduleSweeps(solve, Iterations).Complete();
                else new SolveAllJob { solve = solve }.Run();
                SolveMarker.End();

                MoveMarker.Begin();
                new MoveJob
                {
                    count = Count, grains = grains, discs = discs, velocities = velocities, isFixed = isFixed,
                    stripFirstGrain = stripFirstGrain, pairs = pairs, contactCounts = contactCounts, wakeFlags = wakeFlags, h = h
                }.Run();
                var separate = new SeparateJob
                {
                    discs = discs, isFixed = isFixed, stripFirstGrain = stripFirstGrain, pairs = pairs, contacts = contacts,
                    contactCounts = contactCounts, wallRadius = wallRadius
                };
                if (isParallel) ScheduleSweeps(separate, SeparatePasses).Complete();
                else new SeparateAllJob { separate = separate }.Run();
                MoveMarker.End();
            }

            new SleepJob { count = Count, grains = grains, discs = discs, velocities = velocities, awakeCount = awakeCount }.Run();
            isAllAsleep = awakeCount.Value == 0;
        }

        // A strip also moves grains of the strip to its right, so neighbouring strips never run together.
        private static JobHandle ScheduleSweeps(SolveJob job, int sweeps)
        {
            JobHandle handle = default;
            for (int k = 0; k < sweeps; k++)
                for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
                    handle = job.Schedule(StripCount / 2, 1, handle);
            return handle;
        }

        private static JobHandle ScheduleSweeps(SeparateJob job, int sweeps)
        {
            JobHandle handle = default;
            for (int k = 0; k < sweeps; k++)
                for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
                    handle = job.Schedule(StripCount / 2, 1, handle);
            return handle;
        }

        public void Dispose()
        {
            grains.Dispose();
            spareGrains.Dispose();
            discs.Dispose();
            velocities.Dispose();
            isFixed.Dispose();
            cells.Dispose();
            cellStarts.Dispose();
            columnAwake.Dispose();
            stripFirstGrain.Dispose();
            tileStarts.Dispose();
            tileWalls.Dispose();
            pairs.Dispose();
            contacts.Dispose();
            contactCounts.Dispose();
            wakeFlags.Dispose();
            awakeCount.Dispose();
            jobResult.Dispose();
        }

        /// <summary>Sleeping grains and grains still held in a block carry load without moving.</summary>
        private static bool IsFixed(in RoundGrain grain) => grain.hold > 0 || grain.stillSteps >= SleepSteps;

        private struct Disc
        {
            public float2 position;
            public float radius;
        }

        /// <summary>The two sides of a contact. Kept apart from the rest: pushing grains apart needs little else.</summary>
        private struct Pair
        {
            public const int Wall = -1;

            public int a;
            public int b;
        }

        private struct Contact
        {
            public float2 normal; // a → b
            public float closingSpeed; // speed at which the gap closes within this substep, 0 when touching
            public float push;
            public float drag;
            public float friction;
            // Between grains: how easily a and b give way to a push. Against a wall: the wall's closest point.
            public float2 weightsOrWallPoint;
        }

        [BurstCompile]
        private struct RemoveBelowJob : IJob
        {
            public float height;
            public NativeArray<RoundGrain> grains;
            public NativeList<uint> removedColors;
            public NativeReference<int> count;

            public void Execute()
            {
                int left = count.Value;
                for (int i = left - 1; i >= 0; i--)
                {
                    if (grains[i].position.y >= height) continue;
                    removedColors.Add(grains[i].color);
                    grains[i] = grains[--left];
                }

                count.Value = left;
            }
        }

        [BurstCompile]
        private struct WakeAtJob : IJob
        {
            public int count;
            public NativeArray<RoundGrain> grains;
            public WallSegment wall;
            public float wallRadius;
            public NativeReference<int> wokenCount;

            public void Execute()
            {
                int woken = 0;
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    if (grain.stillSteps == 0) continue; // already moving, so it carried nothing
                    // A grain's width of slack: resting grains sit a little off the wall.
                    float reach = wallRadius + grain.radius * 3f;
                    if (math.distancesq(wall.ClosestPoint(grain.position), grain.position) > reach * reach) continue;
                    grain.stillSteps = 0;
                    grain.wakeReach = byte.MaxValue;
                    grains[i] = grain;
                    woken++;
                }

                wokenCount.Value = woken;
            }
        }

        [BurstCompile]
        private struct WriteDotsJob : IJob
        {
            public int count;
            [ReadOnly] public NativeArray<RoundGrain> grains;
            [WriteOnly] public NativeSlice<ParticleRenderData> target;
            public float2 paneOffset;
            public float backingRadius;
            public float backingShade;
            public float grainScale;

            public void Execute()
            {
                // Dots are painted in order, so a grain drawn larger than itself gets cut into slivers by its neighbours.
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    float2 center = grain.position + paneOffset;
                    target[i] = new ParticleRenderData
                        { center = center, radius = backingRadius, packedColor = Shade(grain.color, backingShade) };
                    target[count + i] = new ParticleRenderData
                        { center = center, radius = grain.radius * grainScale, packedColor = grain.color };
                }
            }

            private static uint Shade(uint packedColor, float shade)
            {
                uint red = (uint)((packedColor & 0xFF) * shade);
                uint green = (uint)(((packedColor >> 8) & 0xFF) * shade);
                uint blue = (uint)(((packedColor >> 16) & 0xFF) * shade);
                return red | (green << 8) | (blue << 16) | (packedColor & 0xFF000000);
            }
        }

        private static int2 CellAt(float2 position, float2 origin, float cellSize, int2 size) =>
            math.clamp((int2)math.floor((position - origin) / cellSize), 0, size - 1);

        /// <summary>
        /// Lists for every tile of the board the walls that a grain in it can touch, so that a grain looks at
        /// one or two walls instead of all of them. Walls keep their order within a tile.
        /// </summary>
        [BurstCompile]
        private struct SortWallsJob : IJob
        {
            public float2 origin;
            public float tileSize;
            public int2 tiles;
            [ReadOnly] public NativeArray<WallSegment> walls;
            public float reach;
            public NativeArray<int> tileStarts;
            public NativeList<int> tileWalls;

            public void Execute()
            {
                for (int i = 0; i < tileStarts.Length; i++) tileStarts[i] = 0;
                for (int w = 0; w < walls.Length; w++)
                {
                    GetTiles(walls[w], out int2 from, out int2 to);
                    for (int x = from.x; x <= to.x; x++)
                        for (int y = from.y; y <= to.y; y++) tileStarts[x * tiles.y + y + 2]++;
                }

                for (int i = 2; i < tileStarts.Length; i++) tileStarts[i] += tileStarts[i - 1];
                tileWalls.ResizeUninitialized(tileStarts[tileStarts.Length - 1]);
                for (int w = 0; w < walls.Length; w++)
                {
                    GetTiles(walls[w], out int2 from, out int2 to);
                    for (int x = from.x; x <= to.x; x++)
                        for (int y = from.y; y <= to.y; y++) tileWalls[tileStarts[x * tiles.y + y + 1]++] = w;
                }
            }

            private void GetTiles(in WallSegment wall, out int2 from, out int2 to)
            {
                from = CellAt(math.min(wall.start, wall.end) - reach, origin, tileSize, tiles);
                to = CellAt(math.max(wall.start, wall.end) + reach, origin, tileSize, tiles);
            }
        }

        /// <summary>
        /// Applies gravity, sorts grains by cell, column after column, and cuts the board into strips.
        /// </summary>
        [BurstCompile]
        private struct SortJob : IJob
        {
            public float2 origin;
            public float cellSize;
            public int2 size;
            public int count;
            public NativeArray<RoundGrain> grains;
            public NativeArray<RoundGrain> spareGrains;
            public bool areBodiesCurrent; // discs and velocities hold the last substep's result, newer than the grains
            public NativeArray<Disc> discs;
            public NativeArray<float2> velocities;
            [WriteOnly] public NativeArray<bool> isFixed;
            public NativeArray<int> cells;
            public NativeArray<int> cellStarts;
            public NativeArray<int> columnAwake;
            public NativeArray<int> stripFirstGrain;
            public NativeReference<int> awakeCount;
            public NativeReference<int> isReordered; // 1: the sorted grains are in spareGrains
            public float fallSpeed;

            public void Execute()
            {
                for (int x = 0; x < size.x; x++) columnAwake[x] = 0;

                int awake = 0;
                int firstColumn = size.x;
                int lastColumn = 0;
                int lastCell = 0;
                bool isSorted = true;
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    if (areBodiesCurrent)
                    {
                        grain.position = discs[i].position;
                        grain.velocity = velocities[i];
                    }

                    int2 cell = CellAt(grain.position, origin, cellSize, size);
                    int cellIndex = cell.x * size.y + cell.y;
                    cells[i] = cellIndex;
                    firstColumn = math.min(firstColumn, cell.x);
                    lastColumn = math.max(lastColumn, cell.x);
                    isSorted &= cellIndex >= lastCell;
                    lastCell = cellIndex;
                    if (!IsFixed(grain))
                    {
                        columnAwake[cell.x]++;
                        awake++;
                        grain.velocity.y -= fallSpeed;
                        float speed = math.length(grain.velocity);
                        if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
                    }

                    grains[i] = grain;
                }

                // Only the columns with sand and the one on either side, the furthest a grain looks, are kept up to date.
                int firstCell = math.max(firstColumn - 1, 0) * size.y;
                int endCell = math.min(lastColumn + 2, size.x) * size.y;
                for (int i = firstCell; i < endCell + 2; i++) cellStarts[i] = 0;
                for (int i = 0; i < count; i++) cellStarts[cells[i] + 2]++;
                int passed = 0;
                for (int i = firstCell + 2; i < endCell + 2; i++)
                {
                    passed += cellStarts[i];
                    cellStarts[i] = passed;
                }

                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    int target = cellStarts[cells[i] + 1]++;
                    if (!isSorted) spareGrains[target] = grain;
                    discs[target] = new Disc { position = grain.position, radius = grain.radius };
                    velocities[target] = grain.velocity;
                    isFixed[target] = IsFixed(grain);
                }

                CutStrips(awake, firstColumn, lastColumn);
                awakeCount.Value = awake;
                isReordered.Value = isSorted ? 0 : 1;
            }

            // Strips hold equal numbers of moving grains, so each core gets the same share of work.
            // Every strip but the trailing empty ones is at least one column wide.
            private void CutStrips(int awake, int firstColumn, int lastColumn)
            {
                int strip = 1;
                int passed = 0;
                stripFirstGrain[0] = 0;
                for (int x = firstColumn; x <= lastColumn && strip < StripCount && awake > 0; x++)
                {
                    passed += columnAwake[x];
                    if (passed * StripCount >= strip * awake) stripFirstGrain[strip++] = cellStarts[(x + 1) * size.y];
                }

                while (strip <= StripCount) stripFirstGrain[strip++] = count;
            }
        }

        /// <summary>
        /// Lists the contacts of the moving grains of one strip: walls first, so each solver sweep carries
        /// the pile's weight upward from its supports.
        /// </summary>
        [BurstCompile]
        private struct FindContactsJob : IJobParallelFor
        {
            public float2 origin;
            public float cellSize;
            public int2 size;
            [ReadOnly] public NativeArray<Disc> discs;
            [ReadOnly] public NativeArray<float2> velocities;
            [ReadOnly] public NativeArray<bool> isFixed;
            [ReadOnly] public NativeArray<int> cellStarts;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [WriteOnly] [NativeDisableParallelForRestriction] public NativeArray<Pair> pairs;
            [WriteOnly] [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
            [WriteOnly] public NativeArray<int> contactCounts;
            [ReadOnly] public NativeArray<WallSegment> walls;
            public float tileSize;
            public int2 tiles;
            [ReadOnly] public NativeArray<int> tileStarts;
            [ReadOnly] public NativeArray<int> tileWalls;
            public float wallRadius;
            public RoundSandSettings settings;
            public float h;

            public void Execute(int strip)
            {
                int first = stripFirstGrain[strip];
                int end = stripFirstGrain[strip + 1];
                int write = first * ContactsPerGrain;
                int limit = end * ContactsPerGrain;

                for (int i = first; i < end; i++)
                    if (!isFixed[i]) AddWallContacts(i, ref write, limit);

                // Only moving grains look for neighbours, so a resting pile costs almost nothing however large it is.
                for (int i = first; i < end; i++)
                {
                    if (isFixed[i]) continue;
                    int2 cell = CellAt(discs[i].position, origin, cellSize, size);
                    int firstRow = math.max(cell.y - 1, 0);
                    int lastRow = math.min(cell.y + 1, size.y - 1);
                    for (int x = math.max(cell.x - 1, 0); x <= math.min(cell.x + 1, size.x - 1); x++)
                        AddGrainContacts(i, cellStarts[x * size.y + firstRow], cellStarts[x * size.y + lastRow + 1], ref write, limit);
                }

                contactCounts[strip] = write - first * ContactsPerGrain;
            }

            private void AddWallContacts(int a, ref int write, int limit)
            {
                Disc disc = discs[a];
                float touching = disc.radius + wallRadius;
                float reach = touching + math.length(velocities[a]) * h + disc.radius;
                int2 tile = CellAt(disc.position, origin, tileSize, tiles);
                int tileIndex = tile.x * tiles.y + tile.y;
                for (int i = tileStarts[tileIndex]; i < tileStarts[tileIndex + 1] && write < limit; i++)
                {
                    WallSegment wall = walls[tileWalls[i]];
                    float2 point = wall.ClosestPoint(disc.position);
                    float2 offset = point - disc.position;
                    float distanceSq = math.lengthsq(offset);
                    if (distanceSq >= reach * reach) continue;
                    float distance = math.sqrt(distanceSq);
                    // Friction alone would hold a grain balanced on the tip of a wall, so a tip has none.
                    bool isTip = math.distancesq(point, wall.start) < 1e-10f || math.distancesq(point, wall.end) < 1e-10f;
                    pairs[write] = new Pair { a = a, b = Pair.Wall };
                    contacts[write++] = new Contact
                    {
                        normal = distance > 1e-6f ? offset / distance : new float2(0f, -1f),
                        closingSpeed = math.max(distance - touching, 0f) / h,
                        friction = isTip ? 0f : settings.wallFriction,
                        weightsOrWallPoint = point
                    };
                }
            }

            private void AddGrainContacts(int a, int first, int end, ref int write, int limit)
            {
                Disc disc = discs[a];
                for (int b = first; b < end && write < limit; b++)
                {
                    if (b == a) continue;
                    bool otherFixed = isFixed[b];
                    // Two moving grains meet twice in the scan; the pair belongs to the lower index,
                    // which also keeps the other grain in this strip or the one to its right.
                    if (!otherFixed && b < a) continue;

                    Disc other = discs[b];
                    float2 offset = other.position - disc.position;
                    float touching = disc.radius + other.radius;
                    float reach = touching + math.min(disc.radius, other.radius) * 0.5f;
                    float distanceSq = math.lengthsq(offset);
                    if (distanceSq >= reach * reach) continue;

                    float distance = math.sqrt(distanceSq);
                    float2 normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f);
                    // The pile beneath holds the lower grain in place, so it barely gives way to the grain resting on it.
                    float share = LowerGrainShare;
                    if (!otherFixed)
                    {
                        float fall = -velocities[normal.y > 0f ? a : b].y;
                        float impact = math.abs(math.dot(velocities[a] - velocities[b], normal));
                        share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
                    }

                    float lowerShare = math.lerp(1f, share, math.saturate(math.abs(normal.y) * 2f));
                    float weightA = normal.y > 0f ? lowerShare : 1f;
                    float weightB = otherFixed ? 0f : normal.y > 0f ? 1f : lowerShare;
                    pairs[write] = new Pair { a = a, b = b };
                    contacts[write++] = new Contact
                    {
                        normal = normal, closingSpeed = math.max(distance - touching, 0f) / h, friction = settings.friction,
                        weightsOrWallPoint = new float2(weightA, weightB)
                    };
                }
            }
        }

        /// <summary>One solver sweep over every second strip, starting at <see cref="firstStrip"/>.</summary>
        [BurstCompile]
        private struct SolveJob : IJobParallelFor
        {
            public int firstStrip;
            [NativeDisableParallelForRestriction] public NativeArray<float2> velocities;
            [ReadOnly] public NativeArray<bool> isFixed;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [ReadOnly] public NativeArray<Pair> pairs;
            [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
            [ReadOnly] public NativeArray<int> contactCounts;

            public void Execute(int index)
            {
                int strip = firstStrip + index * 2;
                int c = stripFirstGrain[strip] * ContactsPerGrain;
                int end = c + contactCounts[strip];
                for (; c < end && pairs[c].b == Pair.Wall; c++)
                {
                    float2 velocity = velocities[pairs[c].a];
                    velocities[pairs[c].a] = velocity - Impulse(c, 0f - velocity, 1f);
                }

                while (c < end)
                {
                    // All contacts of one grain follow each other, so its velocity stays at hand until the last of them.
                    int a = pairs[c].a;
                    float2 velocity = velocities[a];
                    for (; c < end && pairs[c].a == a; c++)
                    {
                        int b = pairs[c].b;
                        float2 weights = contacts[c].weightsOrWallPoint;
                        float2 impulse = Impulse(c, velocities[b] - velocity, weights.x + weights.y);
                        velocity -= impulse * weights.x;
                        if (!isFixed[b]) velocities[b] += impulse * weights.y;
                    }

                    velocities[a] = velocity;
                }
            }

            /// <summary>Updates the push and drag of a contact and returns what they changed by.</summary>
            private float2 Impulse(int c, float2 relative, float weights)
            {
                Contact contact = contacts[c];
                float approach = math.dot(relative, contact.normal) + contact.closingSpeed;
                // Most neighbours never touch: no push before, none now, and drag is never more than a share of push.
                if (contact.push == 0f && approach >= 0f) return 0f;
                float push = math.max(contact.push - approach / weights, 0f);
                float2 impulse = contact.normal * (push - contact.push);
                contact.push = push;

                float2 tangent = new float2(-contact.normal.y, contact.normal.x);
                float limit = contact.friction * push;
                float drag = math.clamp(contact.drag - math.dot(relative, tangent) / weights, -limit, limit);
                impulse += tangent * (drag - contact.drag);
                contact.drag = drag;
                contacts[c] = contact;
                return impulse;
            }
        }

        /// <summary>Every sweep in one go: handing over few grains piecemeal costs more than solving them.</summary>
        [BurstCompile]
        private struct SolveAllJob : IJob
        {
            public SolveJob solve;

            public void Execute()
            {
                for (int k = 0; k < Iterations; k++)
                    for (solve.firstStrip = 0; solve.firstStrip < 2; solve.firstStrip++)
                        for (int i = 0; i < StripCount / 2; i++) solve.Execute(i);
            }
        }

        [BurstCompile]
        private struct MoveJob : IJob
        {
            public int count;
            public NativeArray<RoundGrain> grains;
            public NativeArray<Disc> discs;
            [ReadOnly] public NativeArray<float2> velocities;
            [ReadOnly] public NativeArray<bool> isFixed;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [ReadOnly] public NativeArray<Pair> pairs;
            [ReadOnly] public NativeArray<int> contactCounts;
            public NativeArray<byte> wakeFlags;
            public float h;

            public void Execute()
            {
                // A resting grain acts as a fixed wall, so moving sand wakes the layers around it;
                // otherwise a pile stands as a cliff once the sand beside or below it has flowed away.
                for (int strip = 0; strip < StripCount; strip++)
                {
                    int first = stripFirstGrain[strip] * ContactsPerGrain;
                    int end = first + contactCounts[strip];
                    for (int c = first; c < end; c++)
                    {
                        Pair pair = pairs[c];
                        if (pair.b == Pair.Wall || !isFixed[pair.b]) continue;
                        if (grains[pair.b].hold > 0)
                        {
                            // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
                            wakeFlags[pair.a] = (byte)math.max(wakeFlags[pair.a], 1);
                            continue;
                        }

                        bool isMoving = math.lengthsq(velocities[pair.a]) > SleepSpeed * SleepSpeed;
                        int reach = math.min(isMoving ? WakeLayers : grains[pair.a].wakeReach - 1, byte.MaxValue);
                        if (reach > wakeFlags[pair.b]) wakeFlags[pair.b] = (byte)reach;
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    if (wakeFlags[i] != 0)
                    {
                        RoundGrain grain = grains[i];
                        grain.stillSteps = 0;
                        grain.wakeReach = wakeFlags[i];
                        grains[i] = grain;
                        wakeFlags[i] = 0;
                    }

                    Disc disc = discs[i];
                    disc.position += velocities[i] * h;
                    discs[i] = disc;
                }
            }
        }

        /// <summary>Pushes overlapping grains apart in every second strip, starting at <see cref="firstStrip"/>.</summary>
        [BurstCompile]
        private struct SeparateJob : IJobParallelFor
        {
            public int firstStrip;
            [NativeDisableParallelForRestriction] public NativeArray<Disc> discs;
            // As it was when the contacts were found: a grain woken during this substep acts as fixed until the next.
            [ReadOnly] public NativeArray<bool> isFixed;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [ReadOnly] public NativeArray<Pair> pairs;
            [ReadOnly] public NativeArray<Contact> contacts;
            [ReadOnly] public NativeArray<int> contactCounts;
            public float wallRadius;

            public void Execute(int index)
            {
                int strip = firstStrip + index * 2;
                int c = stripFirstGrain[strip] * ContactsPerGrain;
                int end = c + contactCounts[strip];
                for (; c < end && pairs[c].b == Pair.Wall; c++) PushOffWall(pairs[c].a, contacts[c]);

                while (c < end)
                {
                    int pusher = pairs[c].a;
                    Disc a = discs[pusher];
                    float slop = a.radius * 0.02f;
                    for (; c < end && pairs[c].a == pusher; c++)
                    {
                        Disc b = discs[pairs[c].b];
                        float2 between = b.position - a.position;
                        float distance = math.length(between);
                        float overlap = a.radius + b.radius - slop - distance;
                        if (overlap <= 0f || distance < 1e-6f) continue;

                        // Both grains give way alike, unlike in the solver: favouring the upper one lifts it off the lower,
                        // so the core of a draining pile stays put and sand from the top slides past it and leaves first.
                        float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f);
                        if (isFixed[pairs[c].b])
                        {
                            a.position -= correction;
                            continue;
                        }

                        correction *= 0.5f;
                        a.position -= correction;
                        b.position += correction;
                        discs[pairs[c].b] = b;
                    }

                    discs[pusher] = a;
                }
            }

            private void PushOffWall(int a, in Contact contact)
            {
                Disc disc = discs[a];
                float2 offset = contact.weightsOrWallPoint - disc.position;
                float depth = disc.radius + wallRadius - math.dot(offset, contact.normal);
                // Leaving the end of a wall also shortens the projection; only true overlap counts.
                if (depth <= 0f || math.length(offset) >= disc.radius + wallRadius) return;
                disc.position -= contact.normal * depth;
                discs[a] = disc;
            }
        }

        [BurstCompile]
        private struct SeparateAllJob : IJob
        {
            public SeparateJob separate;

            public void Execute()
            {
                for (int k = 0; k < SeparatePasses; k++)
                    for (separate.firstStrip = 0; separate.firstStrip < 2; separate.firstStrip++)
                        for (int i = 0; i < StripCount / 2; i++) separate.Execute(i);
            }
        }

        /// <summary>Brings the solver's result back into the grains and puts those that stay still to sleep.</summary>
        [BurstCompile]
        private struct SleepJob : IJob
        {
            public int count;
            public NativeArray<RoundGrain> grains;
            [ReadOnly] public NativeArray<Disc> discs;
            [ReadOnly] public NativeArray<float2> velocities;
            [WriteOnly] public NativeReference<int> awakeCount; // held grains count too: they are about to move

            public void Execute()
            {
                int awake = 0;
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    grain.position = discs[i].position;
                    grain.velocity = velocities[i];
                    if (grain.hold > 0)
                    {
                        if (--grain.hold == 0) grain.velocity = grain.launch;
                        grains[i] = grain;
                        awake++;
                        continue;
                    }

                    bool isStill = math.lengthsq(grain.velocity) < SleepSpeed * SleepSpeed;
                    grain.stillSteps = isStill ? math.min(grain.stillSteps + 1, SleepSteps) : 0;
                    // A woken grain that stays put stops waking others, or two neighbours would keep each other awake.
                    if (isStill && grain.wakeReach > 0) grain.wakeReach--;
                    // The long reach of sand that lost its support must not travel with it into another pile.
                    if (!isStill) grain.wakeReach = math.min(grain.wakeReach, WakeLayers);
                    if (grain.stillSteps >= SleepSteps) grain.velocity = 0f;
                    else awake++;
                    grains[i] = grain;
                }

                awakeCount.Value = awake;
            }
        }
    }
}
