using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Owns the high-level game state machine and pause flow.</summary>
    public interface IGameManager : IGameService
    {
        GameState CurrentState { get; }

        /// <summary>Raised after a state transition as (previous, current).</summary>
        event Action<GameState, GameState> OnStateChanged;

        void ChangeState(GameState newState);
        void Pause();
        void Resume();
    }
}
