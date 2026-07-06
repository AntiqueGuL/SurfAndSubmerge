using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.Town;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One card in the town build list: icon, name, description, level progress and a single
    /// action label that reads as the next cost or "MAX". The screen binds it to a definition
    /// and refreshes it whenever town or wallet state changes.
    /// </summary>
    public sealed class TownBuildingItem : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _level;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private Button _button;

        [Header("Labels")]
        [SerializeField] private string _maxLabel = "MAX";

        private TownBuildingDefinition _definition;
        private Action<TownBuildingDefinition> _onClicked;

        public TownBuildingDefinition Definition => _definition;

        private void Awake()
        {
            if (_button != null)
                _button.onClick.AddListener(() => _onClicked?.Invoke(_definition));
        }

        public void Bind(TownBuildingDefinition definition, Action<TownBuildingDefinition> onClicked)
        {
            _definition = definition;
            _onClicked = onClicked;

            if (_icon != null)
            {
                _icon.sprite = definition.Icon;
                _icon.enabled = definition.Icon != null;
            }

            if (_name != null)
                _name.text = definition.DisplayName;

            if (_description != null)
                _description.text = definition.Description;
        }

        public void Refresh(int level, bool affordable)
        {
            if (_definition == null)
                return;

            bool maxed = level >= _definition.MaxLevel;

            if (_level != null)
                _level.text = $"Lv {level}/{_definition.MaxLevel}";

            if (_action != null)
                _action.text = maxed ? _maxLabel : _definition.NextCost(level).ToString();

            if (_button != null)
                _button.interactable = !maxed && affordable;
        }
    }
}
