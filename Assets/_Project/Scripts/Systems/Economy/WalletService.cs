using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Economy
{
    /// <summary>
    /// Holds the player's coin and pearl balances and persists them via <see cref="ISaveManager"/>.
    /// Currency is written on every change — small JSON, but money integrity beats saving writes.
    /// Registers as <see cref="IWallet"/>.
    /// </summary>
    public sealed class WalletService : MonoBehaviour, IWallet
    {
        private const string SaveKey = "wallet";

        private int _coins;
        private int _pearls;
        private ISaveManager _save;

        public event Action<CurrencyType, int> OnBalanceChanged;

        private void Awake() => ServiceLocator.Register<IWallet>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IWallet>();

        private void Start()
        {
            ServiceLocator.TryGet(out _save);
            var data = _save?.Load<WalletSaveData>(SaveKey, null);
            if (data != null)
            {
                _coins = Mathf.Max(0, data.coins);
                _pearls = Mathf.Max(0, data.pearls);
            }
        }

        public int Get(CurrencyType currency) => currency == CurrencyType.Coins ? _coins : _pearls;

        public void Add(CurrencyType currency, int amount)
        {
            if (amount <= 0)
                return;

            SetBalance(currency, Get(currency) + amount);
        }

        public bool TrySpend(CurrencyType currency, int amount)
        {
            if (amount <= 0)
                return true;
            if (Get(currency) < amount)
                return false;

            SetBalance(currency, Get(currency) - amount);
            return true;
        }

        private void SetBalance(CurrencyType currency, int value)
        {
            if (currency == CurrencyType.Coins)
                _coins = value;
            else
                _pearls = value;

            Persist();
            OnBalanceChanged?.Invoke(currency, value);
        }

        private void Persist() => _save?.Save(SaveKey, new WalletSaveData { coins = _coins, pearls = _pearls });
    }
}
