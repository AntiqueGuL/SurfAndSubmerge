using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Iap;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Shop panel over the IAP catalog: shows each product with its store price and buys
    /// through <see cref="IIapManager"/>. Owned non-consumables render as OWNED.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        [SerializeField] private IapCatalog _catalog;
        [SerializeField] private Transform _content;

        private IIapManager _iap;

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _iap);

            if (_iap != null)
            {
                _iap.OnInitialized += Rebuild;
                _iap.OnPurchased += OnPurchaseSettled;
                _iap.OnPurchaseFailed += OnPurchaseSettled;
            }

            Rebuild();
        }

        private void OnDisable()
        {
            if (_iap != null)
            {
                _iap.OnInitialized -= Rebuild;
                _iap.OnPurchased -= OnPurchaseSettled;
                _iap.OnPurchaseFailed -= OnPurchaseSettled;
            }
        }

        private void OnPurchaseSettled(string _) => Rebuild();

        private void Rebuild()
        {
            if (_content == null || _catalog == null || _catalog.Products == null)
                return;

            MenuUiFactory.Clear(_content);

            foreach (var product in _catalog.Products)
            {
                if (product == null)
                    continue;

                var row = MenuUiFactory.MakeRow(_content, $"Row_{product.ProductId}");
                bool owned = product.Type == IapProductType.NonConsumable &&
                             _iap != null && _iap.IsOwned(product.ProductId);

                MenuUiFactory.SetRowTexts(row, product.DisplayName, product.Description,
                    owned ? MenuUiFactory.Gold : MenuUiFactory.TextDim);

                if (owned)
                    continue;

                string price = _iap != null ? _iap.GetPrice(product.ProductId) : "—";
                var button = MenuUiFactory.MakeRowButton(row, price, MenuUiFactory.Accent);
                string id = product.ProductId;
                button.onClick.AddListener(() => _iap?.Purchase(id));
            }
        }
    }
}
