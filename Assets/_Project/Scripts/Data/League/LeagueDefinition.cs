using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Data.League
{
    /// <summary>
    /// Authoring data for one league tier: the lifetime points needed to reach it, its badge
    /// and the reward granted once on promotion into it.
    /// </summary>
    [CreateAssetMenu(fileName = "League", menuName = "Surf & Submerge/League")]
    public sealed class LeagueDefinition : ScriptableObject
    {
        public LeagueTier Tier;

        public string DisplayName;

        [Tooltip("Badge shown in the league UI.")]
        public Sprite Icon;

        [Tooltip("Lifetime league points required to reach this tier. Bronze should be 0.")]
        [Min(0)] public int MinPoints;

        [Tooltip("Granted once, the first time this tier is reached.")]
        public Reward PromotionReward;
    }
}
