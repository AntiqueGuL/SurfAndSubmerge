using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Obstacles
{
    /// <summary>
    /// Authoring data for one obstacle type: its model plus how the player is meant to get
    /// past it. <see cref="ClearMethods"/> is the avoidance contract; <see cref="LaneSpan"/>
    /// tells the spawner how wide it is.
    /// </summary>
    [CreateAssetMenu(fileName = "Obstacle", menuName = "Surf & Submerge/Obstacle")]
    public sealed class ObstacleDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id, e.g. \"big_wave\".")]
        public string Id;

        public string DisplayName;

        [Tooltip("Prefab carrying the model and a trigger collider (+ an Obstacle component).")]
        public GameObject Prefab;

        [Header("Avoidance")]
        [Tooltip("How the player can pass while in an occupied lane. None = must switch lanes.")]
        public ObstacleClear ClearMethods = ObstacleClear.None;

        [Tooltip("Lanes covered (1..3). 3 = full width, so it must be jumped or slid under.")]
        [Range(1, 3)] public int LaneSpan = 1;

        [Header("Effect")]
        [Min(1)] public int Damage = 1;

        [Tooltip("Underwater-bonus hazard (jellyfish, urchin, coral spike…) instead of a surface obstacle.")]
        public bool IsUnderwater;
    }
}
