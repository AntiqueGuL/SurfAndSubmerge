using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Translates the runner's movement state into character animations each frame. Keeps
    /// the movement controller free of any animation knowledge (single responsibility).
    /// While perfect play is active the ground pose becomes the special PerfectSurf animation.
    /// Idle and Celebrate are driven by game flow, not movement, so they're set externally.
    /// </summary>
    public sealed class PlayerAnimationBinder : MonoBehaviour
    {
        private const float AirVelocityThreshold = 0.1f;

        [SerializeField] private RunnerPlayerController _controller;

        private ICharacterAnimator _animator;
        private IPerfectSurf _perfect;

        private void Start() => ServiceLocator.TryGet(out _perfect);

        /// <summary>Wires the binder to a controller and a freshly spawned character animator.</summary>
        public void Initialize(RunnerPlayerController controller, ICharacterAnimator animator)
        {
            _controller = controller;
            _animator = animator;
        }

        private void Update()
        {
            if (_controller == null || _animator == null)
                return;

            _animator.Play(ResolveState());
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
