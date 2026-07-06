using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.League;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One rung of the league ladder: badge, name and threshold, with a highlight when it is
    /// the player's current tier and a locked look while unreached.
    /// </summary>
    public sealed class LeagueTierItem : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _threshold;
        [SerializeField] private GameObject _currentFrame;
        [SerializeField] private GameObject _lockedOverlay;

        private LeagueDefinition _definition;

        public LeagueDefinition Definition => _definition;

        public void Bind(LeagueDefinition definition)
        {
            _definition = definition;

            if (_icon != null)
            {
                _icon.sprite = definition.Icon;
                _icon.enabled = definition.Icon != null;
            }

            if (_name != null)
                _name.text = definition.DisplayName;

            if (_threshold != null)
                _threshold.text = definition.MinPoints.ToString();
        }

        public void Refresh(bool reached, bool current)
        {
            if (_currentFrame != null)
                _currentFrame.SetActive(current);

            if (_lockedOverlay != null)
                _lockedOverlay.SetActive(!reached);
        }
    }
}
