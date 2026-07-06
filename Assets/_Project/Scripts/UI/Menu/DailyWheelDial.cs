using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.Wheel;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Builds the Daily Spin wheel's segments from a <see cref="WheelDefinition"/> (equal-sized
    /// visual wedges — the actual odds live in each segment's Weight, not its on-screen size,
    /// same convention as most mobile prize wheels) and spins the dial to a physics-feeling stop
    /// under a fixed pointer at the top, ticking a callback each time a segment boundary passes
    /// the pointer (for a tick sound + a light camera kick).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class DailyWheelDial : MonoBehaviour
    {
        [SerializeField] private WheelDefinition _wheel;
        [SerializeField] private float _radius = 260f;
        [SerializeField] private float _duration = 4.2f;
        [SerializeField] private int _extraSpins = 5;

        private RectTransform _dial;
        private float _stepDegrees;
        private int _segmentCount;
        private readonly List<RectTransform> _labels = new();

        private bool _spinning;
        private float _elapsed;
        private float _startAngle;
        private float _deltaAngle;
        private Action _onComplete;
        private Action _onTick;
        private int _lastTickSegment;

        private void Awake()
        {
            _dial = (RectTransform)transform;
            Build();
        }

        private void Build()
        {
            _segmentCount = _wheel != null ? _wheel.Count : 0;
            if (_segmentCount == 0)
                return;

            _stepDegrees = 360f / _segmentCount;
            float halfStepRad = _stepDegrees * 0.5f * Mathf.Deg2Rad;

            for (int i = 0; i < _segmentCount; i++)
            {
                var segment = _wheel.Segments[i];

                var wedge = new GameObject($"Segment_{i}", typeof(RectTransform), typeof(Image));
                wedge.transform.SetParent(_dial, false);
                var rt = (RectTransform)wedge.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(_radius * 2f, _radius * 2f);
                // Wedges are laid out clockwise from the top pointer, one full step apart.
                rt.localRotation = Quaternion.Euler(0f, 0f, i * _stepDegrees);

                var image = wedge.GetComponent<Image>();
                image.sprite = MenuUiFactory.WheelDisc;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = 1f / _segmentCount;
                image.color = segment.Color;
                image.raycastTarget = false;

                // Small + narrow + pushed toward the rim (where the slice is widest) so the
                // longer labels ("MYSTERY CHEST") still fit without crowding the wheel's hub.
                var label = MenuUiFactory.MakeText(wedge.transform, "Label", segment.Label, 20,
                    Color.white, TextAnchor.MiddleCenter);
                label.fontStyle = FontStyle.Bold;
                var labelRt = (RectTransform)label.transform;
                labelRt.anchorMin = labelRt.anchorMax = new Vector2(0.5f, 0.5f);
                labelRt.sizeDelta = new Vector2(_radius * 0.48f, 42f);
                // Position sits at the slice's visual bisector (half a step clockwise from top),
                // in the wedge's own unrotated local frame — the wedge's rotation then carries it
                // to the correct spot around the dial. Rotation itself is NOT set here: Update()
                // forces every label to world-upright every frame regardless of how far the dial
                // has spun, so labels never end up sideways/upside-down mid-spin or at rest.
                labelRt.anchoredPosition = new Vector2(
                    _radius * 0.72f * Mathf.Sin(halfStepRad),
                    _radius * 0.72f * Mathf.Cos(halfStepRad));
                _labels.Add(labelRt);
            }
        }

        /// <summary>The on-wheel label for a segment (e.g. "500", "MAGNET", "MYSTERY CHEST"), for the reward card.</summary>
        public string GetLabel(int segmentIndex) =>
            _wheel != null && segmentIndex >= 0 && segmentIndex < _segmentCount
                ? _wheel.Segments[segmentIndex].Label
                : string.Empty;

        /// <summary>Spins the dial to a stop on <paramref name="segmentIndex"/>, easing out like a real wheel.</summary>
        public void SpinTo(int segmentIndex, Action onComplete, Action onTick = null)
        {
            if (_segmentCount == 0)
            {
                onComplete?.Invoke();
                return;
            }

            _onComplete = onComplete;
            _onTick = onTick;
            _lastTickSegment = CurrentSegmentIndex();

            float centerAngle = segmentIndex * _stepDegrees + _stepDegrees * 0.5f;
            _startAngle = NormalizeAngle(_dial.localEulerAngles.z);
            float target = NormalizeAngle(-centerAngle);
            float forwardDelta = NormalizeAngle(target - _startAngle);
            _deltaAngle = -(_extraSpins * 360f + (360f - forwardDelta) % 360f);

            _elapsed = 0f;
            _spinning = true;
        }

        private void Update()
        {
            if (_spinning)
            {
                _elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_elapsed / _duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f); // cubic ease-out: fast start, gentle settle
                _dial.localRotation = Quaternion.Euler(0f, 0f, _startAngle + _deltaAngle * eased);

                int segment = CurrentSegmentIndex();
                if (segment != _lastTickSegment)
                {
                    _lastTickSegment = segment;
                    _onTick?.Invoke();
                }

                if (t >= 1f)
                {
                    _spinning = false;
                    var done = _onComplete;
                    _onComplete = null;
                    done?.Invoke();
                }
            }

            // Labels are children of the spinning wedges, so left alone they'd tumble upside
            // down along with the dial. Forcing world rotation (not local) keeps every label
            // screen-upright regardless of how far the dial has rotated, mid-spin or at rest.
            for (int i = 0; i < _labels.Count; i++)
                _labels[i].rotation = Quaternion.identity;
        }

        private int CurrentSegmentIndex()
        {
            if (_segmentCount == 0)
                return -1;

            float pointerAngle = NormalizeAngle(-_dial.localEulerAngles.z);
            return Mathf.Clamp(Mathf.FloorToInt(pointerAngle / _stepDegrees), 0, _segmentCount - 1);
        }

        private static float NormalizeAngle(float degrees)
        {
            degrees %= 360f;
            if (degrees < 0f)
                degrees += 360f;
            return degrees;
        }
    }
}
