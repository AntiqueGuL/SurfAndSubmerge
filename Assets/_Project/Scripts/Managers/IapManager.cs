using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Iap;
#if UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Unity IAP behind the <see cref="IIapManager"/> facade (requires Unity IAP 4.8+).
    /// Fulfillment routes every product's rewards through <see cref="IRewardService"/>, so
    /// pearl packs, premium boards and cosmetic bundles need no special cases. Non-consumable
    /// ownership follows store receipts and is cached in the save for offline starts; buying
    /// an ad-free product silences banners/interstitials immediately. Without the Purchasing
    /// package (define <c>UNITY_PURCHASING</c>) it compiles as a stub that grants purchases
    /// instantly, keeping the shop testable in the editor.
    /// </summary>
    public sealed class IapManager : MonoSingleton<IapManager>, IIapManager
#if UNITY_PURCHASING
        , IDetailedStoreListener
#endif
    {
        private const string SaveKey = "iap";

        [Serializable]
        private sealed class IapSaveData
        {
            public List<string> owned;
        }

        [SerializeField] private IapCatalog _catalog;

        private readonly HashSet<string> _owned = new();
        private ISaveManager _save;

        public bool IsInitialized { get; private set; }

        public bool IsAdFree
        {
            get
            {
                if (_catalog == null || _catalog.Products == null)
                    return false;

                foreach (var product in _catalog.Products)
                    if (product != null && product.RemovesAds && _owned.Contains(product.ProductId))
                        return true;

                return false;
            }
        }

        public event Action OnInitialized;
        public event Action<string> OnPurchased;
        public event Action<string> OnPurchaseFailed;

        protected override void OnAwake() => ServiceLocator.Register<IIapManager>(this);

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            var data = _save?.Load<IapSaveData>(SaveKey, null);
            if (data?.owned != null)
                foreach (var id in data.owned)
                    if (!string.IsNullOrEmpty(id))
                        _owned.Add(id);

            InitializeStore();
        }

        public bool IsOwned(string productId) =>
            !string.IsNullOrEmpty(productId) && _owned.Contains(productId);

        private void GrantProduct(IapProduct product)
        {
            if (product == null)
                return;

            if (product.Rewards != null && ServiceLocator.TryGet<IRewardService>(out var rewards))
                foreach (var reward in product.Rewards)
                    rewards.Grant(reward);

            if (product.Type == IapProductType.NonConsumable && _owned.Add(product.ProductId))
                Persist();

            if (product.RemovesAds && ServiceLocator.TryGet<IAdsManager>(out var ads))
                ads.HideBanner(); // takes effect mid-session, not just next launch

            _save?.Flush(); // a real-money purchase must never be lost
            OnPurchased?.Invoke(product.ProductId);
        }

        private void Persist() =>
            _save?.Save(SaveKey, new IapSaveData { owned = new List<string>(_owned) });

        protected override void OnDestroy()
        {
            if (IsOwner)
                ServiceLocator.Unregister<IIapManager>();
            base.OnDestroy();
        }

#if UNITY_PURCHASING
        private IStoreController _controller;
        private IExtensionProvider _extensions;

        private void InitializeStore()
        {
            if (_catalog == null || _catalog.Products == null || _catalog.Products.Count == 0)
            {
                Debug.LogWarning("[IapManager] Catalog is empty — store not initialized.");
                return;
            }

            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            foreach (var product in _catalog.Products)
                if (product != null && !string.IsNullOrEmpty(product.ProductId))
                    builder.AddProduct(product.ProductId, product.Type == IapProductType.Consumable
                        ? ProductType.Consumable
                        : ProductType.NonConsumable);

            UnityPurchasing.Initialize(this, builder);
        }

        public void Purchase(string productId)
        {
            if (_controller == null)
            {
                Debug.LogWarning($"[IapManager] Purchase '{productId}' before store init.");
                OnPurchaseFailed?.Invoke(productId);
                return;
            }

            _controller.InitiatePurchase(productId);
        }

        public string GetPrice(string productId)
        {
            var product = _controller?.products.WithID(productId);
            return product != null && product.availableToPurchase
                ? product.metadata.localizedPriceString
                : "—";
        }

        public void RestorePurchases()
        {
#if UNITY_IOS
            _extensions?.GetExtension<IAppleExtensions>().RestoreTransactions((success, message) =>
                Debug.Log($"[IapManager] Restore finished: {success} {message}"));
#else
            Debug.Log("[IapManager] Restore is automatic on this platform.");
#endif
        }

        void IStoreListener.OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _controller = controller;
            _extensions = extensions;
            IsInitialized = true;

            // Receipts are the truth for non-consumables (also covers Google auto-restore).
            bool changed = false;
            foreach (var product in controller.products.all)
                if (product.definition.type != ProductType.Consumable && product.hasReceipt)
                    changed |= _owned.Add(product.definition.id);
            if (changed)
                Persist();

            if (IsAdFree && ServiceLocator.TryGet<IAdsManager>(out var ads))
                ads.HideBanner();

            OnInitialized?.Invoke();
        }

        void IStoreListener.OnInitializeFailed(InitializationFailureReason error) =>
            Debug.LogWarning($"[IapManager] Store init failed: {error}");

        void IStoreListener.OnInitializeFailed(InitializationFailureReason error, string message) =>
            Debug.LogWarning($"[IapManager] Store init failed: {error} {message}");

        PurchaseProcessingResult IStoreListener.ProcessPurchase(PurchaseEventArgs args)
        {
            string id = args.purchasedProduct.definition.id;
            var product = _catalog != null ? _catalog.GetById(id) : null;
            if (product == null)
            {
                Debug.LogError($"[IapManager] Purchased '{id}' is missing from the catalog.");
                return PurchaseProcessingResult.Complete;
            }

            GrantProduct(product);
            return PurchaseProcessingResult.Complete;
        }

        void IStoreListener.OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            Debug.LogWarning($"[IapManager] Purchase failed: {product?.definition.id} ({reason})");
            OnPurchaseFailed?.Invoke(product != null ? product.definition.id : null);
        }

        void IDetailedStoreListener.OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            Debug.LogWarning($"[IapManager] Purchase failed: {product?.definition.id} ({description?.message})");
            OnPurchaseFailed?.Invoke(product != null ? product.definition.id : null);
        }
#else
        // ---------- Purchasing package not present: instant-grant stub for editor testing ----------

        private void InitializeStore()
        {
            IsInitialized = true;
            Debug.Log("[IapManager] Unity IAP not present — running as a stub.");
            OnInitialized?.Invoke();
        }

        public void Purchase(string productId)
        {
            var product = _catalog != null ? _catalog.GetById(productId) : null;
            if (product == null)
            {
                OnPurchaseFailed?.Invoke(productId);
                return;
            }

            Debug.Log($"[IapManager] Purchase '{productId}' (stub) -> granting");
            GrantProduct(product);
        }

        public string GetPrice(string productId) => "—";

        public void RestorePurchases() => Debug.Log("[IapManager] RestorePurchases (stub)");
#endif
    }
}
