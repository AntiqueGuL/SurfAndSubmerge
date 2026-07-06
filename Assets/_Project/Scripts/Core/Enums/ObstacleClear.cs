using System;

namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>
    /// Ways to pass an obstacle while occupying one of its lanes. Combine with flags.
    /// <c>None</c> means the only way past is switching to a free lane (pure dodge).
    /// </summary>
    [Flags]
    public enum ObstacleClear
    {
        None = 0,
        Jump = 1 << 0,  // clear by being airborne (jump over)
        Slide = 1 << 1  // clear by sliding (duck under)
    }
}
