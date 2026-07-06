using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;

namespace SurfAndSubmerge.Gameplay.Achievements
{
    /// <summary>
    /// Bridges run events to lifetime achievement stats: finished runs, best score, pickups,
    /// power-ups, bonus dives and survived tsunamis. Place it in the gameplay scene; the meta
    /// stats (coins, missions, town, league) are observed by the achievement service itself.
    /// </summary>
    public sealed class AchievementReporter : MonoBehaviour
    {
        [Tooltip("Player's collector, for pickup counting. Optional.")]
        [SerializeField] private CollectibleCollector _collector;

        private IAchievementService _achievements;
        private IGameManager _game;
        private IScoreService _score;
        private IBonusMode _bonus;
        private ITsunamiEvent _tsunami;
        private IPowerUpController _power;

        private void Start()
        {
            if (!ServiceLocator.TryGet(out _achievements))
                return;

            if (ServiceLocator.TryGet(out _game))
                _game.OnStateChanged += OnStateChanged;

            if (ServiceLocator.TryGet(out _score))
            {
                _score.OnNewBest += OnNewBest;
                _achievements.ReportMax(AchievementStat.BestScore, _score.Best); // saved best from past sessions
            }

            if (ServiceLocator.TryGet(out _bonus))
                _bonus.OnStarted += OnBonusStarted;

            if (ServiceLocator.TryGet(out _tsunami))
                _tsunami.OnEnded += OnTsunamiSurvived;

            if (ServiceLocator.TryGet(out _power))
                _power.OnActivated += OnPowerUpActivated;

            if (_collector != null)
                _collector.OnCollected += OnCollected;
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;
            if (_score != null)
                _score.OnNewBest -= OnNewBest;
            if (_bonus != null)
                _bonus.OnStarted -= OnBonusStarted;
            if (_tsunami != null)
                _tsunami.OnEnded -= OnTsunamiSurvived;
            if (_power != null)
                _power.OnActivated -= OnPowerUpActivated;
            if (_collector != null)
                _collector.OnCollected -= OnCollected;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (from == GameState.Playing && to == GameState.GameOver)
                _achievements.Report(AchievementStat.RunsFinished, 1);
        }

        private void OnNewBest(int best) => _achievements.ReportMax(AchievementStat.BestScore, best);
        private void OnBonusStarted() => _achievements.Report(AchievementStat.BonusDives, 1);
        private void OnTsunamiSurvived() => _achievements.Report(AchievementStat.TsunamisSurvived, 1);
        private void OnPowerUpActivated(PowerUpType _) => _achievements.Report(AchievementStat.PowerUpsActivated, 1);
        private void OnCollected(Collectible _) => _achievements.Report(AchievementStat.CollectiblesCollected, 1);
    }
}
