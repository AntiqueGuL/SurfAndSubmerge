using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Live coin/pearl balance readout in the menu header.</summary>
    public sealed class WalletHud : MonoBehaviour
    {
        [SerializeField] private Text _coinsText;
        [SerializeField] private Text _pearlsText;

        private IWallet _wallet;

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _wallet);
            if (_wallet != null)
                _wallet.OnBalanceChanged += OnBalanceChanged;
            RefreshAll();
        }

        private void OnDisable()
        {
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnBalanceChanged;
        }

        private void OnBalanceChanged(CurrencyType _, int __) => RefreshAll();

        private void RefreshAll()
        {
            if (_coinsText != null)
                _coinsText.text = _wallet != null ? _wallet.Get(CurrencyType.Coins).ToString("N0") : "0";
            if (_pearlsText != null)
                _pearlsText.text = _wallet != null ? _wallet.Get(CurrencyType.Pearls).ToString("N0") : "0";
        }
    }
}
