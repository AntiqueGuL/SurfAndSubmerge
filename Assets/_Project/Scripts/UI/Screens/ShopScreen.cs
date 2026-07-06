using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Iap;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The IAP shop: lists every catalog product with its localized price, buys through
    /// <see cref="IIapManager"/> and refreshes on purchase, failure or late store
    /// initialization. Owned non-consumables (ad-free, premium boards) show as owned. The
    /// optional restore button covers Apple's requirement. Registers itself with
    /// <see cref="IUIManager"/> under <see cref="ScreenId"/>; without the manager
    /// (standalone scene) it simply stays visible.
    /// </summary>
    public sealed class ShopScreen : MonoBehaviour
    {
        public const string ScreenId = "shop";

        [SerializeField] private IapCatalog _catalog;
        [SerializeField] private ShopItem _itemPrefab;
        [Tooltip("List container the product cards are instantiated under.")]
        [SerializeField] private Transform _content;

        [Tooltip("Optional: iOS-required 'Restore Purchases' button.")]
        [SerializeField] private Button _restoreButton;

        private readonly List<ShopItem> _items = new();
        private IIapManager _iap;

        private void Awake()
        {
            if (ServiceLocator.TryGet<IUIManager>(out var ui))
                ui.Register(ScreenId, gameObject); // deactivates until first Show

            if (_restoreButton != null)
                _restoreButton.onClick.AddListener(() => _iap?.RestorePurchases());
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet<IUIManager>(out var ui))
                ui.Unregister(ScreenId);
        }

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _iap);

            if (_items.Count == 0)
                BuildItems();

            if (_iap != null)
            {
                _iap.OnInitialized += RefreshAll;
                _iap.OnPurchased += OnPurchaseSettled;
                _iap.OnPurchaseFailed += OnPurchaseSettled;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            if (_iap != null)
            {
                _iap.OnInitialized -= RefreshAll;
                _iap.OnPurchased -= OnPurchaseSettled;
                _iap.OnPurchaseFailed -= OnPurchaseSettled;
            }
        }

        private void BuildItems()
        {
            if (_catalog == null || _itemPrefab == null || _content == null)
            {
                Debug.LogError("[ShopScreen] Catalog, item prefab or content is not assigned.", this);
                return;
            }

            foreach (var product in _catalog.Products)
            {
                if (product == null)
                    continue;

                var item = Instantiate(_itemPrefab, _content);
                item.Bind(product, OnItemClicked);
                _items.Add(item);
            }
        }

        private void OnItemClicked(IapProduct product)
        {
            if (_iap == null || product == null)
                return;

            // Non-consumables can't be re-bought; the button is disabled anyway.
            if (product.Type == IapProductType.NonConsumable && _iap.IsOwned(product.ProductId))
                return;

            _iap.Purchase(product.ProductId);
        }

        private void OnPurchaseSettled(string _) => RefreshAll();

        private void RefreshAll()
        {
            foreach (var item in _items)
            {
                var product = item.Product;
                if (product == null)
                    continue;

                bool owned = product.Type == IapProductType.NonConsumable &&
                             _iap != null && _iap.IsOwned(product.ProductId);
                item.Refresh(_iap != null ? _iap.GetPrice(product.ProductId) : "—", owned);
            }
        }
    }
}
