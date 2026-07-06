namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Every one-shot visual moment, decoupled from prefabs — the VfxLibrary asset maps each
    /// event to its pooled particle prefab. Looping ambient effects (foam wake, bubbles, neon,
    /// plankton…) are not events; the EnvironmentVfxController owns those.
    /// </summary>
    public enum VfxEvent
    {
        SplashSmall,  // şerit değiştirme, zıplayış anı
        SplashBig,    // suya iniş, dalış, sudan çıkış
        SplashCrash,  // engele çarpma
        Fireworks     // kutlama: başarım, günlük çark
    }
}
