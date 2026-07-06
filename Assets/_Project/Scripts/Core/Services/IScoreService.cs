using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The authoritative run score. Also the registered <see cref="IScoreProvider"/>, so weather
    /// and the tsunami boss are driven by real points. Base points added via
    /// <see cref="AddPoints"/> are scaled by the combo and x2 Score power-up; already-scaled
    /// amounts use <see cref="AddRaw"/>.
    /// </summary>
    public interface IScoreService : IScoreProvider
    {
        int Best { get; }
        event Action<int> OnNewBest;

        /// <summary>Adds points scaled by combo × score multiplier.</summary>
        void AddPoints(int basePoints);

        /// <summary>Adds points as-is (distance ticks, pre-scaled bonuses).</summary>
        void AddRaw(int points);

        /// <summary>Resets the score for a new run.</summary>
        void ResetRun();

        /// <summary>Persists the best score (call at game over).</summary>
        void FinalizeRun();
    }
}
