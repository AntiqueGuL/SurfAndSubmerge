using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Rewards squeezing past obstacles without hitting them. HUD and score systems read the
    /// count / accumulated bonus and react to each near miss.
    /// </summary>
    public interface INearMiss : IGameService
    {
        int Count { get; }
        int TotalBonus { get; }

        /// <summary>Raised with the bonus points earned from this near miss.</summary>
        event Action<int> OnNearMiss;

        /// <summary>Clears the run's tally (call when a run starts).</summary>
        void ResetRun();
    }
}
