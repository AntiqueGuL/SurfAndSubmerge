using System;
using System.Collections.Generic;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Owns today's daily missions and their progress. Gameplay reporters push progress in via
    /// <see cref="ReportProgress"/>; UI reads <see cref="ActiveMissions"/> and the events. The
    /// service knows nothing about how progress is produced.
    /// </summary>
    public interface IMissionService : IGameService
    {
        IReadOnlyList<IMissionState> ActiveMissions { get; }

        event Action<IMissionState> OnProgress;
        event Action<IMissionState> OnCompleted;

        /// <summary>Adds progress to every active, incomplete mission with this objective.</summary>
        void ReportProgress(MissionObjective objective, int amount);

        /// <summary>Claims a completed mission's reward once. Returns false if not claimable.</summary>
        bool TryClaim(string missionId, out int reward);
    }
}
