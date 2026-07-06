using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Ads
{
    /// <summary>
    /// Binds ads to the game flow: the banner shows in the menu and on the game-over screen
    /// but never during play, and each finished run offers the ads manager a frequency-capped
    /// interstitial. Rewarded placements (revive, double coins) stay with their own buttons —
    /// this component only handles the ambient flow.
    /// </summary>
    public sealed class RunAdGate : MonoBehaviour
    {
        private IGameManager _game;
        private IAdsManager _ads;

        private void Start()
        {
            if (!ServiceLocator.TryGet(out _ads))
                return;

            if (ServiceLocator.TryGet(out _game))
            {
                _game.OnStateChanged += OnStateChanged;
                ApplyBanner(_game.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            ApplyBanner(to);

            if (from == GameState.Playing && to == GameState.GameOver)
                _ads.TryShowInterstitialAfterRun();
        }

        private void ApplyBanner(GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                case GameState.GameOver:
                    _ads.ShowBanner();
                    break;

                case GameState.Playing:
                    _ads.HideBanner();
                    break;
            }
        }
    }
}
