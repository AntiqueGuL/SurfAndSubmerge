using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Data.Achievements
{
    /// <summary>
    /// One achievement row inside the AchievementDatabase: the stat it watches, the target
    /// that unlocks it and the reward granted once. A plain serializable row (not an asset)
    /// so a 50-strong catalog stays a single asset.
    /// </summary>
    [Serializable]
    public sealed class AchievementDefinition
    {
        [Tooltip("Stable unique id used in saves, e.g. \"runs_3\". Never rename once shipped.")]
        public string Id;

        public string Title;
        [TextArea] public string Description;

        public AchievementStat Stat;

        [Min(1)] public int Target = 1;

        [Tooltip("Granted once, the moment the achievement unlocks.")]
        public Reward Reward;
    }
}
