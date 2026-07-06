using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Central reward granter. Routes any <see cref="Reward"/> to the right system (wallet,
    /// character/board unlock), so every reward source — wheel, missions, daily bonus — grants
    /// the same way and new reward kinds are added in one place.
    /// </summary>
    public interface IRewardService : IGameService
    {
        void Grant(Reward reward);
        event Action<Reward> OnGranted;
    }
}
