using System;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>
    /// Exposes the active weather so other systems (audio, VFX, storm lightning) can react to
    /// changes without knowing how weather is chosen or rendered.
    /// </summary>
    public interface IWeatherSystem : IGameService
    {
        WeatherType Current { get; }
        event Action<WeatherType> OnWeatherChanged;
    }
}
