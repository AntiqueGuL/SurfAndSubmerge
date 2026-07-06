using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Missions;

namespace SurfAndSubmerge.Data.Season
{
    /// <summary>
    /// Authoring data for one season: its reward track (milestones claimed with season
    /// points — put the season character/board here as unlock rewards), an optional themed
    /// mission pool that replaces the daily one, and timed events within the season.
    /// </summary>
    [CreateAssetMenu(fileName = "Season", menuName = "Surf & Submerge/Season")]
    public sealed class SeasonDefinition : ScriptableObject
    {
        [Serializable]
        public struct Milestone
        {
            [Tooltip("Season points required to claim this reward.")]
            [Min(0)] public int Points;

            public Reward Reward;
        }

        [Serializable]
        public struct Event
        {
            [Tooltip("Banner text, e.g. \"Coin Rush Weekend\".")]
            public string Label;

            public SeasonEventKind Kind;

            [Tooltip("2 = double while the event runs.")]
            [Min(1f)] public float Multiplier;

            [Tooltip("0-based day of the season the event starts on.")]
            [Min(0)] public int StartDay;

            [Min(1)] public int DurationDays;
        }

        [Tooltip("Stable unique id, e.g. \"season_pirates\".")]
        public string Id;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Season banner/badge for the UI.")]
        public Sprite Icon;

        [Tooltip("Optional themed mission pool; empty keeps the default daily pool.")]
        public MissionDatabase MissionPool;

        [Tooltip("The reward track, ascending points. Season character/board go here as unlock rewards.")]
        public Milestone[] Milestones;

        [Tooltip("Timed boosts within the season.")]
        public Event[] Events;
    }
}
