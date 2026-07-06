using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Ambient
{
    /// <summary>
    /// Decorative drift for an ambient creature: it travels along its spawn heading with a
    /// vertical sine bob and a gentle body sway, all tuned per prefab — a slow rise for a
    /// whale, tall fast arcs for a leaping dolphin, lazy pulses for a jellyfish. Purely
    /// visual; it re-randomizes its rhythm every time the pool activates it.
    /// </summary>
    public sealed class AmbientCreatureMotion : MonoBehaviour
    {
        [Header("Travel")]
        [SerializeField, Min(0f)] private float _speed = 3f;
        [Tooltip("Random ± range applied to the speed on each spawn.")]
        [SerializeField, Min(0f)] private float _speedJitter = 1f;

        [Header("Bob (vertical sine)")]
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.5f;
        [SerializeField, Min(0f)] private float _bobFrequency = 0.5f;
        [Tooltip("Pitch the body along the bob so dips and leaps read as arcs.")]
        [SerializeField] private bool _pitchWithBob;

        [Header("Sway (body yaw sine, degrees)")]
        [SerializeField, Min(0f)] private float _swayAngle = 6f;
        [SerializeField, Min(0f)] private float _swayFrequency = 0.4f;

        private bool _initialized;
        private Vector3 _heading;
        private Quaternion _baseRotation;
        private float _baseY;
        private float _actualSpeed;
        private float _phase;

        private void OnEnable() => _initialized = false;

        private void Update()
        {
            // The pool may activate a fresh instance before placing it, so the spawn pose is
            // only trusted from the first Update on.
            if (!_initialized)
                CaptureSpawnPose();

            float time = Time.time;

            Vector3 p = transform.position + _heading * (_actualSpeed * Time.deltaTime);
            p.y = _baseY + Mathf.Sin(time * _bobFrequency + _phase) * _bobAmplitude;
            transform.position = p;

            float yaw = Mathf.Sin(time * _swayFrequency + _phase) * _swayAngle;
            float pitch = 0f;
            if (_pitchWithBob && _actualSpeed > 0.01f)
            {
                float verticalSpeed = Mathf.Cos(time * _bobFrequency + _phase) * _bobAmplitude * _bobFrequency;
                pitch = -Mathf.Atan2(verticalSpeed, _actualSpeed) * Mathf.Rad2Deg;
            }

            if (yaw != 0f || pitch != 0f)
                transform.rotation = _baseRotation * Quaternion.Euler(pitch, yaw, 0f);
        }

        private void CaptureSpawnPose()
        {
            _initialized = true;
            _baseRotation = transform.rotation;
            _heading = _baseRotation * Vector3.forward;
            _heading.y = 0f;
            _heading = _heading.sqrMagnitude > 0.0001f ? _heading.normalized : Vector3.forward;
            _baseY = transform.position.y;
            _actualSpeed = Mathf.Max(0f, _speed + Random.Range(-_speedJitter, _speedJitter));
            _phase = Random.value * Mathf.PI * 2f;
        }
    }
}
