using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Audio settings panel: music/SFX volume sliders and a mute toggle, applied and persisted
    /// through <see cref="IAudioManager"/>.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private Toggle _muteToggle;

        private IAudioManager _audio;
        private bool _syncing; // guard: initializing the controls must not re-write settings

        private void Awake()
        {
            if (_musicSlider != null)
                _musicSlider.onValueChanged.AddListener(v => { if (!_syncing) _audio?.SetMusicVolume(v); });
            if (_sfxSlider != null)
                _sfxSlider.onValueChanged.AddListener(v => { if (!_syncing) _audio?.SetSfxVolume(v); });
            if (_muteToggle != null)
                _muteToggle.onValueChanged.AddListener(v => { if (!_syncing) _audio?.SetMuted(v); });
        }

        private void OnEnable()
        {
            ServiceLocator.TryGet(out _audio);
            if (_audio == null)
                return;

            _syncing = true;
            if (_musicSlider != null)
                _musicSlider.value = _audio.MusicVolume;
            if (_sfxSlider != null)
                _sfxSlider.value = _audio.SfxVolume;
            if (_muteToggle != null)
                _muteToggle.isOn = _audio.IsMuted;
            _syncing = false;
        }
    }
}
