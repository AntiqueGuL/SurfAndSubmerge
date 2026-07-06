using System;

namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Where an ambient creature lives, as flags so one creature can span zones (a turtle
    /// can show at the surface and underwater). Spawners filter by the zones the camera
    /// can currently see.
    /// </summary>
    [Flags]
    public enum AmbientZone
    {
        None = 0,
        Sky = 1 << 0,
        Surface = 1 << 1,
        Underwater = 1 << 2,
    }
}
