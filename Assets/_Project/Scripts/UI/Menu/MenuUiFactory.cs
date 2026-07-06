using UnityEngine;
using UnityEngine.UI;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Runtime UI construction shared by the menu panels: list rows are code-built (no prefab
    /// assets needed) in one consistent visual language. Colors and the generated 9-slice
    /// sprites (rounded corners, soft shadow, circle — created by MenuSceneSetup under
    /// Resources/MenuUi) live here so every panel stays on theme.
    /// </summary>
    public static class MenuUiFactory
    {
        public static readonly Color PanelColor = new(0.04f, 0.13f, 0.22f, 0.98f);
        public static readonly Color RowColor = new(1f, 1f, 1f, 0.07f);
        public static readonly Color Accent = new(0.13f, 0.82f, 0.74f);
        public static readonly Color AccentDark = new(0.07f, 0.36f, 0.4f);
        public static readonly Color Gold = new(1f, 0.78f, 0.28f);
        public static readonly Color Pearl = new(0.82f, 0.8f, 0.95f);
        public static readonly Color Navy = new(0.03f, 0.16f, 0.26f);
        public static readonly Color TextMain = Color.white;
        public static readonly Color TextDim = new(1f, 1f, 1f, 0.6f);

        private static Sprite _rounded;
        private static Sprite _shadow;
        private static Sprite _circle;
        private static Sprite _ring;
        private static Sprite _glow;
        private static Sprite _wheelDisc;

        public static Sprite Rounded => _rounded != null ? _rounded : _rounded = Resources.Load<Sprite>("MenuUi/ui_rounded");
        public static Sprite Shadow => _shadow != null ? _shadow : _shadow = Resources.Load<Sprite>("MenuUi/ui_shadow");
        public static Sprite Circle => _circle != null ? _circle : _circle = Resources.Load<Sprite>("MenuUi/ui_circle");
        public static Sprite Ring => _ring != null ? _ring : _ring = Resources.Load<Sprite>("MenuUi/ui_ring");
        public static Sprite Glow => _glow != null ? _glow : _glow = Resources.Load<Sprite>("MenuUi/ui_glow");

        /// <summary>Crisp full-bleed circle (minimal AA edge) — used for the Daily Spin wheel, where ui_circle's soft edge would blur badly when stretched large.</summary>
        public static Sprite WheelDisc => _wheelDisc != null ? _wheelDisc : _wheelDisc = Resources.Load<Sprite>("MenuUi/ui_wheel_disc");

        /// <summary>Rounded-corner fill; falls back to a flat rect if the sprite is missing.</summary>
        public static void StyleImage(Image image, Color color)
        {
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static Text MakeText(Transform parent, string name, string content, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static RectTransform Place(Component c, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>
        /// Fake glassmorphism (no real-time blur — mobile-safe): a translucent tinted fill, a
        /// thin bright border and a soft top-left inner shine. Reserved for chrome that sits
        /// directly over the animated backdrop (grid cards, wallet pills, the logo pill) —
        /// scrolling list rows stay on the cheaper flat <see cref="RowColor"/> style to avoid
        /// extra overdraw where it churns most.
        /// </summary>
        public static void GlassCard(GameObject go, Color tint)
        {
            var image = go.GetComponent<Image>();
            if (image == null)
                image = go.AddComponent<Image>();
            StyleImage(image, tint);

            var border = new GameObject("GlassBorder", typeof(RectTransform), typeof(Image));
            border.transform.SetParent(go.transform, false);
            StretchFull((RectTransform)border.transform);
            var borderImg = border.GetComponent<Image>();
            borderImg.sprite = Ring;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(1f, 1f, 1f, 0.35f);
            borderImg.raycastTarget = false;

            var shine = new GameObject("GlassShine", typeof(RectTransform), typeof(Image));
            shine.transform.SetParent(go.transform, false);
            var shineRt = (RectTransform)shine.transform;
            shineRt.anchorMin = new Vector2(0f, 0.5f);
            shineRt.anchorMax = new Vector2(0.6f, 1f);
            shineRt.offsetMin = Vector2.zero;
            shineRt.offsetMax = Vector2.zero;
            var shineImg = shine.GetComponent<Image>();
            shineImg.sprite = Glow;
            shineImg.color = new Color(1f, 1f, 1f, 0.18f);
            shineImg.raycastTarget = false;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>A list row: rounded card with title, subtitle and one action button on the right.</summary>
        public static RectTransform MakeRow(Transform content, string name, float height = 150f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(content, false);
            StyleImage(go.GetComponent<Image>(), RowColor);
            var layout = go.GetComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            return (RectTransform)go.transform;
        }

        public static Button MakeRowButton(Transform row, string label, Color background)
        {
            var go = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(row, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-24f, 0f);
            rt.sizeDelta = new Vector2(240f, 92f);

            StyleImage(go.GetComponent<Image>(), background);
            go.AddComponent<MenuButtonFx>();

            var text = MakeText(go.transform, "Label", label, 34, TextMain, TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            Place(text, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return go.GetComponent<Button>();
        }

        public static void SetRowTexts(RectTransform row, string title, string subtitle, Color subtitleColor)
        {
            var titleText = MakeText(row, "Title", title, 40, TextMain);
            titleText.fontStyle = FontStyle.Bold;
            Place(titleText, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(36f, 0f), new Vector2(-290f, -14f));

            var subText = MakeText(row, "Subtitle", subtitle, 28, subtitleColor);
            Place(subText, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(36f, 14f), new Vector2(-290f, 0f));
        }

        public static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
                Object.Destroy(content.GetChild(i).gameObject);
        }
    }
}
