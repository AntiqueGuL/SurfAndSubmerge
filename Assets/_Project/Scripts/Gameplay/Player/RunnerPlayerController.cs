using System;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Configs;

namespace SurfAndSubmerge.Gameplay.Player
{
    /// <summary>
    /// Drives the endless-runner player: constant auto-run forward, smooth 3-lane
    /// switching, jump, and slide. All motion is composed into a single
    /// <see cref="CharacterController.Move"/> call per frame for hitch-free movement.
    /// Input arrives through <see cref="IRunnerInput"/>, so this controller stays
    /// device-agnostic.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class RunnerPlayerController : MonoBehaviour
    {
        [SerializeField] private RunnerPlayerConfig _config;

        [Tooltip("Optional visual root; squashed vertically while sliding.")]
        [SerializeField] private Transform _model;

        private CharacterController _controller;
        private IRunnerInput _input;
        private LaneTracker _lanes;

        private float _forwardSpeed;
        private float _verticalVelocity;
        private float _lateralVelocity;      // SmoothDamp state for lane easing
        private bool _isSliding;
        private float _slideTimer;

        private float _defaultHeight;
        private Vector3 _defaultCenter;
        private Vector3 _modelBaseScale;

        public float ForwardSpeed => _forwardSpeed;
        public float VerticalVelocity => _verticalVelocity;

        /// <summary>Sideways velocity in m/s (positive = moving right); the lane-easing SmoothDamp state.</summary>
        public float LateralVelocity => _lateralVelocity;

        /// <summary>Effective forward speed (multiplier included) normalized 0..1 against MaxSpeed.</summary>
        public float NormalizedSpeed => _config != null && _config.MaxSpeed > 0f
            ? Mathf.Clamp01(_forwardSpeed * SpeedMultiplier / _config.MaxSpeed)
            : 0f;

        /// <summary>Multiplies final forward speed (e.g. an equipped board's Speed perk). 1 = default.</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        public bool IsGrounded => _controller.isGrounded;
        public bool IsSliding => _isSliding;
        public int CurrentLane => _lanes?.CurrentLane ?? 1;

        /// <summary>Raised on a successful ground jump (not the scripted <see cref="Leap"/>).</summary>
        public event Action OnJumped;

        /// <summary>Raised when a slide actually starts.</summary>
        public event Action OnSlideStarted;

        /// <summary>Raised when the active lane actually changes (not on blocked edge moves).</summary>
        public event Action OnLaneChanged;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _defaultHeight = _controller.height;
            _defaultCenter = _controller.center;
            if (_model != null)
                _modelBaseScale = _model.localScale;

            if (_config == null)
            {
                Debug.LogError("[RunnerPlayerController] RunnerPlayerConfig is not assigned.", this);
                enabled = false;
                return;
            }

            _lanes = new LaneTracker(_config.LaneDistance);
            _forwardSpeed = _config.StartSpeed;
        }

        private void Start()
        {
            if (ServiceLocator.TryGet(out _input))
                Subscribe();
            else
                Debug.LogWarning("[RunnerPlayerController] No IRunnerInput registered; player will not respond to input.", this);
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            _input.OnMoveLeft += MoveLeft;
            _input.OnMoveRight += MoveRight;
            _input.OnJump += Jump;
            _input.OnSlide += Slide;
        }

        private void Unsubscribe()
        {
            if (_input == null)
                return;

            _input.OnMoveLeft -= MoveLeft;
            _input.OnMoveRight -= MoveRight;
            _input.OnJump -= Jump;
            _input.OnSlide -= Slide;
        }

        // ----- Input handlers (lane switching works on the ground and mid-air) -----

        private void MoveLeft()
        {
            if (_lanes.MoveLeft())
                OnLaneChanged?.Invoke();
        }

        private void MoveRight()
        {
            if (_lanes.MoveRight())
                OnLaneChanged?.Invoke();
        }

        private void Jump()
        {
            if (!_controller.isGrounded)
                return;

            if (_isSliding)
                EndSlide();

            // v = sqrt(2 * g * h) lands the apex exactly at JumpHeight.
            _verticalVelocity = Mathf.Sqrt(2f * _config.Gravity * _config.JumpHeight);
            OnJumped?.Invoke();
        }

        private void Slide()
        {
            if (!_controller.isGrounded)
            {
                _verticalVelocity -= _config.FastFallBoost; // slam down when airborne
                return;
            }

            if (!_isSliding)
                StartSlide();
        }

        /// <summary>Scripted vertical launch (e.g. surfacing from the bonus). Ignores grounded state.</summary>
        public void Leap(float jumpHeight)
        {
            if (_config == null)
                return;

            _verticalVelocity = Mathf.Sqrt(2f * _config.Gravity * Mathf.Max(0.01f, jumpHeight));
        }

        // ----- Per-frame motion -----

        // Caps the simulated step so a hitch (scene load, GC) can't turn into a one-frame
        // teleport through/into whatever is immediately ahead — worst case the run just
        // renders one slow-motion-ish frame instead.
        private const float MaxDeltaTime = 1f / 30f;

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, MaxDeltaTime);

            _forwardSpeed = Mathf.Min(_config.MaxSpeed, _forwardSpeed + _config.Acceleration * dt);
            TickSlide(dt);
            _controller.Move(ComposeMotion(dt));
        }

        private Vector3 ComposeMotion(float dt)
        {
            // Lateral: critically-damped ease toward the active lane for a buttery feel.
            float x = transform.position.x;
            float newX = Mathf.SmoothDamp(x, _lanes.TargetX, ref _lateralVelocity, _config.LaneChangeTime, Mathf.Infinity, dt);
            float deltaX = newX - x;

            // Vertical: custom gravity for a snappy, tunable arc.
            if (_controller.isGrounded && _verticalVelocity <= 0f)
                _verticalVelocity = -2f; // small constant keeps isGrounded stable
            _verticalVelocity -= _config.Gravity * dt;
            float deltaY = _verticalVelocity * dt;

            // Forward: constant auto-run, scaled by the equipped board.
            float deltaZ = _forwardSpeed * SpeedMultiplier * dt;

            return new Vector3(deltaX, deltaY, deltaZ);
        }

        // ----- Slide state -----

        private void StartSlide()
        {
            _isSliding = true;
            _slideTimer = _config.SlideDuration;

            _controller.height = _config.SlideHeight;
            _controller.center = new Vector3(_defaultCenter.x, _config.SlideHeight * 0.5f, _defaultCenter.z);

            if (_model != null)
            {
                Vector3 s = _modelBaseScale;
                s.y *= _config.SlideHeight / _defaultHeight;
                _model.localScale = s;
            }

            OnSlideStarted?.Invoke();
        }

        private void EndSlide()
        {
            _isSliding = false;
            _controller.height = _defaultHeight;
            _controller.center = _defaultCenter;

            if (_model != null)
                _model.localScale = _modelBaseScale;
        }

        private void TickSlide(float dt)
        {
            if (!_isSliding)
                return;

            _slideTimer -= dt;
            if (_slideTimer <= 0f)
                EndSlide();
        }
    }
}
