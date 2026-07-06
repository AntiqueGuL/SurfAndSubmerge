using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Town;

namespace SurfAndSubmerge.Gameplay.Town
{
    /// <summary>
    /// The visible beach town: each built building's prefab appears at its authored anchor,
    /// so the town literally grows as the player invests. Reacts live to build/upgrade events;
    /// per-level looks can be layered on later by listening to the same event.
    /// </summary>
    public sealed class TownView : MonoBehaviour
    {
        [Serializable]
        private struct Slot
        {
            [Tooltip("Building id from the catalog, e.g. \"lighthouse\".")]
            public string BuildingId;

            [Tooltip("Where its prefab stands in the town scene.")]
            public Transform Anchor;
        }

        [SerializeField] private TownDatabase _database;
        [SerializeField] private Slot[] _slots;

        private ITownService _town;
        private readonly Dictionary<string, GameObject> _spawned = new();

        private void Start()
        {
            if (ServiceLocator.TryGet(out _town))
                _town.OnBuildingChanged += OnBuildingChanged;

            RefreshAll();
        }

        private void OnDestroy()
        {
            if (_town != null)
                _town.OnBuildingChanged -= OnBuildingChanged;
        }

        private void OnBuildingChanged(string buildingId, int level) => RefreshAll();

        private void RefreshAll()
        {
            if (_database == null || _slots == null || _town == null)
                return;

            foreach (var slot in _slots)
            {
                if (string.IsNullOrEmpty(slot.BuildingId) || slot.Anchor == null)
                    continue;
                if (_town.GetLevel(slot.BuildingId) <= 0 || _spawned.ContainsKey(slot.BuildingId))
                    continue;

                var def = _database.GetById(slot.BuildingId);
                if (def == null || def.Prefab == null)
                    continue;

                var instance = Instantiate(def.Prefab, slot.Anchor);
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                _spawned[slot.BuildingId] = instance;
            }
        }
    }
}
