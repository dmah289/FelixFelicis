using System;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>How a popped block turns into loose sand. Both simulations use the same values.</summary>
    [Serializable]
    public struct SandRelease
    {
        [UnityEngine.Tooltip("Speed at which the block crumbles from its bottom tip upward.")]
        public float riseSpeed;
        [UnityEngine.Tooltip("Sideways speed at the block's left and right tips: the block widens into a cloud as it falls.")]
        public float spreadSpeed;
        [UnityEngine.Tooltip("Random speed on top of the spread, which breaks up the block's neat rows.")]
        public float scatterSpeed;
        [UnityEngine.Tooltip("Share of grains thrown outward at the moment the block pops.")]
        public float burstShare;
        public float burstSpeed;

        public float HoldTime(float heightAboveTip, ref Random random) =>
            math.max(heightAboveTip / riseSpeed + random.NextFloat(-0.04f, 0.04f), 0f);

        /// <param name="side">Where the grain sits across the block, from -1 (left tip) to 1 (right tip).</param>
        public float2 LooseVelocity(float side, ref Random random) =>
            new(side * spreadSpeed + random.NextFloat(-1f, 1f) * scatterSpeed, -random.NextFloat() * scatterSpeed);

        public float2 BurstVelocity(ref Random random) =>
            math.normalize(new float2(random.NextFloat(-1f, 1f), random.NextFloat(0.3f, 1f))) *
            random.NextFloat(0.5f, 1f) * burstSpeed;
    }
}
