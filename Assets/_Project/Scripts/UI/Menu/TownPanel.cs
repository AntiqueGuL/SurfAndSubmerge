using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Town;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Beach town panel: upgrade buildings with coins for permanent run bonuses. The town
    /// service owns costs and spending; this panel only renders and forwards clicks.
    /// </summary>
    public sealed class TownPanel : MonoBehaviour
    {
        [SerializeField] private TownDatabase _database;
        [SerializeField] private Transform _content;
        [SerializeField] private Text _headerText;

        private ITownService _town;
        private IWallet _wallet;

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _town);
            ServiceLocator.TryGet(out _wallet);

            if (_town != null)
                _town.OnBuildingChanged += OnBuildingChanged;
            if (_wallet != null)
                _wallet.OnBalanceChanged += OnBalanceChanged; // affordability recolors buttons
            Rebuild();
        }

        private void OnDisable()
        {
            if (_town != null)
                _town.OnBuildingChanged -= OnBuildingChanged;
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnBalanceChanged;
        }

        private void OnBuildingChanged(string _, int __) => Rebuild();
        private void OnBalanceChanged(CurrencyType _, int __) => Rebuild();

        private void Rebuild()
        {
            if (_content == null || _database == null || _database.Buildings == null)
                return;

            if (_headerText != null)
                _headerText.text = $"TOWN LEVEL {(_town != null ? _town.TownLevel : 0)}";

            MenuUiFactory.Clear(_content);
            int coins = _wallet != null ? _wallet.Get(CurrencyType.Coins) : 0;

            foreach (var def in _database.Buildings)
            {
                if (def == null)
                    continue;

                var row = MenuUiFactory.MakeRow(_content, $"Row_{def.Id}");
                int level = _town != null ? _town.GetLevel(def.Id) : 0;
                bool maxed = level >= def.MaxLevel;
                int cost = def.NextCost(level);

                string subtitle = maxed
                    ? $"Lv {level} — MAX. {def.Description}"
                    : $"Lv {level} → {level + 1}: {cost:N0} coins. {def.Description}";
                MenuUiFactory.SetRowTexts(row, def.DisplayName, subtitle,
                    maxed ? MenuUiFactory.Gold : MenuUiFactory.TextDim);

                if (maxed)
                    continue;

                var button = MenuUiFactory.MakeRowButton(row, "UPGRADE",
                    coins >= cost ? MenuUiFactory.Accent : MenuUiFactory.AccentDark);
                button.interactable = coins >= cost;
                string id = def.Id;
                button.onClick.AddListener(() => _town?.TryUpgrade(id)); // OnBuildingChanged refreshes
            }
        }
    }
}
