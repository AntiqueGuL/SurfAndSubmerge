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

        /// <summary>Feeds continuous locomotion: forward speed normalized 0..1 and lean -1..1.</summary>
        void SetLocomotion(float normalizedSpeed, float turn);

        /// <summary>Fires the jump trigger (no-op for animators without one).</summary>
        void TriggerJump();
    }
}
