using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Store-agnostic in-app purchase facade. Products live in the IapCatalog asset; buying
    /// one grants its rewards through the reward service, so pearl packs, premium boards and
    /// cosmetic bundles all reuse the same fulfillment path. Non-consumable ownership (ad-free)
    /// is receipt-backed and cached locally for offline starts.
    /// </summary>
    public interface IIapManager : IGameService
    {
        bool IsInitialized { get; }

        /// <summary>True once any owned product removes forced ads (rewarded ads stay).</summary>
        bool IsAdFree { get; }

        /// <summary>Raised when the store finishes initializing (localized prices are ready).</summary>
        event Action OnInitialized;

        /// <summary>Raised with the product id after a successful, fulfilled purchase.</summary>
        event Action<string> OnPurchased;

        /// <summary>Raised with the product id when a purchase fails or is cancelled.</summary>
        event Action<string> OnPurchaseFailed;

        bool IsOwned(string productId);

        /// <summary>Localized price string for UI, or a placeholder before the store is ready.</summary>
        string GetPrice(string productId);

        void Purchase(string productId);

        /// <summary>Restores non-consumables (required by Apple; automatic on Google).</summary>
        void RestorePurchases();
    }
}
