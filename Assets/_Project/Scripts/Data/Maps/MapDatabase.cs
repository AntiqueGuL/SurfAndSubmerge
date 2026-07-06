using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Maps
{
    /// <summary>The map catalog — a single data-driven asset the selection UI and run scene read.</summary>
    [CreateAssetMenu(fileName = "MapDatabase", menuName = "Surf & Submerge/Map Database")]
    public sealed class MapDatabase : ScriptableObject
    {
        [SerializeField] private MapDefinition[] _maps;

        public IReadOnlyList<MapDefinition> Maps => _maps;

        public MapDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _maps == null)
                return null;

            for (int i = 0; i < _maps.Length; i++)
                if (_maps[i] != null && _maps[i].Id == id)
                    return _maps[i];

            return null;
        }
    }
}
