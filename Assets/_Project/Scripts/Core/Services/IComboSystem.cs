using System;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Tracks the collect combo. Each collected pickup raises the count; missing one (or
    /// crashing) breaks it. The current <see cref="Multiplier"/> is the score coefficient the
    /// scoring system applies to points earned.
    /// </summary>
    public interface IComboSystem : IGameService
    {
        int Count { get; }
        int Multiplier { get; }

        /// <summary>Raised with (count, multiplier) whenever either changes.</summary>
        event Action<int, int> OnComboChanged;
        event Action OnComboBroken;

        /// <summary>Advances the combo by one collected pickup.</summary>
        void Register();

        /// <summary>Resets the combo (a pickup was missed or the player crashed).</summary>
        void Break();
    }
}
