using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// High-level camera control. Gameplay expresses intent ("play the tsunami shot",
    /// "shake", "go underwater") without knowing how the camera is rigged.
    /// </summary>
    public interface ICameraDirector : IGameService
    {
        void SetTarget(Transform target);

        /// <summary>Blends to a named framing. Pass a negative duration to use the profile default.</summary>
        void PlayShot(CameraShot shot, float blendDuration = -1f);

        /// <summary>Adds trauma to the additive shake layer (0..1 typical).</summary>
        void Shake(float intensity);

        /// <summary>Sets a FOV multiplier (1 = default, &lt;1 zooms in) eased over blendDuration.</summary>
        void SetZoom(float multiplier, float blendDuration = 0.4f);

        /// <summary>Quick, self-decaying FOV kick for impacts. Negative amount zooms in.</summary>
        void PunchZoom(float amount, float duration = 0.25f);
    }
}
