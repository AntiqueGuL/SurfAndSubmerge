using UnityEngine;

namespace SurfAndSubmerge.Core.Services
{
    /// <summary>Central audio playback and volume control.</summary>
    public interface IAudioManager : IGameService
    {
        float MusicVolume { get; }
        float SfxVolume { get; }
        bool IsMuted { get; }

        void PlayMusic(AudioClip clip, bool loop = true);
        void StopMusic();
        void PlaySfx(AudioClip clip, float volumeScale = 1f);

        /// <summary>Plays a one-shot with a specific pitch (for randomized takes).</summary>
        void PlaySfx(AudioClip clip, float volumeScale, float pitch);

        /// <summary>Sets volume from a normalized [0..1] value.</summary>
        void SetMusicVolume(float normalized);
        void SetSfxVolume(float normalized);
        void SetMuted(bool muted);
    }
}
