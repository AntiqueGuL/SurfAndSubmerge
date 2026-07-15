using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Code-driven character animation — an <see cref="ICharacterAnimator"/> that needs no
    /// Animator, no rig and no clips: each logical state is a pose (pitch/roll lean + height
    /// offset) the body eases toward, layered with a state-scaled surf bob and side-to-side
    /// carve sway. Self-wires into the <see cref="PlayerAnimationBinder"/> on Start, so it's
    /// a drop-on component for the placeholder capsule; swap in a rigged model with the
    /// Animator-based <see cref="CharacterAnimator"/> later without touching the binder.
    /// </summary>
    public sealed class ProceduralCharacterAnimator : MonoBehaviour, ICharacterAnimator
    {
        [Header("Blend")]
        [Tooltip("Pose ease speed; the default crossfade when Play() gives none.")]
        [SerializeField, Min(0.5f)] private float _blendSpeed = 9f;

        [Header("Alive motion")]
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.05f;
        [SerializeField, Min(0f)] private float _bobFrequency = 1.4f;
        [SerializeField, Min(0f)] private float _carveSwayDegrees = 6f;
        [SerializeField, Min(0f)] private float _carveSwayFrequency = 0.5f;

        [Tooltip("Extra roll at full turn input (lean into lane changes).")]
        [SerializeField, Min(0f)] private float _turnLeanDegrees = 14f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private Vector3 _targetEuler;
        private Vector3 _currentEuler;
        private float _targetHeight;
        private float _currentHeight;
        private float _bobScale = 1f, _swayScale = 1f;
        private float _spin; // Celebrate keeps turning
        private float _turn; // -1..1 lean fed from the binder

        public CharacterAnimation Current { get; private set; } = CharacterAnimation.Idle;

        private void Awake()
        {
            _basePosition = transform.localPosition;
            _baseRotation = transform.localRotation;
            Apply(CharacterAnimation.Idle);
        }

        private void Start()
        {
            // Drop-on wiring: hand ourselves to the binder that drives states from movement.
            var binder = GetComponentInParent<PlayerAnimationBinder>();
            var controller = GetComponentInParent<RunnerPlayerController>();
            if (binder != null && controller != null)
                binder.Initialize(controller, this);
        }

        public void Play(CharacterAnimation animation, float crossFade = -1f)
        {
            if (animation == Current)
                return;

            Current = animation;
            Apply(animation);
        }

        public void SetLocomotion(float normalizedSpeed, float turn) => _turn = Mathf.Clamp(turn, -1f, 1f);

        public void TriggerJump() { } // Play(Jump) already poses the launch; nothing extra here.

        /// <summary>Each state is a lean pose plus how much of the bob/sway life it keeps.</summary>
        private void Apply(CharacterAnimation animation)
        {
            switch (animation)
            {
                case CharacterAnimation.Surf:
                    Set(pitch: -4f, roll: 0f, height: 0f, bob: 1f, sway: 1f);
                    break;
                case CharacterAnimation.PerfectSurf:
                    Set(pitch: -8f, roll: 12f, height: 0.05f, bob: 1.3f, sway: 1.6f);
                    break;
                case CharacterAnimation.Jump:
                    Set(pitch: -20f, roll: 0f, height: 0.08f, bob: 0f, sway: 0.3f);
                    break;
                case CharacterAnimation.Fall:
                    Set(pitch: 14f, roll: 0f, height: 0f, bob: 0f, sway: 0.3f);
                    break;
                case CharacterAnimation.Slide:
                    Set(pitch: 30f, roll: 0f, height: -0.12f, bob: 0.4f, sway: 0.4f);
                    break;
                case CharacterAnimation.Celebrate:
                    Set(pitch: -10f, roll: 0f, height: 0.1f, bob: 1.5f, sway: 0f);
                    break;
                default: // Idle
                    Set(pitch: 0f, roll: 0f, height: 0f, bob: 0.6f, sway: 0.5f);
                    break;
            }
        }

        private void Set(float pitch, float roll, float height, float bob, float sway)
        {
            _targetEuler = new Vector3(pitch, 0f, roll);
            _targetHeight = height;
            _bobScale = bob;
            _swayScale = sway;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float blend = 1f - Mathf.Exp(-_blendSpeed * dt); // framerate-independent ease

            _currentEuler = Vector3.Lerp(_currentEuler, _targetEuler, blend);
            _currentHeight = Mathf.Lerp(_currentHeight, _targetHeight, blend);

            if (Current == CharacterAnimation.Celebrate)
                _spin += 240f * dt; // victory twirl
            else
                _spin = Mathf.LerpAngle(_spin, 0f, blend);

            float time = Time.time;
            float bob = Mathf.Sin(time * _bobFrequency * Mathf.PI * 2f) * _bobAmplitude * _bobScale;
            float sway = Mathf.Sin(time * _carveSwayFrequency * Mathf.PI * 2f) * _carveSwayDegrees * _swayScale;

            // Turn lean rolls opposite the lateral motion (bank into the carve).
            transform.localRotation = _baseRotation *
                Quaternion.Euler(_currentEuler.x, _spin, _currentEuler.z + sway - _turn * _turnLeanDegrees);
            transform.localPosition = _basePosition + new Vector3(0f, _currentHeight + bob, 0f);
        }
    }
}
