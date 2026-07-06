using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Maps;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The map selection screen: lists every map in the catalog, selects unlocked ones with a
    /// tap and buys locked ones with coins through <see cref="IWallet"/> +
    /// <see cref="IMapService"/>. Registers itself with <see cref="IUIManager"/> under
    /// <see cref="ScreenId"/>; without the manager (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class MapSelectScreen : MonoBehaviour
    {
        public const string ScreenId = "map-select";

        [SerializeField] private MapDatabase _database;
        [SerializeField] private MapSelectItem _itemPrefab;
        [Tooltip("List container the item cards are instantiated under.")]
        [SerializeField] private Transform _content;

        private readonly List<MapSelectItem> _items = new();
        private IMapService _maps;
        private IWallet _wallet;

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
            ServiceLocator.TryGet(out _maps);
            ServiceLocator.TryGet(out _wallet);

            if (_items.Count == 0)
                BuildItems();

            if (_maps != null)
            {
                _maps.OnSelectionChanged += OnCollectionChanged;
                _maps.OnUnlocked += OnCollectionChanged;
            }
            if (_wallet != null)
                _wallet.OnBalanceChanged += OnBalanceChanged;

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_maps != null)
            {
                _maps.OnSelectionChanged -= OnCollectionChanged;
                _maps.OnUnlocked -= OnCollectionChanged;
            }
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnBalanceChanged;
        }

        private void BuildItems()
        {
            if (_database == null || _itemPrefab == null || _content == null)
            {
                Debug.LogError("[MapSelectScreen] Database, item prefab or content is not assigned.", this);
                return;
            }

            foreach (var def in _database.Maps)
            {
                if (def == null)
                    continue;

                var item = Instantiate(_itemPrefab, _content);
                item.Bind(def, OnItemClicked);
                _items.Add(item);
            }
        }

        private void OnItemClicked(MapDefinition def)
        {
            if (_maps == null || def == null)
                return;

            if (_maps.IsUnlocked(def.Id))
            {
                _maps.Select(def.Id);
                return;
            }

            // Locked: buy with coins, then equip right away — one tap, no second "select" step.
            if (_wallet != null && _wallet.TrySpend(CurrencyType.Coins, def.UnlockCost) && _maps.Unlock(def.Id))
                _maps.Select(def.Id);
        }

        private void OnCollectionChanged(string _) => RefreshAll();
        private void OnBalanceChanged(CurrencyType _, int __) => RefreshAll();

        private void RefreshAll()
        {
            int coins = _wallet != null ? _wallet.Get(CurrencyType.Coins) : 0;

            foreach (var item in _items)
            {
                var def = item.Definition;
                if (def == null)
                    continue;

                // Without the service (standalone scene) starters read as unlocked, nothing selected.
                bool unlocked = _maps != null ? _maps.IsUnlocked(def.Id) : def.IsStarter;
                bool selected = _maps != null && _maps.SelectedId == def.Id;
                item.Refresh(unlocked, selected, coins >= def.UnlockCost);
            }
        }
    }
}
