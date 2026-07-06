using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Boards;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Surfboard rack panel: equip or unlock boards from the catalog.</summary>
    public sealed class BoardSelectPanel : UnlockListPanel
    {
        [SerializeField] private BoardDatabase _database;

        private IBoardService _boards;

        private void Awake() => ServiceLocator.TryGet(out _boards);

        protected override int EntryCount =>
            _database != null && _database.Boards != null ? _database.Boards.Count : 0;

        protected override (string, string, string, bool, UnlockMethod, int) Entry(int index)
        {
            var def = _database.Boards[index];
            return def == null
                ? (null, null, null, false, UnlockMethod.Coins, 0)
                : (def.Id, def.DisplayName, def.Description, def.IsStarter, def.Method, def.UnlockCost);
        }

        protected override string SelectedId => _boards?.SelectedId;
        protected override bool IsUnlocked(string id) => _boards != null && _boards.IsUnlocked(id);
        protected override bool Select(string id) => _boards != null && _boards.Select(id);
        protected override bool Unlock(string id) => _boards != null && _boards.Unlock(id);
        protected override PieceType PieceKind => PieceType.Board;
    }
}
