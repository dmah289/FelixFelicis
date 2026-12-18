using System;
using Horcrux.Runtime.Utilities.Common;
using Horcrux.Runtime.Tweening.Easing;
using Horcrux.Runtime.Utilities.PhysXHelper;
using UnityEngine;

namespace FelixFelicis.FelixFelicis
{
    public class Test : MonoBehaviour
    {
        [Range(0,1)]
        [SerializeField] private float t = 1.0f;
        
        private void Update()
        {
            float eased = Easer.Evaluate(EaseType.OutBack, t);
            transform.localScale = SquashStretch.GetSquashStretch(eased, 0.6f, 1f, AxisType.Y, CoordinateSystem.XYZ);
        }
    }
}