using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Owns which characters are unlocked and which is selected, and persists that state.
    /// UI reads the catalog (CharacterDatabase) for display and asks this service for
    /// unlock/selection state — the two concerns stay separate.
    /// </summary>
    public interface ICharacterService : IGameService
    {
        string SelectedId { get; }
        IReadOnlyList<string> UnlockedIds { get; }

        event Action<string> OnSelectionChanged;
        event Action<string> OnUnlocked;

        bool IsUnlocked(string characterId);

        /// <returns>True if the character was newly unlocked.</returns>
        bool Unlock(string characterId);

        /// <returns>True if the selection actually changed (must be unlocked).</returns>
        bool Select(string characterId);
    }
}
