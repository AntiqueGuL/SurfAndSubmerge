using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Flags "perfect" play — a sustained flawless, max-combo run. The animation binder swaps
    /// to the special surf pose while active; VFX, camera and audio react to the events.
    /// </summary>
    public interface IPerfectSurf : IGameService
    {
        bool IsPerfect { get; }

        event Action OnPerfectStarted;
        event Action OnPerfectEnded;
    }
}
