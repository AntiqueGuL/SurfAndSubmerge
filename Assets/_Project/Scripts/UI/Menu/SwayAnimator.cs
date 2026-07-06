using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Gentle idle motion for background props: sways rotation (palm fronds in the breeze)
    /// and/or drifts position (clouds), around the pose the object was authored in.
    /// </summary>
    public sealed class SwayAnimator : MonoBehaviour
    {
        [Header("Rotation sway (degrees)")]
        [SerializeField] private Vector3 _rotationAmplitude = new(2f, 0f, 4f);
        [SerializeField] private float _rotationSpeed = 0.9f;

        [Header("Position drift (local units)")]
        [SerializeField] private Vector3 _positionAmplitude = Vector3.zero;
        [SerializeField] private float _positionSpeed = 0.3f;

        [Tooltip("Desynchronizes neighbours so a row of palms never sways in lockstep.")]
        [SerializeField] private float _phase;

        private Quaternion _baseRotation;
        private Vector3 _basePosition;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            _basePosition = transform.localPosition;
        }

        private void Update()
        {
            float tr = Time.time * _rotationSpeed + _phase;
            transform.localRotation = _baseRotation * Quaternion.Euler(
                Mathf.Sin(tr) * _rotationAmplitude.x,
                Mathf.Sin(tr * 0.7f + 1.3f) * _rotationAmplitude.y,
                Mathf.Sin(tr * 1.13f + 0.5f) * _rotationAmplitude.z);

            if (_positionAmplitude == Vector3.zero)
                return;

            float tp = Time.time * _positionSpeed + _phase;
            transform.localPosition = _basePosition + new Vector3(
                Mathf.Sin(tp) * _positionAmplitude.x,
                Mathf.Sin(tp * 0.8f + 2.1f) * _positionAmplitude.y,
                Mathf.Sin(tp * 0.6f + 4.2f) * _positionAmplitude.z);
        }
    }
}
