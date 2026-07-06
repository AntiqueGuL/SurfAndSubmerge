using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Characters
{
    /// <summary>
    /// Authoring data for one playable character. The prefab carries the visual + Animator
    /// (with the six named states) and a CharacterAnimator component.
    /// </summary>
    [CreateAssetMenu(fileName = "Character", menuName = "Surf & Submerge/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id used in saves. Never rename once shipped.")]
        public string Id;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Prefab with the character model, Animator and a CharacterAnimator.")]
        public GameObject Prefab;

        [Tooltip("Portrait used in the selection/menu UI.")]
        public Sprite Icon;

        [Header("Progression")]
        [Tooltip("Starters are always unlocked and free.")]
        public bool IsStarter;

        [Tooltip("Which currency/resource UnlockCost is denominated in (ignored for starters).")]
        public UnlockMethod Method = UnlockMethod.Coins;

        [Tooltip("Cost to unlock: coin/pearl amount, or piece count when Method is Pieces (ignored for starters).")]
        [Min(0)] public int UnlockCost;
    }
}
