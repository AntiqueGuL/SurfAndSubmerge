using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.PowerUps
{
    /// <summary>Authoring data for one power-up: its effect type, how long it lasts, and its strength.</summary>
    [CreateAssetMenu(fileName = "PowerUp", menuName = "Surf & Submerge/Power-Up")]
    public sealed class PowerUpDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id, e.g. \"dolphin_speed\".")]
        public string Id;

        public string DisplayName;
        public PowerUpType Type;

        [Tooltip("Prefab with the model, a trigger collider and a PowerUpPickup component.")]
        public GameObject Prefab;

        public Sprite Icon;

        [Min(0.1f)] public float Duration = 6f;

        [Tooltip("Meaning depends on Type — Speed: multiplier, Magnet: radius, x2: multiplier (2), Shield: unused.")]
        public float Magnitude = 1f;
    }
}
