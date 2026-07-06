namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// The lifetime statistic an achievement watches. Most accumulate forever; BestScore,
    /// TownLevel and LeagueTier are high-water marks.
    /// </summary>
    public enum AchievementStat
    {
        None,
        RunsFinished,
        BestScore,
        CoinsEarned,
        CollectiblesCollected,
        PowerUpsActivated,
        BonusDives,
        TsunamisSurvived,
        MissionsCompleted,
        TownLevel,
        LeagueTier
    }
}
