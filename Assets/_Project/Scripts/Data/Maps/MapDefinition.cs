using UnityEngine;
using UnityEngine.AddressableAssets;
using SurfAndSubmerge.Data.Ambient;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Data.Obstacles;

namespace SurfAndSubmerge.Data.Maps
{
    /// <summary>
    /// Authoring data for one map theme (Tropical Island, Pirate Bay, Ice Sea…): its unlock
    /// state plus everything that dresses the run scene — scenery, skybox, water, music and
    /// optional themed catalogs for obstacles and wildlife. Weather stays a separate layer:
    /// a map sets the stage, the weather system lights it.
    /// </summary>
    [CreateAssetMenu(fileName = "Map", menuName = "Surf & Submerge/Map")]
    public sealed class MapDefinition : ScriptableObject
    {
        [Tooltip("Stable unique id used in saves, e.g. \"tropical_island\". Never rename once shipped.")]
        public string Id;

        public string DisplayName;
        [TextArea] public string Description;

        [Tooltip("Thumbnail used in the map selection UI.")]
        public Sprite Icon;

        [Header("Progression")]
        [Tooltip("Starters are always unlocked and free.")]
        public bool IsStarter;

        [Min(0)] public int UnlockCost;

        [Header("Theme")]
        [Tooltip("Scenery root spawned once per run (islands, palms, wrecks, icebergs…).")]
        public GameObject EnvironmentPrefab;

        [Tooltip("Addressable scenery — preferred over EnvironmentPrefab when set: only the " +
                 "selected map's scenery lives in memory, loaded without blocking. Mark the " +
                 "prefab Addressable and drop it here.")]
        public AssetReferenceGameObject EnvironmentAddress;

        public Material Skybox;

        [Tooltip("Swapped onto the water plane renderer.")]
        public Material WaterMaterial;

        [Tooltip("Legacy single run loop, used only when the scene has no MusicDirector. Empty = keep whatever is playing.")]
        public AudioClip Music;

        [Header("Catalog overrides (optional — empty keeps the scene defaults)")]
        [Tooltip("Map-themed obstacle catalog (icebergs, shipwrecks…).")]
        public ObstacleDatabase ObstacleOverride;

        [Tooltip("Map-themed wildlife for the ambient life spawner.")]
        public AmbientCreatureDatabase CreatureOverride;

        [Tooltip("Map-themed soundscape (waves, birds, harbor…) for the ambience controller.")]
        public AmbienceProfile AmbienceOverride;

        [Tooltip("Map-themed adaptive songbook (day/night/storm/tsunami… tracks) for the music director.")]
        public MusicLibrary MusicOverride;
    }
}
