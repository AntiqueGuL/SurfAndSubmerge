using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The end-of-run panel: appears when the game enters <see cref="GameState.GameOver"/>,
    /// shows the final and best score, and restarts the run by reloading the scene (restoring
    /// the time scale the game-over freeze zeroed).
    /// </summary>
    public sealed class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _finalScoreText;
        [SerializeField] private Text _bestScoreText;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private string _menuSceneName = "Menu";

        private IGameManager _game;

        private void Start()
        {
            if (_panel != null)
                _panel.SetActive(false);

            if (ServiceLocator.TryGet(out _game))
                _game.OnStateChanged += OnStateChanged;

            if (_restartButton != null)
                _restartButton.onClick.AddListener(Restart);
            if (_menuButton != null)
                _menuButton.onClick.AddListener(GoToMenu);
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;

            if (_restartButton != null)
                _restartButton.onClick.RemoveListener(Restart);
            if (_menuButton != null)
                _menuButton.onClick.RemoveListener(GoToMenu);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to != GameState.GameOver)
                return;

            if (ServiceLocator.TryGet<IScoreService>(out var score))
            {
                if (_finalScoreText != null)
                    _finalScoreText.text = score.Score.ToString();
                if (_bestScoreText != null)
                    _bestScoreText.text = $"BEST {score.Best}";
            }

            if (_panel != null)
                _panel.SetActive(true);
        }

        private void Restart()
        {
            Time.timeScale = 1f; // undo the game-over freeze before the new run boots
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void GoToMenu()
        {
            Time.timeScale = 1f; // undo the game-over freeze before the menu takes over
            SceneManager.LoadScene(_menuSceneName);
        }
    }
}
