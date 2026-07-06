using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// Cures the pink: the project ships the URP package but no pipeline asset was ever
    /// assigned, so it silently ran on Built-in and every URP material rendered magenta.
    /// This tool creates the URP renderer + pipeline assets (mobile-friendly defaults),
    /// assigns them as the project-wide default, converts every broken/Standard material to
    /// URP Lit (preserving color, texture and smoothness), builds a procedural ocean skybox,
    /// and fixes the Game scene's camera + ambient lighting. Idempotent — re-running only
    /// touches what's still wrong.
    /// </summary>
    public static class RenderPipelineSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererPath = SettingsFolder + "/URP_Renderer.asset";
        private const string PipelinePath = SettingsFolder + "/URP_Asset.asset";
        private const string SkyboxPath = "Assets/_Project/Prefabs/Gameplay/Materials/Skybox_Ocean.mat";
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Surf & Submerge/Setup/Render Pipeline (URP) + material repair")]
        private static void Setup() => Run();

        internal static void Run()
        {
            var pipeline = EnsurePipelineAssigned();
            int repaired = RepairMaterials();
            var skybox = EnsureSkybox();
            bool sceneFixed = FixGameSceneRendering(skybox);

            AssetDatabase.SaveAssets();
            Debug.Log($"[RenderPipelineSetup] URP active: {GraphicsSettings.defaultRenderPipeline != null} " +
                      $"({AssetDatabase.GetAssetPath(pipeline)}) | Materials repaired: {repaired} | " +
                      $"Skybox: {SkyboxPath} | Game scene lighting {(sceneFixed ? "updated" : "unchanged")}.");
        }

        // ---------- Pipeline asset ----------

        private static UniversalRenderPipelineAsset EnsurePipelineAssigned()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Settings");

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = false;              // mobile: bandwidth over range
                pipeline.msaaSampleCount = 4;              // cheap edge quality on tilers
                pipeline.shadowDistance = 60f;             // runner camera never looks far
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            // Project-wide default. Quality levels keep no per-level override (fileID 0),
            // so every level falls through to this asset.
            if (GraphicsSettings.defaultRenderPipeline != pipeline)
                GraphicsSettings.defaultRenderPipeline = pipeline;

            return pipeline;
        }

        // ---------- Materials ----------

        private static int RepairMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null)
            {
                Debug.LogError("[RenderPipelineSetup] URP Lit shader not found — is the URP package installed?");
                return 0;
            }

            int repaired = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null)
                    continue;

                if (!NeedsRepair(material.shader))
                    continue;

                // Salvage the authored look before the shader swap wipes the properties.
                Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor")
                    : material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
                Texture texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap")
                    : material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                float smoothness = material.HasProperty("_Smoothness") ? material.GetFloat("_Smoothness")
                    : material.HasProperty("_Glossiness") ? material.GetFloat("_Glossiness") : 0.35f;

                material.shader = lit;
                material.SetColor("_BaseColor", color);
                if (texture != null)
                    material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Smoothness", smoothness);

                EditorUtility.SetDirty(material);
                repaired++;
            }

            return repaired;
        }

        private static bool NeedsRepair(Shader shader) =>
            shader.name == "Standard" ||
            shader.name == "Hidden/InternalErrorShader" ||
            shader.name.StartsWith("Legacy Shaders/");

        // ---------- Skybox ----------

        private static Material EnsureSkybox()
        {
            var skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
            if (skybox != null)
                return skybox;

            // Skybox/Procedural is a built-in shader that URP renders natively.
            skybox = new Material(Shader.Find("Skybox/Procedural"));
            skybox.SetFloat("_SunSize", 0.045f);
            skybox.SetFloat("_AtmosphereThickness", 0.9f);
            skybox.SetColor("_SkyTint", new Color(0.45f, 0.7f, 0.95f));
            skybox.SetColor("_GroundColor", new Color(0.28f, 0.45f, 0.55f)); // sea at the horizon
            skybox.SetFloat("_Exposure", 1.25f);

            Directory.CreateDirectory(Path.GetDirectoryName(SkyboxPath)!);
            AssetDatabase.CreateAsset(skybox, SkyboxPath);
            return skybox;
        }

        // ---------- Scene lighting ----------

        private static bool FixGameSceneRendering(Material skybox)
        {
            if (!File.Exists(ScenePath))
                return false;

            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return false; // user cancelled the scene switch
                EditorSceneManager.OpenScene(ScenePath);
            }

            RenderSettings.skybox = skybox;
            // Editor-time defaults matching the Day profile; the weather system takes over in play.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.65f);

            var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera != null)
                camera.clearFlags = CameraClearFlags.Skybox; // fog still tints geometry; sky stays clean

            // Any renderer left with a missing material slot gets a visible gray instead of pink.
            var fallback = FallbackMaterial();
            int patched = 0;
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var materials = renderer.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && materials[i].shader != null && !NeedsRepair(materials[i].shader))
                        continue;
                    materials[i] = fallback;
                    dirty = true;
                }
                if (dirty)
                {
                    renderer.sharedMaterials = materials;
                    patched++;
                }
            }
            if (patched > 0)
                Debug.Log($"[RenderPipelineSetup] {patched} renderer(s) had broken material slots — patched with the fallback material.");

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            return true;
        }

        private static Material FallbackMaterial()
        {
            const string path = "Assets/_Project/Prefabs/Gameplay/Materials/Fallback_Gray.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.6f, 0.6f, 0.6f) };
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }
    }
}
