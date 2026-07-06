using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The league climb: finished runs feed points in, lifetime points decide the tier
    /// (Bronze → Legend), and each newly reached tier grants its promotion reward once.
    /// Thresholds and rewards live in the LeagueDatabase catalog.
    /// </summary>
    public interface ILeagueService : IGameService
    {
        LeagueTier Tier { get; }

        /// <summary>Lifetime league points.</summary>
        int Points { get; }

        event Action<int> OnPointsChanged;
        event Action<LeagueTier> OnPromoted;

        /// <summary>Adds run-earned points and resolves any promotions they cause.</summary>
        void AddPoints(int points);
    }
}
