using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Season;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The season screen: banner, day countdown, active event ribbon, season points and the
    /// milestone reward track with claim buttons. Rebuilds itself when the season rolls over.
    /// Registers itself with <see cref="IUIManager"/> under <see cref="ScreenId"/>; without
    /// the manager (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class SeasonScreen : MonoBehaviour
    {
        public const string ScreenId = "season";

        [SerializeField] private SeasonDatabase _database;
        [SerializeField] private SeasonMilestoneItem _itemPrefab;
        [Tooltip("Track container the milestone rungs are instantiated under.")]
        [SerializeField] private Transform _content;

        [Header("Header")]
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _dayCounter;
        [SerializeField] private TMP_Text _points;

        [Tooltip("Ribbon shown only while a season event is running.")]
        [SerializeField] private GameObject _eventBanner;
        [SerializeField] private TMP_Text _eventLabel;

        private readonly List<SeasonMilestoneItem> _items = new();
        private ISeasonService _season;
        private int _builtIndex = -1;

        private void Awake()
        {
            if (ServiceLocator.TryGet<IUIManager>(out var ui))
                ui.Register(ScreenId, gameObject); // deactivates until first Show
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet<IUIManager>(out var ui))
                ui.Unregister(ScreenId);
        }

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _season);

            if (_season != null)
            {
                _season.OnPointsChanged += OnPointsChanged;
                _season.OnMilestoneClaimed += OnMilestoneClaimed;
                _season.OnSeasonChanged += RefreshAll;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_season != null)
            {
                _season.OnPointsChanged -= OnPointsChanged;
                _season.OnMilestoneClaimed -= OnMilestoneClaimed;
                _season.OnSeasonChanged -= RefreshAll;
            }
        }

        private void OnPointsChanged(int _) => RefreshAll();
        private void OnMilestoneClaimed(int _) => RefreshAll();

        private SeasonDefinition CurrentDefinition()
        {
            int index = _season != null ? _season.SeasonIndex : 0;
            return _database != null ? _database.SeasonAt(index) : null;
        }

        private void RebuildTrack(SeasonDefinition def, int index)
        {
            foreach (var item in _items)
                if (item != null)
                    Destroy(item.gameObject);
            _items.Clear();
            _builtIndex = index;

            if (def?.Milestones == null || _itemPrefab == null || _content == null)
                return;

            for (int i = 0; i < def.Milestones.Length; i++)
            {
                var milestone = def.Milestones[i];
                var item = Instantiate(_itemPrefab, _content);
                item.Bind(i, milestone.Points, milestone.Reward, OnClaimClicked);
                _items.Add(item);
            }
        }

        private void OnClaimClicked(int milestoneIndex) => _season?.TryClaimMilestone(milestoneIndex);

        private void RefreshAll()
        {
            var def = CurrentDefinition();
            int index = _season != null ? _season.SeasonIndex : 0;

            if (index != _builtIndex)
                RebuildTrack(def, index);

            if (_icon != null && def != null)
            {
                _icon.sprite = def.Icon;
                _icon.enabled = def.Icon != null;
            }

            if (_title != null && def != null)
                _title.text = def.DisplayName;

            if (_dayCounter != null && _database != null)
                _dayCounter.text = $"Day {(_season != null ? _season.DayOfSeason : 0) + 1}/{_database.DurationDays}";

            if (_points != null)
                _points.text = (_season != null ? _season.Points : 0).ToString();

            string eventLabel = _season != null ? _season.ActiveEventLabel : null;
            if (_eventBanner != null)
                _eventBanner.SetActive(!string.IsNullOrEmpty(eventLabel));
            if (_eventLabel != null)
                _eventLabel.text = eventLabel;

            int points = _season != null ? _season.Points : 0;
            if (def?.Milestones != null)
                for (int i = 0; i < _items.Count && i < def.Milestones.Length; i++)
                    _items[i].Refresh(points >= def.Milestones[i].Points,
                        _season != null && _season.IsMilestoneClaimed(i));
        }
    }
}
