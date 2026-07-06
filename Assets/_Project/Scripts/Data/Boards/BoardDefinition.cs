using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Boards
{
    /// <summary>
    /// Authoring data for one surfboard: its model, its unlock state, and the gameplay
    /// modifiers it applies while equipped.
    /// </summary>
    [CreateAssetMenu(fileName = "Board", menuName = "Surf & Submerge/Board")]
    public sealed class BoardDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id used in saves. Never rename once shipped.")]
        public string Id;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Board model prefab, mounted under the player.")]
        public GameObject Prefab;

        [Tooltip("Thumbnail used in the board selection UI.")]
        public Sprite Icon;

        [Header("Progression")]
        [Tooltip("Starters are always unlocked and free.")]
        public bool IsStarter;

        [Tooltip("Which currency/resource UnlockCost is denominated in (ignored for starters).")]
        public UnlockMethod Method = UnlockMethod.Coins;

        [Tooltip("Cost to unlock: coin/pearl amount, or piece count when Method is Pieces (ignored for starters).")]
        [Min(0)] public int UnlockCost;

        [Header("Gameplay")]
        public BoardPerk Perk = BoardPerk.None;

        [Tooltip("Perk magnitude — meaning depends on Perk (e.g. magnet radius, multiplier).")]
        [Min(0f)] public float PerkValue;

        [Tooltip("Forward-speed multiplier applied while this board is equipped.")]
        [Min(0.1f)] public float SpeedMultiplier = 1f;
    }
}
