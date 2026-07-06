using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Track
{
    /// <summary>
    /// Kicks off a run: clears run-scoped state (active power-ups, near-miss tally) and moves
    /// the game into the Playing state. Lives in the gameplay scene; the long-lived services it
    /// talks to are resolved from the <see cref="ServiceLocator"/>.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private bool _startPlaying = true;

        private void Start()
        {
            Time.timeScale = 1f; // clear any freeze left by a previous game over

            if (ServiceLocator.TryGet<IPowerUpController>(out var powerUps))
            {
                powerUps.ClearAll();

                // A power-up won from the Daily Spin (or another menu source) carries into the
                // very next run, applied fresh right after the clear above.
                if (ServiceLocator.TryGet<IPendingPowerUp>(out var pending) &&
                    pending.TryConsume(out var type, out var duration, out var magnitude))
                    powerUps.Activate(type, duration, magnitude);
            }

            if (ServiceLocator.TryGet<INearMiss>(out var nearMiss))
                nearMiss.ResetRun();

            if (ServiceLocator.TryGet<IScoreService>(out var score))
                score.ResetRun();

            if (_startPlaying && ServiceLocator.TryGet<IGameManager>(out var game))
                game.ChangeState(GameState.Playing);
        }
    }
}
