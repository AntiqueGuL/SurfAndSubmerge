using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Collectibles;

namespace SurfAndSubmerge.Gameplay.Collectibles
{
    /// <summary>
    /// Runtime pickup: a thin holder over a <see cref="CollectibleDefinition"/>. Knows its
    /// reward and whether it responds to the magnet; it does not decide when it is collected.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Collectible : MonoBehaviour
    {
        [SerializeField] private CollectibleDefinition _definition;

        public CollectibleKind Kind => _definition != null ? _definition.Kind : CollectibleKind.Shell;
        public int Value => _definition != null ? _definition.Value : 1;
        public bool IsMagnetic => _definition == null || _definition.CanBeMagnetized;

        /// <summary>Lets a spawner reuse a generic prefab by injecting the definition.</summary>
        public void Configure(CollectibleDefinition definition) => _definition = definition;
    }
}
