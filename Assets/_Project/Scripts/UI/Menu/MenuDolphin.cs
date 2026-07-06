using UnityEngine;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// A background dolphin: spends most of its cycle hidden below the opaque ocean surface,
    /// then breaches in a short arcing leap across a fixed span before diving again. Phase
    /// offsets keep a pair of dolphins from surfacing together. Pure Update() transform math,
    /// no collider — same spirit as <see cref="MenuBird"/>.
    /// </summary>
    public sealed class MenuDolphin : MonoBehaviour
    {
        [SerializeField] private Vector3 _center = new(0f, -2.5f, 10f);
        [SerializeField] private Vector3 _travelDirection = Vector3.right;
        [SerializeField, Min(1f)] private float _span = 6f;

        [SerializeField, Min(0.1f)] private float _cycleDuration = 11f;
        [SerializeField, Min(0.1f)] private float _leapDuration = 1.6f;
        [SerializeField] private float _leapHeight = 1.1f;
        [SerializeField] private float _diveDepth = 2.5f;
        [SerializeField] private float _phase;

        [Header("Tail")]
        [SerializeField] private Transform _tail;
        [SerializeField] private float _tailFlickAngle = 22f;

        private void Update()
        {
            float cycle = Mathf.Repeat(Time.time + _phase, _cycleDuration);
            var direction = _travelDirection.sqrMagnitude > 0.0001f ? _travelDirection.normalized : Vector3.right;

            if (cycle < _leapDuration)
            {
                float t = cycle / _leapDuration;
                float along = Mathf.Lerp(-_span * 0.5f, _span * 0.5f, t);
                float height = -_diveDepth + (_leapHeight + _diveDepth) * Mathf.Sin(t * Mathf.PI);

                transform.position = _center + direction * along + Vector3.up * height;

                // Numerical tangent of the arc for a nose-up-then-down breach rotation.
                float dAlong = _span; // d(along)/dt over the full unit interval
                float dHeight = (_leapHeight + _diveDepth) * Mathf.PI * Mathf.Cos(t * Mathf.PI);
                var tangent = direction * dAlong + Vector3.up * dHeight;
                if (tangent.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(tangent.normalized);
            }
            else
            {
                transform.position = _center + direction * (-_span * 0.5f) + Vector3.up * -_diveDepth;
            }

            if (_tail != null)
            {
                float flickSpeed = cycle < _leapDuration ? 10f : 4f;
                _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * flickSpeed + _phase) * _tailFlickAngle, 0f);
            }
        }
    }
}
