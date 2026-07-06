using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Achievements
{
    /// <summary>
    /// The achievement catalog — one asset holding every achievement as a row. Seed the
    /// default 50 via the "Surf &amp; Submerge/Seed Achievement Database" menu, then tune
    /// freely in the inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "Surf & Submerge/Achievement Database")]
    public sealed class AchievementDatabase : ScriptableObject
    {
        [SerializeField] private AchievementDefinition[] _achievements;

        public IReadOnlyList<AchievementDefinition> Achievements => _achievements;

        public AchievementDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _achievements == null)
                return null;

            for (int i = 0; i < _achievements.Length; i++)
                if (_achievements[i] != null && _achievements[i].Id == id)
                    return _achievements[i];

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Editor tooling only: replaces the whole catalog (used by the seeder).</summary>
        public void EditorSetAchievements(AchievementDefinition[] achievements) => _achievements = achievements;
#endif
    }
}
