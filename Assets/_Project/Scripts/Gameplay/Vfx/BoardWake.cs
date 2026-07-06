using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Vfx
{
    /// <summary>
    /// The foam trail the board carves into the water: a world-space particle system emitting
    /// over distance, so faster surfing lays a denser wake that stays behind on the surface.
    /// Emission cuts while airborne or during the underwater bonus — boards don't foam in the
    /// air. Lives on (or under) the player rig; references are found automatically.
    /// </summary>
    public sealed class BoardWake : MonoBehaviour
    {
        [Tooltip("Auto-found in parents when empty.")]
        [SerializeField] private RunnerPlayerController _player;

        [Tooltip("World-space, distance-emitting foam system (created by VfxSetup).")]
        [SerializeField] private ParticleSystem _foam;

        [Tooltip("Foam density multiplier while surfing; 0 shuts the wake off.")]
        [SerializeField, Min(0f)] private float _rateOverDistance = 6f;

        private IBonusMode _bonus;

        private void Start()
        {
            if (_player == null)
                _player = GetComponentInParent<RunnerPlayerController>();

            ServiceLocator.TryGet(out _bonus);
        }

        private void Update()
        {
            if (_foam == null)
                return;

            bool surfing = _player != null && _player.IsGrounded &&
                           (_bonus == null || !_bonus.IsActive);

            var emission = _foam.emission;
            emission.rateOverDistanceMultiplier = surfing ? _rateOverDistance : 0f;
        }
    }
}
