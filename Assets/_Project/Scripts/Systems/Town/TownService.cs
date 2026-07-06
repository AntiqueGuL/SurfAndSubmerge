using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Town;

namespace SurfAndSubmerge.Systems.Town
{
    /// <summary>
    /// Owns the beach town: building levels, coin-funded upgrades and persistence. Perk sums
    /// are cached per <see cref="TownPerk"/> so gameplay reads (<see cref="GetBonus"/>) are a
    /// plain array lookup. Registers as <see cref="ITownService"/>.
    /// </summary>
    public sealed class TownService : MonoBehaviour, ITownService
    {
        private const string SaveKey = "town";

        [SerializeField] private TownDatabase _database;

        private readonly Dictionary<string, int> _levels = new();
        private float[] _bonuses;
        private ISaveManager _save;

        public int TownLevel { get; private set; }

        public event Action<string, int> OnBuildingChanged;

        private void Awake()
        {
            _bonuses = new float[Enum.GetValues(typeof(TownPerk)).Length];
            ServiceLocator.Register<ITownService>(this);
        }

        private void OnDestroy() => ServiceLocator.Unregister<ITownService>();

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            var data = _save?.Load<TownSaveData>(SaveKey, null);
            if (data?.buildings != null)
                foreach (var entry in data.buildings)
                    if (!string.IsNullOrEmpty(entry.id) && entry.level > 0)
                        _levels[entry.id] = entry.level;

            Recompute();
        }

        public int GetLevel(string buildingId) =>
            !string.IsNullOrEmpty(buildingId) && _levels.TryGetValue(buildingId, out int level) ? level : 0;

        public bool TryUpgrade(string buildingId)
        {
            var def = _database != null ? _database.GetById(buildingId) : null;
            if (def == null)
                return false;

            int level = GetLevel(buildingId);
            if (level >= def.MaxLevel)
                return false;

            if (!ServiceLocator.TryGet<IWallet>(out var wallet) ||
                !wallet.TrySpend(CurrencyType.Coins, def.NextCost(level)))
                return false;

            _levels[buildingId] = ++level;
            Recompute();
            Persist();
            OnBuildingChanged?.Invoke(buildingId, level);
            return true;
        }

        public float GetBonus(TownPerk perk) => _bonuses[(int)perk];

        private void Recompute()
        {
            Array.Clear(_bonuses, 0, _bonuses.Length);
            TownLevel = 0;

            if (_database == null)
                return;

            foreach (var def in _database.Buildings)
            {
                if (def == null)
                    continue;

                int level = GetLevel(def.Id);
                if (level <= 0)
                    continue;

                TownLevel += level;
                if (def.Perk != TownPerk.None)
                    _bonuses[(int)def.Perk] += def.PerkValueAt(level);
            }
        }

        private void Persist()
        {
            if (_save == null)
                return;

            var data = new TownSaveData { buildings = new List<TownSaveData.Entry>(_levels.Count) };
            foreach (var pair in _levels)
                data.buildings.Add(new TownSaveData.Entry { id = pair.Key, level = pair.Value });

            _save.Save(SaveKey, data);
        }
    }
}
