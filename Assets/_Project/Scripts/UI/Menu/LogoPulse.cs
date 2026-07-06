using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Soft breathing scale + tilt on the menu logo. Unscaled time, UI-safe.</summary>
    public sealed class LogoPulse : MonoBehaviour
    {
        [SerializeField] private float _scaleAmplitude = 0.025f;
        [SerializeField] private float _tiltDegrees = 1.2f;
        [SerializeField] private float _speed = 1.1f;

        private Vector3 _baseScale;

        private void Awake() => _baseScale = transform.localScale;

        private void Update()
        {
            float t = Time.unscaledTime * _speed;
            transform.localScale = _baseScale * (1f + Mathf.Sin(t) * _scaleAmplitude);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.6f) * _tiltDegrees);
        }
    }
}
