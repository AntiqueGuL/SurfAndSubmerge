using System;
using System.Collections;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Bonus
{
    /// <summary>
    /// Orchestrates the underwater bonus round: a cinematic camera dive, a 7–10 s window that
    /// ends early if the player reaches the exit girdap (<see cref="RequestExit"/>), then a big
    /// surfacing leap while the camera eases back to the run shot. Registers as
    /// <see cref="IBonusMode"/> so spawners and effects react without coupling.
    /// </summary>
    public sealed class UnderwaterBonusController : MonoBehaviour, IBonusMode
    {
        [SerializeField] private RunnerPlayerController _controller;

        [Header("Timing")]
        [SerializeField, Min(1f)] private float _minDuration = 7f;
        [SerializeField, Min(1f)] private float _maxDuration = 10f;

        [Tooltip("The exit girdap can't end the round before this many seconds, so an unlucky early spawn doesn't cut the dive short.")]
        [SerializeField, Min(0f)] private float _minBeforeExit = 2f;

        [Header("Camera blends (seconds)")]
        [Tooltip("Slow, cinematic ease down into the water.")]
        [SerializeField, Min(0f)] private float _diveBlend = 1.2f;
        [SerializeField, Min(0f)] private float _surfaceBlend = 0.8f;

        [Header("Surfacing")]
        [SerializeField, Min(0.5f)] private float _surfaceLeapHeight = 5f;

        private ICameraDirector _camera;
        private bool _running;
        private bool _exitRequested;
        private float _elapsed;

        public bool IsActive { get; private set; }

        public event Action OnStarted;
        public event Action OnEnded;

        private void Awake() => ServiceLocator.Register<IBonusMode>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IBonusMode>();
        private void Start() => ServiceLocator.TryGet(out _camera);

        public bool TryBegin()
        {
            if (_running)
                return false;

            StartCoroutine(Sequence());
            return true;
        }

        /// <summary>Called by the exit girdap. Ends the dive on the next frame it's allowed to.</summary>
        public void RequestExit()
        {
            if (_running)
                _exitRequested = true;
        }

        private IEnumerator Sequence()
        {
            _running = true;
            IsActive = true;
            _exitRequested = false;
            _elapsed = 0f;

            // Dive: ease the camera underwater and open the bonus window.
            _camera?.PlayShot(CameraShot.Underwater, _diveBlend);
            OnStarted?.Invoke();

            float duration = UnityEngine.Random.Range(_minDuration, Mathf.Max(_minDuration, _maxDuration));
            while (_elapsed < duration && !(_exitRequested && _elapsed >= _minBeforeExit))
            {
                yield return null;
                _elapsed += Time.deltaTime;
            }

            // Surface: big leap while the camera returns to the run framing.
            _camera?.PlayShot(CameraShot.Run, _surfaceBlend);
            if (_controller != null)
                _controller.Leap(_surfaceLeapHeight);
            else
                Debug.LogWarning("[UnderwaterBonusController] No RunnerPlayerController assigned; cannot surface.", this);

            IsActive = false;
            OnEnded?.Invoke();
            _running = false;
        }
    }
}
