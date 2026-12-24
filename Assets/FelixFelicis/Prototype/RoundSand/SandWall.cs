using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>
    /// A wall sand cannot pass, shaped by the points of a line. Deactivate the GameObject to open it.
    /// Walls do not move: sand only notices a wall when it appears or disappears.
    /// </summary>
    public sealed class SandWall : MonoBehaviour
    {
        [SerializeField] private SandBoard board;
        [Tooltip("Its points are the wall. Its width comes from the board's wall radius, so a width set here is overwritten.")]
        [SerializeField] private LineRenderer line;

        private void OnEnable()
        {
            MatchBoardWidth();
            board.Register(this);
        }

        private void OnDisable() => board.Unregister(this);

        private void OnValidate()
        {
            if (board != null && line != null) MatchBoardWidth();
        }

        private void MatchBoardWidth() => line.widthMultiplier = board.WallRadius * 2f;

        /// <summary>Adds one segment per pair of neighbouring points, in the board's local space.</summary>
        public void AppendSegments(NativeList<WallSegment> target, Transform boardTransform)
        {
            int count = line.positionCount;
            for (int i = 1; i < count; i++)
                target.Add(new WallSegment { start = PointOf(i - 1, boardTransform), end = PointOf(i, boardTransform) });
            if (line.loop && count > 2)
                target.Add(new WallSegment { start = PointOf(count - 1, boardTransform), end = PointOf(0, boardTransform) });
        }

        private float2 PointOf(int index, Transform boardTransform)
        {
            Vector3 point = line.GetPosition(index);
            if (!line.useWorldSpace) point = line.transform.TransformPoint(point);
            return ((float3)boardTransform.InverseTransformPoint(point)).xy;
        }
    }
}
