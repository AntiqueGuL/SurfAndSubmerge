using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Treasure;

namespace SurfAndSubmerge.Systems.Economy
{
    /// <summary>
    /// Routes a <see cref="Reward"/> to the system that fulfils it: currency to the wallet,
    /// character/board rewards to their unlock services. Every reward source grants through
    /// here, so behaviour is consistent and new reward kinds are added in one place.
    /// Registers as <see cref="IRewardService"/>.
    /// </summary>
    public sealed class RewardService : MonoBehaviour, IRewardService
    {
        [Tooltip("Resolves PowerUp reward ItemIds to a type/duration/magnitude.")]
        [SerializeField] private PowerUpDatabase _powerUps;

        [Tooltip("Drawn from for MysteryChest rewards.")]
        [SerializeField] private TreasureChestDatabase _chests;

        public event Action<Reward> OnGranted;

        private void Awake() => ServiceLocator.Register<IRewardService>(this);
        private void OnDestroy() => ServiceLocator.Unregister<IRewardService>();

        public void Grant(Reward reward)
        {
            switch (reward.Kind)
            {
                case RewardKind.Coins:
                    if (ServiceLocator.TryGet<IWallet>(out var wallet))
                        wallet.Add(CurrencyType.Coins, ApplyIncomeBonuses(reward.Amount));
                    break;

                case RewardKind.Pearls:
                    if (ServiceLocator.TryGet<IWallet>(out var pearlWallet))
                        pearlWallet.Add(CurrencyType.Pearls, reward.Amount);
                    break;

                case RewardKind.Character:
                    if (ServiceLocator.TryGet<ICharacterService>(out var characters))
                        characters.Unlock(reward.ItemId);
                    break;

                case RewardKind.Board:
                    if (ServiceLocator.TryGet<IBoardService>(out var boards))
                        boards.Unlock(reward.ItemId);
                    break;

                case RewardKind.Map:
                    if (ServiceLocator.TryGet<IMapService>(out var maps))
                        maps.Unlock(reward.ItemId);
                    break;

                case RewardKind.CharacterPieces:
                    if (ServiceLocator.TryGet<IPieceWallet>(out var characterPieces))
                        characterPieces.Add(PieceType.Character, reward.Amount);
                    break;

                case RewardKind.BoardPieces:
                    if (ServiceLocator.TryGet<IPieceWallet>(out var boardPieces))
                        boardPieces.Add(PieceType.Board, reward.Amount);
                    break;

                case RewardKind.PowerUp:
                    GrantPowerUp(reward.ItemId);
                    break;

                case RewardKind.MysteryChest:
                    GrantMysteryChest();
                    break;
            }

            OnGranted?.Invoke(reward);
        }

        /// <summary>Queues the power-up for the next run instead of activating it immediately — Grant() can be called from the menu, where no run is in progress.</summary>
        private void GrantPowerUp(string powerUpId)
        {
            var def = _powerUps != null ? _powerUps.GetById(powerUpId) : null;
            if (def == null || !ServiceLocator.TryGet<IPendingPowerUp>(out var pending))
                return;

            pending.Queue(def.Type, def.Duration, def.Magnitude);
        }

        /// <summary>Falls back to a flat coin bonus if no chest catalog is configured — never a dead reward.</summary>
        private void GrantMysteryChest()
        {
            var chest = _chests != null ? _chests.GetRandom() : null;
            if (chest != null)
            {
                Grant(chest.Roll());
                return;
            }

            if (ServiceLocator.TryGet<IWallet>(out var wallet))
                wallet.Add(CurrencyType.Coins, ApplyIncomeBonuses(500));
        }

        /// <summary>Permanent town perks and live season events both boost every coin income.</summary>
        private static int ApplyIncomeBonuses(int amount)
        {
            float multiplier = 1f;

            if (ServiceLocator.TryGet<ITownService>(out var town))
                multiplier += town.GetBonus(TownPerk.CoinBonus);

            if (ServiceLocator.TryGet<ISeasonService>(out var season))
                multiplier *= season.GetEventMultiplier(SeasonEventKind.CoinRush);

            return Mathf.RoundToInt(amount * multiplier);
        }
    }
}
