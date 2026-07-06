namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Every one-shot gameplay/UI sound moment, decoupled from clips — the SfxLibrary asset
    /// maps each event to its takes and randomization ranges.
    /// </summary>
    public enum SfxEvent
    {
        CoinCollect,
        PearlCollect,
        PowerUpPickup,
        Jump,
        Slide,
        LaneChange,
        Crash,
        TsunamiWarning,
        WhirlpoolEnter,
        Dive,
        Surface,
        DailyReward,
        AchievementUnlocked,
        MenuClick
    }
}
