using UnityEngine;

namespace SurfAndSubmerge.Data.Configs
{
    /// <summary>
    /// A single camera framing (offset, aim, FOV, damping) plus how to blend into it.
    /// One asset per <c>CameraShot</c> — e.g. Run, Tsunami, Underwater.
    /// </summary>
    [CreateAssetMenu(fileName = "CameraShotProfile", menuName = "Surf & Submerge/Camera Shot Profile")]
    public sealed class CameraShotProfile : ScriptableObject
    {
        [Header("Framing")]
        [Tooltip("Camera position relative to the target (world space).")]
        public Vector3 FollowOffset = new(0f, 5f, -7f);

        [Tooltip("Aim point relative to the target (world space).")]
        public Vector3 LookAtOffset = new(0f, 1.5f, 6f);

        [Range(20f, 90f)] public float FieldOfView = 60f;

        [Header("Damping (seconds — higher = looser, more cinematic)")]
        [Min(0f)] public float PositionDamping = 0.25f;
        [Min(0f)] public float RotationDamping = 0.15f;

        [Header("Blend")]
        [Tooltip("Default time to blend into this shot when no override is given.")]
        [Min(0f)] public float DefaultBlendDuration = 0.6f;

        [Tooltip("Eased 0->1 curve driving the blend — use a slow ease for cinematic moves.")]
        public AnimationCurve BlendCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    }
}
