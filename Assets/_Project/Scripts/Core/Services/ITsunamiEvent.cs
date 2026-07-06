using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The score-triggered tsunami escape. The giant-wave visual, HUD countdown, audio and
    /// difficulty systems react to <see cref="IsActive"/> / <see cref="Remaining"/> and the
    /// events, without depending on how the encounter is scheduled.
    /// </summary>
    public interface ITsunamiEvent : IGameService
    {
        bool IsActive { get; }

        /// <summary>Seconds left in the current escape (0 when inactive).</summary>
        float Remaining { get; }

        event Action OnStarted;
        event Action OnEnded;
    }
}
