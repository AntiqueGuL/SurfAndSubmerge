using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.League
{
    /// <summary>
    /// Converts each finished run into league points: on the Playing → GameOver transition it
    /// hands the final score to <see cref="ILeagueService"/>. Runs abandoned to the menu award
    /// nothing. Place it in the gameplay scene next to the score service.
    /// </summary>
    public sealed class LeagueRunReporter : MonoBehaviour
    {
        [Tooltip("Run score needed per 1 league point.")]
        [SerializeField, Min(1f)] private float _scorePerPoint = 100f;

        private IGameManager _game;
        private IScoreProvider _score;

        private void Start()
        {
            ServiceLocator.TryGet(out _score);

            if (ServiceLocator.TryGet(out _game))
                _game.OnStateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (from != GameState.Playing || to != GameState.GameOver || _score == null)
                return;

            int points = Mathf.FloorToInt(_score.Score / _scorePerPoint);
            if (points > 0 && ServiceLocator.TryGet<ILeagueService>(out var league))
                league.AddPoints(points);
        }
    }
}
