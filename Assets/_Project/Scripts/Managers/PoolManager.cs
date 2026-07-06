using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurfAndSubmerge.Core.Patterns;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Managers
{
    /// <summary>
    /// Prefab-keyed object pool. Reusing instances avoids Instantiate/Destroy hitches and
    /// GC pressure — a key lever for holding 60 FPS on low-end mobile hardware.
    /// </summary>
    public sealed class PoolManager : MonoSingleton<PoolManager>, IPoolManager
    {
        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new();
        private readonly Dictionary<GameObject, GameObject> _instanceToPrefab = new();
        private readonly List<GameObject> _pruneScratch = new();

        protected override void OnAwake()
        {
            ServiceLocator.Register<IPoolManager>(this);
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        /// <summary>
        /// Live instances parented into an unloading scene are destroyed with it; their map
        /// entries would otherwise pile up run after run (this manager persists). Prune them,
        /// and purge any destroyed instance from the idle queues so <see cref="Get"/> can never
        /// hand out a dead object after a reload.
        /// </summary>
        private void OnSceneUnloaded(Scene _)
        {
            _pruneScratch.Clear();
            foreach (var pair in _instanceToPrefab)
                if (pair.Key == null)
                    _pruneScratch.Add(pair.Key);

            foreach (var dead in _pruneScratch)
                _instanceToPrefab.Remove(dead);

            foreach (var queue in _pools.Values)
            {
                int n = queue.Count;
                for (int i = 0; i < n; i++)
                {
                    var instance = queue.Dequeue();
                    if (instance != null)
                        queue.Enqueue(instance);
                }
            }
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0)
                return;

            // Top up to `count` rather than blindly adding: spawners re-run Prewarm on every
            // scene load while this pool persists, and unconditional adds would grow the pool
            // without bound across restarts.
            var queue = GetOrCreateQueue(prefab);
            for (int i = queue.Count; i < count; i++)
            {
                var instance = CreateInstance(prefab);
                instance.SetActive(false);
                queue.Enqueue(instance);
            }
        }

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
                return null;

            var queue = GetOrCreateQueue(prefab);

            // Skip entries destroyed behind the pool's back (e.g. external Destroy calls).
            GameObject instance = null;
            while (queue.Count > 0 && instance == null)
            {
                instance = queue.Dequeue();
                if (instance == null)
                    continue;
            }
            if (instance == null)
                instance = CreateInstance(prefab);

            var t = instance.transform;
            t.SetParent(parent, false);
            if (parent == null)
            {
                // Idle instances live under this DontDestroyOnLoad pool; a plain SetParent(null)
                // would leave the object in the DDOL scene, where it survives restarts as a
                // ghost. Hand it to the active scene so it dies with the run if never released.
                SceneManager.MoveGameObjectToScene(instance, SceneManager.GetActiveScene());
            }
            t.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        public void Release(GameObject instance)
        {
            if (instance == null)
                return;

            if (!_instanceToPrefab.TryGetValue(instance, out var prefab))
            {
                // Not created by this pool — destroy rather than leak it.
                Destroy(instance);
                return;
            }

            // Released mid-teardown (spawners flush their actives from OnDisable while the
            // scene unloads): let the instance die with its scene instead of reparenting a
            // half-destroyed object under the pool.
            if (!instance.scene.isLoaded)
            {
                _instanceToPrefab.Remove(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            _pools[prefab].Enqueue(instance);
        }

        public void Clear(GameObject prefab)
        {
            if (prefab == null || !_pools.TryGetValue(prefab, out var queue))
                return;

            while (queue.Count > 0)
                DestroyInstance(queue.Dequeue());

            _pools.Remove(prefab);
        }

        public void ClearAll()
        {
            foreach (var queue in _pools.Values)
                while (queue.Count > 0)
                    DestroyInstance(queue.Dequeue());

            _pools.Clear();
            _instanceToPrefab.Clear();
        }

        private Queue<GameObject> GetOrCreateQueue(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out var queue))
            {
                queue = new Queue<GameObject>();
                _pools[prefab] = queue;
            }
            return queue;
        }

        private GameObject CreateInstance(GameObject prefab)
        {
            // Parent under this persistent pool so idle instances survive scene reloads
            // (unparented ones would be destroyed with the scene while their queue entries
            // lived on — the classic recipe for MissingReferenceException on the next run).
            var instance = Instantiate(prefab, transform);
            _instanceToPrefab[instance] = prefab;
            return instance;
        }

        private void DestroyInstance(GameObject instance)
        {
            _instanceToPrefab.Remove(instance);
            Destroy(instance);
        }

        protected override void OnDestroy()
        {
            if (IsOwner)
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                ServiceLocator.Unregister<IPoolManager>();
            }
            base.OnDestroy();
        }
    }
}
