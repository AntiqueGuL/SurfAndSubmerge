using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Single authority on active timed power-ups. Systems that care about an effect
    /// (movement, magnet, obstacles, score, coins) query this instead of being pushed to —
    /// keeping each system independent and letting effects compose cleanly.
    /// </summary>
    public interface IPowerUpController : IGameService
    {
        event Action<PowerUpType> OnActivated;
        event Action<PowerUpType> OnExpired;

        /// <summary>Activates (or extends) a power-up. Magnitude meaning depends on the type.</summary>
        void Activate(PowerUpType type, float duration, float magnitude);

        bool IsActive(PowerUpType type);

        /// <summary>The active magnitude, or 0 when inactive.</summary>
        float GetMagnitude(PowerUpType type);

        /// <summary>Seconds remaining (for UI timers), or 0.</summary>
        float Remaining(PowerUpType type);

        /// <summary>Convenience: 2 while x2 Score is active, else 1.</summary>
        float ScoreMultiplier { get; }

        /// <summary>Convenience: 2 while x2 Coins is active, else 1.</summary>
        float CoinMultiplier { get; }

        /// <summary>Clears everything (e.g. at the start/end of a run).</summary>
        void ClearAll();
    }
}
