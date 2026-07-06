namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Logical animation states a character can play. The character's Animator must have
    /// states named exactly like these values (Idle, Surf, Jump, Slide, Fall, Celebrate).
    /// </summary>
    public enum CharacterAnimation
    {
        Idle,       // menus / pre-run
        Surf,       // default auto-run
        Jump,       // ascending
        Slide,      // crouch/slide
        Fall,        // descending
        Celebrate,   // run finished / win
        PerfectSurf  // special pose during flawless, max-combo play
    }
}
