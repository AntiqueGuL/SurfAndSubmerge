using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.PowerUps
{
    /// <summary>
    /// In-memory holder for a power-up won in the menu (e.g. the Daily Spin) until the next
    /// gameplay run consumes it. Not persisted to disk — it only needs to survive the Menu→Game
    /// scene transition within the same session, and losing it if the app is killed first is an
    /// acceptable edge case. Registers as <see cref="IPendingPowerUp"/>.
    /// </summary>
    public sealed class PendingPowerUpService : MonoBehaviour, IPendingPowerUp
    {
        private bool _hasPending;
        private PowerUpType _type;
        private float _duration;
        private float _magnitude;

        private void Awake() => ServiceLocator.Register<IPendingPowerUp>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IPendingPowerUp>();

        public void Queue(PowerUpType type, float duration, float magnitude)
        {
            _hasPending = true;
            _type = type;
            _duration = duration;
            _magnitude = magnitude;
        }

        public bool TryConsume(out PowerUpType type, out float duration, out float magnitude)
        {
            type = _type;
            duration = _duration;
            magnitude = _magnitude;

            bool had = _hasPending;
            _hasPending = false;
            return had;
        }
    }
}
