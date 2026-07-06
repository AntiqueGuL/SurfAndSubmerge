using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Persistent balances of the character/board shard pools used for piece-based unlocks.</summary>
    public interface IPieceWallet : IGameService
    {
        int Get(PieceType piece);
        void Add(PieceType piece, int amount);

        /// <returns>True if the balance was sufficient and the amount was deducted.</returns>
        bool TrySpend(PieceType piece, int amount);

        /// <summary>Raised with (piece, new balance) whenever a balance changes.</summary>
        event Action<PieceType, int> OnBalanceChanged;
    }
}
