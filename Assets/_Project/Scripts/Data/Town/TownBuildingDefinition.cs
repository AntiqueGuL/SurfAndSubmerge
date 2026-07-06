using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Town
{
    /// <summary>
    /// Authoring data for one beach town building (cafe, pier, lighthouse…): its visual, the
    /// perk it grants and a level ladder of costs. Perk values are totals per level, so the
    /// tooltip "Lv2: +8%" is exactly what the designer typed.
    /// </summary>
    [CreateAssetMenu(fileName = "TownBuilding", menuName = "Surf & Submerge/Town Building")]
    public sealed class TownBuildingDefinition : ScriptableObject
    {
        [Serializable]
        public struct Level
        {
            [Tooltip("Coin cost to reach this level.")]
            [Min(0)] public int Cost;

            [Tooltip("Total perk value once at this level (0.05 = +5%).")]
            [Min(0f)] public float PerkValue;
        }

        [Tooltip("Stable unique id used in saves, e.g. \"lighthouse\". Never rename once shipped.")]
        public string Id;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Thumbnail used in the town build UI.")]
        public Sprite Icon;

        [Tooltip("Placed at this building's anchor in the town view once built.")]
        public GameObject Prefab;

        [Header("Permanent bonus")]
        public TownPerk Perk = TownPerk.None;

        [Tooltip("The level ladder: element 0 is level 1. Cost to reach it + total bonus at it.")]
        public Level[] Levels;

        public int MaxLevel => Levels != null ? Levels.Length : 0;

        /// <summary>Coin cost of the next level, or 0 when already at max.</summary>
        public int NextCost(int currentLevel) =>
            currentLevel >= 0 && currentLevel < MaxLevel ? Levels[currentLevel].Cost : 0;

        /// <summary>Total perk value at a level; 0 when not built.</summary>
        public float PerkValueAt(int level) =>
            level > 0 && MaxLevel > 0 ? Levels[Mathf.Min(level, MaxLevel) - 1].PerkValue : 0f;
    }
}
