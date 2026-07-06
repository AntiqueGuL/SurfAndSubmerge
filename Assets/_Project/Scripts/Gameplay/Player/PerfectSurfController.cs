using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Player
{
    /// <summary>
    /// Detects "perfect" play from the combo: once the multiplier reaches the perfect tier
    /// (default x5) the player is surfing flawlessly; a break drops out of it. Registers as
    /// <see cref="IPerfectSurf"/> so the animation, VFX, camera and audio react independently.
    /// </summary>
    public sealed class PerfectSurfController : MonoBehaviour, IPerfectSurf
    {
        [Tooltip("Combo multiplier at which play counts as perfect.")]
        [SerializeField, Min(2)] private int _perfectMultiplier = 5;

        private IComboSystem _combo;

        public bool IsPerfect { get; private set; }

        public event Action OnPerfectStarted;
        public event Action OnPerfectEnded;

        private void Awake() => ServiceLocator.Register<IPerfectSurf>(this);

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IPerfectSurf>();
            if (_combo != null)
            {
                _combo.OnComboChanged -= OnComboChanged;
                _combo.OnComboBroken -= OnComboBroken;
            }
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out _combo))
            {
                _combo.OnComboChanged += OnComboChanged;
                _combo.OnComboBroken += OnComboBroken;
            }
        }

        private void OnComboChanged(int count, int multiplier) => SetPerfect(multiplier >= _perfectMultiplier);
        private void OnComboBroken() => SetPerfect(false);

        private void SetPerfect(bool value)
        {
            if (value == IsPerfect)
                return;

            IsPerfect = value;
            if (value)
                OnPerfectStarted?.Invoke();
            else
                OnPerfectEnded?.Invoke();
        }
    }
}
