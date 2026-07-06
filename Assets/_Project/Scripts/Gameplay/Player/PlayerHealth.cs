using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Obstacles;

namespace SurfAndSubmerge.Gameplay.Player
{
    /// <summary>
    /// Player survival. Listens to the obstacle sensor: each unshielded hit costs a life, with a
    /// brief invulnerability window after a non-fatal one. Running out raises <see cref="OnDied"/>.
    /// Default one life = classic one-hit runner. Registers as <see cref="IHealth"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerObstacleSensor))]
    public sealed class PlayerHealth : MonoBehaviour, IHealth
    {
        [SerializeField, Min(1)] private int _maxLives = 1;
        [SerializeField, Min(0f)] private float _invulnerableAfterHit = 1f;

        private PlayerObstacleSensor _sensor;
        private float _invulnerableUntil;

        public int Lives { get; private set; }
        public int MaxLives => _maxLives;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        public event Action<int> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            _sensor = GetComponent<PlayerObstacleSensor>();
            Lives = _maxLives;
            ServiceLocator.Register<IHealth>(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Unregister<IHealth>();
            if (_sensor != null)
                _sensor.OnObstacleHit -= OnObstacleHit;
        }

        private void Start()
        {
            Lives = _maxLives; // fresh run
            _sensor.OnObstacleHit += OnObstacleHit;
        }

        private void OnObstacleHit(Obstacle obstacle) => Damage(1);

        public void Damage(int amount)
        {
            if (amount <= 0 || Lives <= 0 || IsInvulnerable)
                return;

            Lives -= amount;

            if (Lives <= 0)
            {
                Lives = 0;
                OnDamaged?.Invoke(0);
                OnDied?.Invoke();
                return;
            }

            _invulnerableUntil = Time.time + _invulnerableAfterHit;
            OnDamaged?.Invoke(Lives);
        }
    }
}
