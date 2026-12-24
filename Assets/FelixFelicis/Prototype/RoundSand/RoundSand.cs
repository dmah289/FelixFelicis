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
        private NativeArray<RoundGrain> grains;
        private NativeArray<RoundGrain> sorted;
        private NativeArray<int> cellStarts;
        private NativeArray<int> columnAwake;
        private NativeArray<int> stripFirstGrain;
        private NativeArray<Contact> contacts;
        private NativeArray<int> contactCounts;
        private NativeArray<byte> wakeFlags;
        private NativeReference<int> awakeCount;
        // Nothing moves and nothing can start to: the whole step is skipped until something disturbs the sand.
        private bool isAllAsleep;

        public int Count { get; private set; }
        public int Capacity => grains.Length;
        public NativeArray<RoundGrain> Grains => grains;

        public RoundSand(float2 min, float2 max, float maxRadius, int capacity)
        {
            origin = min;
            cellSize = maxRadius * 2.5f;
            size = (int2)math.ceil((max - min) / cellSize);
            grains = new NativeArray<RoundGrain>(capacity, Allocator.Persistent);
            sorted = new NativeArray<RoundGrain>(capacity, Allocator.Persistent);
            cellStarts = new NativeArray<int>(size.x * size.y + 2, Allocator.Persistent);
            columnAwake = new NativeArray<int>(size.x, Allocator.Persistent);
            stripFirstGrain = new NativeArray<int>(StripCount + 1, Allocator.Persistent);
            contacts = new NativeArray<Contact>(capacity * ContactsPerGrain, Allocator.Persistent);
            contactCounts = new NativeArray<int>(StripCount, Allocator.Persistent);
            wakeFlags = new NativeArray<byte>(capacity, Allocator.Persistent);
            awakeCount = new NativeReference<int>(Allocator.Persistent);
        }

        public void Spawn(float2 position, float2 launch, int holdSteps, float radius, uint color)
        {
            isAllAsleep = false;
            grains[Count++] = new RoundGrain
            {
                position = position, launch = launch, velocity = holdSteps > 0 ? 0f : launch, hold = holdSteps,
                radius = radius, color = color
            };
        }

        public void RemoveBelow(float height)
        {
            if (isAllAsleep) return;
            for (int i = Count - 1; i >= 0; i--)
                if (grains[i].position.y < height) grains[i] = grains[--Count];
        }

        /// <summary>Removes the grains below a height and adds the colour of each one to the list.</summary>
        public void RemoveBelow(float height, NativeList<uint> removedColors)
        {
            // Resting sand crosses no line; the walk over every grain is most of a still board's cost.
            if (isAllAsleep) return;
            for (int i = Count - 1; i >= 0; i--)
            {
                if (grains[i].position.y >= height) continue;
                removedColors.Add(grains[i].color);
                grains[i] = grains[--Count];
            }
        }

        /// <summary>Number of drawn dots per grain: a shaded backing dot and the grain itself.</summary>
        public const int DotsPerGrain = 2;

        /// <summary>
        /// Writes every backing dot first, then every grain at its own size, into Count * DotsPerGrain entries.
        /// </summary>
        public void WriteRenderData(NativeSlice<ParticleRenderData> target, float2 paneOffset, float backingRadius,
            float backingShade, float grainScale)
        {
            // Dots are painted in order, so a grain drawn larger than itself gets cut into slivers by its neighbours.
            for (int i = 0; i < Count; i++)
            {
                RoundGrain grain = grains[i];
                float2 center = grain.position + paneOffset;
                target[i] = new ParticleRenderData
                    { center = center, radius = backingRadius, packedColor = Shade(grain.color, backingShade) };
                target[Count + i] = new ParticleRenderData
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

        public void Clear() => Count = 0;

        /// <summary>
        /// Wakes the resting grains that lean on a wall piece which is being taken away, and through them
        /// the sand that piece carried.
        /// </summary>
        public void WakeAt(in WallSegment wall, float wallRadius)
        {
            for (int i = 0; i < Count; i++)
            {
                RoundGrain grain = grains[i];
                // A grain's width of slack: resting grains sit a little off the wall.
                float reach = wallRadius + grain.radius * 3f;
                if (grain.stillSteps == 0) continue; // already moving, so it carried nothing
                if (math.distancesq(wall.ClosestPoint(grain.position), grain.position) > reach * reach) continue;
                isAllAsleep = false;
                grain.stillSteps = 0;
                grain.wakeReach = byte.MaxValue;
                grains[i] = grain;
            }
        }

        public void Step(float deltaTime, NativeArray<WallSegment> walls, float wallRadius, in RoundSandSettings settings)
        {
            if (Count == 0 || isAllAsleep) return;
            float h = deltaTime / Substeps;
            for (int s = 0; s < Substeps; s++)
            {
                SortMarker.Begin();
                new PrepareJob
                {
                    origin = origin, cellSize = cellSize, size = size, count = Count, grains = grains, sorted = sorted,
                    cellStarts = cellStarts, columnAwake = columnAwake, stripFirstGrain = stripFirstGrain,
                    awakeCount = awakeCount, settings = settings, h = h
                }.Run();
                SortMarker.End();
                if (awakeCount.Value == 0) continue;
                bool isParallel = awakeCount.Value >= ParallelGrainCount;

                FindMarker.Begin();
                var find = new FindContactsJob
                {
                    origin = origin, cellSize = cellSize, size = size, grains = grains, cellStarts = cellStarts,
                    stripFirstGrain = stripFirstGrain, contacts = contacts, contactCounts = contactCounts,
                    walls = walls, wallRadius = wallRadius, settings = settings, h = h
                };
                if (isParallel) find.Schedule(StripCount, 1).Complete();
                else find.Run(StripCount);
                FindMarker.End();

                SolveMarker.Begin();
                var solve = new SolveJob
                {
                    grains = grains, stripFirstGrain = stripFirstGrain, contacts = contacts,
                    contactCounts = contactCounts, h = h
                };
                for (int k = 0; k < Iterations; k++) RunBothHalves(ref solve, isParallel);
                SolveMarker.End();

                MoveMarker.Begin();
                new MoveJob
                {
                    count = Count, grains = grains, stripFirstGrain = stripFirstGrain, contacts = contacts,
                    contactCounts = contactCounts, wakeFlags = wakeFlags, h = h
                }.Run();
                var separate = new SeparateJob
                {
                    grains = grains, stripFirstGrain = stripFirstGrain, contacts = contacts,
                    contactCounts = contactCounts, wallRadius = wallRadius
                };
                for (int k = 0; k < SeparatePasses; k++) RunBothHalves(ref separate, isParallel);
                MoveMarker.End();
            }

            new SleepJob { count = Count, grains = grains, awakeCount = awakeCount }.Run();
            isAllAsleep = awakeCount.Value == 0;
        }

        // A strip also moves grains of the strip to its right, so neighbouring strips never run together.
        private static void RunBothHalves(ref SolveJob job, bool isParallel)
        {
            for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
                if (isParallel) job.Schedule(StripCount / 2, 1).Complete();
                else job.Run(StripCount / 2);
        }

        private static void RunBothHalves(ref SeparateJob job, bool isParallel)
        {
            for (job.firstStrip = 0; job.firstStrip < 2; job.firstStrip++)
                if (isParallel) job.Schedule(StripCount / 2, 1).Complete();
                else job.Run(StripCount / 2);
        }

        public void Dispose()
        {
            grains.Dispose();
            sorted.Dispose();
            cellStarts.Dispose();
            columnAwake.Dispose();
            stripFirstGrain.Dispose();
            contacts.Dispose();
            contactCounts.Dispose();
            wakeFlags.Dispose();
            awakeCount.Dispose();
        }

        /// <summary>Sleeping grains and grains still held in a block carry load without moving.</summary>
        private static bool IsFixed(in RoundGrain grain) => grain.hold > 0 || grain.stillSteps >= SleepSteps;

        private struct Contact
        {
            public int a;
            public int b; // -1: wall
            public float2 normal; // a → b
            public float2 wallPoint;
            public float gap;
            public float push;
            public float drag;
            public float friction;
            // Decided when the contact is found: a grain woken during this substep still acts as fixed until the next.
            public bool isOtherFixed;
            // How easily each grain gives way to a push.
            public float weightA;
            public float weightB;
        }

        /// <summary>Sorts grains by cell, column after column, applies gravity and cuts the board into strips.</summary>
        [BurstCompile]
        private struct PrepareJob : IJob
        {
            public float2 origin;
            public float cellSize;
            public int2 size;
            public int count;
            public NativeArray<RoundGrain> grains;
            public NativeArray<RoundGrain> sorted;
            public NativeArray<int> cellStarts;
            public NativeArray<int> columnAwake;
            public NativeArray<int> stripFirstGrain;
            public NativeReference<int> awakeCount;
            public RoundSandSettings settings;
            public float h;

            public void Execute()
            {
                for (int i = 0; i < cellStarts.Length; i++) cellStarts[i] = 0;
                for (int x = 0; x < size.x; x++) columnAwake[x] = 0;

                int awake = 0;
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    int2 cell = CellOf(grain.position);
                    cellStarts[cell.x * size.y + cell.y + 2]++;
                    if (IsFixed(grain)) continue;

                    columnAwake[cell.x]++;
                    awake++;
                    grain.velocity.y -= settings.gravity * h;
                    float speed = math.length(grain.velocity);
                    if (speed > MaxSpeed) grain.velocity *= MaxSpeed / speed;
                    grains[i] = grain;
                }

                for (int i = 2; i < cellStarts.Length; i++) cellStarts[i] += cellStarts[i - 1];
                for (int i = 0; i < count; i++)
                {
                    int2 cell = CellOf(grains[i].position);
                    sorted[cellStarts[cell.x * size.y + cell.y + 1]++] = grains[i];
                }

                NativeArray<RoundGrain>.Copy(sorted, grains, count);
                CutStrips(awake);
                awakeCount.Value = awake;
            }

            private int2 CellOf(float2 position) =>
                math.clamp((int2)math.floor((position - origin) / cellSize), 0, size - 1);

            // Strips hold equal numbers of moving grains, so each core gets the same share of work.
            // Every strip but the trailing empty ones is at least one column wide.
            private void CutStrips(int awake)
            {
                int strip = 1;
                int passed = 0;
                stripFirstGrain[0] = 0;
                for (int x = 0; x < size.x && strip < StripCount && awake > 0; x++)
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
            [ReadOnly] public NativeArray<RoundGrain> grains;
            [ReadOnly] public NativeArray<int> cellStarts;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
            public NativeArray<int> contactCounts;
            [ReadOnly] public NativeArray<WallSegment> walls;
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
                {
                    RoundGrain grain = grains[i];
                    if (!IsFixed(grain)) AddWallContacts(i, grain, ref write, limit);
                }

                // Only moving grains look for neighbours, so a resting pile costs almost nothing however large it is.
                for (int i = first; i < end; i++)
                {
                    RoundGrain grain = grains[i];
                    if (IsFixed(grain)) continue;
                    int2 cell = math.clamp((int2)math.floor((grain.position - origin) / cellSize), 0, size - 1);
                    int firstRow = math.max(cell.y - 1, 0);
                    int lastRow = math.min(cell.y + 1, size.y - 1);
                    for (int x = math.max(cell.x - 1, 0); x <= math.min(cell.x + 1, size.x - 1); x++)
                        AddGrainContacts(i, grain, cellStarts[x * size.y + firstRow], cellStarts[x * size.y + lastRow + 1],
                            ref write, limit);
                }

                contactCounts[strip] = write - first * ContactsPerGrain;
            }

            private void AddWallContacts(int a, in RoundGrain grain, ref int write, int limit)
            {
                float touching = grain.radius + wallRadius;
                float reach = touching + math.length(grain.velocity) * h + grain.radius;
                for (int w = 0; w < walls.Length && write < limit; w++)
                {
                    float2 point = walls[w].ClosestPoint(grain.position);
                    float2 offset = point - grain.position;
                    float distanceSq = math.lengthsq(offset);
                    if (distanceSq >= reach * reach) continue;
                    float distance = math.sqrt(distanceSq);
                    // Friction alone would hold a grain balanced on the tip of a wall, so a tip has none.
                    bool isTip = math.distancesq(point, walls[w].start) < 1e-10f || math.distancesq(point, walls[w].end) < 1e-10f;
                    contacts[write++] = new Contact
                    {
                        a = a, b = -1, gap = distance - touching, wallPoint = point, isOtherFixed = true, weightA = 1f,
                        friction = isTip ? 0f : settings.wallFriction,
                        normal = distance > 1e-6f ? offset / distance : new float2(0f, -1f)
                    };
                }
            }

            private void AddGrainContacts(int a, in RoundGrain grain, int first, int end, ref int write, int limit)
            {
                for (int b = first; b < end && write < limit; b++)
                {
                    if (b == a) continue;
                    RoundGrain other = grains[b];
                    bool otherFixed = IsFixed(other);
                    // Two moving grains meet twice in the scan; the pair belongs to the lower index,
                    // which also keeps the other grain in this strip or the one to its right.
                    if (!otherFixed && b < a) continue;

                    float2 offset = other.position - grain.position;
                    float touching = grain.radius + other.radius;
                    float reach = touching + math.min(grain.radius, other.radius) * 0.5f;
                    float distanceSq = math.lengthsq(offset);
                    if (distanceSq >= reach * reach) continue;

                    float distance = math.sqrt(distanceSq);
                    float2 normal = distance > 1e-6f ? offset / distance : new float2(0f, 1f);
                    float weightA = 1f;
                    float weightB = otherFixed ? 0f : 1f;
                    // The pile beneath holds the lower grain in place, so it barely gives way to the grain resting on it.
                    float share = LowerGrainShare;
                    if (!otherFixed)
                    {
                        float fall = -(normal.y > 0f ? grain : other).velocity.y;
                        float impact = math.abs(math.dot(grain.velocity - other.velocity, normal));
                        share = math.lerp(share, 1f, math.saturate((fall - impact * ImpactWeight) / UnsupportedSpeed));
                    }

                    float lowerShare = math.lerp(1f, share, math.saturate(math.abs(normal.y) * 2f));
                    if (normal.y > 0f) weightA *= lowerShare;
                    else weightB *= lowerShare;
                    contacts[write++] = new Contact
                    {
                        a = a, b = b, gap = distance - touching, normal = normal, isOtherFixed = otherFixed,
                        friction = settings.friction,
                        weightA = weightA, weightB = weightB
                    };
                }
            }
        }

        /// <summary>One solver sweep over every second strip, starting at <see cref="firstStrip"/>.</summary>
        [BurstCompile]
        private struct SolveJob : IJobParallelFor
        {
            public int firstStrip;
            [NativeDisableParallelForRestriction] public NativeArray<RoundGrain> grains;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [NativeDisableParallelForRestriction] public NativeArray<Contact> contacts;
            [ReadOnly] public NativeArray<int> contactCounts;
            public float h;

            public void Execute(int index)
            {
                int strip = firstStrip + index * 2;
                int first = stripFirstGrain[strip] * ContactsPerGrain;
                int end = first + contactCounts[strip];
                for (int c = first; c < end; c++)
                {
                    Contact contact = contacts[c];
                    float weights = contact.weightA + contact.weightB;
                    RoundGrain a = grains[contact.a];
                    RoundGrain b = contact.b >= 0 ? grains[contact.b] : default;
                    float2 relative = b.velocity - a.velocity;
                    float approach = math.dot(relative, contact.normal) + math.max(contact.gap, 0f) / h;
                    float push = math.max(contact.push - approach / weights, 0f);
                    float2 impulse = contact.normal * (push - contact.push);
                    contact.push = push;

                    float2 tangent = new float2(-contact.normal.y, contact.normal.x);
                    float limit = contact.friction * push;
                    float drag = math.clamp(contact.drag - math.dot(relative, tangent) / weights,
                        -limit, limit);
                    impulse += tangent * (drag - contact.drag);
                    contact.drag = drag;
                    contacts[c] = contact;

                    a.velocity -= impulse * contact.weightA;
                    grains[contact.a] = a;
                    if (contact.isOtherFixed) continue;
                    b.velocity += impulse * contact.weightB;
                    grains[contact.b] = b;
                }
            }
        }

        [BurstCompile]
        private struct MoveJob : IJob
        {
            public int count;
            public NativeArray<RoundGrain> grains;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [ReadOnly] public NativeArray<Contact> contacts;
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
                        Contact contact = contacts[c];
                        if (contact.b < 0 || !contact.isOtherFixed) continue;
                        if (grains[contact.b].hold > 0)
                        {
                            // A crumbling block lets go in a moment: a grain asleep against it would be left hanging in the air.
                            wakeFlags[contact.a] = (byte)math.max(wakeFlags[contact.a], 1);
                            continue;
                        }

                        RoundGrain mover = grains[contact.a];
                        bool isMoving = math.lengthsq(mover.velocity) > SleepSpeed * SleepSpeed;
                        int reach = math.min(isMoving ? WakeLayers : mover.wakeReach - 1, byte.MaxValue);
                        if (reach > wakeFlags[contact.b]) wakeFlags[contact.b] = (byte)reach;
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
                    if (wakeFlags[i] != 0)
                    {
                        grain.stillSteps = 0;
                        grain.wakeReach = wakeFlags[i];
                        wakeFlags[i] = 0;
                    }

                    grain.position += grain.velocity * h;
                    grains[i] = grain;
                }
            }
        }

        /// <summary>Pushes overlapping grains apart in every second strip, starting at <see cref="firstStrip"/>.</summary>
        [BurstCompile]
        private struct SeparateJob : IJobParallelFor
        {
            public int firstStrip;
            [NativeDisableParallelForRestriction] public NativeArray<RoundGrain> grains;
            [ReadOnly] public NativeArray<int> stripFirstGrain;
            [ReadOnly] public NativeArray<Contact> contacts;
            [ReadOnly] public NativeArray<int> contactCounts;
            public float wallRadius;

            public void Execute(int index)
            {
                int strip = firstStrip + index * 2;
                int first = stripFirstGrain[strip] * ContactsPerGrain;
                int end = first + contactCounts[strip];
                for (int c = first; c < end; c++)
                {
                    Contact contact = contacts[c];
                    RoundGrain a = grains[contact.a];
                    if (contact.b < 0)
                    {
                        float2 offset = contact.wallPoint - a.position;
                        float depth = a.radius + wallRadius - math.dot(offset, contact.normal);
                        // Leaving the end of a wall also shortens the projection; only true overlap counts.
                        if (depth <= 0f || math.length(offset) >= a.radius + wallRadius) continue;
                        a.position -= contact.normal * depth;
                        grains[contact.a] = a;
                        continue;
                    }

                    RoundGrain b = grains[contact.b];
                    float2 between = b.position - a.position;
                    float distance = math.length(between);
                    float slop = a.radius * 0.02f;
                    float overlap = a.radius + b.radius - slop - distance;
                    if (overlap <= 0f || distance < 1e-6f) continue;

                    // Both grains give way alike, unlike in the solver: favouring the upper one lifts it off the lower,
                    // so the core of a draining pile stays put and sand from the top slides past it and leaves first.
                    float2 correction = between / distance * math.min(overlap * 0.8f, a.radius * 0.4f);
                    if (!contact.isOtherFixed) correction *= 0.5f;
                    a.position -= correction;
                    grains[contact.a] = a;
                    if (contact.isOtherFixed) continue;
                    b.position += correction;
                    grains[contact.b] = b;
                }
            }
        }

        [BurstCompile]
        private struct SleepJob : IJob
        {
            public int count;
            public NativeArray<RoundGrain> grains;
            public NativeReference<int> awakeCount; // held grains count too: they are about to move

            public void Execute()
            {
                int awake = 0;
                for (int i = 0; i < count; i++)
                {
                    RoundGrain grain = grains[i];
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
