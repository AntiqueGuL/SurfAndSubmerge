using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Gameplay.Season
{
    /// <summary>
    /// Converts each finished run into season points: on the Playing → GameOver transition it
    /// hands the final score to <see cref="ISeasonService"/>. Completed missions add their own
    /// points through the season service directly; this reporter only covers raw runs.
    /// </summary>
    public sealed class SeasonRunReporter : MonoBehaviour
    {
        [Tooltip("Run score needed per 1 season point.")]
        [SerializeField, Min(1f)] private float _scorePerPoint = 200f;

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
            if (points > 0 && ServiceLocator.TryGet<ISeasonService>(out var season))
                season.AddPoints(points);
        }
    }
}
