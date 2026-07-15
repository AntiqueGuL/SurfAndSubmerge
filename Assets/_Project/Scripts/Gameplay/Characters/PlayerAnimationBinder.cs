using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Translates the runner's movement state into character animations each frame. Keeps
    /// the movement controller free of any animation knowledge (single responsibility).
    /// Besides the discrete states, it feeds the continuous locomotion parameters: Speed
    /// (forward speed normalized 0..1) and Turn (lateral velocity mapped to a -1..1 lean),
    /// and fires the Jump trigger off the controller's jump event.
    /// While perfect play is active the ground pose becomes the special PerfectSurf animation.
    /// Idle and Celebrate are driven by game flow, not movement, so they're set externally.
    /// Normally <see cref="CharacterSpawner"/> injects the animator via <see cref="Initialize"/>;
    /// when nothing does (a character model placed in the scene by hand), the binder falls
    /// back to the first <see cref="ICharacterAnimator"/> found under its own hierarchy.
    /// </summary>
    public sealed class PlayerAnimationBinder : MonoBehaviour
    {
        private const float AirVelocityThreshold = 0.1f;

        [SerializeField] private RunnerPlayerController _controller;

        [Tooltip("Lateral speed (m/s) that maps to a full |Turn| = 1 lean.")]
        [SerializeField, Min(0.1f)] private float _fullLeanLateralSpeed = 8f;

        private ICharacterAnimator _animator;
        private IPerfectSurf _perfect;
        private RunnerPlayerController _subscribed; // controller whose OnJumped we're hooked to

        private void Start()
        {
            ServiceLocator.TryGet(out _perfect);

            if (_controller == null)
                _controller = GetComponentInParent<RunnerPlayerController>();
            if (_animator == null)
                _animator = GetComponentInChildren<ICharacterAnimator>();
        }

        /// <summary>Wires the binder to a controller and a freshly spawned character animator.</summary>
        public void Initialize(RunnerPlayerController controller, ICharacterAnimator animator)
        {
            _controller = controller;
            _animator = animator;
            Hook(controller);
        }

        private void OnEnable() => Hook(_controller);
        private void OnDisable() => Unhook();

        private void Hook(RunnerPlayerController controller)
        {
            if (_subscribed == controller)
                return;

            Unhook();
            _subscribed = controller;
            if (_subscribed != null)
                _subscribed.OnJumped += HandleJumped;
        }

        private void Unhook()
        {
            if (_subscribed != null)
                _subscribed.OnJumped -= HandleJumped;
            _subscribed = null;
        }

        private void HandleJumped() => _animator?.TriggerJump();

        private void Update()
        {
            if (_controller == null || _animator == null)
                return;

            Hook(_controller); // covers an inspector-assigned controller swapped at runtime

            _animator.Play(ResolveState());

            float turn = Mathf.Clamp(_controller.LateralVelocity / _fullLeanLateralSpeed, -1f, 1f);
            _animator.SetLocomotion(_controller.NormalizedSpeed, turn);
        }

        private CharacterAnimation ResolveState()
        {
            if (!_controller.IsGrounded)
                return _controller.VerticalVelocity > AirVelocityThreshold
                    ? CharacterAnimation.Jump
                    : CharacterAnimation.Fall;

            if (_controller.IsSliding)
                return CharacterAnimation.Slide;

            return _perfect != null && _perfect.IsPerfect
                ? CharacterAnimation.PerfectSurf
                : CharacterAnimation.Surf;
        }
    }
}
