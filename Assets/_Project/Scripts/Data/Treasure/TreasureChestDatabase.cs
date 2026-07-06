using System.Collections.Generic;
using UnityEngine;

namespace SurfAndSubmerge.Data.Treasure
{
    /// <summary>
    /// The treasure chest catalog — a single data-driven asset drawn from by the spawner.
    /// <see cref="GetRandom"/> is weighted by each chest's spawn weight, so richer chests
    /// can be made rarer without code changes.
    /// </summary>
    [CreateAssetMenu(fileName = "TreasureChestDatabase", menuName = "Surf & Submerge/Treasure Chest Database")]
    public sealed class TreasureChestDatabase : ScriptableObject
    {
        [SerializeField] private TreasureChestDefinition[] _chests;

        public IReadOnlyList<TreasureChestDefinition> Chests => _chests;

        /// <summary>Spawn-weight-random chest from the catalog, or null when it is empty.</summary>
        public TreasureChestDefinition GetRandom()
        {
            if (_chests == null || _chests.Length == 0)
                return null;

            float total = 0f;
            foreach (var chest in _chests)
                if (chest != null)
                    total += Mathf.Max(0f, chest.SpawnWeight);

            if (total <= 0f)
                return _chests[Random.Range(0, _chests.Length)];

            float roll = Random.value * total;
            foreach (var chest in _chests)
            {
                if (chest == null)
                    continue;

                roll -= Mathf.Max(0f, chest.SpawnWeight);
                if (roll <= 0f)
                    return chest;
            }

            return _chests[_chests.Length - 1];
        }
    }
}
