using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Characters;
using SurfAndSubmerge.Systems.Characters;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// One-time onboarding overlay: on the very first launch (no <see cref="PlayerProfile"/>
    /// saved) it covers the menu with a name prompt and a male/female custom-surfer choice,
    /// then fades away for good once confirmed. The chosen surfer is unlocked and selected
    /// through <see cref="ICharacterService"/>, so the roster panel and the in-game spawner
    /// both see it. Builds its own UI at runtime like the rest of the menu; on later launches
    /// it destroys itself before building anything.
    /// </summary>
    public sealed class FirstRunSetup : MonoBehaviour
    {
        public const string UsernameKey = "Username";

        [SerializeField] private CharacterDatabase _database;

        [Tooltip("Character offered on the MALE card. Unlocked for free when chosen.")]
        [SerializeField] private string _maleId = PlayerProfile.BoyId;

        [Tooltip("Character offered on the FEMALE card. Unlocked for free when chosen.")]
        [SerializeField] private string _femaleId = PlayerProfile.GirlId;

        [SerializeField, Min(0.5f)] private float _fadeSpeed = 6f;

        private CanvasGroup _group;
        private RectTransform _window;
        private InputField _nameInput;
        private Button _startButton;
        private Image _maleCard;
        private Image _femaleCard;
        private string _chosenId;
        private bool _closing;
        private float _shown; // 0 = hidden, 1 = fully shown

        private void Start()
        {
            // Already onboarded: a saved profile, or (for saves from before profiles existed)
            // just the legacy Username key — never re-run onboarding on an existing install.
            if (PlayerProfile.TryLoad(out _) || PlayerPrefs.HasKey(UsernameKey))
            {
                Destroy(gameObject);
                return;
            }

            _chosenId = _maleId;
            BuildUi();
            RefreshInteractivity();
        }

        private void Update()
        {
            if (_group == null)
                return;

            float target = _closing ? 0f : 1f;
            _shown = Mathf.MoveTowards(_shown, target, _fadeSpeed * Time.unscaledDeltaTime);
            _group.alpha = _shown;
            if (_window != null)
                _window.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, _shown);

            if (_closing && _shown <= 0f)
                Destroy(gameObject);
        }

        private void Confirm()
        {
            string name = _nameInput != null ? _nameInput.text.Trim() : "";
            if (name.Length == 0)
                return;

            PlayerProfile.Save(new PlayerProfile.Data
            {
                Username = name,
                IsFemale = _chosenId == _femaleId,
            });
            PlayerPrefs.SetString(UsernameKey, name); // cheap redundancy for the display name
            PlayerPrefs.Save();

            // The custom surfer is free by design but not a starter in the catalog, so
            // unlock first, then select — it becomes the default ride until the player
            // switches in the roster panel.
            if (ServiceLocator.TryGet<ICharacterService>(out var characters))
            {
                characters.Unlock(_chosenId);
                characters.Select(_chosenId);
            }

            _closing = true;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }

        private void Choose(string id)
        {
            _chosenId = id;
            RefreshInteractivity();
        }

        private void RefreshInteractivity()
        {
            if (_maleCard != null)
                MenuUiFactory.StyleImage(_maleCard, _chosenId == _maleId ? MenuUiFactory.AccentDark : MenuUiFactory.RowColor);
            if (_femaleCard != null)
                MenuUiFactory.StyleImage(_femaleCard, _chosenId == _femaleId ? MenuUiFactory.AccentDark : MenuUiFactory.RowColor);
            if (_startButton != null)
                _startButton.interactable = _nameInput != null && _nameInput.text.Trim().Length > 0;
        }

        // ==================== UI construction ====================

        private void BuildUi()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;

            var rt = gameObject.GetComponent<RectTransform>();
            if (rt == null)
                rt = gameObject.AddComponent<RectTransform>();
            Stretch(rt);
            transform.SetAsLastSibling(); // above every other menu element

            // Dim backdrop that also swallows clicks meant for the menu underneath.
            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
            dim.transform.SetParent(transform, false);
            Stretch((RectTransform)dim.transform);
            var dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(MenuUiFactory.Navy.r, MenuUiFactory.Navy.g, MenuUiFactory.Navy.b, 0.88f);

            var window = new GameObject("Window", typeof(RectTransform));
            window.transform.SetParent(transform, false);
            _window = (RectTransform)window.transform;
            _window.anchorMin = _window.anchorMax = new Vector2(0.5f, 0.5f);
            _window.sizeDelta = new Vector2(880f, 980f);
            MenuUiFactory.GlassCard(window, MenuUiFactory.PanelColor);

            var title = MenuUiFactory.MakeText(_window, "Title", "WELCOME, SURFER!", 58, MenuUiFactory.TextMain, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            MenuUiFactory.Place(title, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -150f), new Vector2(0f, -40f));

            var subtitle = MenuUiFactory.MakeText(_window, "Subtitle", "Pick a name and your starting surfer.", 32, MenuUiFactory.TextDim, TextAnchor.MiddleCenter);
            MenuUiFactory.Place(subtitle, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -215f), new Vector2(0f, -150f));

            BuildNameInput();
            _maleCard = BuildCharacterCard(_maleId, "MALE", new Vector2(-215f, -60f));
            _femaleCard = BuildCharacterCard(_femaleId, "FEMALE", new Vector2(215f, -60f));

            var start = new GameObject("StartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            start.transform.SetParent(_window, false);
            var startRt = (RectTransform)start.transform;
            startRt.anchorMin = startRt.anchorMax = new Vector2(0.5f, 0f);
            startRt.anchoredPosition = new Vector2(0f, 130f);
            startRt.sizeDelta = new Vector2(520f, 130f);
            MenuUiFactory.StyleImage(start.GetComponent<Image>(), MenuUiFactory.Gold);
            start.AddComponent<MenuButtonFx>();
            var startLabel = MenuUiFactory.MakeText(start.transform, "Label", "START SURFING", 42, MenuUiFactory.Navy, TextAnchor.MiddleCenter);
            startLabel.fontStyle = FontStyle.Bold;
            MenuUiFactory.Place(startLabel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _startButton = start.GetComponent<Button>();
            _startButton.onClick.AddListener(Confirm);
        }

        private void BuildNameInput()
        {
            var field = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            field.transform.SetParent(_window, false);
            var rt = (RectTransform)field.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -320f);
            rt.sizeDelta = new Vector2(640f, 110f);
            MenuUiFactory.StyleImage(field.GetComponent<Image>(), new Color(1f, 1f, 1f, 0.1f));

            var placeholder = MenuUiFactory.MakeText(field.transform, "Placeholder", "Your name...", 36, MenuUiFactory.TextDim, TextAnchor.MiddleCenter);
            placeholder.fontStyle = FontStyle.Italic;
            MenuUiFactory.Place(placeholder, Vector2.zero, Vector2.one, new Vector2(30f, 0f), new Vector2(-30f, 0f));

            var text = MenuUiFactory.MakeText(field.transform, "Text", "", 36, MenuUiFactory.TextMain, TextAnchor.MiddleCenter);
            MenuUiFactory.Place(text, Vector2.zero, Vector2.one, new Vector2(30f, 0f), new Vector2(-30f, 0f));
            text.supportRichText = false;

            _nameInput = field.GetComponent<InputField>();
            _nameInput.textComponent = text;
            _nameInput.placeholder = placeholder;
            _nameInput.characterLimit = 16;
            _nameInput.onValueChanged.AddListener(_ => RefreshInteractivity());
        }

        private Image BuildCharacterCard(string id, string genderLabel, Vector2 position)
        {
            var def = _database != null ? _database.GetById(id) : null;
            string displayName = def != null ? def.DisplayName : id;

            var card = new GameObject($"Card_{id}", typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(_window, false);
            var rt = (RectTransform)card.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(380f, 300f);
            card.AddComponent<MenuButtonFx>();

            var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portrait.transform.SetParent(card.transform, false);
            var portraitRt = (RectTransform)portrait.transform;
            portraitRt.anchorMin = portraitRt.anchorMax = new Vector2(0.5f, 1f);
            portraitRt.anchoredPosition = new Vector2(0f, -85f);
            portraitRt.sizeDelta = new Vector2(110f, 110f);
            var portraitImg = portrait.GetComponent<Image>();
            portraitImg.sprite = MenuUiFactory.Circle;
            portraitImg.color = def != null && def.Icon != null ? Color.white : MenuUiFactory.Accent;
            if (def != null && def.Icon != null)
                portraitImg.sprite = def.Icon;
            portraitImg.raycastTarget = false;

            var nameText = MenuUiFactory.MakeText(card.transform, "Name", displayName, 40, MenuUiFactory.TextMain, TextAnchor.MiddleCenter);
            nameText.fontStyle = FontStyle.Bold;
            MenuUiFactory.Place(nameText, new Vector2(0f, 0f), new Vector2(1f, 0.45f), new Vector2(0f, 40f), Vector2.zero);

            var genderText = MenuUiFactory.MakeText(card.transform, "Gender", genderLabel, 28, MenuUiFactory.TextDim, TextAnchor.MiddleCenter);
            MenuUiFactory.Place(genderText, new Vector2(0f, 0f), new Vector2(1f, 0.3f), Vector2.zero, Vector2.zero);

            card.GetComponent<Button>().onClick.AddListener(() => Choose(id));
            return card.GetComponent<Image>();
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
