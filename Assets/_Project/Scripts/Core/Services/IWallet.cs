using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Persistent balances of the player's currencies.</summary>
    public interface IWallet : IGameService
    {
        int Get(CurrencyType currency);
        void Add(CurrencyType currency, int amount);

        /// <returns>True if the balance was sufficient and the amount was deducted.</returns>
        bool TrySpend(CurrencyType currency, int amount);

        /// <summary>Raised with (currency, new balance) whenever a balance changes.</summary>
        event Action<CurrencyType, int> OnBalanceChanged;
    }
}
