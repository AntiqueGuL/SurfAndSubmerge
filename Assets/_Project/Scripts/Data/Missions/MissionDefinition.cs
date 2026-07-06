using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Missions
{
    /// <summary>Authoring data for one mission: what to do, how much, and the reward.</summary>
    [CreateAssetMenu(fileName = "Mission", menuName = "Surf & Submerge/Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id used in saves.")]
        public string Id;

        [Tooltip("Player-facing text, e.g. \"Kabuk topla\".")]
        public string Title;

        public MissionObjective Objective;

        [Tooltip("Amount required (for SurviveSeconds this is seconds, e.g. 180).")]
        [Min(1)] public int Target = 1;

        [Tooltip("Reward granted on claim (interpreted by the economy).")]
        [Min(0)] public int Reward = 100;
    }
}
