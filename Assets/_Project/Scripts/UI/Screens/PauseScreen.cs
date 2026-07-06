using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The pause flow: a HUD button freezes the run through <see cref="IGameManager.Pause"/>
    /// (which zeroes the time scale), a dark panel offers resume or restart. The pause button
    /// only shows while a run is actually pausable, so it never overlaps the game-over panel.
    /// </summary>
    public sealed class PauseScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;

        private IGameManager _game;

        private void Start()
        {
            if (_panel != null)
                _panel.SetActive(false);

            if (ServiceLocator.TryGet(out _game))
            {
                _game.OnStateChanged += OnStateChanged;
                RefreshButton(_game.CurrentState);
            }

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(Pause);
            if (_resumeButton != null)
                _resumeButton.onClick.AddListener(Resume);
            if (_restartButton != null)
                _restartButton.onClick.AddListener(Restart);
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;

            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(Pause);
            if (_resumeButton != null)
                _resumeButton.onClick.RemoveListener(Resume);
            if (_restartButton != null)
                _restartButton.onClick.RemoveListener(Restart);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            RefreshButton(to);

            // Whatever un-paused us (resume, game over) also closes the panel.
            if (to != GameState.Paused && _panel != null)
                _panel.SetActive(false);
        }

        private void RefreshButton(GameState state)
        {
            if (_pauseButton != null)
                _pauseButton.gameObject.SetActive(state == GameState.Playing || state == GameState.Paused);
        }

        private void Pause()
        {
            _game?.Pause();
            if (_panel != null)
                _panel.SetActive(true);
        }

        private void Resume()
        {
            _game?.Resume();
            if (_panel != null)
                _panel.SetActive(false);
        }

        private void Restart()
        {
            Time.timeScale = 1f; // undo the pause freeze before the new run boots
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
