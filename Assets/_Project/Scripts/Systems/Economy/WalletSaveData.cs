using System;

namespace SurfAndSubmerge.Systems.Economy
{
    /// <summary>Persisted wallet balances.</summary>
    [Serializable]
    public sealed class WalletSaveData
    {
        public int coins;
        public int pearls;
    }
}
