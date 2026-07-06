using UnityEngine;

namespace SurfAndSubmerge.Data.Configs
{
    /// <summary>
    /// Tuning for the endless-runner player. Kept as a ScriptableObject so feel can be
    /// iterated in the inspector without recompiling.
    /// </summary>
    [CreateAssetMenu(fileName = "RunnerPlayerConfig", menuName = "Surf & Submerge/Runner Player Config")]
    public sealed class RunnerPlayerConfig : ScriptableObject
    {
        [Header("Lanes")]
        [Tooltip("World-space distance between adjacent lanes.")]
        [Min(0.1f)] public float LaneDistance = 2.5f;

        [Tooltip("SmoothDamp time for a lane change. Lower = snappier.")]
        [Min(0.01f)] public float LaneChangeTime = 0.12f;

        [Header("Forward Motion")]
        [Min(0f)] public float StartSpeed = 9f;
        [Min(0f)] public float MaxSpeed = 24f;

        [Tooltip("Units/sec added to forward speed every second (difficulty ramp).")]
        [Min(0f)] public float Acceleration = 0.35f;

        [Header("Jump")]
        [Tooltip("Apex height of a jump, in world units.")]
        [Min(0.1f)] public float JumpHeight = 2.4f;

        [Tooltip("Downward acceleration. Higher = snappier, less floaty.")]
        [Min(1f)] public float Gravity = 55f;

        [Header("Slide")]
        [Min(0.1f)] public float SlideDuration = 0.8f;

        [Tooltip("CharacterController height while sliding.")]
        [Min(0.2f)] public float SlideHeight = 0.9f;

        [Tooltip("Extra downward velocity applied when slide is triggered mid-air (fast fall).")]
        [Min(0f)] public float FastFallBoost = 30f;
    }
}
