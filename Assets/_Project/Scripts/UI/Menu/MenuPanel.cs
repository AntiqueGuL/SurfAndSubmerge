using UnityEngine;
using UnityEngine.UI;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// An overlay panel of the main menu: fades and scales in when opened, animates out before
    /// deactivating. One panel is open at a time — <see cref="MainMenuScreen"/> enforces that;
    /// this component only owns its own show/hide motion.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MenuPanel : MonoBehaviour
    {
        [SerializeField] private Button _closeButton;
        [Tooltip("The framed window that scales in; the dim backdrop stays full-size.")]
        [SerializeField] private RectTransform _window;
        [SerializeField] private float _speed = 10f;

        private CanvasGroup _group;
        private float _shown;   // 0 = hidden, 1 = fully shown
        private bool _closing;

        public bool IsOpen => gameObject.activeSelf && !_closing;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_closeButton != null)
                _closeButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(Close);
        }

        public void Open()
        {
            _closing = false;
            _shown = 0f;
            gameObject.SetActive(true);
            Apply();
        }

        public void Close() => _closing = true;

        private void Update()
        {
            float target = _closing ? 0f : 1f;
            _shown = Mathf.MoveTowards(_shown, target, _speed * Time.unscaledDeltaTime);
            Apply();

            if (_closing && _shown <= 0f)
            {
                _closing = false;
                gameObject.SetActive(false);
            }
        }

        private void Apply()
        {
            _group.alpha = _shown;
            _group.interactable = !_closing && _shown > 0.9f;
            if (_window != null)
                _window.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, EaseOut(_shown));
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
