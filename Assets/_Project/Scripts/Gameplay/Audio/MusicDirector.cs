using UnityEngine;
using UnityEngine.Audio;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Audio;

namespace SurfAndSubmerge.Gameplay.Audio
{
    /// <summary>
    /// Adaptive music: watches the live game state every frame and keeps the right
    /// <see cref="MusicTrack"/> playing — menu outside the run; underwater and tsunami cues
    /// take priority during it; otherwise the weather picks the mood (day / sunset / night /
    /// storm). Tracks never hard-cut: two decks crossfade on an equal-power curve, with a
    /// faster blend for urgent cues so the music lands with the action. Map themes can swap
    /// the whole songbook via <see cref="OverrideLibrary"/>. Pure audio; owns its sources and
    /// routes them to the given mixer group.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        [SerializeField] private MusicLibrary _library;

        [Tooltip("Mixer group all music routes into (the AudioManager's MusicVolume param should live on it).")]
        [SerializeField] private AudioMixerGroup _output;

        [Header("Crossfade")]
        [Tooltip("Seconds for a mood change (weather, menu ↔ run).")]
        [SerializeField, Min(0.1f)] private float _fadeSeconds = 2.5f;

        [Tooltip("Faster blend for urgent cues (tsunami, dive) so the music reacts with the action.")]
        [SerializeField, Min(0.1f)] private float _urgentFadeSeconds = 0.9f;

        [Header("Weather mapping")]
        [Tooltip("Weather that plays the tension track.")]
        [SerializeField] private WeatherType[] _stormWeathers = { WeatherType.Rain, WeatherType.Storm };

        /// <summary>One of the two crossfade decks: a source plus its eased blend weight.</summary>
        private sealed class Deck
        {
            public AudioSource Source;
            public float Weight;      // 0 = silent, 1 = fully in the mix, eased
            public float TrackVolume; // authored volume of the loaded entry
        }

        private readonly Deck _deckA = new();
        private readonly Deck _deckB = new();
        private Deck _active;           // deck that should be audible; null = fade all to silence
        private MusicLibrary _defaultLibrary;
        private MusicTrack _currentTrack = MusicTrack.MainMenu;
        private AudioClip _currentClip;
        private float _fadeSpeed = 1f;  // 1 / seconds of the fade in flight

        private IGameManager _game;
        private IWeatherSystem _weather;
        private ITsunamiEvent _tsunami;
        private IBonusMode _bonus;

        private void Awake()
        {
            _defaultLibrary = _library;
            _deckA.Source = NewDeck("MusicDeck_A");
            _deckB.Source = NewDeck("MusicDeck_B");
            _fadeSpeed = 1f / _fadeSeconds;
        }

        private void Start()
        {
            ServiceLocator.TryGet(out _game);
            ServiceLocator.TryGet(out _weather);
            ServiceLocator.TryGet(out _tsunami);
            ServiceLocator.TryGet(out _bonus);
        }

        /// <summary>Map themes swap the songbook here; null restores the scene default.</summary>
        public void OverrideLibrary(MusicLibrary library)
        {
            // Update notices the resulting clip change next frame and crossfades to it.
            _library = library != null ? library : _defaultLibrary;
        }

        private AudioSource NewDeck(string label)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.outputAudioMixerGroup = _output;
            return source;
        }

        private void Update()
        {
            var track = ResolveTrack();
            // Urgent cues blend fast both in and out — the tsunami hits with the wave and
            // releases the moment it's over.
            bool urgent = IsUrgent(track) || IsUrgent(_currentTrack);

            AudioClip clip = null;
            float volume = 1f;
            if (_library != null && !_library.TryGet(track, out clip, out volume) && track != MusicTrack.Day)
                _library.TryGet(MusicTrack.Day, out clip, out volume); // partial songbooks fall back to the day loop

            if (clip != _currentClip)
                BeginCrossfade(track, clip, volume, urgent ? _urgentFadeSeconds : _fadeSeconds);
            else
                _currentTrack = track; // same clip serves the new mood — just adopt it

            float dt = Time.unscaledDeltaTime; // fades keep moving while the game is paused
            UpdateDeck(_deckA, dt);
            UpdateDeck(_deckB, dt);
        }

        private MusicTrack ResolveTrack()
        {
            // Everything outside the run (boot, menu, loading, game over) rests on the menu bed.
            var state = _game != null ? _game.CurrentState : GameState.Playing;
            if (state != GameState.Playing && state != GameState.Paused)
                return MusicTrack.MainMenu;

            if (_bonus != null && _bonus.IsActive)
                return MusicTrack.Underwater;
            if (_tsunami != null && _tsunami.IsActive)
                return MusicTrack.Tsunami;

            var weather = _weather != null ? _weather.Current : WeatherType.Day;
            if (IsStorm(weather))
                return MusicTrack.Storm;

            return weather switch
            {
                WeatherType.Sunset => MusicTrack.Sunset,
                WeatherType.Night => MusicTrack.Night,
                _ => MusicTrack.Day, // Day and Fog share the summer loop
            };
        }

        private static bool IsUrgent(MusicTrack track) =>
            track == MusicTrack.Tsunami || track == MusicTrack.Underwater;

        private bool IsStorm(WeatherType weather)
        {
            if (_stormWeathers != null)
                foreach (var storm in _stormWeathers)
                    if (storm == weather)
                        return true;
            return false;
        }

        private void BeginCrossfade(MusicTrack track, AudioClip clip, float volume, float seconds)
        {
            _currentTrack = track;
            _currentClip = clip;
            _fadeSpeed = 1f / Mathf.Max(0.05f, seconds);

            if (clip == null)
            {
                _active = null; // no clip authored — both decks fade to silence
                return;
            }

            // Quick flip-flop (dive in, right back out): the outgoing deck still holds the
            // clip, so fade it back up from wherever it is instead of restarting.
            var other = _active == _deckA ? _deckB : _deckA;
            if (other.Source.clip == clip && other.Source.isPlaying)
            {
                other.TrackVolume = volume;
                _active = other;
                return;
            }

            var incoming = _active != null ? other
                : (_deckA.Weight <= _deckB.Weight ? _deckA : _deckB);

            // Loading a new clip restarts the deck from silence. If the deck was still fading
            // out another clip (three mood changes inside one fade), that tail is cut — it's
            // already quiet, and two decks keep the mobile voice count honest.
            incoming.Source.Stop();
            incoming.Source.clip = clip;
            incoming.Source.volume = 0f;
            incoming.Weight = 0f;
            incoming.TrackVolume = volume;
            incoming.Source.Play();

            _active = incoming;
        }

        private void UpdateDeck(Deck deck, float dt)
        {
            float target = deck == _active ? 1f : 0f;
            deck.Weight = Mathf.MoveTowards(deck.Weight, target, _fadeSpeed * dt);

            // Equal-power curve — perceived loudness holds steady through the middle of the
            // crossfade instead of dipping like a linear fade.
            deck.Source.volume = Mathf.Sin(deck.Weight * Mathf.PI * 0.5f) * deck.TrackVolume;

            if (deck.Weight <= 0f && deck.Source.isPlaying)
                deck.Source.Stop(); // fully faded out — free the voice
        }
    }
}
