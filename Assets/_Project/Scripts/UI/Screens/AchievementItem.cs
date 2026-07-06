using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.Achievements;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One row in the achievement list: title, description, reward label, a progress bar with
    /// "12/50" text and a check once unlocked.
    /// </summary>
    public sealed class AchievementItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _reward;
        [SerializeField] private TMP_Text _progress;
        [Tooltip("Filled-type image; fill = progress toward the target.")]
        [SerializeField] private Image _progressFill;
        [SerializeField] private GameObject _unlockedCheck;

        private AchievementDefinition _definition;

        public AchievementDefinition Definition => _definition;

        public void Bind(AchievementDefinition definition)
        {
            _definition = definition;

            if (_title != null)
                _title.text = definition.Title;

            if (_description != null)
                _description.text = definition.Description;

            if (_reward != null)
                _reward.text = RewardLabelUtil.For(definition.Reward);
        }

        public void Refresh(long value, bool unlocked)
        {
            if (_definition == null)
                return;

            long shown = Math.Min(value, _definition.Target);

            if (_progress != null)
                _progress.text = $"{shown}/{_definition.Target}";

            if (_progressFill != null)
                _progressFill.fillAmount = _definition.Target > 0 ? (float)shown / _definition.Target : 0f;

            if (_unlockedCheck != null)
                _unlockedCheck.SetActive(unlocked);
        }
    }
}
