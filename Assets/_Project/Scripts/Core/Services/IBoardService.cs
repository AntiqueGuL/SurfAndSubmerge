using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Owns which surfboards are unlocked and which is equipped, and persists that state.
    /// The selection UI reads the catalog (BoardDatabase); this service answers unlock and
    /// equip state.
    /// </summary>
    public interface IBoardService : IGameService
    {
        string SelectedId { get; }
        IReadOnlyList<string> UnlockedIds { get; }

        event Action<string> OnSelectionChanged;
        event Action<string> OnUnlocked;

        bool IsUnlocked(string boardId);

        /// <returns>True if the board was newly unlocked.</returns>
        bool Unlock(string boardId);

        /// <returns>True if the equipped board actually changed (must be unlocked).</returns>
        bool Select(string boardId);
    }
}
