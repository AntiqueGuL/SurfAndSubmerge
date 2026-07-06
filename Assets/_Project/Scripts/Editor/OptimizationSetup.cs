using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurfAndSubmerge.Data.Ambient;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.Obstacles;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Treasure;
using SurfAndSubmerge.Systems.Optimization;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// One-click mobile optimization passes, each runnable alone or via Run All:
    /// GPU instancing on every material; LOD cull groups on all pooled catalog prefabs
    /// (obstacles, collectibles, power-ups, chests, creatures) so distant clutter stops
    /// rendering; static flags + an occlusion bake for hand-placed scene decor; mobile
    /// import settings (ASTC textures, streamed music / in-memory SFX); and the
    /// MemoryOptimizer wired into the open scene. Every pass is idempotent — re-running
    /// only touches what still needs changing.
    /// </summary>
    public static class OptimizationSetup
    {
        // Anything culled once it's smaller than this fraction of screen height.
        private const float CullScreenHeight = 0.015f;
        private const float StreamingClipSeconds = 8f; // longer clips stream from disk
        private const float MonoClipSeconds = 3f;      // one-shots this short go mono

        [MenuItem("Surf & Submerge/Optimize/Run All")]
        internal static void RunAll()
        {
            int materials = EnableGpuInstancing();
            int lods = AddLodCulling();
            var (textures, clips) = ApplyMobileImportSettings();
            bool memory = WireMemoryOptimizer();
            var (flagged, baked) = MarkStaticAndBakeOcclusion();

            AssetDatabase.SaveAssets();
            Debug.Log($"[OptimizationSetup] GPU instancing: {materials} material(s) | LOD cull: {lods} prefab(s) | " +
                      $"Mobile import: {textures} texture(s), {clips} clip(s) | MemoryOptimizer: {(memory ? "added" : "already present")} | " +
                      $"Static flags: {flagged} object(s), occlusion {(baked ? "baked" : "skipped")}.");
        }

        // ---------- GPU Instancing ----------

        [MenuItem("Surf & Submerge/Optimize/GPU Instancing (all materials)")]
        private static void RunGpuInstancing()
        {
            int changed = EnableGpuInstancing();
            AssetDatabase.SaveAssets();
            Debug.Log($"[OptimizationSetup] GPU instancing enabled on {changed} material(s).");
        }

        private static int EnableGpuInstancing()
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null || material.enableInstancing)
                    continue;

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                changed++;
            }

            return changed;
        }

        // ---------- LOD (cull groups on catalog prefabs) ----------

        [MenuItem("Surf & Submerge/Optimize/LOD culling (catalog prefabs)")]
        private static void RunLod()
        {
            int changed = AddLodCulling();
            AssetDatabase.SaveAssets();
            Debug.Log($"[OptimizationSetup] LOD cull group added to {changed} prefab(s).");
        }

        private static int AddLodCulling()
        {
            var prefabs = new HashSet<GameObject>();

            foreach (var db in LoadAll<ObstacleDatabase>())
                foreach (var def in db.Obstacles)
                    if (def != null) prefabs.Add(def.Prefab);

            foreach (var db in LoadAll<CollectibleDatabase>())
                foreach (var def in db.Collectibles)
                    if (def != null) prefabs.Add(def.Prefab);

            foreach (var db in LoadAll<PowerUpDatabase>())
                foreach (var def in db.PowerUps)
                    if (def != null) prefabs.Add(def.Prefab);

            foreach (var db in LoadAll<TreasureChestDatabase>())
                foreach (var def in db.Chests)
                    if (def != null) prefabs.Add(def.Prefab);

            foreach (var db in LoadAll<AmbientCreatureDatabase>())
                foreach (var def in db.Creatures)
                    if (def != null) prefabs.Add(def.Prefab);

            int changed = 0;
            foreach (var prefab in prefabs)
            {
                if (prefab == null)
                    continue;

                string path = AssetDatabase.GetAssetPath(prefab);
                if (string.IsNullOrEmpty(path))
                    continue; // scene object, not an asset

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponentInChildren<LODGroup>(true) != null)
                        continue; // already authored — leave it alone

                    var renderers = root.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length == 0)
                        continue;

                    // A single LOD that culls when tiny on screen: distant track clutter
                    // stops costing draw calls without needing low-poly variants yet.
                    var lodGroup = root.AddComponent<LODGroup>();
                    lodGroup.SetLODs(new[] { new LOD(CullScreenHeight, renderers) });
                    lodGroup.RecalculateBounds();

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return changed;
        }

        private static List<T> LoadAll<T>() where T : ScriptableObject
        {
            var results = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                    results.Add(asset);
            }
            return results;
        }

        // ---------- Static flags + occlusion bake ----------

        [MenuItem("Surf & Submerge/Optimize/Static flags + occlusion bake (open scene)")]
        private static void RunOcclusion()
        {
            var (flagged, baked) = MarkStaticAndBakeOcclusion();
            Debug.Log($"[OptimizationSetup] Static flags set on {flagged} object(s); occlusion {(baked ? "baked" : "skipped")}.");
        }

        private static (int flagged, bool baked) MarkStaticAndBakeOcclusion()
        {
            int flagged = 0;

            // Only pure decor gets flagged: mesh objects with no behaviours on themselves or
            // any parent. Spawned/pooled/moving content must never be static.
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var go = renderer.gameObject;
                if (!IsPureDecor(go))
                    continue;

                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                var wanted = flags | StaticEditorFlags.BatchingStatic |
                             StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
                if (wanted == flags)
                    continue;

                GameObjectUtility.SetStaticEditorFlags(go, wanted);
                flagged++;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (flagged > 0)
                EditorSceneManager.MarkSceneDirty(scene);

            // The bake needs a saved scene; it covers everything static, not just newly flagged.
            bool canBake = !string.IsNullOrEmpty(scene.path) && !StaticOcclusionCulling.isRunning;
            bool baked = false;
            if (canBake)
            {
                EditorSceneManager.SaveScene(scene);
                baked = StaticOcclusionCulling.Compute();
            }

            return (flagged, baked);
        }

        private static bool IsPureDecor(GameObject go)
        {
            foreach (var component in go.GetComponents<Component>())
            {
                bool structural = component is Transform || component is MeshFilter ||
                                  component is MeshRenderer || component is Collider;
                if (!structural)
                    return false;
            }

            // Any behaviour above it means it belongs to a moving/managed rig.
            return go.GetComponentInParent<MonoBehaviour>(true) == null;
        }

        // ---------- Mobile import settings (memory) ----------

        [MenuItem("Surf & Submerge/Optimize/Mobile import settings (textures + audio)")]
        private static void RunImportSettings()
        {
            var (textures, clips) = ApplyMobileImportSettings();
            Debug.Log($"[OptimizationSetup] Mobile import settings applied to {textures} texture(s) and {clips} audio clip(s).");
        }

        private static (int textures, int clips) ApplyMobileImportSettings()
        {
            int textures = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                    continue;

                bool dirty = false;

                // CPU-readable copies double a texture's memory; nothing here reads pixels at runtime.
                if (importer.isReadable)
                {
                    importer.isReadable = false;
                    dirty = true;
                }

                if (importer.maxTextureSize > 2048)
                {
                    importer.maxTextureSize = 2048;
                    dirty = true;
                }

                foreach (string platform in new[] { "Android", "iPhone" })
                {
                    var settings = importer.GetPlatformTextureSettings(platform);
                    if (settings.overridden && settings.format == TextureImporterFormat.ASTC_6x6)
                        continue;

                    settings.overridden = true;
                    settings.format = TextureImporterFormat.ASTC_6x6;
                    settings.maxTextureSize = Mathf.Min(importer.maxTextureSize, 2048);
                    importer.SetPlatformTextureSettings(settings);
                    dirty = true;
                }

                if (dirty)
                {
                    importer.SaveAndReimport();
                    textures++;
                }
            }

            int clips = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                    continue;

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;

                // Long beds (music, ambience loops) stream from disk instead of sitting
                // decompressed in RAM; short one-shots stay compressed in memory.
                bool stream = clip.length > StreamingClipSeconds;
                var settings = importer.defaultSampleSettings;
                var wantedLoad = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                float wantedQuality = stream ? 0.6f : 0.7f;
                bool wantedMono = clip.length <= MonoClipSeconds;

                bool dirty = settings.loadType != wantedLoad ||
                             settings.compressionFormat != AudioCompressionFormat.Vorbis ||
                             !Mathf.Approximately(settings.quality, wantedQuality) ||
                             importer.forceToMono != wantedMono;
                if (!dirty)
                    continue;

                settings.loadType = wantedLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = wantedQuality;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = wantedMono;
                importer.SaveAndReimport();
                clips++;
            }

            return (textures, clips);
        }

        // ---------- MemoryOptimizer scene wiring ----------

        [MenuItem("Surf & Submerge/Optimize/Memory optimizer (scene wiring)")]
        private static void RunMemoryWiring()
        {
            bool added = WireMemoryOptimizer();
            Debug.Log($"[OptimizationSetup] MemoryOptimizer {(added ? "added to the scene" : "already present")}.");
        }

        private static bool WireMemoryOptimizer()
        {
            if (Object.FindFirstObjectByType<MemoryOptimizer>(FindObjectsInactive.Include) != null)
                return false;

            var go = new GameObject("MemoryOptimizer");
            go.AddComponent<MemoryOptimizer>();
            Undo.RegisterCreatedObjectUndo(go, "Create MemoryOptimizer");
            EditorSceneManager.MarkSceneDirty(go.scene);
            return true;
        }
    }
}
