using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Collectibles
{
    /// <summary>
    /// Idle showmanship for pickups: spins the visual child and bobs it on a sine, with a
    /// random phase per pool activation so a row of coins never moves in lockstep. Only the
    /// visual moves — the trigger collider on the root stays put for fair collection.
    /// </summary>
    public sealed class SpinAndBob : MonoBehaviour
    {
        [Tooltip("Rotating/bobbing child. Auto-uses the first child when empty.")]
        [SerializeField] private Transform _visual;

        [SerializeField] private float _spinDegreesPerSecond = 110f;
        [SerializeField, Min(0f)] private float _bobAmplitude = 0.12f;
        [SerializeField, Min(0f)] private float _bobFrequency = 1.7f;

        private Vector3 _basePosition;
        private float _phase;
        private bool _captured;

        private void OnEnable()
        {
            if (_visual == null && transform.childCount > 0)
                _visual = transform.GetChild(0);

            if (_visual != null && !_captured)
            {
                _basePosition = _visual.localPosition;
                _captured = true;
            }

            _phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            if (_visual == null)
                return;

            _visual.Rotate(0f, _spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);

            var p = _basePosition;
            p.y += Mathf.Sin(Time.time * _bobFrequency * Mathf.PI * 2f + _phase) * _bobAmplitude;
            _visual.localPosition = p;
        }
    }
}
