using System;
using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Collectibles
{
    /// <summary>
    /// Collects pickups the player touches and announces them. Deactivates the pickup
    /// immediately to prevent a double-collect; the (future) collectible spawner listens to
    /// <see cref="OnCollected"/> to release it back to the pool, while the economy/score/audio
    /// systems react to the same event independently.
    /// Requires a (kinematic) Rigidbody on the player so trigger callbacks fire.
    /// </summary>
    public sealed class CollectibleCollector : MonoBehaviour
    {
        /// <summary>Raised when a pickup is collected.</summary>
        public event Action<Collectible> OnCollected;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out Collectible collectible))
                return;

            OnCollected?.Invoke(collectible);
            collectible.gameObject.SetActive(false);
        }
    }
}
