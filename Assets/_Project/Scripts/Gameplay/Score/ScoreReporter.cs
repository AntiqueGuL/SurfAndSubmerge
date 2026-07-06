using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;

namespace SurfAndSubmerge.Gameplay.Score
{
    /// <summary>
    /// Feeds run events into the score: collectibles award multiplied points (combo × x2), while
    /// near-miss bonuses (already combo-scaled) are added raw. Keeps the score service unaware of
    /// collectibles and near misses.
    /// </summary>
    [RequireComponent(typeof(CollectibleCollector))]
    public sealed class ScoreReporter : MonoBehaviour
    {
        private CollectibleCollector _collector;
        private IScoreService _score;
        private INearMiss _nearMiss;

        private void Awake() => _collector = GetComponent<CollectibleCollector>();

        private void Start()
        {
            ServiceLocator.TryGet(out _score);
            _collector.OnCollected += OnCollected;

            if (ServiceLocator.TryGet(out _nearMiss))
                _nearMiss.OnNearMiss += OnNearMiss;
        }

        private void OnDestroy()
        {
            if (_collector != null)
                _collector.OnCollected -= OnCollected;
            if (_nearMiss != null)
                _nearMiss.OnNearMiss -= OnNearMiss;
        }

        private void OnCollected(Collectible collectible) => _score?.AddPoints(collectible.Value);
        private void OnNearMiss(int bonus) => _score?.AddRaw(bonus);
    }
}
