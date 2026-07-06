using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Characters;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>Character roster panel: pick or unlock surfers from the catalog.</summary>
    public sealed class CharacterSelectPanel : UnlockListPanel
    {
        [SerializeField] private CharacterDatabase _database;

        private ICharacterService _characters;

        private void Awake() => ServiceLocator.TryGet(out _characters);

        protected override int EntryCount =>
            _database != null && _database.Characters != null ? _database.Characters.Count : 0;

        protected override (string, string, string, bool, UnlockMethod, int) Entry(int index)
        {
            var def = _database.Characters[index];
            return def == null
                ? (null, null, null, false, UnlockMethod.Coins, 0)
                : (def.Id, def.DisplayName, def.Description, def.IsStarter, def.Method, def.UnlockCost);
        }

        protected override string SelectedId => _characters?.SelectedId;
        protected override bool IsUnlocked(string id) => _characters != null && _characters.IsUnlocked(id);
        protected override bool Select(string id) => _characters != null && _characters.Select(id);
        protected override bool Unlock(string id) => _characters != null && _characters.Unlock(id);
        protected override PieceType PieceKind => PieceType.Character;
    }
}
