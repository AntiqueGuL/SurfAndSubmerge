using UnityEngine;

namespace SurfAndSubmerge.Gameplay.Cameras
{
    /// <summary>
    /// Numeric snapshot of a camera framing. Blending happens between two of these, so a
    /// shot change can be interrupted smoothly by snapshotting the current live state.
    /// </summary>
    public struct CameraShotState
    {
        public Vector3 FollowOffset;
        public Vector3 LookAtOffset;
        public float FieldOfView;
        public float PositionDamping;
        public float RotationDamping;

        public static CameraShotState Lerp(in CameraShotState a, in CameraShotState b, float t) => new()
        {
            FollowOffset = Vector3.LerpUnclamped(a.FollowOffset, b.FollowOffset, t),
            LookAtOffset = Vector3.LerpUnclamped(a.LookAtOffset, b.LookAtOffset, t),
            FieldOfView = Mathf.LerpUnclamped(a.FieldOfView, b.FieldOfView, t),
            PositionDamping = Mathf.LerpUnclamped(a.PositionDamping, b.PositionDamping, t),
            RotationDamping = Mathf.LerpUnclamped(a.RotationDamping, b.RotationDamping, t)
        };
    }
}
