using UnityEngine;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.UI.Menu
{
    /// <summary>
    /// Loops the tropical menu track on a local source and follows the player's saved music
    /// volume from <see cref="IAudioManager"/> (mute is global via AudioListener, so only the
    /// volume needs mirroring here).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _baseVolume = 0.55f;

        private AudioSource _source;
        private IAudioManager _audio;

        private void Start()
        {
            ServiceLocator.TryGet(out _audio);

            _source = GetComponent<AudioSource>();
            _source.clip = _clip;
            _source.loop = true;
            _source.playOnAwake = false;
            ApplyVolume();
            if (_clip != null)
                _source.Play();
        }

        private void Update() => ApplyVolume();

        private void ApplyVolume() =>
            _source.volume = _baseVolume * (_audio != null ? _audio.MusicVolume : 1f);
    }
}
