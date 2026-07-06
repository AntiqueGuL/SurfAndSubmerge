namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// How a catalog entry (character/board) is unlocked. UnlockCost is interpreted according
    /// to this method: ignored for Starter, a coin/pearl amount for Coins/Pearls, a piece count
    /// for Pieces.
    /// </summary>
    public enum UnlockMethod
    {
        Starter,
        Coins,
        Pearls,
        Pieces
    }
}
