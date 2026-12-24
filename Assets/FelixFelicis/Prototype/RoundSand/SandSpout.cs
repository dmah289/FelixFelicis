using System;
using UnityEngine;

namespace FelixFelicis.Prototype.RoundSandSim
{
    /// <summary>
    /// The way out of the board: sand that falls below this object's height is removed and reported here.
    /// Place it a little under the funnel's mouth so the falling stream stays visible.
    /// </summary>
    public sealed class SandSpout : MonoBehaviour
    {
        [SerializeField] private SandBoard board;

        /// <summary>
        /// Sand left the board: the colour's index on the board, then the number of grains.
        /// Raised at most once per frame for each colour.
        /// </summary>
        public event Action<int, int> SandLeft;

        /// <summary>Called by the board only.</summary>
        public void Report(int colorIndex, int grainCount) => SandLeft?.Invoke(colorIndex, grainCount);

        private void OnEnable() => board.Register(this);

        private void OnDisable() => board.Unregister(this);

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Vector3 reach = Vector3.right * 3f;
            Gizmos.DrawLine(transform.position - reach, transform.position + reach);
        }
    }
}
