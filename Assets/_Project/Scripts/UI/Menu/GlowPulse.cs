using UnityEngine;
using UnityEngine.UI;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Soft breathing alpha pulse for a glow graphic (e.g. behind the PLAY button). Unscaled time, UI-safe.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class GlowPulse : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _minAlpha = 0.15f;
        [SerializeField, Range(0f, 1f)] private float _maxAlpha = 0.32f;
        [SerializeField] private float _speed = 1.4f;

        private Graphic _graphic;
        private Color _baseColor;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _baseColor = _graphic.color;
        }

        private void Update()
        {
            float wave = (Mathf.Sin(Time.unscaledTime * _speed) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(_minAlpha, _maxAlpha, wave);
            _graphic.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
        }
    }
}
