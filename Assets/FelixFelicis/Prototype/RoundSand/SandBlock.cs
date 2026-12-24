using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>
    /// A solid block, square and standing on its corner, that swells for a moment and crumbles into sand when popped.
    /// Until then sand rests on it like on a wall. Blocks do not move.
    /// </summary>
    public sealed class SandBlock : MonoBehaviour
    {
        private const float NotPopped = -1f;
        // The block stops short of its cell, so neighbours read as separate pieces and sand runs between them.
        private const float CellFill = 0.94f;

        [SerializeField] private SandBoard board;
        [Tooltip("Index into the board's colours. The spout reports this block's sand under the same index.")]
        [SerializeField] private int colorIndex;
        [Tooltip("Distance from the centre to a tip.")]
        [SerializeField] private float halfDiagonal = 0.5f;
        [Tooltip("Square sprite turned 45 degrees. Colour and size come from the fields above, so edits on it are overwritten.")]
        [SerializeField] private SpriteRenderer sprite;

        private float popClock = NotPopped;

        public int ColorIndex => colorIndex;
        public float HalfDiagonal => halfDiagonal;
        /// <summary>Centre to tip of the part sand hits: the sprite, so sand passes wherever a gap shows.</summary>
        public float SolidHalfDiagonal => halfDiagonal * CellFill;
        public bool IsSolid { get; private set; } = true;

        /// <summary>Starts the pop; the sand appears when the swell ends. Popping twice does nothing.</summary>
        public void Pop()
        {
            if (popClock == NotPopped) popClock = 0f;
        }

        /// <summary>Called by the board once per simulation step.</summary>
        /// <returns>True on the one step where the block turns into sand.</returns>
        public bool AdvancePop(float stepTime, float popSeconds, float popScale)
        {
            if (popClock == NotPopped || !IsSolid) return false;
            popClock += stepTime;
            float progress = Mathf.Clamp01(popClock / popSeconds);
            Show(progress, popScale);
            if (progress < 1f) return false;
            IsSolid = false;
            return true;
        }

        /// <summary>Called by the board when it restarts.</summary>
        public void Restore()
        {
            popClock = NotPopped;
            IsSolid = true;
            Show(0f, 1f);
        }

        private void OnEnable()
        {
            Show(0f, 1f);
            board.Register(this);
        }

        private void OnDisable() => board.Unregister(this);

        private void OnValidate()
        {
            if (board != null && sprite != null) Show(0f, 1f);
        }

        private void Show(float popProgress, float popScale)
        {
            float side = SolidHalfDiagonal * Mathf.Sqrt(2f) * Mathf.Lerp(1f, popScale, popProgress);
            sprite.enabled = popProgress < 1f;
            sprite.color = Color.Lerp(board.ColorOf(colorIndex), Color.white, popProgress);
            sprite.size = new Vector2(side, side);
        }
    }
}
