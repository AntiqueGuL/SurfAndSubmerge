using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Ambient;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.Obstacles;
using SurfAndSubmerge.Data.Treasure;
using SurfAndSubmerge.Data.Weather;
using SurfAndSubmerge.Gameplay.Ambient;
using SurfAndSubmerge.Gameplay.Bonus;
using SurfAndSubmerge.Gameplay.Cameras;
using SurfAndSubmerge.Gameplay.Obstacles;
using SurfAndSubmerge.Gameplay.Track;
using SurfAndSubmerge.Gameplay.Treasure;
using SurfAndSubmerge.Gameplay.Vfx;
using SurfAndSubmerge.Gameplay.Weather;
using Object = UnityEngine.Object;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// Dresses the underwater bonus with the content it was missing: a sandy sea floor swapped
    /// onto <see cref="WaterSurface"/> while diving, coral + seaweed (fed through the existing
    /// <see cref="AmbientLifeSpawner"/> as stationary Underwater-zone creatures), a light-shaft
    /// and reef fish school on <see cref="EnvironmentVfxController"/>, underwater-only obstacle
    /// hazards + a pearl-weighted pickup catalog + the exit girdap for <see cref="TrackSpawner"/>,
    /// and the treasure chest prefab the catalog was missing entirely. Idempotent, same
    /// convention as VfxSetup/ScenePolishSetup — re-running only fills gaps.
    /// </summary>
    public static class UnderwaterContentSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string DataRoot = "Assets/_Project/Data";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Gameplay";
        private const string MaterialFolder = PrefabFolder + "/Materials";
        private const string VfxFolder = "Assets/_Project/Prefabs/Vfx";

        [MenuItem("Surf & Submerge/Setup/Underwater Bonus (content + wiring)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            if (!OpenGameScene())
                return;

            BuildSeaLife();
            var lightShafts = BuildLightShafts();
            var fishSchool = BuildFishSchoolPrefab();
            var caustics = BuildCausticsPrefab();
            var fishParticles = BuildFishParticlesPrefab();
            var bubbles = BuildBubblesPrefab();
            WireEnvironmentVfx(lightShafts, fishSchool, caustics, fishParticles, bubbles);

            var underwaterObstacles = BuildUnderwaterObstacles();
            var underwaterCollectibles = BuildUnderwaterCollectibles();
            var exitWhirlpool = BuildExitWhirlpool();
            WireTrackSpawner(underwaterObstacles, underwaterCollectibles, exitWhirlpool);

            BuildTreasureChestPrefab();
            WireUnderwaterWeather();
            WireSeabed();
            BuildBloom();
            TuneUnderwaterBalance();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[UnderwaterContentSetup] Underwater bonus dressed: sea floor, coral/seaweed, light shafts, " +
                      "fish school, hazards, pearl-weighted pickups, exit girdap, treasure chest. Dive in to see it.");
        }

        private static bool OpenGameScene()
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath)
                return true;
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[UnderwaterContentSetup] Game scene not found — run 'Playable Game Scene (FULL setup)' first.");
                return false;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(ScenePath);
            return true;
        }

        // ==================== Coral + seaweed (fed through AmbientLifeSpawner) ====================

        private static void BuildSeaLife()
        {
            var coral = Creature("creature_coral", "Mercan", AmbientZone.Underwater, 1f, 2.5f, 7f, -4.4f, -4.2f,
                BuildCoralPrefab, speed: 0f, jitter: 0f, bobAmp: 0.03f, bobFreq: 0.15f, sway: 3f, swayFreq: 0.2f);
            var seaweed = Creature("creature_seaweed", "Yosun", AmbientZone.Underwater, 1f, 2f, 6.5f, -4.4f, -4.3f,
                BuildSeaweedPrefab, speed: 0f, jitter: 0f, bobAmp: 0.05f, bobFreq: 0.3f, sway: 12f, swayFreq: 0.5f);
            var tubeCoral = Creature("creature_coral_tube", "Boru Mercanı", AmbientZone.Underwater, 1f, 2.2f, 6.5f, -4.4f, -4.2f,
                BuildCoralTubePrefab, speed: 0f, jitter: 0f, bobAmp: 0.02f, bobFreq: 0.1f, sway: 1.5f, swayFreq: 0.15f);
            var brainCoral = Creature("creature_coral_brain", "Beyin Mercanı", AmbientZone.Underwater, 1f, 2.8f, 7.5f, -4.45f, -4.3f,
                BuildCoralBrainPrefab, speed: 0f, jitter: 0f, bobAmp: 0f, bobFreq: 0.1f, sway: 0f, swayFreq: 0.1f);
            var reefCluster = Creature("creature_reef_cluster", "Resif Kümesi", AmbientZone.Underwater, 3.5f, 1.8f, 3.8f, -4.5f, -4.3f,
                BuildReefClusterPrefab, speed: 0f, jitter: 0f, bobAmp: 0f, bobFreq: 0.1f, sway: 2f, swayFreq: 0.15f);
            var anemone = Creature("creature_sea_anemone", "Deniz Şakayığı", AmbientZone.Underwater, 2f, 1.4f, 3.4f, -4.5f, -4.3f,
                BuildSeaAnemonePrefab, speed: 0f, jitter: 0f, bobAmp: 0f, bobFreq: 0.1f, sway: 10f, swayFreq: 0.7f);

            var db = Asset<AmbientCreatureDatabase>(DataRoot + "/Ambient/AmbientCreatureDatabase.asset");
            AppendMissingToArray(db, "_creatures", new Object[] { coral, seaweed, tubeCoral, brainCoral, reefCluster, anemone });
            EditorUtility.SetDirty(db);
        }

        private static AmbientCreatureDefinition Creature(string id, string display, AmbientZone zones,
            float weight, float minSide, float maxSide, float minHeight, float maxHeight,
            System.Func<GameObject> buildPrefab, float speed, float jitter, float bobAmp, float bobFreq,
            float sway, float swayFreq)
        {
            var def = Asset<AmbientCreatureDefinition>($"{DataRoot}/Ambient/{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = display;
                d.Zones = zones;
                d.SpawnWeight = weight;
                d.MinSideOffset = minSide;
                d.MaxSideOffset = maxSide;
                d.MinHeight = minHeight;
                d.MaxHeight = maxHeight;
            });

            if (def.Prefab == null)
            {
                var prefab = buildPrefab();

                var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                try
                {
                    var motion = root.GetComponent<AmbientCreatureMotion>();
                    var so = new SerializedObject(motion);
                    so.FindProperty("_speed").floatValue = speed;
                    so.FindProperty("_speedJitter").floatValue = jitter;
                    so.FindProperty("_bobAmplitude").floatValue = bobAmp;
                    so.FindProperty("_bobFrequency").floatValue = bobFreq;
                    so.FindProperty("_swayAngle").floatValue = sway;
                    so.FindProperty("_swayFrequency").floatValue = swayFreq;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, AssetDatabase.GetAssetPath(prefab));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }

                def.Prefab = prefab;
                EditorUtility.SetDirty(def);
            }

            return def;
        }

        private static GameObject CreatureRoot(string name, out GameObject existing)
        {
            existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");
            if (existing != null)
                return null;

            var root = new GameObject(name);
            root.AddComponent<AmbientCreatureMotion>();
            return root;
        }

        private static GameObject BuildCoralPrefab()
        {
            var root = CreatureRoot("Creature_Coral", out var existing);
            if (root == null) return existing;

            var orange = Mat("Creature_Coral_Orange", new Color(1f, 0.42f, 0.3f), 0.3f);
            var purple = Mat("Creature_Coral_Purple", new Color(0.7f, 0.4f, 0.85f), 0.3f);

            Part(root, PrimitiveType.Cylinder, "Branch_0", new Vector3(-0.15f, 0.25f, 0f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0f, 0f, 12f), orange);
            Part(root, PrimitiveType.Cylinder, "Branch_1", new Vector3(0.1f, 0.3f, 0.05f), new Vector3(0.1f, 0.35f, 0.1f), new Vector3(0f, 0f, -8f), orange);
            Part(root, PrimitiveType.Cylinder, "Branch_2", new Vector3(0f, 0.4f, -0.1f), new Vector3(0.09f, 0.4f, 0.09f), new Vector3(6f, 0f, 0f), purple);
            Part(root, PrimitiveType.Sphere, "Tip_0", new Vector3(-0.2f, 0.5f, 0f), new Vector3(0.16f, 0.16f, 0.16f), Vector3.zero, orange);
            Part(root, PrimitiveType.Sphere, "Tip_1", new Vector3(0.14f, 0.62f, 0.08f), new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero, orange);
            Part(root, PrimitiveType.Sphere, "Base", Vector3.zero, new Vector3(0.4f, 0.18f, 0.4f), Vector3.zero, purple);

            root.transform.localScale = Vector3.one * 3f; // a reef feature, not an ankle-height pebble
            return SavePrefab(root, $"{PrefabFolder}/Creature_Coral.prefab");
        }

        private static GameObject BuildSeaweedPrefab()
        {
            var root = CreatureRoot("Creature_Seaweed", out var existing);
            if (root == null) return existing;

            var green = Mat("Creature_Seaweed", new Color(0.2f, 0.55f, 0.3f), 0.25f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.18f;
                float height = 1.2f + i * 0.25f;
                Part(root, PrimitiveType.Cylinder, $"Blade_{i}",
                    new Vector3(x, height * 0.5f, 0f), new Vector3(0.05f, height * 0.5f, 0.05f), Vector3.zero, green);
            }

            root.transform.localScale = Vector3.one * 2.5f;
            return SavePrefab(root, $"{PrefabFolder}/Creature_Seaweed.prefab");
        }

        /// <summary>Cluster of vertical pipes with a dark opening on top — the reef's "organ pipe" coral.</summary>
        private static GameObject BuildCoralTubePrefab()
        {
            var root = CreatureRoot("Creature_CoralTube", out var existing);
            if (root == null) return existing;

            var pink = Mat("Creature_CoralTube_Pink", new Color(1f, 0.45f, 0.55f), 0.35f);
            var dark = Mat("Creature_CoralTube_Opening", new Color(0.15f, 0.05f, 0.08f), 0.1f);

            var offsets = new[] { (-0.16f, 0.5f), (-0.02f, 0.65f), (0.14f, 0.42f), (0.28f, 0.58f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                var (x, height) = offsets[i];
                Part(root, PrimitiveType.Cylinder, $"Tube_{i}",
                    new Vector3(x, height * 0.5f, 0f), new Vector3(0.1f, height * 0.5f, 0.1f), Vector3.zero, pink);
                Part(root, PrimitiveType.Sphere, $"Opening_{i}",
                    new Vector3(x, height, 0f), new Vector3(0.09f, 0.03f, 0.09f), Vector3.zero, dark);
            }

            root.transform.localScale = Vector3.one * 3f;
            return SavePrefab(root, $"{PrefabFolder}/Creature_CoralTube.prefab");
        }

        /// <summary>A big lumpy dome standing in for brain coral's maze-like folds — the reef's boulder coral.</summary>
        private static GameObject BuildCoralBrainPrefab()
        {
            var root = CreatureRoot("Creature_CoralBrain", out var existing);
            if (root == null) return existing;

            var mat = Mat("Creature_CoralBrain", new Color(0.75f, 0.35f, 0.7f), 0.25f);

            Part(root, PrimitiveType.Sphere, "Dome", new Vector3(0f, 0.32f, 0f), new Vector3(0.65f, 0.4f, 0.65f), Vector3.zero, mat);
            Part(root, PrimitiveType.Sphere, "Bulge_0", new Vector3(0.18f, 0.48f, 0.1f), new Vector3(0.3f, 0.22f, 0.3f), Vector3.zero, mat);
            Part(root, PrimitiveType.Sphere, "Bulge_1", new Vector3(-0.16f, 0.44f, -0.12f), new Vector3(0.26f, 0.2f, 0.26f), Vector3.zero, mat);

            root.transform.localScale = Vector3.one * 3.2f;
            return SavePrefab(root, $"{PrefabFolder}/Creature_CoralBrain.prefab");
        }

        /// <summary>
        /// A single spawn that reads as a whole reef wall segment — several branch corals, a
        /// boulder, and kelp grouped together — instead of one lonely piece. The reference art's
        /// density comes from clumps like this repeating along the track, not from isolated
        /// creatures spaced 20m apart.
        /// </summary>
        private static GameObject BuildReefClusterPrefab()
        {
            var root = CreatureRoot("Creature_ReefCluster", out var existing);
            if (root == null) return existing;

            var coral1 = Mat("Creature_Coral_Orange", new Color(1f, 0.35f, 0.25f), 0.3f);
            var coral2 = Mat("Creature_Coral_Purple", new Color(0.75f, 0.3f, 0.9f), 0.3f);
            var boulder = Mat("Creature_CoralBrain", new Color(0.75f, 0.35f, 0.7f), 0.25f);
            var kelp = Mat("Creature_Seaweed", new Color(0.2f, 0.55f, 0.3f), 0.25f);

            // Boulder anchor.
            Part(root, PrimitiveType.Sphere, "Boulder", new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.42f, 0.7f), Vector3.zero, boulder);

            // A few branch clusters at varied heights around the boulder.
            Part(root, PrimitiveType.Cylinder, "Branch_0", new Vector3(-0.35f, 0.4f, 0.1f), new Vector3(0.1f, 0.45f, 0.1f), new Vector3(0f, 0f, 15f), coral1);
            Part(root, PrimitiveType.Sphere, "Branch_0_Tip", new Vector3(-0.48f, 0.7f, 0.12f), new Vector3(0.16f, 0.16f, 0.16f), Vector3.zero, coral1);
            Part(root, PrimitiveType.Cylinder, "Branch_1", new Vector3(0.32f, 0.5f, -0.15f), new Vector3(0.09f, 0.55f, 0.09f), new Vector3(0f, 0f, -10f), coral2);
            Part(root, PrimitiveType.Sphere, "Branch_1_Tip", new Vector3(0.42f, 0.9f, -0.17f), new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero, coral2);
            Part(root, PrimitiveType.Cylinder, "Branch_2", new Vector3(0f, 0.55f, 0.35f), new Vector3(0.08f, 0.5f, 0.08f), new Vector3(6f, 0f, 4f), coral1);

            // Kelp fronds trailing up from behind the boulder.
            for (int i = 0; i < 3; i++)
            {
                float x = 0.1f + i * 0.16f;
                float height = 1.6f + i * 0.3f;
                Part(root, PrimitiveType.Cylinder, $"Kelp_{i}",
                    new Vector3(x, height * 0.5f, -0.3f), new Vector3(0.05f, height * 0.5f, 0.05f), Vector3.zero, kelp);
            }

            root.transform.localScale = Vector3.one * 3.5f;
            return SavePrefab(root, $"{PrefabFolder}/Creature_ReefCluster.prefab");
        }

        /// <summary>A fan of tapered fronds radiating from a low base — the reef's anemone clump.</summary>
        private static GameObject BuildSeaAnemonePrefab()
        {
            var root = CreatureRoot("Creature_SeaAnemone", out var existing);
            if (root == null) return existing;

            var body = Mat("Creature_SeaAnemone", new Color(0.95f, 0.2f, 0.5f), 0.4f);
            var tip = Mat("Creature_SeaAnemone_Tip", new Color(1f, 0.75f, 0.85f), 0.5f);

            Part(root, PrimitiveType.Sphere, "Base", new Vector3(0f, 0.08f, 0f), new Vector3(0.5f, 0.16f, 0.5f), Vector3.zero, body);

            const int frondCount = 9;
            for (int i = 0; i < frondCount; i++)
            {
                float angle = i * (360f / frondCount) + Random.Range(-8f, 8f);
                float tilt = Random.Range(18f, 32f);
                float height = Random.Range(0.55f, 0.85f);
                var euler = new Vector3(tilt, angle, 0f);
                var rot = Quaternion.Euler(euler);

                Part(root, PrimitiveType.Cylinder, $"Frond_{i}", rot * new Vector3(0f, height * 0.5f, 0f),
                    new Vector3(0.045f, height * 0.5f, 0.045f), euler, body);
                Part(root, PrimitiveType.Sphere, $"Frond_{i}_Tip", rot * new Vector3(0f, height, 0f),
                    new Vector3(0.07f, 0.07f, 0.07f), Vector3.zero, tip);
            }

            root.transform.localScale = Vector3.one * 2.2f;
            return SavePrefab(root, $"{PrefabFolder}/Creature_SeaAnemone.prefab");
        }

        // ==================== Light shafts + fish school (EnvironmentVfxController features) ====================

        private static GameObject BuildLightShafts()
        {
            string path = VfxFolder + "/Vfx_LightShafts.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var mat = AdditiveMaterial(VfxFolder + "/VfxLightShaft.mat", LightShaftTexture());

            var root = new GameObject("Vfx_LightShafts");
            int count = Random.Range(4, 6);
            for (int i = 0; i < count; i++)
            {
                var localPos = new Vector3(Random.Range(-2.8f, 2.8f), 6f, 3f + i * 4f + Random.Range(-1.5f, 1.5f));
                var localScale = new Vector3(Random.Range(1.4f, 2.6f), Random.Range(9f, 15f), 1f);
                Beam(root.transform, $"Beam_{i}", localPos, localScale, Random.Range(-16f, 16f), mat);
            }

            return SavePrefab(root, path);
        }

        private static void Beam(Transform parent, string name, Vector3 localPos, Vector3 localScale, float tiltZ, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            // Cull Off on the material means facing direction no longer matters, so a random
            // yaw is safe and breaks up the "identical beams" look.
            go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), tiltZ);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var scroll = go.AddComponent<ScrollingQuad>();
            var so = new SerializedObject(scroll);
            so.FindProperty("_speed").vector2Value = new Vector2(0f, Random.Range(0.03f, 0.08f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// A URP-Unlit material configured for additive, double-sided, unshadowed glow — the
        /// mobile-cheap stand-in for volumetric light/caustics used throughout this file. Reused
        /// by both the light shafts and the seabed caustics so there is one place that knows how
        /// to make a quad "glow" instead of just alpha-blend.
        /// </summary>
        private static Material AdditiveMaterial(string path, Texture2D texture)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                // Upgrades an older placeholder (e.g. the original Sprites/Default) in place —
                // otherwise the properties below would silently no-op on a shader that doesn't have them.
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white); // some templates default this to black
            mat.SetFloat("_Surface", 1f); // Transparent
            // URP Lit/Unlit's own enum: 0 Alpha, 1 Premultiply, 2 Additive, 3 Multiply. The
            // original bug used 1 (Premultiply) by mistake, which resolves to a OneMinusSrcColor
            // dest blend — dark when fed a non-premultiplied white texture. Don't also hand-set
            // _SrcBlend/_DstBlend: URP's ShaderGUI recomputes them from _Surface/_Blend on every
            // save/reimport regardless, so setting them here just fights that (verified below,
            // not assumed).
            mat.SetFloat("_Blend", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            VerifyAdditiveBlend(mat);
            return mat;
        }

        /// <summary>
        /// Reads the properties back from the saved asset instead of trusting what was just set.
        /// URP's own Lit/Unlit ShaderGUI recomputes SrcBlend/DstBlend from _Surface + _Blend on
        /// save/reimport — the original bug was using _Blend=1 (Premultiply, not Additive as
        /// assumed), which resolves to a OneMinusSrcColor dest blend that goes dark when fed a
        /// raw (non-premultiplied) white texture. _Blend=2 correctly resolves to an
        /// alpha-scaled additive (Src=SrcAlpha, Dst=One) or plain (Src=One, Dst=One) — both are
        /// valid, so this only asserts the one invariant that actually matters (DstBlend == One,
        /// meaning the pass accumulates onto the framebuffer instead of replacing it) rather than
        /// fighting whichever variant the ShaderGUI computed.
        /// </summary>
        private static void VerifyAdditiveBlend(Material mat)
        {
            int src = mat.GetInt("_SrcBlend");
            int dst = mat.GetInt("_DstBlend");
            int cull = mat.GetInt("_Cull");
            bool additive = dst == (int)UnityEngine.Rendering.BlendMode.One;
            bool cullOff = cull == (int)UnityEngine.Rendering.CullMode.Off;

            if (additive && cullOff)
                Debug.Log($"[UnderwaterContentSetup] {mat.name}: additive confirmed (Src={src}, Dst=One) + Cull Off.");
            else
                Debug.LogWarning($"[UnderwaterContentSetup] {mat.name}: NOT additive after save " +
                                  $"(Src={src}, Dst={dst}, Cull={cull}) — check _Surface/_Blend on this shader.");
        }

        /// <summary>Soft vertical band, bright near the top (the surface) fading out toward the depths.</summary>
        private static Texture2D LightShaftTexture()
        {
            const string path = VfxFolder + "/LightShaft.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int w = 64, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 bottom .. 1 top
                float fade = Mathf.SmoothStep(0f, 1f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs(x / (float)(w - 1) - 0.5f) * 2f;
                    float edge = Mathf.Clamp01(1f - u * u);
                    tex.SetPixel(x, y, new Color(0.85f, 0.95f, 1f, fade * edge * 0.35f));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static GameObject BuildFishSchoolPrefab()
        {
            string path = $"{PrefabFolder}/Vfx_FishSchool.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var root = new GameObject("Vfx_FishSchool");
            root.AddComponent<FishSchool>();

            var body = Mat("Creature_ReefFish", new Color(1f, 0.65f, 0.2f), 0.6f);
            var fin = Mat("Creature_ReefFish_Fin", new Color(1f, 0.8f, 0.3f), 0.6f);

            for (int i = 0; i < 8; i++)
            {
                var fish = new GameObject($"Fish_{i}");
                fish.transform.SetParent(root.transform, false);
                fish.transform.localPosition = new Vector3(
                    Random.Range(-2.5f, 2.5f), Random.Range(-1f, 1f), Random.Range(0f, 18f));
                fish.transform.localRotation = Quaternion.Euler(0f, Random.Range(-15f, 15f), 0f);

                Part(fish.transform, PrimitiveType.Capsule, "Body", Vector3.zero,
                    new Vector3(0.12f, 0.12f, 0.28f), new Vector3(90f, 0f, 0f), body);
                Part(fish.transform, PrimitiveType.Cube, "Tail", new Vector3(0f, 0f, -0.18f),
                    new Vector3(0.02f, 0.14f, 0.12f), Vector3.zero, fin);
            }

            return SavePrefab(root, path);
        }

        /// <summary>
        /// A real camera-parented ParticleSystem drifting a small blue/yellow shoal
        /// horizontally across the view — a screen-space complement to the world-anchored
        /// <see cref="FishSchool"/> above (its own reef pocket further down the track), both
        /// underwater-bonus only.
        /// </summary>
        private static GameObject BuildFishParticlesPrefab()
        {
            string path = VfxFolder + "/Vfx_FishParticles.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var mat = ParticleAlphaMaterial(VfxFolder + "/VfxFishParticle.mat", FishParticleTexture());

            var root = new GameObject("Vfx_FishParticles");
            var ps = root.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false; // EnvironmentVfxController.Show() starts/stops it
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = 0f; // motion comes from Velocity Over Lifetime below
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startColor = Color.white;
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 2.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(-2f, 0f, 6f);
            shape.scale = new Vector3(1f, 2.5f, 4f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f)
                });
            color.color = fade;

            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return SavePrefab(root, path);
        }

        /// <summary>Small billboard sprite: a blue tapered body with a yellow tail flare.</summary>
        private static Texture2D FishParticleTexture()
        {
            const string path = VfxFolder + "/FishParticle.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var blue = new Color(0.15f, 0.4f, 0.85f);
            var yellow = new Color(1f, 0.85f, 0.15f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1) * 2f - 1f; // -1 (bottom) .. 1 (top)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1); // 0 head .. 1 tail

                    float bodyHalf = Mathf.Lerp(0.42f, 0.08f, Mathf.SmoothStep(0f, 1f, u));
                    float tailHalf = Mathf.Lerp(0.08f, 0.38f, Mathf.InverseLerp(0.72f, 1f, u));
                    bool inBody = u < 0.72f && Mathf.Abs(v) < bodyHalf;
                    bool inTail = u >= 0.72f && Mathf.Abs(v) < tailHalf;

                    if (!inBody && !inTail)
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                        continue;
                    }

                    float edge = inBody ? bodyHalf - Mathf.Abs(v) : tailHalf - Mathf.Abs(v);
                    var c = inBody ? blue : yellow;
                    c.a = Mathf.Clamp01(edge * 14f);
                    tex.SetPixel(x, y, c);
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Camera-parented ParticleSystem of small bubbles drifting up past the lens. Named
        /// "DiveBubbles", not "Vfx_Bubbles" — VfxSetup.cs already owns that exact path/name for
        /// its own wide, world-space ambient bubble field (rig-parented, 10x24 units), which
        /// would otherwise collide on this path and short-circuit this method's own build (and,
        /// since <see cref="EnvironmentVfxController._bubbles"/> was already wired to that one,
        /// silently keep using it instead of this one).
        /// </summary>
        private static GameObject BuildBubblesPrefab()
        {
            string path = VfxFolder + "/Vfx_DiveBubbles.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var mat = ParticleAlphaMaterial(VfxFolder + "/VfxDiveBubble.mat", BubbleTexture());

            var root = new GameObject("Vfx_DiveBubbles");
            var ps = root.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor = Color.white;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = ps.emission;
            emission.rateOverTime = 6f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.5f, 0.2f, 3f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.y = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); // gentle drift, not a dead-straight rise

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.4f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.2f),
                    new GradientAlphaKey(0.6f, 0.8f), new GradientAlphaKey(0f, 1f)
                });
            color.color = fade;

            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            return SavePrefab(root, path);
        }

        /// <summary>Small glassy circle: a bright rim with a faint tinted interior, not a solid dot.</summary>
        private static Texture2D BubbleTexture()
        {
            const string path = VfxFolder + "/DiveBubble.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1) * 2f - 1f;
                    float v = y / (float)(size - 1) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    float rim = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) * 6f);
                    float fill = Mathf.Clamp01(1f - r) * 0.15f;
                    float fadeOut = Mathf.Clamp01(1f - Mathf.Max(0f, r - 1f) * 8f);
                    float alpha = Mathf.Clamp01(rim + fill) * fadeOut;

                    tex.SetPixel(x, y, new Color(0.85f, 0.97f, 1f, alpha));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Alpha-blended material for actual ParticleSystem renderers (fish particles, bubbles)
        /// — the URP particle shader, not the plain-quad Unlit <see cref="AdditiveMaterial"/>
        /// uses, because this one reads per-particle vertex color/alpha (Color Over Lifetime)
        /// instead of rendering every particle at one flat opaque tint.
        /// </summary>
        private static Material ParticleAlphaMaterial(string path, Texture2D texture)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("[UnderwaterContentSetup] Particles/Unlit shader not found; falling back to " +
                                  "plain Unlit (particles will render at a flat tint, no per-particle fade).");
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f); // Alpha
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>
        /// Two large overlapping quads laid flat just above the seabed, each scrolling a
        /// seamless caustic texture at its own speed/direction (<see cref="ScrollingQuad"/>) —
        /// two independent additive layers read as a much busier shimmer than one ever could,
        /// without needing a shader that samples the texture twice.
        /// </summary>
        private static GameObject BuildCausticsPrefab()
        {
            string path = VfxFolder + "/Vfx_Caustics.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var mat = AdditiveMaterial(VfxFolder + "/VfxCaustic.mat", CausticTexture());

            var root = new GameObject("Vfx_Caustics");
            CausticLayer(root.transform, "Layer_A", new Vector2(0.06f, 0.03f), tiling: 3f);
            CausticLayer(root.transform, "Layer_B", new Vector2(-0.04f, 0.07f), tiling: 4.5f);

            void CausticLayer(Transform parent, string name, Vector2 speed, float tiling)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                // The seabed's own wave amplitude while diving is up to ~0.03 (WaterSurface's
                // _seabedAmplitudeScale), so sitting at 0.02 risked poking through the crests —
                // clear it with margin instead.
                go.transform.localPosition = new Vector3(0f, 0.08f, 10f);
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // flat, facing up
                go.transform.localScale = new Vector3(16f, 30f, 1f);
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;

                var scroll = go.AddComponent<ScrollingQuad>();
                var so = new SerializedObject(scroll);
                so.FindProperty("_speed").vector2Value = speed;
                so.FindProperty("_tiling").vector2Value = Vector2.one * tiling;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return SavePrefab(root, path);
        }

        /// <summary>Seamless light-net pattern — additive-blended, it reads as shimmering caustics.</summary>
        private static Texture2D CausticTexture()
        {
            const string path = VfxFolder + "/Caustic.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int size = 256;

            // Integer frequencies only, so Noise(x, y) == Noise(x + size, y) == Noise(x, y + size)
            // exactly (sin/cos have period 2*pi) — the PNG tiles with zero seam. Verified below,
            // not assumed.
            float Noise(float x, float y)
            {
                float u = x * 2f * Mathf.PI / size;
                float v = y * 2f * Mathf.PI / size;
                float n1 = Mathf.Sin(u * 5f + Mathf.Sin(v * 3f)) * Mathf.Sin(v * 4f + Mathf.Sin(u * 2f));
                float n2 = Mathf.Sin((u + v) * 3f) * Mathf.Sin((u - v) * 4f);
                return Mathf.Abs(n1) * 0.6f + Mathf.Abs(n2) * 0.4f;
            }

            bool seamlessX = Mathf.Approximately(Noise(0f, 40f), Noise(size, 40f));
            bool seamlessY = Mathf.Approximately(Noise(40f, 0f), Noise(40f, size));
            if (!seamlessX || !seamlessY)
                Debug.LogWarning($"[UnderwaterContentSetup] Caustic texture is NOT seamless (X:{seamlessX} Y:{seamlessY}).");
            else
                Debug.Log("[UnderwaterContentSetup] Caustic texture verified seamless/tileable.");

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float bright = Mathf.SmoothStep(0.45f, 1f, Noise(x, y));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, bright * 0.75f));
                }
            }

            tex.wrapMode = TextureWrapMode.Repeat;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void WireEnvironmentVfx(GameObject lightShaftsPrefab, GameObject fishSchoolPrefab, GameObject causticsPrefab,
            GameObject fishParticlesPrefab, GameObject bubblesPrefab)
        {
            var environment = Object.FindFirstObjectByType<EnvironmentVfxController>(FindObjectsInactive.Include);
            if (environment == null)
                return;

            var so = new SerializedObject(environment);
            AssignFeature(so, "_lightShafts", lightShaftsPrefab, environment.transform, new Vector3(0f, 0.5f, 12f), Vector3.one);
            AssignFeature(so, "_fishSchool", fishSchoolPrefab, environment.transform, new Vector3(3f, -1.5f, 10f), Vector3.one);
            AssignFeature(so, "_caustics", causticsPrefab, environment.transform, Vector3.zero, Vector3.one);

            // Camera-parented, not the environment rig — these two need to read as fixed
            // screen-space ambiance (crossing the view / drifting past the lens) rather than
            // sitting at a spot in world space the player runs toward and past.
            var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera != null)
            {
                AssignFeature(so, "_fishParticles", fishParticlesPrefab, camera.transform, new Vector3(0f, -0.3f, 0f), Vector3.one);
                // force: true — VfxSetup.cs already wired a generic, rig-parented bubble field
                // into this same slot; replace it with the camera-parented, viewpoint-tight one.
                AssignFeature(so, "_bubbles", bubblesPrefab, camera.transform, new Vector3(0f, -1.3f, 0f), Vector3.one, force: true);
            }
            else
            {
                Debug.LogWarning("[UnderwaterContentSetup] No Camera found in scene — fish particles/bubbles not wired.");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignFeature(SerializedObject serialized, string property,
            GameObject prefab, Transform parent, Vector3 localPos, Vector3 localScale, bool force = false)
        {
            var slot = serialized.FindProperty(property);
            if (prefab == null || (slot.objectReferenceValue != null && !force))
                return;

            // Force path: replaces an already-wired instance (e.g. VfxSetup's generic
            // world-space bubble field) instead of leaving it as an orphaned, no-longer
            // referenced child under the rig.
            if (slot.objectReferenceValue is GameObject previous && previous != null)
                Object.DestroyImmediate(previous);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPos;
            instance.transform.localScale = localScale;
            slot.objectReferenceValue = instance;
        }

        // ==================== Underwater obstacles ====================

        private static ObstacleDatabase BuildUnderwaterObstacles()
        {
            var urchinMat = Mat("Obstacle_Urchin", new Color(0.35f, 0.15f, 0.45f), 0.3f);
            var jellyMat = Mat("Obstacle_JellySwarm", new Color(0.85f, 0.4f, 0.85f), 0.7f);

            var urchin = ObstacleDef("obstacle_uw_urchin", "Deniz Kirpisi", ObstacleClear.Jump, 1);
            var jelly = ObstacleDef("obstacle_uw_jelly_swarm", "Denizanası Sürüsü", ObstacleClear.Slide, 1);

            LinkUnderwaterObstacle(urchin, "Obstacle_UwUrchin",
                new Vector3(1f, 0.9f, 1f), new Vector3(0f, 0.4f, 0f), t => BuildUrchinVisual(t, urchinMat));
            LinkUnderwaterObstacle(jelly, "Obstacle_UwJellySwarm",
                new Vector3(1.4f, 1f, 0.8f), new Vector3(0f, 1.3f, 0f), t => BuildJellySwarmVisual(t, jellyMat));

            var db = Asset<ObstacleDatabase>(DataRoot + "/Obstacles/UnderwaterObstacleDatabase.asset");
            AppendMissingToArray(db, "_obstacles", new Object[] { urchin, jelly });
            EditorUtility.SetDirty(db);
            return db;
        }

        private static ObstacleDefinition ObstacleDef(string id, string display, ObstacleClear clear, int span) =>
            Asset<ObstacleDefinition>($"{DataRoot}/Obstacles/{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = display;
                d.ClearMethods = clear;
                d.LaneSpan = span;
                d.Damage = 1;
                d.IsUnderwater = true;
            });

        private static void LinkUnderwaterObstacle(ObstacleDefinition def, string name,
            Vector3 colliderSize, Vector3 colliderCenter, System.Action<Transform> buildVisual)
        {
            if (def.Prefab != null)
                return;

            string path = $"{PrefabFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                var root = new GameObject(name);
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = colliderSize;
                box.center = colliderCenter;
                root.AddComponent<Obstacle>().Configure(def);
                buildVisual(root.transform);
                prefab = SavePrefab(root, path);
            }

            def.Prefab = prefab;
            EditorUtility.SetDirty(def);
        }

        private static void BuildUrchinVisual(Transform root, Material mat)
        {
            Part(root, PrimitiveType.Sphere, "Core", new Vector3(0f, 0.35f, 0f), new Vector3(0.5f, 0.35f, 0.5f), Vector3.zero, mat);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                var dir = new Vector3(Mathf.Cos(angle), 0.4f, Mathf.Sin(angle));
                Part(root, PrimitiveType.Cube, $"Spike_{i}",
                    new Vector3(dir.x * 0.3f, 0.5f, dir.z * 0.3f),
                    new Vector3(0.04f, 0.35f, 0.04f),
                    new Vector3(Mathf.Sin(angle) * 40f, 0f, Mathf.Cos(angle) * -40f),
                    mat);
            }
        }

        private static void BuildJellySwarmVisual(Transform root, Material mat)
        {
            float[] xs = { -0.5f, 0f, 0.5f };
            for (int i = 0; i < xs.Length; i++)
            {
                var bellPos = new Vector3(xs[i], 1.3f, 0f);
                Part(root, PrimitiveType.Sphere, $"Bell_{i}", bellPos, new Vector3(0.35f, 0.3f, 0.35f), Vector3.zero, mat);
                for (int t = 0; t < 3; t++)
                {
                    float a = t * Mathf.PI * 2f / 3f;
                    Part(root, PrimitiveType.Cube, $"Tentacle_{i}_{t}",
                        bellPos + new Vector3(Mathf.Cos(a) * 0.1f, -0.35f, Mathf.Sin(a) * 0.1f),
                        new Vector3(0.04f, 0.35f, 0.04f), Vector3.zero, mat);
                }
            }
        }

        // ==================== Underwater pickups + exit girdap ====================

        private static CollectibleDatabase BuildUnderwaterCollectibles()
        {
            var db = Asset<CollectibleDatabase>(DataRoot + "/Collectibles/UnderwaterCollectibleDatabase.asset");
            if (db.Collectibles == null || db.Collectibles.Count == 0)
            {
                var pearl = AssetDatabase.LoadAssetAtPath<CollectibleDefinition>(DataRoot + "/Collectibles/collectible_pearl.asset");
                var shell = AssetDatabase.LoadAssetAtPath<CollectibleDefinition>(DataRoot + "/Collectibles/collectible_shell.asset");

                var list = new List<Object>();
                if (pearl != null) { list.Add(pearl); list.Add(pearl); list.Add(pearl); } // pearls read as the dive's reward, not a coincidence
                if (shell != null) list.Add(shell);

                if (list.Count > 0)
                    SetObjectArray(db, "_collectibles", list);
            }
            EditorUtility.SetDirty(db);
            return db;
        }

        private static GameObject BuildExitWhirlpool()
        {
            string path = $"{PrefabFolder}/Whirlpool_Exit.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var root = new GameObject("Whirlpool_Exit");
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.6f, 2f, 2.6f);
            box.center = new Vector3(0f, 1f, 0f);

            var trigger = root.AddComponent<WhirlpoolTrigger>();
            var so = new SerializedObject(trigger);
            so.FindProperty("_kind").enumValueIndex = (int)WhirlpoolTrigger.Kind.Exit;
            so.ApplyModifiedPropertiesWithoutUndo();

            Visual(PrimitiveType.Cylinder, root.transform, "Visual",
                new Vector3(0f, 0.03f, 0f), new Vector3(2.6f, 0.05f, 2.6f),
                Mat("Whirlpool_Exit", new Color(0.95f, 0.6f, 0.15f), 0.8f));

            return SavePrefab(root, path);
        }

        private static void WireTrackSpawner(ObstacleDatabase underwaterObstacles,
            CollectibleDatabase underwaterCollectibles, GameObject exitWhirlpool)
        {
            var spawner = Object.FindFirstObjectByType<TrackSpawner>(FindObjectsInactive.Include);
            if (spawner == null)
                return;

            // The base game setup never wired this at all — chests (surface and underwater
            // alike) have never been able to spawn.
            var chests = AssetDatabase.LoadAssetAtPath<TreasureChestDatabase>(DataRoot + "/Treasure/TreasureChestDatabase.asset");

            var so = new SerializedObject(spawner);
            SetIfEmpty(so, "_chests", chests);
            SetIfEmpty(so, "_underwaterObstacles", underwaterObstacles);
            SetIfEmpty(so, "_underwaterCollectibles", underwaterCollectibles);
            SetIfEmpty(so, "_exitWhirlpoolPrefab", exitWhirlpool);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetIfEmpty(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p.objectReferenceValue == null)
                p.objectReferenceValue = value;
        }

        // ==================== Treasure chest ====================

        private static void BuildTreasureChestPrefab()
        {
            var chest = AssetDatabase.LoadAssetAtPath<TreasureChestDefinition>(DataRoot + "/Treasure/chest_mystery.asset");
            if (chest == null || chest.Prefab != null)
                return;

            string path = $"{PrefabFolder}/TreasureChest_Mystery.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                var root = new GameObject("TreasureChest_Mystery");
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(1f, 1f, 0.8f);
                box.center = new Vector3(0f, 0.5f, 0f);
                root.AddComponent<TreasureChest>();

                var wood = Mat("TreasureChest_Wood", new Color(0.4f, 0.25f, 0.12f));
                var gold = Mat("TreasureChest_Gold", new Color(1f, 0.82f, 0.2f), 0.85f);

                Part(root.transform, PrimitiveType.Cube, "Base", new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.55f, 0.7f), Vector3.zero, wood);
                Part(root.transform, PrimitiveType.Cube, "Lid", new Vector3(0f, 0.62f, -0.05f), new Vector3(0.92f, 0.25f, 0.72f), new Vector3(-12f, 0f, 0f), wood);
                Part(root.transform, PrimitiveType.Cube, "Band", new Vector3(0f, 0.3f, 0f), new Vector3(0.94f, 0.1f, 0.74f), Vector3.zero, gold);
                Part(root.transform, PrimitiveType.Sphere, "Latch", new Vector3(0f, 0.55f, 0.36f), new Vector3(0.14f, 0.14f, 0.1f), Vector3.zero, gold);

                prefab = SavePrefab(root, path);
            }

            var so = new SerializedObject(chest);
            so.FindProperty("_prefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(chest);
        }

        // ==================== Underwater fog/lighting ====================

        private static void WireUnderwaterWeather()
        {
            var weather = Object.FindFirstObjectByType<WeatherSystem>(FindObjectsInactive.Include);
            if (weather == null)
                return;

            var so = new SerializedObject(weather);
            var slot = so.FindProperty("_underwaterProfile");
            if (slot.objectReferenceValue == null)
                slot.objectReferenceValue = BuildUnderwaterWeatherProfile();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static WeatherProfile BuildUnderwaterWeatherProfile() =>
            Asset<WeatherProfile>(DataRoot + "/Weather/Weather_Underwater.asset", p =>
            {
                p.SunColor = new Color(0.4f, 0.75f, 0.8f);
                p.SunIntensity = 0.35f;
                p.SunEuler = new Vector3(70f, -30f, 0f);
                p.AmbientColor = new Color(0.05f, 0.25f, 0.3f);
                p.FogEnabled = true;
                p.FogColor = new Color(0.02f, 0.2f, 0.28f);
                p.FogDensity = 0.05f;
                p.RainIntensity = 0f;
                p.BlendDuration = 1.2f;
            });

        // ==================== Bloom ====================

        /// <summary>
        /// A single global Volume with a Bloom override, driven at runtime by
        /// <see cref="UnderwaterBloomController"/> to strengthen while diving. HDR stayed off
        /// (mobile bandwidth), so the threshold is tuned low enough to still catch the additive
        /// god-ray/caustic highlights in LDR instead of the true-overbright range HDR would allow.
        /// </summary>
        private static void BuildBloom()
        {
            var profile = Asset<VolumeProfile>(DataRoot + "/Vfx/BloomProfile.asset");
            profile.components.RemoveAll(c => c == null); // self-heal a prior run's un-persisted override
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(false);
                // Add() only appends to the in-memory components list; without this the override
                // never becomes a sub-asset of the profile and reloads/serializes it back to a
                // null (fileID: 0) entry, silently reading back as "no overrides".
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }

            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0f; // UnderwaterBloomController drives this live; starts at the surface value
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.6f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = false; // mobile: skip the extra filtering pass
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);

            if (AssetDatabase.GetAssetPath(bloom) != AssetDatabase.GetAssetPath(profile))
                Debug.LogError("[UnderwaterContentSetup] Bloom override failed to save as a sub-asset of BloomProfile.");

            var existingVolume = Object.FindFirstObjectByType<Volume>(FindObjectsInactive.Include);
            var volumeGo = existingVolume != null ? existingVolume.gameObject : SceneRoot("UnderwaterBloomVolume");
            var volume = existingVolume != null ? existingVolume : volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.weight = 1f;
            if (volume.sharedProfile == null)
                volume.sharedProfile = profile;

            if (volumeGo.GetComponent<UnderwaterBloomController>() == null)
                volumeGo.AddComponent<UnderwaterBloomController>();

            EnableCameraPostProcessing();
            EnsurePostProcessData();
            VerifyBloomCoverage(volume);
        }

        private static void EnableCameraPostProcessing()
        {
            var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (camera == null)
                return;

            var additional = camera.GetUniversalAdditionalCameraData();
            if (!additional.renderPostProcessing)
            {
                additional.renderPostProcessing = true;
                EditorUtility.SetDirty(camera);
            }
        }

        /// <summary>
        /// Without this, post-processing (Bloom included) never renders no matter how correct
        /// the Volume/Camera setup is — confirmed by reading URP_Renderer.asset directly and
        /// finding postProcessData empty. RenderPipelineSetup built the renderer but never filled
        /// this field.
        /// </summary>
        private static void EnsurePostProcessData()
        {
            const string rendererPath = "Assets/_Project/Settings/URP_Renderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                Debug.LogWarning("[UnderwaterContentSetup] URP_Renderer.asset not found — run Render Pipeline setup first.");
                return;
            }

            if (renderer.postProcessData != null)
                return; // already assigned — don't clobber a deliberate choice

            var guids = AssetDatabase.FindAssets("t:PostProcessData");
            if (guids.Length == 0)
            {
                Debug.LogWarning("[UnderwaterContentSetup] No PostProcessData asset found in the project or packages — " +
                                 "Bloom (and all post-processing) cannot render without one.");
                return;
            }

            var data = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(guids[0]));
            renderer.postProcessData = data;
            EditorUtility.SetDirty(renderer);
            Debug.Log($"[UnderwaterContentSetup] Assigned {AssetDatabase.GetAssetPath(data)} to URP_Renderer.postProcessData " +
                      "— it was empty, which silently disables all post-processing regardless of Volume/Camera settings.");
        }

        /// <summary>Confirms Is Global is on and the camera's volume layer mask actually includes this Volume's layer — not assumed.</summary>
        private static void VerifyBloomCoverage(Volume volume)
        {
            var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            var additionalData = camera != null ? camera.GetUniversalAdditionalCameraData() : null;
            bool layerMatches = additionalData != null
                && (additionalData.volumeLayerMask.value & (1 << volume.gameObject.layer)) != 0;

            if (volume.isGlobal && layerMatches)
            {
                Debug.Log($"[UnderwaterContentSetup] Bloom Volume verified: Is Global on, camera's volume layer mask " +
                          $"includes layer '{LayerMask.LayerToName(volume.gameObject.layer)}'.");
            }
            else
            {
                Debug.LogWarning($"[UnderwaterContentSetup] Bloom Volume coverage problem — IsGlobal={volume.isGlobal}, " +
                                  $"layerMatches={layerMatches} (volume layer={volume.gameObject.layer}, " +
                                  $"camera volumeLayerMask={(additionalData != null ? additionalData.volumeLayerMask.value : -1)}).");
            }
        }

        private static GameObject SceneRoot(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                    return root;
            return new GameObject(name);
        }

        // ==================== Sea floor ====================

        private static void WireSeabed()
        {
            var mat = BuildSeabedMaterial();
            foreach (var water in Object.FindObjectsByType<WaterSurface>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(water);
                var slot = so.FindProperty("_seabedMaterial");
                if (slot.objectReferenceValue == null)
                    slot.objectReferenceValue = mat;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Material BuildSeabedMaterial()
        {
            string path = MaterialFolder + "/Water_Seabed.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            mat = new Material(shader) { color = new Color(0.78f, 0.68f, 0.45f) };
            mat.SetTexture("_BaseMap", SeabedTexture());
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", 0.1f); // sand, not glossy water
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Tileable mottled sand — soft tan noise with darker pebble speckles.</summary>
        private static Texture2D SeabedTexture()
        {
            const string path = MaterialFolder + "/SeabedSand.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(7);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * 2f * Mathf.PI / size;
                    float v = y * 2f * Mathf.PI / size;
                    float n = Mathf.Sin(u * 5f) * Mathf.Sin(v * 6f) + 0.5f * Mathf.Sin(u * 11f - v * 3f);
                    float shade = Mathf.InverseLerp(-1.5f, 1.5f, n);
                    var sand = Color.Lerp(new Color(0.62f, 0.52f, 0.34f), new Color(0.85f, 0.76f, 0.55f), shade);

                    // Sparse darker speckles read as pebbles/shell grit.
                    if (rng.NextDouble() < 0.02)
                        sand = Color.Lerp(sand, new Color(0.35f, 0.3f, 0.22f), 0.6f);

                    tex.SetPixel(x, y, sand);
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ==================== Balance tuning ====================

        /// <summary>
        /// First-pass placement/atmosphere numbers turned out too sparse and too subtle in an
        /// actual playtest (coral/seaweed read as distant horizon dots, fog barely tinted the
        /// sky, a short dive could easily never roll a chest or an exit girdap at all). A later
        /// pass then pushed the atmosphere toward a dark, murky deep-sea look — but the intended
        /// mood (per reference art) is a bright, sunlit tropical lagoon, not an abyss, so the
        /// fog/ambient/sun here now aim for vivid turquoise instead of gloom. A third pass found
        /// the creatures really were spawning (confirmed in the Hierarchy) but were tiny,
        /// isolated placeholder pieces that never read as a reef — this round scales them up and
        /// adds a dense multi-piece cluster prefab so a single spawn reads as a reef wall
        /// segment. Unlike the rest of this file, these are deliberately force-applied on every
        /// run — they are balance/mood values nobody has hand-tuned yet, not references to
        /// preserve.
        /// </summary>
        private static void TuneUnderwaterBalance()
        {
            Retune("creature_coral", minSide: 1.5f, maxSide: 3.5f, weight: 2.5f);
            Retune("creature_seaweed", minSide: 1.3f, maxSide: 3.2f, weight: 2.5f);
            Retune("creature_coral_tube", minSide: 1.4f, maxSide: 3.4f, weight: 2f);
            Retune("creature_coral_brain", minSide: 1.6f, maxSide: 3.6f, weight: 1.6f);
            Retune("creature_reef_cluster", minSide: 1.8f, maxSide: 3.8f, weight: 3.5f);
            Retune("creature_sea_anemone", minSide: 1.4f, maxSide: 3.4f, weight: 2f);

            RetuneScale("Creature_Coral", 3f);
            RetuneScale("Creature_Seaweed", 2.5f);
            RetuneScale("Creature_CoralTube", 3f);
            RetuneScale("Creature_CoralBrain", 3.2f);
            RetuneScale("Creature_ReefCluster", 3.5f);
            RetuneScale("Creature_SeaAnemone", 2.2f);
            RetuneScale("Vfx_FishSchool", 1.8f); // bigger fish + a wider spread, both scale with the root
            RetuneLightShafts();
            RetuneCaustics();

            var weather = AssetDatabase.LoadAssetAtPath<WeatherProfile>(DataRoot + "/Weather/Weather_Underwater.asset");
            if (weather != null)
            {
                weather.SunColor = new Color(0.6f, 0.9f, 0.95f);
                weather.SunIntensity = 0.55f;
                weather.AmbientColor = DepthColor;
                weather.FogColor = DepthColor;
                weather.FogDensity = 0.09f;
                EditorUtility.SetDirty(weather);
            }

            var spawner = Object.FindFirstObjectByType<TrackSpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                var so = new SerializedObject(spawner);
                so.FindProperty("_exitWhirlpoolChance").floatValue = 0.09f;
                so.FindProperty("_underwaterChestChance").floatValue = 0.07f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Individual creature definitions were already tuned above, but AmbientLifeSpawner's
            // own cadence was still at its untouched code defaults (max 8 alive, one roll every
            // 20 units on a single coin-flipped side) — that, not the per-creature weights, was
            // why the reef read as sparse dots instead of the reference art's continuous walls.
            var lifeSpawner = Object.FindFirstObjectByType<AmbientLifeSpawner>(FindObjectsInactive.Include);
            if (lifeSpawner != null)
            {
                var so = new SerializedObject(lifeSpawner);
                so.FindProperty("_maxAlive").intValue = 22;
                so.FindProperty("_spawnInterval").floatValue = 9f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            RetuneFishSchoolColors();
            RetuneColor("Creature_Coral_Orange", new Color(1f, 0.35f, 0.25f));
            RetuneColor("Creature_Coral_Purple", new Color(0.75f, 0.3f, 0.9f));

            var camera = Object.FindFirstObjectByType<CameraDirector>(FindObjectsInactive.Include);
            if (camera != null)
            {
                var camSo = new SerializedObject(camera);
                camSo.FindProperty("_underwaterBackground").colorValue = DepthColor;
                camSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// The depth tone (RGB 8,55,100) — a darker, more saturated blue than the earlier
        /// 15,90,140 pass, for a moodier "vast depth" read against the reference art. Shared by
        /// fog, ambient, and the camera background so they read as one wash instead of three
        /// slightly different blues.
        /// </summary>
        private static readonly Color DepthColor = new(8f / 255f, 55f / 255f, 100f / 255f);

        private static void Retune(string creatureId, float minSide, float maxSide, float weight)
        {
            var def = AssetDatabase.LoadAssetAtPath<AmbientCreatureDefinition>($"{DataRoot}/Ambient/{creatureId}.asset");
            if (def == null)
                return;

            def.MinSideOffset = minSide;
            def.MaxSideOffset = maxSide;
            def.SpawnWeight = weight;
            EditorUtility.SetDirty(def);
        }

        /// <summary>Blue/yellow tang palette instead of the original orange — reads as a real reef school.</summary>
        private static void RetuneFishSchoolColors()
        {
            RetuneColor("Creature_ReefFish", new Color(0.15f, 0.35f, 0.75f));
            RetuneColor("Creature_ReefFish_Fin", new Color(1f, 0.85f, 0.15f));
        }

        private static void RetuneColor(string materialName, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{materialName}.mat");
            if (mat == null)
                return;

            mat.color = color;
            EditorUtility.SetDirty(mat);
        }

        /// <summary>Forces a prefab's root scale — children keep their local transforms, so the whole thing grows together.</summary>
        private static void RetuneScale(string prefabName, float scale)
        {
            string path = $"{PrefabFolder}/{prefabName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                return;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.transform.localScale = Vector3.one * scale;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Upgrades an already-built Vfx_LightShafts prefab in place: forces the shared material
        /// to the additive shader (BuildLightShafts's own upgrade path never runs once the
        /// prefab already exists) and adds the scroll component + a fresh random tilt/scale to
        /// any beam that doesn't have one yet, so pre-existing installs catch up to a fresh one.
        /// </summary>
        private static void RetuneLightShafts()
        {
            string texPath = VfxFolder + "/LightShaft.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            AdditiveMaterial(VfxFolder + "/VfxLightShaft.mat", texture);

            string prefabPath = VfxFolder + "/Vfx_LightShafts.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                return;

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                foreach (Transform beam in root.transform)
                {
                    if (beam.GetComponent<ScrollingQuad>() != null)
                        continue;

                    var scroll = beam.gameObject.AddComponent<ScrollingQuad>();
                    var so = new SerializedObject(scroll);
                    so.FindProperty("_speed").vector2Value = new Vector2(0f, Random.Range(0.03f, 0.08f));
                    so.ApplyModifiedPropertiesWithoutUndo();

                    beam.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), beam.localRotation.eulerAngles.z);
                    changed = true;
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Same idea as <see cref="RetuneLightShafts"/> — BuildCausticsPrefab's own upgrade path
        /// never runs once Vfx_Caustics.prefab already exists, so a pre-existing install would
        /// otherwise keep the broken material and the too-low (z-fighting-prone) layer height forever.
        /// </summary>
        private static void RetuneCaustics()
        {
            // Force-regenerate: CausticTexture() only builds fresh when the PNG is missing, so a
            // pre-existing install (this one included) would otherwise keep the dimmer, earlier
            // shimmer forever instead of picking up the brighter contrast tuned in below.
            AssetDatabase.DeleteAsset(VfxFolder + "/Caustic.png");
            AdditiveMaterial(VfxFolder + "/VfxCaustic.mat", CausticTexture());

            string prefabPath = VfxFolder + "/Vfx_Caustics.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                return;

            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                foreach (Transform layer in root.transform)
                {
                    if (Mathf.Approximately(layer.localPosition.y, 0.08f))
                        continue;

                    var p = layer.localPosition;
                    p.y = 0.08f;
                    layer.localPosition = p;
                    changed = true;
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ==================== Shared plumbing (mirrors PlayableSceneSetup/ScenePolishSetup) ====================

        private static T Asset<T>(string path, System.Action<T> init = null) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetObjectArray(Object target, string prop, IReadOnlyList<Object> items)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(prop);
            array.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Adds any candidate not already present, keeping existing entries untouched.</summary>
        private static void AppendMissingToArray(Object target, string prop, IReadOnlyList<Object> candidates)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(prop);

            var existing = new HashSet<Object>();
            for (int i = 0; i < array.arraySize; i++)
                existing.Add(array.GetArrayElementAtIndex(i).objectReferenceValue);

            foreach (var candidate in candidates)
            {
                if (candidate == null || existing.Contains(candidate))
                    continue;

                int index = array.arraySize;
                array.arraySize++;
                array.GetArrayElementAtIndex(index).objectReferenceValue = candidate;
                existing.Add(candidate);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material Mat(string name, Color color, float smoothness = 0.35f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            mat = new Material(shader) { color = color };
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name,
            Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // cosmetic only
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Primitive without its collider — pure visual child, parented directly under a root GameObject.</summary>
        private static GameObject Part(GameObject root, PrimitiveType type, string name,
            Vector3 pos, Vector3 scale, Vector3 euler, Material mat) => Part(root.transform, type, name, pos, scale, euler, mat);

        private static GameObject Visual(PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 localScale, Material mat) => Part(parent, type, name, localPos, localScale, Vector3.zero, mat);

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
