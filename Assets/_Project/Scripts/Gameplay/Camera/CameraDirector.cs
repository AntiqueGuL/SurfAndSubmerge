using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Configs;

namespace SurfAndSubmerge.Gameplay.Cameras
{
    /// <summary>
    /// A lightweight, Cinemachine-style camera rig for the runner. Smoothly follows the
    /// target (SmoothDamp damping), blends between named shots (Run / Tsunami / Underwater)
    /// with eased curves, and layers additive shake, idle sway and zoom on top. Also swaps the
    /// skybox for a solid murky color while diving, since fog alone doesn't touch the sky. All
    /// work happens in a single LateUpdate after the target has moved, so framing never lags a
    /// frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraDirector : MonoBehaviour, ICameraDirector
    {
        [System.Serializable]
        private struct ShotBinding
        {
            public CameraShot Shot;
            public CameraShotProfile Profile;
        }

        [SerializeField] private Transform _target;
        [SerializeField] private ShotBinding[] _shots;

        [Header("Shake")]
        [SerializeField] private float _shakeMaxOffset = 0.6f;
        [SerializeField] private float _shakeMaxRoll = 4f;

        [Header("Ambient sway")]
        [Tooltip("Idle drift amplitude (meters) on the surface — barely noticeable.")]
        [SerializeField] private float _swayAmplitude = 0.03f;
        [Tooltip("Drift amplitude while the underwater bonus is active — a lazier, adrift feel.")]
        [SerializeField] private float _underwaterSwayAmplitude = 0.15f;
        [SerializeField, Min(0.01f)] private float _swayFrequency = 0.35f;

        [Header("Underwater background")]
        [Tooltip("Solid background swapped in for the skybox while diving — sells the murky depth the fog alone can't.")]
        [SerializeField] private Color _underwaterBackground = new(0.02f, 0.15f, 0.2f);

        [Header("FOV smoothing")]
        [SerializeField, Min(0.01f)] private float _fovDamping = 0.12f;

        private Camera _camera;
        private TraumaShake _shake;
        private IBonusMode _bonus;
        private float _swayBlend; // 0 = surface amplitude, 1 = underwater amplitude, eased
        private CameraClearFlags _surfaceClearFlags;
        private Color _surfaceBackground;
        private bool _showingUnderwaterBg;

        // Blend state
        private CameraShotState _from, _to, _current;
        private AnimationCurve _blendCurve;
        private float _blendDuration, _blendTimer;

        // Follow smoothing state
        private Vector3 _posVelocity;
        private Vector3 _smoothLook;
        private Vector3 _lookVelocity;

        // Zoom state
        private float _zoomTarget = 1f, _zoomCurrent = 1f, _zoomVelocity, _zoomBlend = 0.4f;
        private float _punch, _punchRate;
        private float _fovVelocity;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _shake = new TraumaShake(_shakeMaxOffset, _shakeMaxRoll);
            _blendCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            _surfaceClearFlags = _camera.clearFlags;
            _surfaceBackground = _camera.backgroundColor;

            _current = ResolveState(CameraShot.Run);
            _from = _to = _current;
            _blendDuration = _blendTimer = 0f;

            if (_target != null)
                SnapToTarget();

            ServiceLocator.Register<ICameraDirector>(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister<ICameraDirector>();
        private void Start() => ServiceLocator.TryGet(out _bonus);

        // ---------- ICameraDirector ----------

        public void SetTarget(Transform target)
        {
            _target = target;
            if (_target != null)
                SnapToTarget();
        }

        public void PlayShot(CameraShot shot, float blendDuration = -1f)
        {
            var profile = FindProfile(shot);

            _from = _current;                    // snapshot live state -> smooth even mid-blend
            _to = ToState(profile);
            _blendCurve = profile != null ? profile.BlendCurve : _blendCurve;
            _blendDuration = blendDuration >= 0f
                ? blendDuration
                : (profile != null ? profile.DefaultBlendDuration : 0.6f);
            _blendTimer = 0f;
        }

        public void Shake(float intensity) => _shake.Add(intensity);

        public void SetZoom(float multiplier, float blendDuration = 0.4f)
        {
            _zoomTarget = Mathf.Max(0.2f, multiplier);
            _zoomBlend = Mathf.Max(0.01f, blendDuration);
        }

        public void PunchZoom(float amount, float duration = 0.25f)
        {
            _punch = amount;                     // e.g. negative FOV delta = quick zoom-in
            _punchRate = Mathf.Abs(amount) / Mathf.Max(0.01f, duration);
        }

        // ---------- Per-frame ----------

        private void LateUpdate()
        {
            if (_target == null)
                return;

            float dt = Time.deltaTime;
            AdvanceBlend(dt);
            AdvanceZoom(dt);

            // Follow position.
            Vector3 desiredPos = _target.position + _current.FollowOffset;
            transform.position = Vector3.SmoothDamp(
                transform.position, desiredPos, ref _posVelocity, _current.PositionDamping, Mathf.Infinity, dt);

            // Smoothed aim -> base rotation.
            Vector3 desiredLook = _target.position + _current.LookAtOffset;
            _smoothLook = Vector3.SmoothDamp(
                _smoothLook, desiredLook, ref _lookVelocity, _current.RotationDamping, Mathf.Infinity, dt);
            Quaternion baseRot = Quaternion.LookRotation((_smoothLook - transform.position).normalized, Vector3.up);

            // Additive shake in view space.
            _shake.Tick(dt, Time.time, out Vector3 shakeOffset, out float roll);

            // Gentle idle sway on top — barely there on the surface, an adrift feel underwater.
            bool diving = _bonus != null && _bonus.IsActive;
            _swayBlend = Mathf.MoveTowards(_swayBlend, diving ? 1f : 0f, dt);
            SwapUnderwaterBackground();
            float swayAmp = Mathf.Lerp(_swayAmplitude, _underwaterSwayAmplitude, _swayBlend);
            Vector3 swayOffset = new Vector3(
                Mathf.Sin(Time.time * _swayFrequency * 1.3f),
                Mathf.Sin(Time.time * _swayFrequency * 0.7f + 1.7f),
                0f) * swayAmp;

            transform.position += baseRot * (shakeOffset + swayOffset);
            transform.rotation = baseRot * Quaternion.Euler(0f, 0f, roll);

            // FOV = framing * zoom + punch, softened once more.
            float targetFov = _current.FieldOfView * _zoomCurrent + _punch;
            _camera.fieldOfView = Mathf.SmoothDamp(_camera.fieldOfView, targetFov, ref _fovVelocity, _fovDamping, Mathf.Infinity, dt);
        }

        private void AdvanceBlend(float dt)
        {
            if (_blendDuration <= 0f)
            {
                _current = _to;
                return;
            }

            _blendTimer = Mathf.Min(_blendDuration, _blendTimer + dt);
            float t = _blendCurve.Evaluate(_blendTimer / _blendDuration);
            _current = CameraShotState.Lerp(_from, _to, t);
        }

        private void AdvanceZoom(float dt)
        {
            _zoomCurrent = Mathf.SmoothDamp(_zoomCurrent, _zoomTarget, ref _zoomVelocity, _zoomBlend, Mathf.Infinity, dt);
            if (Mathf.Abs(_punch) > 0.001f)
                _punch = Mathf.MoveTowards(_punch, 0f, _punchRate * dt);
        }

        /// <summary>
        /// The skybox doesn't react to fog, so a bright sky would give the dive away — swap to a
        /// solid murky color mid-blend (same trick as the seabed material) so it reads as the same
        /// underwater world's atmosphere instead of open sky.
        /// </summary>
        private void SwapUnderwaterBackground()
        {
            bool wantUnderwater = _swayBlend > 0.5f;
            if (wantUnderwater == _showingUnderwaterBg)
                return;

            _showingUnderwaterBg = wantUnderwater;
            _camera.clearFlags = wantUnderwater ? CameraClearFlags.SolidColor : _surfaceClearFlags;
            _camera.backgroundColor = wantUnderwater ? _underwaterBackground : _surfaceBackground;
        }

        private void SnapToTarget()
        {
            transform.position = _target.position + _current.FollowOffset;
            _smoothLook = _target.position + _current.LookAtOffset;
            transform.rotation = Quaternion.LookRotation((_smoothLook - transform.position).normalized, Vector3.up);
            if (_camera != null)
                _camera.fieldOfView = _current.FieldOfView;
        }

        // ---------- Profile lookup ----------

        private CameraShotProfile FindProfile(CameraShot shot)
        {
            if (_shots != null)
            {
                for (int i = 0; i < _shots.Length; i++)
                    if (_shots[i].Shot == shot)
                        return _shots[i].Profile;
            }
            return null;
        }

        private CameraShotState ResolveState(CameraShot shot) => ToState(FindProfile(shot));

        private static CameraShotState ToState(CameraShotProfile p)
        {
            if (p == null)
            {
                // Sensible default so the rig works even before profiles are authored.
                return new CameraShotState
                {
                    FollowOffset = new Vector3(0f, 5f, -7f),
                    LookAtOffset = new Vector3(0f, 1.5f, 6f),
                    FieldOfView = 60f,
                    PositionDamping = 0.25f,
                    RotationDamping = 0.15f
                };
            }

            return new CameraShotState
            {
                FollowOffset = p.FollowOffset,
                LookAtOffset = p.LookAtOffset,
                FieldOfView = p.FieldOfView,
                PositionDamping = p.PositionDamping,
                RotationDamping = p.RotationDamping
            };
        }
    }
}
