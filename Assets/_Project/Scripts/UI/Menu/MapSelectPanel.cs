using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Maps;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Map/theme selection panel: pick or unlock run destinations from the catalog.</summary>
    public sealed class MapSelectPanel : UnlockListPanel
    {
        [SerializeField] private MapDatabase _database;

        private IMapService _maps;

        private void Awake() => ServiceLocator.TryGet(out _maps);

        protected override int EntryCount =>
            _database != null && _database.Maps != null ? _database.Maps.Count : 0;

        protected override (string, string, string, bool, UnlockMethod, int) Entry(int index)
        {
            var def = _database.Maps[index];
            return def == null
                ? (null, null, null, false, UnlockMethod.Coins, 0)
                : (def.Id, def.DisplayName, def.Description, def.IsStarter, UnlockMethod.Coins, def.UnlockCost);
        }

        protected override string SelectedId => _maps?.SelectedId;
        protected override bool IsUnlocked(string id) => _maps != null && _maps.IsUnlocked(id);
        protected override bool Select(string id) => _maps != null && _maps.Select(id);
        protected override bool Unlock(string id) => _maps != null && _maps.Unlock(id);

        // Maps have no piece-tier entries yet — this is never exercised, just satisfying the
        // shared base class's contract.
        protected override PieceType PieceKind => PieceType.Character;
    }
}
