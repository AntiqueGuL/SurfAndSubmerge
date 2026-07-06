using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Collectibles
{
    /// <summary>Authoring data for one pickup: its kind, model, reward value, and whether the magnet affects it.</summary>
    [CreateAssetMenu(fileName = "Collectible", menuName = "Surf & Submerge/Collectible")]
    public sealed class CollectibleDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id, e.g. \"pearl\".")]
        public string Id;

        public string DisplayName;
        public CollectibleKind Kind = CollectibleKind.Shell;

        [Tooltip("Prefab with the model, a trigger collider and a Collectible component.")]
        public GameObject Prefab;

        public Sprite Icon;

        [Tooltip("Reward granted on pickup (interpreted by the economy per Kind).")]
        [Min(1)] public int Value = 1;

        [Tooltip("If off, the magnet ignores this pickup (must be collected by running into it).")]
        public bool CanBeMagnetized = true;
    }
}
