namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// What a timed season event boosts while its window is active. Multipliers stack
    /// multiplicatively with permanent town perks.
    /// </summary>
    public enum SeasonEventKind
    {
        None,

        /// <summary>Multiplies every coin income.</summary>
        CoinRush,

        /// <summary>Multiplies collectible score points.</summary>
        ScoreFever,

        /// <summary>Multiplies power-up durations.</summary>
        PowerSurge
    }
}
