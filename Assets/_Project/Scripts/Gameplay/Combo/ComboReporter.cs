using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Obstacles;

namespace SurfAndSubmerge.Gameplay.Combo
{
    /// <summary>
    /// Feeds the combo from the player's run: each pickup advances it, and crashing into an
    /// obstacle breaks it. Missed coins are handled separately by <see cref="ComboMissZone"/>.
    /// </summary>
    [RequireComponent(typeof(CollectibleCollector))]
    public sealed class ComboReporter : MonoBehaviour
    {
        private CollectibleCollector _collector;
        private PlayerObstacleSensor _sensor;
        private IComboSystem _combo;

        private void Awake()
        {
            _collector = GetComponent<CollectibleCollector>();
            _sensor = GetComponent<PlayerObstacleSensor>(); // optional
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _combo);
            _collector.OnCollected += OnCollected;
            if (_sensor != null)
                _sensor.OnObstacleHit += OnObstacleHit;
        }

        private void OnDestroy()
        {
            if (_collector != null)
                _collector.OnCollected -= OnCollected;
            if (_sensor != null)
                _sensor.OnObstacleHit -= OnObstacleHit;
        }

        private void OnCollected(Collectible collectible) => _combo?.Register();
        private void OnObstacleHit(Obstacle obstacle) => _combo?.Break();
    }
}
