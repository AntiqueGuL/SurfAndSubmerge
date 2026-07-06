using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// JSON persistence to <see cref="Application.persistentDataPath"/>, one file per key.
    /// Saves land in a memory cache (unchanged data is deduplicated) and flush to disk
    /// automatically — on a timer, on pause/focus loss (the only reliable signals on mobile,
    /// where apps are killed rather than quit) and on quit. Files are written atomically via
    /// a temp file, so a mid-write crash can never corrupt an existing save.
    /// </summary>
    public sealed class SaveManager : MonoSingleton<SaveManager>, ISaveManager
    {
        [Tooltip("Seconds between automatic background flushes of pending changes.")]
        [SerializeField, Min(1f)] private float _autoFlushInterval = 5f;

        private readonly Dictionary<string, string> _cache = new();
        private readonly HashSet<string> _dirty = new();
        private readonly List<string> _flushScratch = new();
        private string _root;
        private float _nextFlushTime;

        protected override void OnAwake()
        {
            _root = Path.Combine(Application.persistentDataPath, "saves");
            Directory.CreateDirectory(_root);
            _nextFlushTime = Time.unscaledTime + _autoFlushInterval;
            ServiceLocator.Register<ISaveManager>(this);
        }

        private void Update()
        {
            if (_dirty.Count > 0 && Time.unscaledTime >= _nextFlushTime)
                Flush();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Flush();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Flush();
        }

        private void OnApplicationQuit() => Flush();

        private string PathFor(string key) => Path.Combine(_root, key + ".json");

        public void Save<T>(string key, T data)
        {
            try
            {
                string json = JsonUtility.ToJson(data);
                if (_cache.TryGetValue(key, out string current) && current == json)
                    return; // unchanged — no write needed

                _cache[key] = json;
                _dirty.Add(key);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Save '{key}' failed: {e.Message}");
            }
        }

        public T Load<T>(string key, T defaultValue = default)
        {
            try
            {
                if (!_cache.TryGetValue(key, out string json))
                {
                    string path = PathFor(key);
                    if (!File.Exists(path))
                        return defaultValue;

                    json = File.ReadAllText(path);
                    _cache[key] = json;
                }

                return string.IsNullOrEmpty(json) ? defaultValue : JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Load '{key}' failed: {e.Message}");
                return defaultValue;
            }
        }

        public bool HasKey(string key) => _cache.ContainsKey(key) || File.Exists(PathFor(key));

        public void Delete(string key)
        {
            _cache.Remove(key);
            _dirty.Remove(key);

            string path = PathFor(key);
            if (File.Exists(path))
                File.Delete(path);
            if (File.Exists(path + ".tmp"))
                File.Delete(path + ".tmp");
        }

        public void DeleteAll()
        {
            _cache.Clear();
            _dirty.Clear();

            if (!Directory.Exists(_root))
                return;

            Directory.Delete(_root, recursive: true);
            Directory.CreateDirectory(_root);
        }

        public void Flush()
        {
            _nextFlushTime = Time.unscaledTime + _autoFlushInterval;
            if (_dirty.Count == 0)
                return;

            _flushScratch.Clear();
            _flushScratch.AddRange(_dirty);

            foreach (string key in _flushScratch)
            {
                try
                {
                    WriteAtomic(PathFor(key), _cache[key]);
                    _dirty.Remove(key);
                }
                catch (Exception e)
                {
                    // Stays dirty; the next flush retries.
                    Debug.LogError($"[SaveManager] Flush '{key}' failed: {e.Message}");
                }
            }
        }

        private static void WriteAtomic(string path, string contents)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, contents);

            if (File.Exists(path))
                File.Replace(tmp, path, null);
            else
                File.Move(tmp, path);
        }

        protected override void OnDestroy()
        {
            // A culled duplicate never loaded anything — flushing it would overwrite the
            // real save with empty state.
            if (IsOwner)
            {
                Flush();
                ServiceLocator.Unregister<ISaveManager>();
            }
            base.OnDestroy();
        }
    }
}
