using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;

namespace SurfAndSubmerge.Gameplay.Missions
{
    /// <summary>
    /// Bridges collectible pickups to daily-mission progress (Kabuk / İnci topla). Lives beside
    /// the collector; the mission service stays unaware of collectibles.
    /// </summary>
    [RequireComponent(typeof(CollectibleCollector))]
    public sealed class CollectibleMissionReporter : MonoBehaviour
    {
        private CollectibleCollector _collector;
        private IMissionService _missions;

        private void Awake() => _collector = GetComponent<CollectibleCollector>();

        private void Start()
        {
            ServiceLocator.TryGet(out _missions);
            _collector.OnCollected += OnCollected;
        }

        private void OnDestroy()
        {
            if (_collector != null)
                _collector.OnCollected -= OnCollected;
        }

        private void OnCollected(Collectible collectible)
        {
            if (_missions == null)
                return;

            switch (collectible.Kind)
            {
                case CollectibleKind.Shell:
                    _missions.ReportProgress(MissionObjective.CollectShells, 1);
                    break;
                case CollectibleKind.Pearl:
                    _missions.ReportProgress(MissionObjective.CollectPearls, 1);
                    break;
            }
        }
    }
}
