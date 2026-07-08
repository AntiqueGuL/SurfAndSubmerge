using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Ambient;

namespace SurfAndSubmerge.Gameplay.Ambient
{
    /// <summary>
    /// Keeps the world feeling alive: as the player advances it seeds decorative creatures
    /// (whales, gulls, jellyfish…) off to the sides of the track and recycles them once they
    /// fall behind, all through <see cref="IPoolManager"/>. Sky and surface creatures appear
    /// during the normal run; underwater ones only while the bonus dive is active — and any
    /// surface stragglers still active are cleared the instant the dive starts, so the shared
    /// <see cref="_maxAlive"/> cap can't starve underwater spawns and nothing from the surface
    /// lingers in a biome it doesn't belong in. Purely cosmetic — nothing spawns on the lanes.
    /// </summary>
    public sealed class AmbientLifeSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _player;
        [SerializeField] private AmbientCreatureDatabase _creatures;

        [Header("World")]
        [Tooltip("Y of the water line; creature height bands are relative to it.")]
        [SerializeField] private float _waterY;

        [Header("Spawning (world units)")]
        [Tooltip("Meters of player progress between spawn rolls, on the surface.")]
        [SerializeField, Min(1f)] private float _spawnInterval = 20f;
        [SerializeField, Range(0f, 1f)] private float _spawnChance = 0.75f;
        [SerializeField, Min(1f)] private float _spawnAhead = 80f;
        [SerializeField, Min(1f)] private float _despawnBehind = 30f;
        [Tooltip("Cap on live creatures on the surface, to keep mobile draw calls in check.")]
        [SerializeField, Min(1)] private int _maxAlive = 8;
        [Tooltip("Random yaw around the run direction for each creature's heading.")]
        [SerializeField, Range(0f, 90f)] private float _headingJitter = 20f;

        [Header("Underwater density (own knobs — a reef wall needs to be far denser than gulls/whales)")]
        [Tooltip("Meters of player progress between spawn rolls while diving.")]
        [SerializeField, Min(1f)] private float _underwaterSpawnInterval = 9f;
        [Tooltip("Cap on live creatures while diving.")]
        [SerializeField, Min(1)] private int _underwaterMaxAlive = 22;

        private IPoolManager _pool;
        private IBonusMode _bonus;
        private AmbientCreatureDatabase _defaultCreatures;
        private float _nextZ;
        private readonly List<GameObject> _active = new();

        /// <summary>Map themes swap the wildlife catalog here; null restores the scene default.</summary>
        public void OverrideCreatures(AmbientCreatureDatabase creatures) =>
            _creatures = creatures != null ? creatures : _defaultCreatures;

        private void Awake() => _defaultCreatures = _creatures;

        private void Start()
        {
            ServiceLocator.TryGet(out _pool);
            ServiceLocator.TryGet(out _bonus);
            if (_bonus != null)
                _bonus.OnStarted += ReleaseActiveCreatures;
            _nextZ = (_player != null ? _player.position.z : 0f) + _spawnInterval;
        }

        private void OnDestroy()
        {
            if (_bonus != null)
                _bonus.OnStarted -= ReleaseActiveCreatures;
        }

        /// <summary>
        /// Without this, gulls/dolphins still circling from the surface (they only recycle by
        /// distance) keep <see cref="_active"/> at its <see cref="_maxAlive"/> cap, silently
        /// starving underwater spawns for a chunk of the dive — and they'd keep flying around a
        /// biome they don't belong in. Purely decorative, so clearing them all outright is safe.
        /// </summary>
        private void ReleaseActiveCreatures()
        {
            if (_pool == null)
                return;

            foreach (var go in _active)
                if (go != null)
                    _pool.Release(go);
            _active.Clear();
        }

        private void Update()
        {
            if (_player == null || _pool == null)
                return;

            bool diving = _bonus != null && _bonus.IsActive;
            float interval = diving ? _underwaterSpawnInterval : _spawnInterval;

            float z = _player.position.z;
            while (_nextZ < z + _spawnAhead)
            {
                TrySpawn(_nextZ, diving);
                _nextZ += interval;
            }

            Recycle(z);
        }

        private void OnDisable()
        {
            if (_pool == null)
                return;

            foreach (var go in _active)
                if (go != null)
                    _pool.Release(go);
            _active.Clear();
        }

        private void TrySpawn(float z, bool diving)
        {
            if (_creatures == null)
                return;

            var zones = diving ? AmbientZone.Underwater : AmbientZone.Sky | AmbientZone.Surface;
            int maxAlive = diving ? _underwaterMaxAlive : _maxAlive;

            if (diving)
            {
                // A continuous reef wall needs both edges filling independently — a single
                // coin-flipped side (below) leaves one edge sparse half the time.
                SpawnSide(z, zones, -1f, maxAlive);
                SpawnSide(z, zones, 1f, maxAlive);
                return;
            }

            SpawnSide(z, zones, Random.value < 0.5f ? -1f : 1f, maxAlive);
        }

        private void SpawnSide(float z, AmbientZone zones, float side, int maxAlive)
        {
            if (_active.Count >= maxAlive || Random.value >= _spawnChance)
                return;

            var def = _creatures.GetRandom(zones);
            if (def == null || def.Prefab == null)
                return;

            var position = new Vector3(
                side * Random.Range(def.MinSideOffset, def.MaxSideOffset),
                _waterY + Random.Range(def.MinHeight, def.MaxHeight),
                z);
            var heading = Quaternion.Euler(0f, Random.Range(-_headingJitter, _headingJitter), 0f);

            var go = _pool.Get(def.Prefab, position, heading);
            if (go != null)
                _active.Add(go);
        }

        private void Recycle(float playerZ)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var go = _active[i];
                if (go == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                // Behind the player, or a fast swimmer that raced too far ahead to ever be seen.
                float z = go.transform.position.z;
                if (z < playerZ - _despawnBehind || z > playerZ + _spawnAhead * 2f)
                {
                    _pool.Release(go);
                    _active.RemoveAt(i);
                }
            }
        }
    }
}
