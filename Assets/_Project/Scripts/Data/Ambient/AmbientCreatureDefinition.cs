using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Ambient
{
    /// <summary>
    /// Authoring data for one decorative creature (whale, gull, jellyfish…): its prefab,
    /// the zone(s) it lives in and where around the track it may appear. Purely cosmetic —
    /// prefabs carry no gameplay colliders and the spawner keeps them off the lanes.
    /// </summary>
    [CreateAssetMenu(fileName = "AmbientCreature", menuName = "Surf & Submerge/Ambient Creature")]
    public sealed class AmbientCreatureDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id, e.g. \"whale\".")]
        public string Id;

        public string DisplayName;

        [Tooltip("Prefab with an AmbientCreatureMotion component tuned to its swim/fly style.")]
        public GameObject Prefab;

        [Tooltip("Sky/Surface creatures show during the normal run, Underwater ones during the bonus dive.")]
        public AmbientZone Zones = AmbientZone.Surface;

        [Tooltip("Relative chance of being the one picked; rare sights get smaller weights. 0 = never.")]
        [Min(0f)] public float SpawnWeight = 1f;

        [Header("Placement (relative to the track)")]
        [Tooltip("Closest lateral distance from the track centre, in world units. Keep clear of the lanes.")]
        [Min(0f)] public float MinSideOffset = 8f;

        [Min(0f)] public float MaxSideOffset = 18f;

        [Tooltip("Height band relative to the water line: positive = sky, ~0 = surface, negative = depth.")]
        public float MinHeight;

        public float MaxHeight;
    }
}
