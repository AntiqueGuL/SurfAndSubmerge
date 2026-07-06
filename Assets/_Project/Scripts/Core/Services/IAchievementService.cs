using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Lifetime achievements: gameplay and meta systems feed stats in, thresholds defined in
    /// the AchievementDatabase unlock automatically (granting their reward through the reward
    /// service) and stay unlocked forever.
    /// </summary>
    public interface IAchievementService : IGameService
    {
        int UnlockedCount { get; }

        /// <summary>Raised with the achievement id at the moment it unlocks.</summary>
        event Action<string> OnUnlocked;

        /// <summary>Adds to an accumulating stat (runs finished, coins earned…).</summary>
        void Report(AchievementStat stat, int amount);

        /// <summary>Raises a high-water stat (best score, league tier…) if the value beats it.</summary>
        void ReportMax(AchievementStat stat, int value);

        long GetValue(AchievementStat stat);

        bool IsUnlocked(string achievementId);
    }
}
