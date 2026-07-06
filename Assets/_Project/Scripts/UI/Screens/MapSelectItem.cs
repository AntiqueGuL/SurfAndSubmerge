using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.Maps;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One card in the map selection list: icon, name and a single action label that reads
    /// as "Selected", "Select" or the unlock price. The screen binds it to a definition and
    /// refreshes it whenever unlock, selection or wallet state changes.
    /// </summary>
    public sealed class MapSelectItem : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _action;
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _selectedFrame;
        [SerializeField] private GameObject _lockedOverlay;

        [Header("Labels")]
        [SerializeField] private string _selectedLabel = "SELECTED";
        [SerializeField] private string _selectLabel = "SELECT";

        private MapDefinition _definition;
        private Action<MapDefinition> _onClicked;

        public MapDefinition Definition => _definition;

        private void Awake()
        {
            if (_button != null)
                _button.onClick.AddListener(() => _onClicked?.Invoke(_definition));
        }

        public void Bind(MapDefinition definition, Action<MapDefinition> onClicked)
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
        }

        public void Refresh(bool unlocked, bool selected, bool affordable)
        {
            if (_selectedFrame != null)
                _selectedFrame.SetActive(selected);

            if (_lockedOverlay != null)
                _lockedOverlay.SetActive(!unlocked);

            if (_button != null)
                _button.interactable = !selected && (unlocked || affordable);

            if (_action != null && _definition != null)
                _action.text = selected ? _selectedLabel
                    : unlocked ? _selectLabel
                    : _definition.UnlockCost.ToString();
        }
    }
}
