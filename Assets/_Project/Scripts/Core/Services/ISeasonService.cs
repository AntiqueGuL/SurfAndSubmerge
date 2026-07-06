using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The 30-day season: a rolling calendar window that swaps in a themed reward track,
    /// mission pool and timed events. Season points come from runs and completed missions;
    /// milestone rewards (including the season character/board) are claimed against them.
    /// Points and claims reset when the season rolls over.
    /// </summary>
    public interface ISeasonService : IGameService
    {
        /// <summary>Absolute season number since the schedule epoch.</summary>
        int SeasonIndex { get; }

        /// <summary>Id of the current season definition, for UI/debugging.</summary>
        string SeasonId { get; }

        /// <summary>0-based day within the season.</summary>
        int DayOfSeason { get; }

        int DaysRemaining { get; }

        /// <summary>Season points earned this season.</summary>
        int Points { get; }

        /// <summary>Label of a currently running season event, or null when none is active.</summary>
        string ActiveEventLabel { get; }

        event Action OnSeasonChanged;
        event Action<int> OnPointsChanged;
        event Action<int> OnMilestoneClaimed;

        /// <summary>Adds season points earned from runs or missions.</summary>
        void AddPoints(int points);

        bool IsMilestoneClaimed(int milestoneIndex);

        /// <summary>Claims a reached, unclaimed milestone's reward once.</summary>
        bool TryClaimMilestone(int milestoneIndex);

        /// <summary>Combined multiplier from events of this kind active today; 1 when none.</summary>
        float GetEventMultiplier(SeasonEventKind kind);
    }
}
