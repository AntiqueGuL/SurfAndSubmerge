using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// The in-run HUD: live score, session best and coin balance, fed by
    /// <see cref="IScoreService"/> / <see cref="IWallet"/> events — no per-frame polling,
    /// no string churn unless a value actually changed.
    /// </summary>
    public sealed class HudScreen : MonoBehaviour
    {
        [SerializeField] private Text _scoreText;
        [SerializeField] private Text _bestText;
        [SerializeField] private Text _coinsText;

        private IScoreService _score;
        private IWallet _wallet;

        private void Start()
        {
            if (ServiceLocator.TryGet(out _wallet))
            {
                _wallet.OnBalanceChanged += OnBalanceChanged;
                OnBalanceChanged(CurrencyType.Coins, _wallet.Get(CurrencyType.Coins));
            }

            if (!ServiceLocator.TryGet(out _score))
                return;

            _score.OnScoreChanged += OnScoreChanged;
            _score.OnNewBest += OnNewBest;
            OnScoreChanged(_score.Score);
            OnNewBest(_score.Best);
        }

        private void OnDestroy()
        {
            if (_wallet != null)
                _wallet.OnBalanceChanged -= OnBalanceChanged;

            if (_score == null)
                return;

            _score.OnScoreChanged -= OnScoreChanged;
            _score.OnNewBest -= OnNewBest;
        }

        private void OnBalanceChanged(CurrencyType currency, int balance)
        {
            if (currency == CurrencyType.Coins && _coinsText != null)
                _coinsText.text = balance.ToString();
        }

        private void OnScoreChanged(int score)
        {
            if (_scoreText != null)
                _scoreText.text = score.ToString();
        }

        private void OnNewBest(int best)
        {
            if (_bestText != null)
                _bestText.text = $"BEST {best}";
        }
    }
}
