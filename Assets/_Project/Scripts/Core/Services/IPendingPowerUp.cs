using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Bridges a power-up won in the menu (e.g. from the Daily Spin) into the next gameplay run.
    /// The gameplay scene consumes the pending power-up once, right after it clears run-scoped
    /// state at boot.
    /// </summary>
    public interface IPendingPowerUp : IGameService
    {
        void Queue(PowerUpType type, float duration, float magnitude);

        /// <returns>True if a power-up was pending; it is cleared regardless after this call.</returns>
        bool TryConsume(out PowerUpType type, out float duration, out float magnitude);
    }
}
