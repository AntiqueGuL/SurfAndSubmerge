using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// A background gull: circles a sky anchor with a bobbing altitude, always facing its
    /// direction of travel, flapping its two wing children. Phase offsets keep a flock from
    /// moving in formation.
    /// </summary>
    public sealed class MenuBird : MonoBehaviour
    {
        [SerializeField] private Vector3 _center = new(0f, 9f, 12f);
        [SerializeField, Min(1f)] private float _radius = 14f;
        [SerializeField] private float _speed = 0.25f;      // revolutions are slow, glide-like
        [SerializeField] private float _bobAmplitude = 0.8f;
        [SerializeField] private float _phase;

        [Header("Wings")]
        [SerializeField] private Transform _leftWing;
        [SerializeField] private Transform _rightWing;
        [SerializeField] private float _flapSpeed = 7f;
        [SerializeField] private float _flapAngle = 35f;

        private void Update()
        {
            float t = Time.time * _speed * Mathf.PI * 2f + _phase;
            var position = _center + new Vector3(
                Mathf.Cos(t) * _radius,
                Mathf.Sin(t * 2.3f + _phase) * _bobAmplitude,
                Mathf.Sin(t) * _radius * 0.6f); // elliptical path reads better from a low camera

            // Face along the travel direction (numerical tangent).
            var velocity = new Vector3(-Mathf.Sin(t), 0f, Mathf.Cos(t) * 0.6f);
            if (velocity.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(velocity);
            transform.position = position;

            float flap = Mathf.Sin(Time.time * _flapSpeed + _phase) * _flapAngle;
            if (_leftWing != null)
                _leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (_rightWing != null)
                _rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }
}
