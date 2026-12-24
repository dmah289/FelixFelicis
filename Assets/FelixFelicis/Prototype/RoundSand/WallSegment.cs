using System;
using Unity.Mathematics;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>Straight wall piece in the local space of one sand pane; both simulations collide with the same list.</summary>
    [Serializable]
    public struct WallSegment
    {
        public float2 start;
        public float2 end;

        public float2 ClosestPoint(float2 point)
        {
            float2 edge = end - start;
            float along = math.saturate(math.dot(point - start, edge) / math.max(math.lengthsq(edge), 1e-8f));
            return start + edge * along;
        }
    }
}
