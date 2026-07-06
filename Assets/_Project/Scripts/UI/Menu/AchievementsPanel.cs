using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Achievements;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Achievement list panel: every catalog entry with live progress toward its target,
    /// plus an unlocked counter in the header.
    /// </summary>
    public sealed class AchievementsPanel : MonoBehaviour
    {
        [SerializeField] private AchievementDatabase _database;
        [SerializeField] private Transform _content;
        [SerializeField] private Text _headerText;

        private IAchievementService _achievements;

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _achievements);
            if (_achievements != null)
                _achievements.OnUnlocked += OnUnlocked;
            Rebuild();
        }

        private void OnDisable()
        {
            if (_achievements != null)
                _achievements.OnUnlocked -= OnUnlocked;
        }

        private void OnUnlocked(string _) => Rebuild();

        private void Rebuild()
        {
            if (_content == null || _database == null || _database.Achievements == null)
                return;

            int total = _database.Achievements.Count;
            if (_headerText != null)
                _headerText.text = $"{(_achievements != null ? _achievements.UnlockedCount : 0)}/{total} UNLOCKED";

            MenuUiFactory.Clear(_content);

            foreach (var def in _database.Achievements)
            {
                if (def == null)
                    continue;

                var row = MenuUiFactory.MakeRow(_content, $"Row_{def.Id}", 130f);
                bool unlocked = _achievements != null && _achievements.IsUnlocked(def.Id);
                long value = _achievements != null ? _achievements.GetValue(def.Stat) : 0;

                string subtitle = unlocked
                    ? def.Description
                    : $"{def.Description}  ({System.Math.Min(value, def.Target):N0}/{def.Target:N0})";
                MenuUiFactory.SetRowTexts(row, unlocked ? $"★ {def.Title}" : def.Title,
                    subtitle, unlocked ? MenuUiFactory.Gold : MenuUiFactory.TextDim);
            }
        }
    }
}
