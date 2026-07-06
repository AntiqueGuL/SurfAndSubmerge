using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Flow
{
    /// <summary>
    /// Ends the run when the player dies: persists the best score, moves the game into the
    /// GameOver state and freezes time. The game-over UI reads the score/best and the game state;
    /// restarting reloads the scene and restores <c>Time.timeScale</c>.
    /// </summary>
    public sealed class GameOverController : MonoBehaviour
    {
        private IHealth _health;
        private IGameManager _game;
        private IScoreService _score;
        private bool _over;

        private void Start()
        {
            if (ServiceLocator.TryGet(out _health))
                _health.OnDied += OnDied;
            ServiceLocator.TryGet(out _game);
            ServiceLocator.TryGet(out _score);
        }

        private void OnDestroy()
        {
            if (_health != null)
                _health.OnDied -= OnDied;
        }

        private void OnDied()
        {
            if (_over)
                return;
            _over = true;

            _score?.FinalizeRun();
            _game?.ChangeState(GameState.GameOver);
            Time.timeScale = 0f;
        }
    }
}
