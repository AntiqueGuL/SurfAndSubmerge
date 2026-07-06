using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Obstacles
{
    /// <summary>
    /// Awards a near-miss bonus when an obstacle passes through the player's proximity zone
    /// without being hit. Put this on a child of the player with a wide trigger collider (a bit
    /// past the body, reaching into the neighbouring lanes). Actual hits are excluded via the
    /// player's <see cref="PlayerObstacleSensor"/>. Registers as <see cref="INearMiss"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class NearMissDetector : MonoBehaviour, INearMiss
    {
        [SerializeField] private PlayerObstacleSensor _sensor;
        [SerializeField, Min(0)] private int _baseBonus = 50;

        [Tooltip("Multiply the bonus by the current combo multiplier.")]
        [SerializeField] private bool _scaleByCombo = true;

        private readonly HashSet<Obstacle> _candidates = new();
        private readonly HashSet<Obstacle> _hit = new();
        private IComboSystem _combo;

        public int Count { get; private set; }
        public int TotalBonus { get; private set; }

        public event Action<int> OnNearMiss;

        private void Awake()
        {
            if (_sensor == null)
                _sensor = GetComponentInParent<PlayerObstacleSensor>();
            ServiceLocator.Register<INearMiss>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<INearMiss>();
            if (_sensor != null)
                _sensor.OnObstacleHit -= OnObstacleHit;
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _combo);
            if (_sensor != null)
                _sensor.OnObstacleHit += OnObstacleHit;
        }

        private void OnObstacleHit(Obstacle obstacle)
        {
            _hit.Add(obstacle);       // a real hit never counts as a near miss
            _candidates.Remove(obstacle);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Obstacle obstacle) && !_hit.Contains(obstacle))
                _candidates.Add(obstacle);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.TryGetComponent(out Obstacle obstacle))
                return;

            if (_candidates.Remove(obstacle) && !_hit.Contains(obstacle))
                Award();

            _hit.Remove(obstacle);
        }

        private void Award()
        {
            int bonus = _baseBonus;
            if (_scaleByCombo && _combo != null)
                bonus *= Mathf.Max(1, _combo.Multiplier);

            Count++;
            TotalBonus += bonus;
            OnNearMiss?.Invoke(bonus);
        }

        public void ResetRun()
        {
            Count = 0;
            TotalBonus = 0;
            _candidates.Clear();
            _hit.Clear();
        }
    }
}
