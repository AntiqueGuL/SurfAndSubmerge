using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Systems.Achievements
{
    /// <summary>Serializable snapshot of achievement stats and unlocks, persisted via ISaveManager.</summary>
    [Serializable]
    public sealed class AchievementSaveData
    {
        [Serializable]
        public struct StatEntry
        {
            public int stat;
            public long value;
        }

        public List<StatEntry> stats;
        public List<string> unlocked;
    }
}
