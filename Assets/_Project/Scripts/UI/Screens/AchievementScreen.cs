using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Achievements;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The achievement list: every catalog entry with live progress, plus an unlocked
    /// counter in the header. Registers itself with <see cref="IUIManager"/> under
    /// <see cref="ScreenId"/>; without the manager (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class AchievementScreen : MonoBehaviour
    {
        public const string ScreenId = "achievements";

        [SerializeField] private AchievementDatabase _database;
        [SerializeField] private AchievementItem _itemPrefab;
        [Tooltip("List container the achievement rows are instantiated under.")]
        [SerializeField] private Transform _content;

        [Tooltip("Optional \"12/50\" header counter.")]
        [SerializeField] private TMP_Text _counter;

        private readonly List<AchievementItem> _items = new();
        private IAchievementService _achievements;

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
            ServiceLocator.TryGet(out _achievements);

            if (_items.Count == 0)
                BuildItems();

            if (_achievements != null)
                _achievements.OnUnlocked += OnUnlocked;

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_achievements != null)
                _achievements.OnUnlocked -= OnUnlocked;
        }

        private void BuildItems()
        {
            if (_database == null || _itemPrefab == null || _content == null)
            {
                Debug.LogError("[AchievementScreen] Database, item prefab or content is not assigned.", this);
                return;
            }

            foreach (var def in _database.Achievements)
            {
                if (def == null)
                    continue;

                var item = Instantiate(_itemPrefab, _content);
                item.Bind(def);
                _items.Add(item);
            }
        }

        private void OnUnlocked(string _) => RefreshAll();

        private void RefreshAll()
        {
            int total = _database != null && _database.Achievements != null ? _database.Achievements.Count : 0;
            if (_counter != null)
                _counter.text = $"{(_achievements != null ? _achievements.UnlockedCount : 0)}/{total}";

            foreach (var item in _items)
            {
                var def = item.Definition;
                if (def == null)
                    continue;

                long value = _achievements != null ? _achievements.GetValue(def.Stat) : 0;
                item.Refresh(value, _achievements != null && _achievements.IsUnlocked(def.Id));
            }
        }
    }
}
