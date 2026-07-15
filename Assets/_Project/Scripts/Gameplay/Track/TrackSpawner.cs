using System.Collections.Generic;
using UnityEngine;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.Obstacles;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Treasure;
using SurfAndSubmerge.Gameplay.Obstacles;
using SurfAndSubmerge.Gameplay.Treasure;

namespace SurfAndSubmerge.Gameplay.Track
{
    /// <summary>
    /// Procedurally fills the track ahead of the player row by row and recycles content behind
    /// it, all through <see cref="IPoolManager"/>. Normal rows mix an obstacle with collectibles
    /// and the odd power-up; while the underwater bonus is active, rows switch to a pearl-heavy
    /// gallery with their own rare hazards, treasure chests, and an exit girdap. Every biome
    /// switch (dive start AND surfacing) clears all spawned content and regenerates the track
    /// ahead as the new biome (see <see cref="ResetTrackContent"/>). Entrance whirlpools appear
    /// rarely on the surface.
    /// </summary>
    public sealed class TrackSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _player;
        [SerializeField] private ObstacleDatabase _obstacles;
        [SerializeField] private CollectibleDatabase _collectibles;
        [SerializeField] private PowerUpDatabase _powerUps;
        [SerializeField] private TreasureChestDatabase _chests;
        [SerializeField] private GameObject _whirlpoolPrefab;

        [Header("Underwater bonus")]
        [Tooltip("Hazard catalog used only while the underwater bonus is active (jellyfish, urchins…).")]
        [SerializeField] private ObstacleDatabase _underwaterObstacles;
        [Tooltip("Pickup catalog for the dive; falls back to _collectibles when empty. Weight it toward pearls.")]
        [SerializeField] private CollectibleDatabase _underwaterCollectibles;
        [Tooltip("Ends the bonus early when reached — the exit girdap.")]
        [SerializeField] private GameObject _exitWhirlpoolPrefab;

        [Header("Lanes")]
        [SerializeField] private float _laneDistance = 2.5f;
        [SerializeField] private float _groundY;
        [SerializeField] private float _pickupY = 1f;

        [Header("Spawning (world units)")]
        [SerializeField, Min(1f)] private float _rowSpacing = 6f;
        [SerializeField, Min(1f)] private float _spawnAhead = 90f;
        [SerializeField, Min(1f)] private float _despawnBehind = 20f;

        [Header("Chances (0..1)")]
        [SerializeField, Range(0f, 1f)] private float _obstacleChance = 0.55f;
        [SerializeField, Range(0f, 1f)] private float _collectiblePerLaneChance = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _powerUpChance = 0.05f;
        [SerializeField, Range(0f, 1f)] private float _chestChance = 0.03f;
        [SerializeField, Range(0f, 1f)] private float _whirlpoolChance = 0.02f;
        [SerializeField, Range(0f, 1f)] private float _underwaterObstacleChance = 0.2f;
        [Tooltip("Higher than the surface chest chance on purpose — a short dive should reliably offer one.")]
        [SerializeField, Range(0f, 1f)] private float _underwaterChestChance = 0.07f;
        [Tooltip("Tuned so a 7-10s dive reliably passes at least one exit girdap instead of always timing out.")]
        [SerializeField, Range(0f, 1f)] private float _exitWhirlpoolChance = 0.09f;

        private const int LaneCount = 3;
        private const int AllLanesBlocked = -2;

        private IPoolManager _pool;
        private IBonusMode _bonus;
        private ObstacleDatabase _defaultObstacles;
        private float _nextZ;
        private readonly List<GameObject> _active = new();

        /// <summary>Map themes swap the obstacle catalog here; null restores the scene default.</summary>
        public void OverrideObstacles(ObstacleDatabase obstacles) =>
            _obstacles = obstacles != null ? obstacles : _defaultObstacles;

        private void Awake() => _defaultObstacles = _obstacles;

        private void Start()
        {
            ServiceLocator.TryGet(out _pool);
            ServiceLocator.TryGet(out _bonus);
            if (_bonus != null)
            {
                _bonus.OnStarted += ResetTrackContent;
                _bonus.OnEnded += ResetTrackContent;
            }
            Prewarm();
            _nextZ = (_player != null ? _player.position.z : 0f) + _rowSpacing;
        }

        private void OnDestroy()
        {
            if (_bonus != null)
            {
                _bonus.OnStarted -= ResetTrackContent;
                _bonus.OnEnded -= ResetTrackContent;
            }
        }

        /// <summary>
        /// Runs on both dive start and surfacing. Rows are pre-spawned up to
        /// <see cref="_spawnAhead"/> ahead, so at either transition everything currently live
        /// belongs to the biome that just ended — surface boats/coins/chests would hang at the
        /// dive's ceiling, and dive jellyfish/pearls/exit girdaps would float on the open water
        /// after surfacing. Clear it all and pull <see cref="_nextZ"/> back so Update refills
        /// the track ahead as the new biome this same frame (leaving _nextZ alone after a
        /// release used to mean the first ~<see cref="_spawnAhead"/> meters of a dive had no
        /// pearl rows at all). Two rows of grace keep the first new row from materializing on
        /// top of the player.
        /// </summary>
        private void ResetTrackContent()
        {
            if (_pool == null)
                return;

            foreach (var go in _active)
                if (go != null)
                    _pool.Release(go);
            _active.Clear();

            if (_player != null)
                _nextZ = _player.position.z + _rowSpacing * 2f;
        }

        /// <summary>Warm instances per catalog prefab so the opening seconds never Instantiate.</summary>
        private void Prewarm()
        {
            if (_pool == null)
                return;

            if (_obstacles != null)
                foreach (var def in _obstacles.Obstacles)
                    if (def != null)
                        _pool.Prewarm(def.Prefab, 3);

            if (_collectibles != null)
                foreach (var def in _collectibles.Collectibles)
                    if (def != null)
                        _pool.Prewarm(def.Prefab, 12); // coins fill whole lanes at once

            if (_powerUps != null)
                foreach (var def in _powerUps.PowerUps)
                    if (def != null)
                        _pool.Prewarm(def.Prefab, 1);

            if (_chests != null)
                foreach (var def in _chests.Chests)
                    if (def != null)
                        _pool.Prewarm(def.Prefab, 1);

            _pool.Prewarm(_whirlpoolPrefab, 1);
        }

        private void Update()
        {
            if (_player == null || _pool == null)
                return;

            float z = _player.position.z;
            while (_nextZ < z + _spawnAhead)
            {
                SpawnRow(_nextZ);
                _nextZ += _rowSpacing;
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

        private void SpawnRow(float z)
        {
            if (_bonus != null && _bonus.IsActive)
            {
                SpawnUnderwaterRow(z);
                return;
            }

            // Rare whirlpool takes the whole row.
            if (_whirlpoolPrefab != null && Random.value < _whirlpoolChance)
            {
                Spawn(_whirlpoolPrefab, LaneX(1), _groundY, z);
                return;
            }

            int blockedLane = TrySpawnObstacle(z);
            if (blockedLane == AllLanesBlocked)
                return; // full-width obstacle owns the row

            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (lane == blockedLane)
                    continue;
                if (Random.value < _collectiblePerLaneChance)
                    SpawnPickup(RandomFrom(_collectibles?.Collectibles)?.Prefab, lane, z);
            }

            if (Random.value < _powerUpChance)
            {
                int lane = FreeLane(blockedLane);
                if (lane >= 0)
                    SpawnPickup(RandomFrom(_powerUps?.PowerUps)?.Prefab, lane, z);
            }

            // Rare treasure chest, rolled from the catalog so which chest appears is random too.
            if (_chests != null && Random.value < _chestChance)
            {
                var def = _chests.GetRandom();
                int lane = FreeLane(blockedLane);
                if (def != null && def.Prefab != null && lane >= 0)
                {
                    var go = Spawn(def.Prefab, LaneX(lane), _groundY, z);
                    if (go != null)
                        go.GetComponentInChildren<TreasureChest>()?.Configure(def);
                }
            }
        }

        /// <summary>
        /// Underwater bonus row: a coin/pearl gallery like before, but now with its own rare
        /// hazards, treasure chests, and the exit girdap — a real underwater lane, not just an
        /// obstacle-free surface lane.
        /// </summary>
        private void SpawnUnderwaterRow(float z)
        {
            // Rare exit whirlpool takes the whole row and ends the dive when reached.
            if (_exitWhirlpoolPrefab != null && Random.value < _exitWhirlpoolChance)
            {
                Spawn(_exitWhirlpoolPrefab, LaneX(1), _groundY, z);
                return;
            }

            int blockedLane = -1;
            if (_underwaterObstacles != null && Random.value < _underwaterObstacleChance)
            {
                var def = _underwaterObstacles.GetRandom();
                if (def != null && def.Prefab != null)
                {
                    if (def.LaneSpan >= LaneCount)
                    {
                        Spawn(def.Prefab, LaneX(1), _groundY, z);
                        return; // full-width hazard owns the row
                    }

                    blockedLane = Random.Range(0, LaneCount);
                    Spawn(def.Prefab, LaneX(blockedLane), _groundY, z);
                }
            }

            var pickups = (_underwaterCollectibles != null ? _underwaterCollectibles : _collectibles)?.Collectibles;
            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (lane == blockedLane)
                    continue;
                SpawnPickup(RandomFrom(pickups)?.Prefab, lane, z);
            }

            // Rare treasure chest during the dive too — its own chance so tuning the surface
            // rate never accidentally starves (or floods) the underwater one.
            if (_chests != null && Random.value < _underwaterChestChance)
            {
                var def = _chests.GetRandom();
                int lane = FreeLane(blockedLane);
                if (def != null && def.Prefab != null && lane >= 0)
                {
                    var go = Spawn(def.Prefab, LaneX(lane), _groundY, z);
                    if (go != null)
                        go.GetComponentInChildren<TreasureChest>()?.Configure(def);
                }
            }
        }

        /// <returns>The blocked lane index, -1 if none, or AllLanesBlocked for full width.</returns>
        private int TrySpawnObstacle(float z)
        {
            if (_obstacles == null || Random.value >= _obstacleChance)
                return -1;

            var def = _obstacles.GetRandom();
            if (def == null || def.Prefab == null)
                return -1;

            if (def.LaneSpan >= LaneCount)
            {
                Spawn(def.Prefab, LaneX(1), _groundY, z);
                return AllLanesBlocked;
            }

            int lane = Random.Range(0, LaneCount);
            Spawn(def.Prefab, LaneX(lane), _groundY, z);
            return lane;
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

                if (go.transform.position.z < playerZ - _despawnBehind)
                {
                    _pool.Release(go);
                    _active.RemoveAt(i);
                }
            }
        }

        private void SpawnPickup(GameObject prefab, int lane, float z)
        {
            if (prefab != null)
                Spawn(prefab, LaneX(lane), _pickupY, z);
        }

        private GameObject Spawn(GameObject prefab, float x, float y, float z)
        {
            var go = _pool.Get(prefab, new Vector3(x, y, z), Quaternion.identity);
            if (go != null)
                _active.Add(go);
            return go;
        }

        private float LaneX(int lane) => (lane - 1) * _laneDistance;

        private int FreeLane(int blockedLane)
        {
            if (blockedLane == AllLanesBlocked)
                return -1;

            int lane = Random.Range(0, LaneCount);
            if (lane == blockedLane)
                lane = (lane + 1) % LaneCount;
            return lane;
        }

        private static T RandomFrom<T>(IReadOnlyList<T> list) where T : class =>
            list != null && list.Count > 0 ? list[Random.Range(0, list.Count)] : null;
    }
}
