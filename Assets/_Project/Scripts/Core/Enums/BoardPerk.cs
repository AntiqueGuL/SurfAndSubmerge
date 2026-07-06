namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// The signature ability a surfboard grants while equipped. The numeric magnitude is
    /// authored per board (PerkValue); gameplay systems read it when they come online.
    /// </summary>
    public enum BoardPerk
    {
        None,     // balanced, no bonus
        Speed,    // faster forward run
        Magnet,   // pulls in nearby coins
        Score,    // score multiplier
        Coin,     // bonus coin value
        Shield,   // absorbs one hit
        Dash      // periodic burst / boost
    }
}
