using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Read-only view of one active daily mission, for UI binding.</summary>
    public interface IMissionState
    {
        string Id { get; }
        string Title { get; }
        MissionObjective Objective { get; }
        int Target { get; }
        int Progress { get; }
        bool IsCompleted { get; }
        bool IsClaimed { get; }
        int Reward { get; }
    }
}
