using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Gameplay.Player;

namespace SurfAndSubmerge.Gameplay.PowerUps
{
    /// <summary>
    /// A collectible power-up. On contact with the player it activates its effect through
    /// <see cref="IPowerUpController"/> and deactivates itself (the spawner returns it to the
    /// pool). Self-contained: no player-side sensor needed.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PowerUpPickup : MonoBehaviour
    {
        [SerializeField] private PowerUpDefinition _definition;

        /// <summary>Lets a spawner reuse a generic prefab by injecting the definition.</summary>
        public void Configure(PowerUpDefinition definition) => _definition = definition;

        private void OnTriggerEnter(Collider other)
        {
            if (_definition == null || other.GetComponentInParent<RunnerPlayerController>() == null)
                return;

            if (ServiceLocator.TryGet<IPowerUpController>(out var powerUps))
                powerUps.Activate(_definition.Type, _definition.Duration, _definition.Magnitude);

            gameObject.SetActive(false);
        }
    }
}
