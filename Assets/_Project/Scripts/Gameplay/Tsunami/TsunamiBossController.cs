using System;
using System.Collections;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Tsunami
{
    /// <summary>
    /// Schedules and runs the tsunami boss. Every 30–40k points a giant wave appears and the
    /// player must survive a 15-second escape: the camera snaps to the dramatic tsunami shot
    /// and rumbles periodically. Registers as <see cref="ITsunamiEvent"/> so the wave, HUD and
    /// audio react independently.
    /// </summary>
    public sealed class TsunamiBossController : MonoBehaviour, ITsunamiEvent
    {
        [Header("Trigger (points between encounters)")]
        [SerializeField, Min(1)] private int _minInterval = 30000;
        [SerializeField, Min(1)] private int _maxInterval = 40000;

        [Header("Escape")]
        [SerializeField, Min(1f)] private float _escapeDuration = 15f;

        [Header("Camera")]
        [SerializeField, Min(0f)] private float _tsunamiBlend = 0.8f;
        [SerializeField, Min(0f)] private float _returnBlend = 1f;
        [SerializeField, Range(0f, 1f)] private float _startShake = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _rumbleShake = 0.25f;
        [SerializeField, Min(0.1f)] private float _rumbleInterval = 1.5f;

        private IScoreProvider _score;
        private ICameraDirector _camera;
        private int _nextThreshold;
        private bool _running;

        public bool IsActive { get; private set; }
        public float Remaining { get; private set; }

        public event Action OnStarted;
        public event Action OnEnded;

        private void Awake() => ServiceLocator.Register<ITsunamiEvent>(this);

        private void OnDestroy()
        {
            ServiceLocator.Unregister<ITsunamiEvent>();
            if (_score != null)
                _score.OnScoreChanged -= OnScoreChanged;
        }

        private void Start()
        {
            _nextThreshold = UnityEngine.Random.Range(_minInterval, _maxInterval);
            if (ServiceLocator.TryGet(out _score))
                _score.OnScoreChanged += OnScoreChanged;
            ServiceLocator.TryGet(out _camera);
        }

        private void OnScoreChanged(int score)
        {
            if (!_running && score >= _nextThreshold)
                StartCoroutine(Escape());
        }

        private IEnumerator Escape()
        {
            _running = true;
            IsActive = true;
            Remaining = _escapeDuration;

            _camera?.PlayShot(CameraShot.Tsunami, _tsunamiBlend);
            _camera?.Shake(_startShake);
            OnStarted?.Invoke();

            float rumble = _rumbleInterval;
            while (Remaining > 0f)
            {
                float dt = Time.deltaTime;
                Remaining -= dt;

                rumble -= dt;
                if (rumble <= 0f)
                {
                    _camera?.Shake(_rumbleShake);
                    rumble = _rumbleInterval;
                }

                yield return null;
            }

            Remaining = 0f;
            IsActive = false;
            _camera?.PlayShot(CameraShot.Run, _returnBlend);
            OnEnded?.Invoke();

            // Schedule the next encounter 30–40k points from here.
            _nextThreshold += UnityEngine.Random.Range(_minInterval, _maxInterval);
            _running = false;
        }
    }
}
