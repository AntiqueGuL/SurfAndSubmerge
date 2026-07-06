using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Data.Iap
{
    /// <summary>
    /// One store product row inside the IapCatalog: the store id, what it grants (any mix of
    /// rewards — pearls, a premium board, a whole cosmetic bundle) and whether it removes ads.
    /// </summary>
    [Serializable]
    public sealed class IapProduct
    {
        [Tooltip("Store product id, e.g. \"com.yourcompany.surf.pearls_small\". Must match the store console.")]
        public string ProductId;

        [Tooltip("Consumable = re-buyable (pearl packs). NonConsumable = owned forever (ad-free, premium boards).")]
        public IapProductType Type = IapProductType.Consumable;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Thumbnail used in the shop UI.")]
        public Sprite Icon;

        [Tooltip("Granted through the reward service on purchase. A bundle simply lists several rewards.")]
        public Reward[] Rewards;

        [Tooltip("Owning this product disables banner and interstitial ads (rewarded ads stay).")]
        public bool RemovesAds;
    }
}
