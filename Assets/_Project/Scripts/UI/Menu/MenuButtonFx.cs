using UnityEngine;
using UnityEngine.EventSystems;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Smooth hover/press feedback for menu buttons: grows slightly under the pointer, dips on
    /// press, springs back on release. Pointer events cover both mouse and touch, and the tween
    /// runs on unscaled time so it never freezes with a paused time scale.
    /// </summary>
    public sealed class MenuButtonFx : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float _hoverScale = 1.06f;
        [SerializeField] private float _pressScale = 0.92f;
        [SerializeField] private float _speed = 14f;

        private Vector3 _baseScale;
        private float _target = 1f;
        private bool _hovered;
        private bool _pressed;

        private void Awake() => _baseScale = transform.localScale;

        private void OnEnable()
        {
            _hovered = _pressed = false;
            _target = 1f;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float current = transform.localScale.x / _baseScale.x;
            float next = Mathf.Lerp(current, _target, 1f - Mathf.Exp(-_speed * Time.unscaledDeltaTime));
            transform.localScale = _baseScale * next;
        }

        public void OnPointerEnter(PointerEventData _) { _hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData _) { _hovered = false; _pressed = false; Refresh(); }
        public void OnPointerDown(PointerEventData _) { _pressed = true; Refresh(); }
        public void OnPointerUp(PointerEventData _) { _pressed = false; Refresh(); }

        private void Refresh() =>
            _target = _pressed ? _pressScale : _hovered ? _hoverScale : 1f;
    }
}
