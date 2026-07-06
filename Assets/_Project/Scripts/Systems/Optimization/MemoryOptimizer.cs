using System.Collections;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Systems.Optimization
{
    /// <summary>
    /// Keeps the memory footprint honest on mobile. Unused assets are released and a full GC
    /// runs only at safe, non-gameplay moments — entering the menu or the game-over screen,
    /// never mid-run where the hitch would be felt. The OS low-memory warning triggers a more
    /// aggressive pass that also flushes the idle spares out of the object pools (live pooled
    /// instances are untouched).
    /// </summary>
    public sealed class MemoryOptimizer : MonoBehaviour
    {
        [Tooltip("Also clean when a run starts. Off by default — the transition into Playing should stay instant.")]
        [SerializeField] private bool _cleanOnRunStart;

        private IGameManager _game;
        private bool _cleaning;

        private void Start()
        {
            if (ServiceLocator.TryGet(out _game))
                _game.OnStateChanged += OnStateChanged;

            Application.lowMemory += OnLowMemory;
        }

        private void OnDestroy()
        {
            if (_game != null)
                _game.OnStateChanged -= OnStateChanged;

            Application.lowMemory -= OnLowMemory;
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            bool safeMoment = to == GameState.MainMenu || to == GameState.GameOver ||
                              (_cleanOnRunStart && to == GameState.Playing);
            if (safeMoment && !_cleaning)
                StartCoroutine(Cleanup(flushPools: false));
        }

        private void OnLowMemory()
        {
            // The OS is about to start killing apps — drop everything droppable, now.
            StopAllCoroutines();
            _cleaning = false;
            StartCoroutine(Cleanup(flushPools: true));
        }

        private IEnumerator Cleanup(bool flushPools)
        {
            _cleaning = true;

            // Idle pooled instances are pure spare memory under pressure. Live ones keep
            // working; when later released they get destroyed instead of re-pooled.
            if (flushPools && ServiceLocator.TryGet<IPoolManager>(out var pool))
                pool.ClearAll();

            yield return Resources.UnloadUnusedAssets();
            System.GC.Collect();

            _cleaning = false;
        }
    }
}
