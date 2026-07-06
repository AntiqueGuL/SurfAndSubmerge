using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Barely-there camera motion for the menu backdrop — a slow positional bob and a light
    /// roll, like standing on a jetty. Keeps the still scene from feeling like a screenshot.
    /// </summary>
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private Vector3 _positionAmplitude = new(0.25f, 0.15f, 0f);
        [SerializeField] private float _rollDegrees = 0.6f;
        [SerializeField] private float _speed = 0.35f;

        private const float KickDuration = 0.4f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private float _kickStartUnscaled = -KickDuration;
        private float _kickMagnitude;

        private void Awake()
        {
            _basePosition = transform.position;
            _baseRotation = transform.rotation;
        }

        /// <summary>A short decaying shake on top of the idle bob — e.g. when the Daily Spin wheel lands.</summary>
        public void Kick(float magnitude)
        {
            _kickStartUnscaled = Time.unscaledTime;
            _kickMagnitude = magnitude;
        }

        private void Update()
        {
            float t = Time.time * _speed;
            transform.position = _basePosition + ComputeKick() + new Vector3(
                Mathf.Sin(t) * _positionAmplitude.x,
                Mathf.Sin(t * 1.31f + 1f) * _positionAmplitude.y,
                Mathf.Sin(t * 0.7f + 2f) * _positionAmplitude.z);
            transform.rotation = _baseRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * _rollDegrees);
        }

        private Vector3 ComputeKick()
        {
            float elapsed = Time.unscaledTime - _kickStartUnscaled;
            if (elapsed >= KickDuration)
                return Vector3.zero;

            float decay = 1f - elapsed / KickDuration;
            float wobble = Mathf.Sin(elapsed * 45f) * decay * decay * _kickMagnitude;
            return new Vector3(wobble * 0.4f, wobble, 0f);
        }
    }
}
