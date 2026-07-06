using UnityEngine;
using UnityEngine.Audio;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Central audio playback. SFX play through a fixed pool of voices (round-robin) so
    /// no AudioSource is allocated at runtime — important for GC-sensitive mobile frames.
    /// </summary>
    public sealed class AudioManager : MonoSingleton<AudioManager>, IAudioManager
    {
        [Header("Mixer")]
        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private string _musicVolumeParam = "MusicVolume";
        [SerializeField] private string _sfxVolumeParam = "SfxVolume";

        [Header("Sources")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField, Min(1)] private int _sfxVoices = 8;

        private const string SaveKey = "audio_settings";

        [System.Serializable]
        private sealed class AudioSettingsData
        {
            public float music = 1f;
            public float sfx = 1f;
            public bool muted;
        }

        private AudioSource[] _sfxSources;
        private int _nextVoice;
        private ISaveManager _save;

        public float MusicVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;
        public bool IsMuted { get; private set; }

        protected override void OnAwake()
        {
            BuildSfxVoices();
            ServiceLocator.Register<IAudioManager>(this);
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _save);

            var data = _save?.Load<AudioSettingsData>(SaveKey, null);
            if (data == null)
                return;

            SetMusicVolume(data.music);
            SetSfxVolume(data.sfx);
            SetMuted(data.muted);
        }

        private void Persist() =>
            _save?.Save(SaveKey, new AudioSettingsData { music = MusicVolume, sfx = SfxVolume, muted = IsMuted });

        private void BuildSfxVoices()
        {
            _sfxSources = new AudioSource[_sfxVoices];
            for (int i = 0; i < _sfxSources.Length; i++)
            {
                var voice = new GameObject($"SfxVoice_{i}").AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                _sfxSources[i] = voice;
            }
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (_musicSource == null || clip == null)
                return;

            _musicSource.clip = clip;
            _musicSource.loop = loop;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource != null)
                _musicSource.Stop();
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f) => PlaySfx(clip, volumeScale, 1f);

        public void PlaySfx(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || _sfxSources == null)
                return;

            var voice = _sfxSources[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfxSources.Length; // round-robin voice stealing
            voice.pitch = pitch; // always set — clears drift left by a previous randomized take
            voice.PlayOneShot(clip, volumeScale);
        }

        public void SetMusicVolume(float normalized) =>
            ApplyMixerVolume(_musicVolumeParam, normalized, v => MusicVolume = v);

        public void SetSfxVolume(float normalized) =>
            ApplyMixerVolume(_sfxVolumeParam, normalized, v => SfxVolume = v);

        private void ApplyMixerVolume(string param, float normalized, System.Action<float> store)
        {
            normalized = Mathf.Clamp01(normalized);
            store(normalized);
            Persist();

            if (_mixer == null)
                return;

            // Perceptual mapping: linear slider [0..1] -> decibels for the mixer group.
            float decibels = normalized > 0.0001f ? Mathf.Log10(normalized) * 20f : -80f;
            _mixer.SetFloat(param, decibels);
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            AudioListener.volume = muted ? 0f : 1f;
            Persist();
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
                ServiceLocator.Unregister<IAudioManager>();
            base.OnDestroy();
        }
    }
}
