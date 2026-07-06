using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Ambient
{
    /// <summary>
    /// The ambient creature catalog — a single data-driven asset drawn from by the spawner.
    /// <see cref="GetRandom"/> filters by zone and rolls the spawn weights, so rare sights
    /// (a whale) can be tuned against common ones (gulls) without code changes.
    /// </summary>
    [CreateAssetMenu(fileName = "AmbientCreatureDatabase", menuName = "Surf & Submerge/Ambient Creature Database")]
    public sealed class AmbientCreatureDatabase : ScriptableObject
    {
        [SerializeField] private AmbientCreatureDefinition[] _creatures;

        public IReadOnlyList<AmbientCreatureDefinition> Creatures => _creatures;

        /// <summary>
        /// Weight-random creature living in any of the given zones, or null when none match
        /// (a weight of 0 means the creature never spawns).
        /// </summary>
        public AmbientCreatureDefinition GetRandom(AmbientZone zones)
        {
            if (_creatures == null || _creatures.Length == 0)
                return null;

            float total = 0f;
            foreach (var creature in _creatures)
                if (Matches(creature, zones))
                    total += creature.SpawnWeight;

            if (total <= 0f)
                return null;

            float roll = Random.value * total;
            AmbientCreatureDefinition last = null;
            foreach (var creature in _creatures)
            {
                if (!Matches(creature, zones))
                    continue;

                last = creature;
                roll -= creature.SpawnWeight;
                if (roll <= 0f)
                    return creature;
            }

            return last;
        }

        private static bool Matches(AmbientCreatureDefinition creature, AmbientZone zones) =>
            creature != null && (creature.Zones & zones) != 0 && creature.SpawnWeight > 0f;
    }
}
