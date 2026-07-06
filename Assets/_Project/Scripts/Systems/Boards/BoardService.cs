using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Boards;
using SurfAndSubmerge.Systems.Progression;

namespace SurfAndSubmerge.Systems.Boards
{
    /// <summary>
    /// Board unlock/selection service. Shares all logic with
    /// <see cref="UnlockableCollectionService"/>; only supplies the board catalog and
    /// registers itself as <see cref="IBoardService"/>.
    /// </summary>
    public sealed class BoardService : UnlockableCollectionService, IBoardService
    {
        [SerializeField] private BoardDatabase _database;

        protected override string SaveKey => "boards";
        protected override IEnumerable<string> StarterIds => GetStarterIds();

        private void Awake() => ServiceLocator.Register<IBoardService>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IBoardService>();
        private void Start() => LoadState();

        private IEnumerable<string> GetStarterIds()
        {
            if (_database == null)
                yield break;

            foreach (var def in _database.Boards)
                if (def != null && def.IsStarter && !string.IsNullOrEmpty(def.Id))
                    yield return def.Id;
        }
    }
}
