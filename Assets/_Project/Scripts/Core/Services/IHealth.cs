using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Player survival. One hit costs a life; running out ends the run. HUD reads the lives and
    /// the game-over flow listens for <see cref="OnDied"/>.
    /// </summary>
    public interface IHealth : IGameService
    {
        int Lives { get; }
        int MaxLives { get; }
        bool IsInvulnerable { get; }

        event Action<int> OnDamaged; // remaining lives
        event Action OnDied;

        void Damage(int amount);
    }
}
