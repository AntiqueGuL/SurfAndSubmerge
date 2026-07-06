using UnityEngine;
using SurfAndSubmerge.Data.Ambient;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.Obstacles;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Treasure;

namespace SurfAndSubmerge.Gameplay
{
    /// <summary>
    /// A parking spot the project bootstrapper fills: holds the run-rig catalogs (obstacles,
    /// collectibles, power-ups, chests, creatures) so they are one drag away when the actual
    /// TrackSpawner / AmbientLifeSpawner scene objects get assembled. Carries no behavior —
    /// delete it once the run rig is wired.
    /// </summary>
    public sealed class BootstrapNote : MonoBehaviour
    {
        [Tooltip("Assign to TrackSpawner.")]
        [SerializeField] private ObstacleDatabase _obstacles;
        [SerializeField] private CollectibleDatabase _collectibles;
        [SerializeField] private PowerUpDatabase _powerUps;
        [SerializeField] private TreasureChestDatabase _chests;

        [Tooltip("Assign to AmbientLifeSpawner.")]
        [SerializeField] private AmbientCreatureDatabase _creatures;

        public ObstacleDatabase Obstacles => _obstacles;
        public CollectibleDatabase Collectibles => _collectibles;
        public PowerUpDatabase PowerUps => _powerUps;
        public TreasureChestDatabase Chests => _chests;
        public AmbientCreatureDatabase Creatures => _creatures;
    }
}
