using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.League;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The league screen: the player's current badge, points and progress toward the next
    /// tier, above the full Bronze → Legend ladder. Registers itself with
    /// <see cref="IUIManager"/> under <see cref="ScreenId"/>; without the manager
    /// (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class LeagueScreen : MonoBehaviour
    {
        public const string ScreenId = "league";

        [SerializeField] private LeagueDatabase _database;
        [SerializeField] private LeagueTierItem _itemPrefab;
        [Tooltip("Ladder container the tier rungs are instantiated under.")]
        [SerializeField] private Transform _content;

        [Header("Current standing")]
        [SerializeField] private Image _currentIcon;
        [SerializeField] private TMP_Text _currentName;
        [SerializeField] private TMP_Text _points;
        [Tooltip("Filled-type image; fill = progress toward the next tier.")]
        [SerializeField] private Image _progressFill;

        [SerializeField] private string _maxLabel = "MAX";

        private readonly List<LeagueTierItem> _items = new();
        private ILeagueService _league;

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
            ServiceLocator.TryGet(out _league);

            if (_items.Count == 0)
                BuildItems();

            if (_league != null)
            {
                _league.OnPointsChanged += OnPointsChanged;
                _league.OnPromoted += OnPromoted;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_league != null)
            {
                _league.OnPointsChanged -= OnPointsChanged;
                _league.OnPromoted -= OnPromoted;
            }
        }

        private void BuildItems()
        {
            if (_database == null || _itemPrefab == null || _content == null)
            {
                Debug.LogError("[LeagueScreen] Database, item prefab or content is not assigned.", this);
                return;
            }

            foreach (var def in _database.Leagues)
            {
                if (def == null)
                    continue;

                var item = Instantiate(_itemPrefab, _content);
                item.Bind(def);
                _items.Add(item);
            }
        }

        private void OnPointsChanged(int _) => RefreshAll();
        private void OnPromoted(LeagueTier _) => RefreshAll();

        private void RefreshAll()
        {
            var tier = _league != null ? _league.Tier : LeagueTier.Bronze;
            int points = _league != null ? _league.Points : 0;

            foreach (var item in _items)
            {
                var def = item.Definition;
                if (def != null)
                    item.Refresh(def.Tier <= tier, def.Tier == tier);
            }

            var current = _database != null ? _database.GetByTier(tier) : null;
            var next = _database != null && tier < LeagueTier.Legend
                ? _database.GetByTier((LeagueTier)((int)tier + 1))
                : null;

            if (_currentIcon != null && current != null)
            {
                _currentIcon.sprite = current.Icon;
                _currentIcon.enabled = current.Icon != null;
            }

            if (_currentName != null && current != null)
                _currentName.text = current.DisplayName;

            if (_points != null)
                _points.text = next != null ? $"{points} / {next.MinPoints}" : $"{points} · {_maxLabel}";

            if (_progressFill != null)
            {
                float floor = current != null ? current.MinPoints : 0f;
                _progressFill.fillAmount = next != null && next.MinPoints > floor
                    ? Mathf.Clamp01((points - floor) / (next.MinPoints - floor))
                    : 1f;
            }
        }
    }
}
