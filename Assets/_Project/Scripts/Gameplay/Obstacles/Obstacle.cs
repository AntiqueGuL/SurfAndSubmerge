using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Obstacles;

namespace SurfAndSubmerge.Gameplay.Obstacles
{
    /// <summary>
    /// Runtime obstacle: a thin holder over an <see cref="ObstacleDefinition"/> that knows
    /// whether a given player state clears it. Horizontal (lane) avoidance is handled by the
    /// trigger collider's placement; this component owns the vertical (jump/slide) rule.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Obstacle : MonoBehaviour
    {
        [SerializeField] private ObstacleDefinition _definition;

        public string Id => _definition != null ? _definition.Id : name;
        public int Damage => _definition != null ? _definition.Damage : 1;
        public bool IsUnderwater => _definition != null && _definition.IsUnderwater;

        /// <summary>Lets a spawner reuse a generic prefab by injecting the definition.</summary>
        public void Configure(ObstacleDefinition definition) => _definition = definition;

        /// <summary>True if a player who is airborne / sliding gets past this obstacle.</summary>
        public bool IsClearedBy(bool airborne, bool sliding)
        {
            ObstacleClear clear = _definition != null ? _definition.ClearMethods : ObstacleClear.None;

            if (airborne && (clear & ObstacleClear.Jump) != 0)
                return true;

            if (sliding && (clear & ObstacleClear.Slide) != 0)
                return true;

            return false;
        }
    }
}
