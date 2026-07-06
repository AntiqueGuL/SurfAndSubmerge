using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The beach town meta-progression: buildings are built and upgraded with coins, persist
    /// forever and each grants a permanent <see cref="TownPerk"/> bonus. Gameplay systems only
    /// ask <see cref="GetBonus"/>; the UI drives <see cref="TryUpgrade"/>.
    /// </summary>
    public interface ITownService : IGameService
    {
        /// <summary>Sum of all building levels — the town's overall growth.</summary>
        int TownLevel { get; }

        /// <summary>Raised with (buildingId, newLevel) after a successful build/upgrade.</summary>
        event Action<string, int> OnBuildingChanged;

        /// <summary>Current level of a building; 0 = not built yet.</summary>
        int GetLevel(string buildingId);

        /// <summary>
        /// Builds (0→1) or upgrades the building, spending coins. False when the building is
        /// unknown, already at max level or the balance is insufficient.
        /// </summary>
        bool TryUpgrade(string buildingId);

        /// <summary>Total additive bonus for a perk across the whole town (0.15 = +15%).</summary>
        float GetBonus(TownPerk perk);
    }
}
