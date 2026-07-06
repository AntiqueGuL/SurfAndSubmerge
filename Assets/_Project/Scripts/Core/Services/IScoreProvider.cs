using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Supplies the current run score. Anything that reacts to score (weather, difficulty,
    /// UI) depends on this rather than on a concrete scoring implementation.
    /// </summary>
    public interface IScoreProvider : IGameService
    {
        int Score { get; }
        event Action<int> OnScoreChanged;
    }
}
