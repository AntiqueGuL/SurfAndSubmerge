using System;
using System.Collections.Generic;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Owns which maps are unlocked and which one the next run takes place on, and persists
    /// that state. The selection UI reads the catalog (MapDatabase); this service answers
    /// unlock and selection state.
    /// </summary>
    public interface IMapService : IGameService
    {
        string SelectedId { get; }
        IReadOnlyList<string> UnlockedIds { get; }

        event Action<string> OnSelectionChanged;
        event Action<string> OnUnlocked;

        bool IsUnlocked(string mapId);

        /// <returns>True if the map was newly unlocked.</returns>
        bool Unlock(string mapId);

        /// <returns>True if the selected map actually changed (must be unlocked).</returns>
        bool Select(string mapId);
    }
}
