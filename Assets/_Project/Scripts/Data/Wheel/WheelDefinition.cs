using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Data.Wheel
{
    /// <summary>
    /// The daily wheel's segments: each pairs a reward with a draw weight and its on-wheel
    /// display. The UI renders the segments; the wheel service uses the weights to pick.
    /// </summary>
    [CreateAssetMenu(fileName = "WheelDefinition", menuName = "Surf & Submerge/Wheel Definition")]
    public sealed class WheelDefinition : ScriptableObject
    {
        [Serializable]
        public struct Segment
        {
            [Tooltip("On-wheel label, e.g. \"500\" or \"Nadir Karakter\".")]
            public string Label;
            public Reward Reward;

            [Tooltip("Relative draw weight. Rarer prizes get smaller weights.")]
            [Min(0f)] public float Weight;

            public Color Color;
            public Sprite Icon;
        }

        [SerializeField] private Segment[] _segments;

        public IReadOnlyList<Segment> Segments => _segments;
        public int Count => _segments != null ? _segments.Length : 0;

        public float TotalWeight
        {
            get
            {
                float total = 0f;
                if (_segments != null)
                    foreach (var segment in _segments)
                        total += Mathf.Max(0f, segment.Weight);
                return total;
            }
        }
    }
}
