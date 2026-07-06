using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Data.Treasure
{
    /// <summary>
    /// A treasure chest and its weighted loot table. Opening one rolls a single reward from the
    /// table; rarer prizes get smaller weights. The spawn weight plays the same role between
    /// chests: it sets how often this chest is the one that appears on the track.
    /// </summary>
    [CreateAssetMenu(fileName = "TreasureChest", menuName = "Surf & Submerge/Treasure Chest")]
    public sealed class TreasureChestDefinition : ScriptableObject
    {
        [Serializable]
        public struct LootEntry
        {
            public string Label;
            public Reward Reward;
            [Min(0f)] public float Weight;
        }

        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0f)] private float _spawnWeight = 1f;
        [SerializeField] private LootEntry[] _loot;

        public GameObject Prefab => _prefab;

        /// <summary>Relative chance of this chest being the one spawned; richer chests get smaller weights.</summary>
        public float SpawnWeight => _spawnWeight;

        public IReadOnlyList<LootEntry> Loot => _loot;

        public float TotalWeight
        {
            get
            {
                float total = 0f;
                if (_loot != null)
                    foreach (var entry in _loot)
                        total += Mathf.Max(0f, entry.Weight);
                return total;
            }
        }

        /// <summary>Weighted-random one reward from the table.</summary>
        public Reward Roll()
        {
            if (_loot == null || _loot.Length == 0)
                return default;

            float total = TotalWeight;
            if (total <= 0f)
                return _loot[UnityEngine.Random.Range(0, _loot.Length)].Reward;

            float roll = UnityEngine.Random.value * total;
            foreach (var entry in _loot)
            {
                roll -= Mathf.Max(0f, entry.Weight);
                if (roll <= 0f)
                    return entry.Reward;
            }

            return _loot[_loot.Length - 1].Reward;
        }

#if UNITY_EDITOR
        /// <summary>Editor tooling only: fills a fresh asset (used by the bootstrapper).</summary>
        public void EditorConfigure(GameObject prefab, float spawnWeight, LootEntry[] loot)
        {
            _prefab = prefab;
            _spawnWeight = spawnWeight;
            _loot = loot;
        }
#endif
    }
}
