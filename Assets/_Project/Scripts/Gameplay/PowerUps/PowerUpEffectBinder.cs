using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.PowerUps
{
    /// <summary>
    /// The single owner of the player's live speed multiplier and magnet radius. It composes
    /// the equipped board's base modifiers (fed in via <see cref="SetBase"/>) with any active
    /// Speed / Magnet power-ups, then pushes the result down each frame. This keeps the
    /// movement controller and magnet dumb and resolves board-vs-power-up conflicts in one place.
    /// </summary>
    public sealed class PowerUpEffectBinder : MonoBehaviour
    {
        [SerializeField] private RunnerPlayerController _controller;
        [SerializeField] private CollectibleMagnet _magnet;

        private float _baseSpeedMultiplier = 1f;
        private float _baseMagnetRadius;
        private IPowerUpController _powerUps;

        /// <summary>Sets the equipped board's base modifiers (called by the board spawner).</summary>
        public void SetBase(float speedMultiplier, float magnetRadius)
        {
            _baseSpeedMultiplier = speedMultiplier;
            _baseMagnetRadius = magnetRadius;
        }

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<RunnerPlayerController>();
            if (_magnet == null) _magnet = GetComponent<CollectibleMagnet>();
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _powerUps);
            Apply();
        }

        private void Update() => Apply();

        private void Apply()
        {
            float speed = _baseSpeedMultiplier;
            float radius = _baseMagnetRadius;

            if (_powerUps != null)
            {
                if (_powerUps.IsActive(PowerUpType.Speed))
                    speed *= _powerUps.GetMagnitude(PowerUpType.Speed);

                if (_powerUps.IsActive(PowerUpType.Magnet))
                    radius = Mathf.Max(radius, _powerUps.GetMagnitude(PowerUpType.Magnet));
            }

            if (_controller != null) _controller.SpeedMultiplier = speed;
            if (_magnet != null) _magnet.Radius = radius;
        }
    }
}
