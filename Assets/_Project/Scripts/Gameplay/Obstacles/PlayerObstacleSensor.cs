using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Obstacles
{
    /// <summary>
    /// Detects obstacle contact on the player and decides — from the runner's live state —
    /// whether it was cleared or hit. The Turtle Shield power-up absorbs hits while active.
    /// Raises <see cref="OnObstacleHit"/> for game-flow, score, audio and camera systems to
    /// react to independently. Requires a (kinematic) Rigidbody on the player so trigger
    /// callbacks fire.
    /// </summary>
    [RequireComponent(typeof(RunnerPlayerController))]
    public sealed class PlayerObstacleSensor : MonoBehaviour
    {
        private RunnerPlayerController _controller;
        private IPowerUpController _powerUps;
        private IBonusMode _bonus;

        /// <summary>Raised when the player fails to clear an obstacle it collided with.</summary>
        public event Action<Obstacle> OnObstacleHit;

        private void Awake() => _controller = GetComponent<RunnerPlayerController>();

        private void Start()
        {
            ServiceLocator.TryGet(out _powerUps);
            ServiceLocator.TryGet(out _bonus);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out Obstacle obstacle))
                return;

            // Zone guard: an underwater hazard can't hurt on the surface and vice versa — a
            // stray obstacle mid-recycle at the dive/surface boundary never counts as a hit.
            bool diving = _bonus != null && _bonus.IsActive;
            if (diving != obstacle.IsUnderwater)
                return;

            bool airborne = !_controller.IsGrounded;
            if (obstacle.IsClearedBy(airborne, _controller.IsSliding))
                return;

            // Kaplumbağa Kalkanı: shrug off the hit while the shield is up.
            if (_powerUps != null && _powerUps.IsActive(PowerUpType.Shield))
                return;

            OnObstacleHit?.Invoke(obstacle);
        }
    }
}
