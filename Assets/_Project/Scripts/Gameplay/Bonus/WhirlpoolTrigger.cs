using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Bonus
{
    /// <summary>
    /// Placed on the track. An <see cref="Kind.Entrance"/> girdap asks the bonus mode to begin;
    /// an <see cref="Kind.Exit"/> girdap (only spawned during the dive) asks it to surface early.
    /// Decoupled from the controller via <see cref="IBonusMode"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WhirlpoolTrigger : MonoBehaviour
    {
        public enum Kind { Entrance, Exit }

        [SerializeField] private Kind _kind = Kind.Entrance;

        [Tooltip("Consume the trigger after a successful activation.")]
        [SerializeField] private bool _oneShot = true;

        private bool _spent;

        private void OnEnable() => _spent = false; // reset when pulled from the pool

        private void OnTriggerEnter(Collider other)
        {
            if (_spent || other.GetComponentInParent<RunnerPlayerController>() == null)
                return;

            if (!ServiceLocator.TryGet<IBonusMode>(out var bonus))
                return;

            if (_kind == Kind.Entrance)
            {
                if (bonus.TryBegin() && _oneShot)
                    _spent = true;
                return;
            }

            if (!bonus.IsActive)
                return;

            bonus.RequestExit();
            if (_oneShot)
                _spent = true;
        }
    }
}
