using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Iap
{
    /// <summary>The store catalog — a single data-driven asset the IAP manager and shop UI read.</summary>
    [CreateAssetMenu(fileName = "IapCatalog", menuName = "Surf & Submerge/IAP Catalog")]
    public sealed class IapCatalog : ScriptableObject
    {
        [SerializeField] private IapProduct[] _products;

        public IReadOnlyList<IapProduct> Products => _products;

        public IapProduct GetById(string productId)
        {
            if (string.IsNullOrEmpty(productId) || _products == null)
                return null;

            for (int i = 0; i < _products.Length; i++)
                if (_products[i] != null && _products[i].ProductId == productId)
                    return _products[i];

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Editor tooling only: replaces the whole catalog (used by the bootstrapper).</summary>
        public void EditorSetProducts(IapProduct[] products) => _products = products;
#endif
    }
}
