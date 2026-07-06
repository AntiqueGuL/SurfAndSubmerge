using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// The underwater bonus round. Other systems query <see cref="IsActive"/> (e.g. the
    /// obstacle spawner pauses while it's true) and react to the start/end events, without
    /// depending on the bonus implementation.
    /// </summary>
    public interface IBonusMode : IGameService
    {
        bool IsActive { get; }

        event Action OnStarted;
        event Action OnEnded;

        /// <summary>Attempts to start the bonus. Returns false if one is already running.</summary>
        bool TryBegin();

        /// <summary>Asks the running bonus to surface now (e.g. the player reached the exit girdap).</summary>
        void RequestExit();
    }
}
