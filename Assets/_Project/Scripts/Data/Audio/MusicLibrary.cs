using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Audio
{
    /// <summary>
    /// Maps every <see cref="MusicTrack"/> to its looping clip and mix volume. One asset for
    /// the whole game (maps can override it with a themed one); the MusicDirector performs it,
    /// crossfading between tracks as the game state changes.
    /// </summary>
    [CreateAssetMenu(fileName = "MusicLibrary", menuName = "Surf & Submerge/Music Library")]
    public sealed class MusicLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public MusicTrack Track;

            [Tooltip("Seamless music loop for this mood.")]
            public AudioClip Clip;

            [Tooltip("Mix volume for this track — action cues usually sit louder than menu beds.")]
            [Range(0f, 1f)] public float Volume = 0.8f;
        }

        [SerializeField] private Entry[] _entries;

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>False when the track has no clip assigned — the director then falls back.</summary>
        public bool TryGet(MusicTrack track, out AudioClip clip, out float volume)
        {
            clip = null;
            volume = 1f;

            if (_entries != null)
            {
                for (int i = 0; i < _entries.Length; i++)
                {
                    var entry = _entries[i];
                    if (entry != null && entry.Track == track && entry.Clip != null)
                    {
                        clip = entry.Clip;
                        volume = entry.Volume;
                        return true;
                    }
                }
            }

            return false;
        }

#if UNITY_EDITOR
        /// <summary>Editor tooling only: replaces all entries (used by the setup script).</summary>
        public void EditorSetEntries(Entry[] entries) => _entries = entries;
#endif
    }
}
