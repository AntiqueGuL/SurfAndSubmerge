using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.League
{
    /// <summary>The league ladder — a single data-driven asset the service and UI read.</summary>
    [CreateAssetMenu(fileName = "LeagueDatabase", menuName = "Surf & Submerge/League Database")]
    public sealed class LeagueDatabase : ScriptableObject
    {
        [Tooltip("One entry per tier, Bronze first. Thresholds must rise with the tiers.")]
        [SerializeField] private LeagueDefinition[] _leagues;

        public IReadOnlyList<LeagueDefinition> Leagues => _leagues;

        public LeagueDefinition GetByTier(LeagueTier tier)
        {
            if (_leagues == null)
                return null;

            for (int i = 0; i < _leagues.Length; i++)
                if (_leagues[i] != null && _leagues[i].Tier == tier)
                    return _leagues[i];

            return null;
        }

        /// <summary>The highest tier whose threshold the points meet, or null when the ladder is empty.</summary>
        public LeagueDefinition TierFor(int points)
        {
            LeagueDefinition best = null;
            if (_leagues == null)
                return null;

            foreach (var league in _leagues)
            {
                if (league == null || league.MinPoints > points)
                    continue;
                if (best == null || league.MinPoints > best.MinPoints)
                    best = league;
            }

            return best;
        }
    }
}
