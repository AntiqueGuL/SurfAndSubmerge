using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.PowerUps
{
    /// <summary>
    /// Tracks active timed power-ups and counts them down. State is held in flat arrays
    /// indexed by enum value, so activation, queries and the per-frame tick are all
    /// allocation-free. Registers itself as <see cref="IPowerUpController"/>.
    /// </summary>
    public sealed class PowerUpController : MonoBehaviour, IPowerUpController
    {
        private float[] _remaining;
        private float[] _magnitude;
        private int _count;

        public event Action<PowerUpType> OnActivated;
        public event Action<PowerUpType> OnExpired;

        private void Awake()
        {
            _count = Enum.GetValues(typeof(PowerUpType)).Length;
            _remaining = new float[_count];
            _magnitude = new float[_count];
            ServiceLocator.Register<IPowerUpController>(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister<IPowerUpController>();

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _count; i++)
            {
                if (_remaining[i] <= 0f)
                    continue;

                _remaining[i] -= dt;
                if (_remaining[i] <= 0f)
                {
                    _remaining[i] = 0f;
                    OnExpired?.Invoke((PowerUpType)i);
                }
            }
        }

        public void Activate(PowerUpType type, float duration, float magnitude)
        {
            // Town perks (lighthouse & co.) permanently stretch every pickup's duration,
            // and a running Power Surge season event stretches it further.
            if (ServiceLocator.TryGet<ITownService>(out var town))
                duration *= 1f + town.GetBonus(TownPerk.PowerUpDuration);
            if (ServiceLocator.TryGet<ISeasonService>(out var season))
                duration *= season.GetEventMultiplier(SeasonEventKind.PowerSurge);

            int i = (int)type;
            bool wasActive = _remaining[i] > 0f;

            _remaining[i] = Mathf.Max(_remaining[i], duration); // re-pickup extends
            _magnitude[i] = magnitude;

            if (!wasActive)
                OnActivated?.Invoke(type);
        }

        public bool IsActive(PowerUpType type) => _remaining[(int)type] > 0f;

        public float GetMagnitude(PowerUpType type) =>
            _remaining[(int)type] > 0f ? _magnitude[(int)type] : 0f;

        public float Remaining(PowerUpType type) => Mathf.Max(0f, _remaining[(int)type]);

        public float ScoreMultiplier =>
            IsActive(PowerUpType.DoubleScore) ? _magnitude[(int)PowerUpType.DoubleScore] : 1f;

        public float CoinMultiplier =>
            IsActive(PowerUpType.DoubleCoins) ? _magnitude[(int)PowerUpType.DoubleCoins] : 1f;

        public void ClearAll()
        {
            for (int i = 0; i < _count; i++)
            {
                if (_remaining[i] <= 0f)
                    continue;

                _remaining[i] = 0f;
                OnExpired?.Invoke((PowerUpType)i);
            }
        }
    }
}
