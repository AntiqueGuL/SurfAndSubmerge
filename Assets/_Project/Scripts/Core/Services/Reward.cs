using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// A single reward payload. <see cref="Amount"/> is used for currency rewards;
    /// <see cref="ItemId"/> names the character/board for unlock rewards.
    /// </summary>
    [Serializable]
    public struct Reward
    {
        public RewardKind Kind;
        public int Amount;
        public string ItemId;

        public static Reward Coins(int amount) => new() { Kind = RewardKind.Coins, Amount = amount };
        public static Reward Pearls(int amount) => new() { Kind = RewardKind.Pearls, Amount = amount };
        public static Reward CharacterPieces(int amount) => new() { Kind = RewardKind.CharacterPieces, Amount = amount };
        public static Reward BoardPieces(int amount) => new() { Kind = RewardKind.BoardPieces, Amount = amount };
        public static Reward PowerUp(string powerUpId) => new() { Kind = RewardKind.PowerUp, ItemId = powerUpId };
        public static Reward MysteryChest() => new() { Kind = RewardKind.MysteryChest };
    }
}
