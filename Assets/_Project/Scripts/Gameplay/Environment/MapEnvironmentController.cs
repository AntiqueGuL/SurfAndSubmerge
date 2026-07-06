using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Maps;
using SurfAndSubmerge.Gameplay.Ambient;
using SurfAndSubmerge.Gameplay.Audio;
using SurfAndSubmerge.Gameplay.Track;

namespace SurfAndSubmerge.Gameplay.Environment
{
    /// <summary>
    /// Dresses the run scene as the selected map: spawns its scenery prefab, swaps the skybox
    /// and water material, starts its music and hands the themed catalogs to the spawners.
    /// Sun, ambient and fog stay owned by the weather system. Falls back to the first catalog
    /// entry so the scene works standalone, and re-applies live if the selection changes.
    /// </summary>
    public sealed class MapEnvironmentController : MonoBehaviour
    {
        [SerializeField] private MapDatabase _database;

        [Header("Scene hooks")]
        [Tooltip("Parent for the spawned scenery. Defaults to this transform.")]
        [SerializeField] private Transform _environmentRoot;

        [Tooltip("Water plane renderer whose material the map swaps.")]
        [SerializeField] private Renderer _waterRenderer;

        [SerializeField] private TrackSpawner _trackSpawner;
        [SerializeField] private AmbientLifeSpawner _ambientLife;
        [SerializeField] private AmbienceController _ambience;
        [SerializeField] private MusicDirector _music;

        private IMapService _maps;
        private GameObject _scenery;
        private AsyncOperationHandle<GameObject> _sceneryHandle;
        private string _appliedId;

        private void Start()
        {
            if (ServiceLocator.TryGet(out _maps))
                _maps.OnSelectionChanged += OnSelectionChanged;

            Apply(ResolveSelected());
        }

        private void OnDestroy()
        {
            if (_maps != null)
                _maps.OnSelectionChanged -= OnSelectionChanged;

            ReleaseScenery();
        }

        private void OnSelectionChanged(string id) =>
            Apply(_database != null ? _database.GetById(id) : null);

        private MapDefinition ResolveSelected()
        {
            if (_database == null)
            {
                Debug.LogError("[MapEnvironmentController] MapDatabase is not assigned.", this);
                return null;
            }

            if (_maps != null && !string.IsNullOrEmpty(_maps.SelectedId))
            {
                var def = _database.GetById(_maps.SelectedId);
                if (def != null)
                    return def;
            }

            return _database.Maps.Count > 0 ? _database.Maps[0] : null;
        }

        private void Apply(MapDefinition def)
        {
            if (def == null || def.Id == _appliedId)
                return;

            _appliedId = def.Id;

            ReleaseScenery();
            var parent = _environmentRoot != null ? _environmentRoot : transform;
            if (def.EnvironmentAddress != null && def.EnvironmentAddress.RuntimeKeyIsValid())
            {
                // Addressable path: only the selected map's scenery is ever resident, and it
                // streams in without blocking the frame.
                _sceneryHandle = def.EnvironmentAddress.InstantiateAsync(parent);
                var handle = _sceneryHandle;
                handle.Completed += h =>
                {
                    if (_sceneryHandle.Equals(handle))
                        _scenery = h.Status == AsyncOperationStatus.Succeeded ? h.Result : null;
                    else
                        Addressables.ReleaseInstance(h); // superseded by a newer map switch
                };
            }
            else if (def.EnvironmentPrefab != null)
            {
                _scenery = Instantiate(def.EnvironmentPrefab, parent);
            }

            // Ambient lighting is Flat (weather-owned), so no GI rebuild is needed for a new sky.
            if (def.Skybox != null)
                RenderSettings.skybox = def.Skybox;

            if (def.WaterMaterial != null && _waterRenderer != null)
                _waterRenderer.sharedMaterial = def.WaterMaterial;

            // The adaptive director owns music when present; the single-loop path is the
            // legacy fallback for scenes without one.
            if (_music != null)
                _music.OverrideLibrary(def.MusicOverride);
            else if (def.Music != null && ServiceLocator.TryGet<IAudioManager>(out var audio))
                audio.PlayMusic(def.Music);

            if (_trackSpawner != null)
                _trackSpawner.OverrideObstacles(def.ObstacleOverride);
            if (_ambientLife != null)
                _ambientLife.OverrideCreatures(def.CreatureOverride);
            if (_ambience != null)
                _ambience.OverrideProfile(def.AmbienceOverride);
        }

        /// <summary>
        /// Tears down the current scenery whichever way it was loaded. An in-flight
        /// addressable load isn't released here — its own Completed callback notices it was
        /// superseded and releases itself.
        /// </summary>
        private void ReleaseScenery()
        {
            if (_sceneryHandle.IsValid())
            {
                if (_sceneryHandle.IsDone)
                    Addressables.ReleaseInstance(_sceneryHandle); // also destroys the instance
                _sceneryHandle = default;
            }
            else if (_scenery != null)
            {
                Destroy(_scenery);
            }

            _scenery = null;
        }
    }
}
