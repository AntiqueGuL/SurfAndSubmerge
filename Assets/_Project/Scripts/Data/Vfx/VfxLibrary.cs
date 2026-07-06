using System;
using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;

namespace SurfAndSubmerge.Data.Vfx
{
    /// <summary>
    /// Maps every <see cref="VfxEvent"/> to its pooled particle prefab plus scale and how long
    /// an instance lives before returning to the pool. One asset for the whole game; the
    /// GameplayVfx component plays entries through the pool manager.
    /// </summary>
    [CreateAssetMenu(fileName = "VfxLibrary", menuName = "Surf & Submerge/VFX Library")]
    public sealed class VfxLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public VfxEvent Event;

            [Tooltip("One-shot particle prefab (play-on-awake, non-looping).")]
            public GameObject Prefab;

            [Tooltip("Seconds before the instance returns to the pool — longer than the particle lifetime.")]
            [Min(0.1f)] public float Lifetime = 3f;

            [Min(0.05f)] public float Scale = 1f;
        }

        [SerializeField] private Entry[] _entries;

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>False when the event has no prefab assigned — the caller then skips it.</summary>
        public bool TryGet(VfxEvent vfxEvent, out GameObject prefab, out float lifetime, out float scale)
        {
            prefab = null;
            lifetime = 3f;
            scale = 1f;

            if (_entries != null)
            {
                for (int i = 0; i < _entries.Length; i++)
                {
                    var entry = _entries[i];
                    if (entry != null && entry.Event == vfxEvent && entry.Prefab != null)
                    {
                        prefab = entry.Prefab;
                        lifetime = entry.Lifetime;
                        scale = entry.Scale;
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
