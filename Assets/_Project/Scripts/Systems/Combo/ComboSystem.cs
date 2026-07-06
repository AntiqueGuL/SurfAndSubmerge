using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Combo
{
    /// <summary>
    /// Counts consecutive collects and maps the count to a score multiplier through
    /// authored tiers (default x2 / x3 / x5). Registers as <see cref="IComboSystem"/>.
    /// </summary>
    public sealed class ComboSystem : MonoBehaviour, IComboSystem
    {
        [Serializable]
        private struct Tier
        {
            [Min(0)] public int Threshold;
            [Min(1)] public int Multiplier;
        }

        [Tooltip("Combo count -> multiplier. The highest tier at or below the count wins.")]
        [SerializeField]
        private Tier[] _tiers =
        {
            new() { Threshold = 0, Multiplier = 1 },
            new() { Threshold = 5, Multiplier = 2 },
            new() { Threshold = 10, Multiplier = 3 },
            new() { Threshold = 20, Multiplier = 5 }
        };

        public int Count { get; private set; }
        public int Multiplier { get; private set; } = 1;

        public event Action<int, int> OnComboChanged;
        public event Action OnComboBroken;

        private void Awake()
        {
            Multiplier = MultiplierFor(0);
            ServiceLocator.Register<IComboSystem>(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister<IComboSystem>();

        public void Register()
        {
            Count++;
            Multiplier = MultiplierFor(Count);
            OnComboChanged?.Invoke(Count, Multiplier);
        }

        public void Break()
        {
            if (Count == 0 && Multiplier <= 1)
                return;

            Count = 0;
            Multiplier = MultiplierFor(0);
            OnComboBroken?.Invoke();
            OnComboChanged?.Invoke(Count, Multiplier);
        }

        private int MultiplierFor(int count)
        {
            int best = 1;
            int bestThreshold = int.MinValue;

            if (_tiers != null)
            {
                foreach (var tier in _tiers)
                {
                    if (count >= tier.Threshold && tier.Threshold >= bestThreshold)
                    {
                        bestThreshold = tier.Threshold;
                        best = Mathf.Max(1, tier.Multiplier);
                    }
                }
            }

            return best;
        }
    }
}
