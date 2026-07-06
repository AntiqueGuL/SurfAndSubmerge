using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Town
{
    /// <summary>The town building catalog — a single data-driven asset the service, view and UI read.</summary>
    [CreateAssetMenu(fileName = "TownDatabase", menuName = "Surf & Submerge/Town Database")]
    public sealed class TownDatabase : ScriptableObject
    {
        [SerializeField] private TownBuildingDefinition[] _buildings;

        public IReadOnlyList<TownBuildingDefinition> Buildings => _buildings;

        public TownBuildingDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id) || _buildings == null)
                return null;

            for (int i = 0; i < _buildings.Length; i++)
                if (_buildings[i] != null && _buildings[i].Id == id)
                    return _buildings[i];

            return null;
        }
    }
}
