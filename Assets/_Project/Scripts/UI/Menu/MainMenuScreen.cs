using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// The main menu hub: Play loads the gameplay scene, every other button opens its overlay
    /// panel (one at a time). Pure navigation — feature logic lives in the panels themselves.
    /// </summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [Serializable]
        public struct PanelEntry
        {
            public Button Button;
            public MenuPanel Panel;
        }

        [SerializeField] private string _gameSceneName = "Game";
        [SerializeField] private Button _playButton;
        [SerializeField] private PanelEntry[] _panels;

        private MenuPanel _open;

        private void Awake()
        {
            Time.timeScale = 1f; // returning from a paused/game-over run must not freeze the menu

            if (_playButton != null)
                _playButton.onClick.AddListener(Play);

            if (_panels == null)
                return;

            foreach (var entry in _panels)
            {
                if (entry.Button == null || entry.Panel == null)
                    continue;

                var panel = entry.Panel;
                entry.Button.onClick.AddListener(() => OpenPanel(panel));
                panel.gameObject.SetActive(false);
            }
        }

        private void OpenPanel(MenuPanel panel)
        {
            if (_open != null && _open != panel)
                _open.Close();

            _open = panel;
            panel.Open();
        }

        private void Play() => SceneManager.LoadScene(_gameSceneName);
    }
}
