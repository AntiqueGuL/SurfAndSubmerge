using System.Collections.Generic;
using TMPro;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Town;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The beach town build screen: lists every building in the catalog and builds/upgrades
    /// them with coins through <see cref="ITownService"/>. Registers itself with
    /// <see cref="IUIManager"/> under <see cref="ScreenId"/>; without the manager
    /// (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class TownScreen : MonoBehaviour
    {
        public const string ScreenId = "town";

        [SerializeField] private TownDatabase _database;
        [SerializeField] private TownBuildingItem _itemPrefab;
        [Tooltip("List container the building cards are instantiated under.")]
        [SerializeField] private Transform _content;

        [Tooltip("Optional 'Town Lv N' header.")]
        [SerializeField] private TMP_Text _townLevel;

        private readonly List<TownBuildingItem> _items = new();
        private ITownService _town;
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
            ServiceLocator.TryGet(out _town);
            ServiceLocator.TryGet(out _wallet);

            if (_items.Count == 0)
                BuildItems();

            if (_town != null)
                _town.OnBuildingChanged += OnBuildingChanged;
            if (_wallet != null)
                _wallet.OnBalanceChanged += OnBalanceChanged;

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_town != null)
                _town.OnBuildingChanged -= OnBuildingChanged;
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnBalanceChanged;
        }

        private void BuildItems()
        {
            if (_database == null || _itemPrefab == null || _content == null)
            {
                Debug.LogError("[TownScreen] Database, item prefab or content is not assigned.", this);
                return;
            }

            foreach (var def in _database.Buildings)
            {
                if (def == null)
                    continue;

                var item = Instantiate(_itemPrefab, _content);
                item.Bind(def, OnItemClicked);
                _items.Add(item);
            }
        }

        private void OnItemClicked(TownBuildingDefinition def)
        {
            if (_town != null && def != null)
                _town.TryUpgrade(def.Id); // events drive the refresh
        }

        private void OnBuildingChanged(string _, int __) => RefreshAll();
        private void OnBalanceChanged(CurrencyType _, int __) => RefreshAll();

        private void RefreshAll()
        {
            int coins = _wallet != null ? _wallet.Get(CurrencyType.Coins) : 0;

            if (_townLevel != null)
                _townLevel.text = $"Town Lv {(_town != null ? _town.TownLevel : 0)}";

            foreach (var item in _items)
            {
                var def = item.Definition;
                if (def == null)
                    continue;

                int level = _town != null ? _town.GetLevel(def.Id) : 0;
                item.Refresh(level, coins >= def.NextCost(level));
            }
        }
    }
}
