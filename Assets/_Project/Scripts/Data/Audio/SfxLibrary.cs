using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Audio
{
    /// <summary>
    /// Maps every <see cref="SfxEvent"/> to its audio takes plus volume/pitch randomization —
    /// several takes with a little pitch drift is what keeps a 200th coin pickup from grating.
    /// One asset for the whole game; consumers roll a take via <see cref="TryPick"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SfxLibrary", menuName = "Surf & Submerge/SFX Library")]
    public sealed class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public SfxEvent Event;

            [Tooltip("Random one plays each time; add takes to fight repetition.")]
            public AudioClip[] Clips;

            [Range(0f, 1f)] public float MinVolume = 0.9f;
            [Range(0f, 1f)] public float MaxVolume = 1f;

            [Min(0.1f)] public float MinPitch = 0.95f;
            [Min(0.1f)] public float MaxPitch = 1.05f;
        }

        [SerializeField] private Entry[] _entries;

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>Rolls a take for the event. False when the event has no clips assigned.</summary>
        public bool TryPick(SfxEvent sfxEvent, out AudioClip clip, out float volume, out float pitch)
        {
            clip = null;
            volume = 1f;
            pitch = 1f;

            var entry = Find(sfxEvent);
            if (entry?.Clips == null || entry.Clips.Length == 0)
                return false;

            clip = entry.Clips[UnityEngine.Random.Range(0, entry.Clips.Length)];
            volume = UnityEngine.Random.Range(entry.MinVolume, entry.MaxVolume);
            pitch = UnityEngine.Random.Range(entry.MinPitch, entry.MaxPitch);
            return clip != null;
        }

        private Entry Find(SfxEvent sfxEvent)
        {
            if (_entries != null)
                for (int i = 0; i < _entries.Length; i++)
                    if (_entries[i] != null && _entries[i].Event == sfxEvent)
                        return _entries[i];

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Editor tooling only: replaces all entries (used by the bootstrapper).</summary>
        public void EditorSetEntries(Entry[] entries) => _entries = entries;
#endif
    }
}
