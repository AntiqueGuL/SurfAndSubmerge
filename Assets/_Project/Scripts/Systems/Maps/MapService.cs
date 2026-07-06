using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Maps;
using SurfAndSubmerge.Systems.Progression;

namespace SurfAndSubmerge.Systems.Maps
{
    /// <summary>
    /// Map unlock/selection service. Shares all logic with
    /// <see cref="UnlockableCollectionService"/>; only supplies the map catalog and
    /// registers itself as <see cref="IMapService"/>.
    /// </summary>
    public sealed class MapService : UnlockableCollectionService, IMapService
    {
        [SerializeField] private MapDatabase _database;

        protected override string SaveKey => "maps";
        protected override IEnumerable<string> StarterIds => GetStarterIds();

        private void Awake() => ServiceLocator.Register<IMapService>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IMapService>();
        private void Start() => LoadState();

        private IEnumerable<string> GetStarterIds()
        {
            if (_database == null)
                yield break;

            foreach (var def in _database.Maps)
                if (def != null && def.IsStarter && !string.IsNullOrEmpty(def.Id))
                    yield return def.Id;
        }
    }
}
