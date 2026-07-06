namespace SurfAndSubmerge.Core.Enums
{
    /// <summary>What a reward grants. Currency uses Amount; unlocks use ItemId.</summary>
    public enum RewardKind
    {
        Coins,
        Pearls,
        Character,
        Board,
        Map,

        /// <summary>Amount = piece count added to the character-shard pool.</summary>
        CharacterPieces,

        /// <summary>Amount = piece count added to the board-shard pool.</summary>
        BoardPieces,

        /// <summary>ItemId = PowerUpDefinition id; queued for the next run via IPendingPowerUp.</summary>
        PowerUp,

        /// <summary>Rolls a random treasure chest and grants its loot.</summary>
        MysteryChest
    }
}
