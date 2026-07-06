using UnityEngine;

namespace SurfAndSubmerge.Core.Patterns
{
    /// <summary>
    /// Base class for a persistent MonoBehaviour singleton that survives scene loads.
    /// Guarantees a single live instance and clears the static reference on destroy.
    /// </summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T _instance;

        public static T Instance => _instance;
        public static bool Exists => _instance != null;

        [SerializeField] private bool _persistAcrossScenes = true;

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = (T)this;
            if (_persistAcrossScenes)
                DontDestroyOnLoad(gameObject);

            OnAwake();
        }

        /// <summary>Runs once for the surviving instance. Override this instead of Awake.</summary>
        protected virtual void OnAwake() { }

        /// <summary>
        /// True only for the surviving singleton. Duplicates culled by Awake (one arrives with
        /// every scene reload) still get their OnDestroy called; teardown that touches global
        /// state — service registrations, static events, saves — must check this first, or a
        /// dying duplicate wipes the live instance's registrations.
        /// </summary>
        protected bool IsOwner => _instance == this;

        protected virtual void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
