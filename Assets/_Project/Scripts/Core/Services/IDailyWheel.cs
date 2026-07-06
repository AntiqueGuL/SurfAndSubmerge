using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The once-per-day reward wheel. The UI spins to the returned segment index and reveals
    /// the reward; granting happens the moment the spin is taken.
    /// </summary>
    public interface IDailyWheel : IGameService
    {
        bool CanSpin { get; }
        int Streak { get; }

        /// <summary>Seconds until the next free spin unlocks (24h after the last spin).</summary>
        double SecondsUntilNextSpin { get; }

        /// <summary>Raised with (segment index, reward) after a successful spin.</summary>
        event Action<int, Reward> OnSpun;

        /// <summary>Takes today's spin. Returns false (with index -1) if already spun today.</summary>
        bool TrySpin(out int segmentIndex, out Reward reward);
    }
}
