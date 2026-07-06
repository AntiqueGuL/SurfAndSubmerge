using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Treasure;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.Treasure
{
    /// <summary>
    /// A track treasure chest. On contact with the player it rolls its loot table and grants the
    /// prize through <see cref="IRewardService"/> (so the reward popup, wallet and unlocks all
    /// react the same way), then deactivates for the pool to reclaim.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TreasureChest : MonoBehaviour
    {
        [SerializeField] private TreasureChestDefinition _definition;

        private bool _opened;

        /// <summary>Lets a spawner reuse a generic prefab by injecting the definition.</summary>
        public void Configure(TreasureChestDefinition definition) => _definition = definition;

        private void OnEnable() => _opened = false; // reset when pulled from the pool

        private void OnTriggerEnter(Collider other)
        {
            if (_opened || _definition == null || other.GetComponentInParent<RunnerPlayerController>() == null)
                return;

            _opened = true;

            if (ServiceLocator.TryGet<IRewardService>(out var rewards))
                rewards.Grant(_definition.Roll());

            gameObject.SetActive(false);
        }
    }
}
