using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Collectibles;

namespace SurfAndSubmerge.Gameplay.Combo
{
    /// <summary>
    /// A full-width trigger sitting just behind the player. Any collectible that reaches it is
    /// one the player didn't grab — so it breaks the combo ("hiç para kaçırmadan"). Collected
    /// pickups are deactivated at the player, so they never arrive here.
    /// Place it as a child of the player, offset behind, spanning all lanes.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ComboMissZone : MonoBehaviour
    {
        private IComboSystem _combo;

        private void Start() => ServiceLocator.TryGet(out _combo);

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out Collectible _))
                _combo?.Break();
        }
    }
}
