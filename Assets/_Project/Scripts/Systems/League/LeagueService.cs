using System;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.League;

namespace SurfAndSubmerge.Systems.League
{
    /// <summary>
    /// Owns the league climb: lifetime points, the current tier and persistence. Promotions
    /// can jump several tiers after one big run — each newly crossed tier grants its reward
    /// through <see cref="IRewardService"/> (so popups and wallets react as usual) and raises
    /// <see cref="OnPromoted"/> in order. Tiers never demote. Registers as <see cref="ILeagueService"/>.
    /// </summary>
    public sealed class LeagueService : MonoBehaviour, ILeagueService
    {
        private const string SaveKey = "league";

        [SerializeField] private LeagueDatabase _database;

        private ISaveManager _save;

        public LeagueTier Tier { get; private set; } = LeagueTier.Bronze;
        public int Points { get; private set; }

        public event Action<int> OnPointsChanged;
        public event Action<LeagueTier> OnPromoted;

        private void Awake() => ServiceLocator.Register<ILeagueService>(this);
        private void OnDestroy() => ServiceLocator.Unregister<ILeagueService>();

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            var data = _save?.Load<LeagueSaveData>(SaveKey, null);
            if (data != null)
                Points = Mathf.Max(0, data.points);

            // Rewards for these tiers were granted when they were first reached.
            var def = _database != null ? _database.TierFor(Points) : null;
            if (def != null)
                Tier = def.Tier;
        }

        public void AddPoints(int points)
        {
            if (points <= 0)
                return;

            Points += points;
            OnPointsChanged?.Invoke(Points);

            var reached = _database != null ? _database.TierFor(Points) : null;
            while (reached != null && Tier < reached.Tier)
            {
                Tier = (LeagueTier)((int)Tier + 1);

                var def = _database.GetByTier(Tier);
                if (def != null && ServiceLocator.TryGet<IRewardService>(out var rewards))
                    rewards.Grant(def.PromotionReward);

                OnPromoted?.Invoke(Tier);
            }

            _save?.Save(SaveKey, new LeagueSaveData { points = Points });
        }
    }
}
