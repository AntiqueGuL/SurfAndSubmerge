using UnityEngine;

namespace SurfAndSubmerge.UI
{
    /// <summary>
    /// Pins this RectTransform to <see cref="Screen.safeArea"/> so UI clears notches, punch
    /// holes and home indicators. Put it on a full-screen panel directly under the Canvas and
    /// parent the screen content to it. Re-applies automatically on resolution or orientation
    /// changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _applied = new(-1f, -1f, 0f, 0f);

        private void Awake()
        {
            _rect = (RectTransform)transform;
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_rect != null)
                Apply();
        }

        private void Apply()
        {
            var area = Screen.safeArea;
            if (area == _applied || Screen.width == 0 || Screen.height == 0)
                return;

            _applied = area;

            // Express the safe area as normalized anchors; zero offsets do the rest.
            var min = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            var max = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            _rect.anchorMin = min;
            _rect.anchorMax = max;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
