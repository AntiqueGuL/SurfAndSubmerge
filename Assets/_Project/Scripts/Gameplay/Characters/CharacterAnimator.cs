using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Drives an <see cref="Animator"/> from <see cref="CharacterAnimation"/> states.
    /// State name hashes are cached once so switching is allocation-free every frame.
    /// The Animator must contain states named after the enum values; states the
    /// controller doesn't define are skipped (the current one keeps playing).
    /// On top of the state machine, the continuous Speed (0..1) and Turn (-1..1) floats
    /// and the Jump trigger are forwarded when the controller defines them, so blend
    /// trees (surf stance / lean poses) can shape the pose inside a state. Characters
    /// whose controllers don't have the parameters yet keep working unchanged.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterAnimator : MonoBehaviour, ICharacterAnimator
    {
        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int TurnParam = Animator.StringToHash("Turn");
        private static readonly int JumpParam = Animator.StringToHash("Jump");

        [SerializeField, Min(0f)] private float _defaultCrossFade = 0.1f;

        [Tooltip("Damp time for the Speed/Turn floats; smooths lane-change lean flicker.")]
        [SerializeField, Min(0f)] private float _parameterDampTime = 0.08f;

        private Animator _animator;
        private int[] _stateHashes;
        private bool[] _stateExists;
        private bool _hasSpeed, _hasTurn, _hasJump;

        public CharacterAnimation Current { get; private set; } = CharacterAnimation.Idle;

        private void Awake()
        {
            _animator = GetComponent<Animator>();

            var values = (CharacterAnimation[])Enum.GetValues(typeof(CharacterAnimation));
            _stateHashes = new int[values.Length];
            _stateExists = new bool[values.Length];
            foreach (var value in values)
            {
                int hash = Animator.StringToHash(value.ToString());
                _stateHashes[(int)value] = hash;
                _stateExists[(int)value] = _animator.HasState(0, hash);
            }

            foreach (var parameter in _animator.parameters)
            {
                if (parameter.nameHash == SpeedParam && parameter.type == AnimatorControllerParameterType.Float)
                    _hasSpeed = true;
                else if (parameter.nameHash == TurnParam && parameter.type == AnimatorControllerParameterType.Float)
                    _hasTurn = true;
                else if (parameter.nameHash == JumpParam && parameter.type == AnimatorControllerParameterType.Trigger)
                    _hasJump = true;
            }
        }

        public void Play(CharacterAnimation animation, float crossFade = -1f)
        {
            if (animation == Current)
                return;

            // Controllers may define only a subset of states (e.g. Surf + Jump);
            // keep the current one rather than crossfading into a missing state.
            if (!_stateExists[(int)animation])
                return;

            Current = animation;
            float duration = crossFade >= 0f ? crossFade : _defaultCrossFade;
            _animator.CrossFadeInFixedTime(_stateHashes[(int)animation], duration);

            // The direct crossfade bypasses any trigger-consuming transition, so a Jump
            // trigger set this frame would linger and re-fire the jump off the next
            // ground state. Once we drive states directly, a pending trigger is stale.
            if (_hasJump)
                _animator.ResetTrigger(JumpParam);
        }

        public void SetLocomotion(float normalizedSpeed, float turn)
        {
            if (_hasSpeed)
                _animator.SetFloat(SpeedParam, normalizedSpeed, _parameterDampTime, Time.deltaTime);
            if (_hasTurn)
                _animator.SetFloat(TurnParam, turn, _parameterDampTime, Time.deltaTime);
        }

        public void TriggerJump()
        {
            if (_hasJump)
                _animator.SetTrigger(JumpParam);
        }
    }
}
