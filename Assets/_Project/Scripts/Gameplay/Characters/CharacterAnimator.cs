using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Drives an <see cref="Animator"/> from <see cref="CharacterAnimation"/> states.
    /// State name hashes are cached once so switching is allocation-free every frame.
    /// The Animator must contain states named after the enum values.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterAnimator : MonoBehaviour, ICharacterAnimator
    {
        [SerializeField, Min(0f)] private float _defaultCrossFade = 0.1f;

        private Animator _animator;
        private int[] _stateHashes;

        public CharacterAnimation Current { get; private set; } = CharacterAnimation.Idle;

        private void Awake()
        {
            _animator = GetComponent<Animator>();

            var values = (CharacterAnimation[])Enum.GetValues(typeof(CharacterAnimation));
            _stateHashes = new int[values.Length];
            foreach (var value in values)
                _stateHashes[(int)value] = Animator.StringToHash(value.ToString());
        }

        public void Play(CharacterAnimation animation, float crossFade = -1f)
        {
            if (animation == Current)
                return;

            Current = animation;
            float duration = crossFade >= 0f ? crossFade : _defaultCrossFade;
            _animator.CrossFadeInFixedTime(_stateHashes[(int)animation], duration);
        }
    }
}
