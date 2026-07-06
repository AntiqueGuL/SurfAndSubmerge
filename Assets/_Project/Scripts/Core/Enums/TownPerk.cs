namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// The permanent, always-on bonus a town building grants once built. Values are additive
    /// across buildings (two +5% CoinBonus buildings = +10%).
    /// </summary>
    public enum TownPerk
    {
        None,

        /// <summary>Extra fraction on every coin income (0.05 = +5%).</summary>
        CoinBonus,

        /// <summary>Extra fraction on collectible score points.</summary>
        ScoreBonus,

        /// <summary>Extra fraction on power-up durations.</summary>
        PowerUpDuration
    }
}
