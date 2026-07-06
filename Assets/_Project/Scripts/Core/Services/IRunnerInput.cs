using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Semantic runner input. Abstracts away the device (touch swipe, keyboard, or
    /// on-screen buttons) so gameplay reacts to intent, not to how it was produced.
    /// </summary>
    public interface IRunnerInput : IGameService
    {
        event Action OnMoveLeft;
        event Action OnMoveRight;
        event Action OnJump;
        event Action OnSlide;
    }
}
