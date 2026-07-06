using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Collectibles
{
    /// <summary>The collectible catalog — a single data-driven asset drawn from by the spawner.</summary>
    [CreateAssetMenu(fileName = "CollectibleDatabase", menuName = "Surf & Submerge/Collectible Database")]
    public sealed class CollectibleDatabase : ScriptableObject
    {
        [SerializeField] private CollectibleDefinition[] _collectibles;

        public IReadOnlyList<CollectibleDefinition> Collectibles => _collectibles;

        public CollectibleDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _collectibles == null)
                return null;

            for (int i = 0; i < _collectibles.Length; i++)
                if (_collectibles[i] != null && _collectibles[i].Id == id)
                    return _collectibles[i];

            return null;
        }
    }
}
