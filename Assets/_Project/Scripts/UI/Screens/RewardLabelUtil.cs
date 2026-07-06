using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>Human-readable one-liner for a Reward, shared by every reward-listing widget.</summary>
    internal static class RewardLabelUtil
    {
        public static string For(in Reward reward) => reward.Kind switch
        {
            RewardKind.Coins => $"{reward.Amount} Coins",
            RewardKind.Pearls => $"{reward.Amount} Pearls",
            _ => reward.ItemId
        };
    }
}
