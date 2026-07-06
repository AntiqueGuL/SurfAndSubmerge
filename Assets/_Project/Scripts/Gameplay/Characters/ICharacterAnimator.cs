using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Gameplay.Characters
{
    /// <summary>
    /// Plays logical animation states on a character instance. Abstracts the concrete
    /// Animator so movement code depends on intent, not on animator parameter details.
    /// </summary>
    public interface ICharacterAnimator
    {
        CharacterAnimation Current { get; }

        /// <summary>Crossfades to the given state. Negative crossFade uses the component default.</summary>
        void Play(CharacterAnimation animation, float crossFade = -1f);
    }
}
