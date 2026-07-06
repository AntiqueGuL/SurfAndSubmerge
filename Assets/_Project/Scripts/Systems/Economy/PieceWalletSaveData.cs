using System;

namespace SurfAndSubmerge.Systems.Economy
{
    /// <summary>Persisted shard-pool balances.</summary>
    [Serializable]
    public sealed class PieceWalletSaveData
    {
        public int characterPieces;
        public int boardPieces;
    }
}
