using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Vfx;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Gameplay.Vfx;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// One-click VFX setup that needs no art: procedurally builds every placeholder particle
    /// prefab (splashes, fireworks, foam wake, sun glitter, neon, plankton, bubbles) plus a
    /// generated soft-dot particle texture and a rainbow-arc quad, creates the VfxLibrary,
    /// drops GameplayVfx + EnvironmentVfxController into the open scene, and puts the
    /// BoardWake on the player rig. Idempotent — existing prefabs, library rows and scene
    /// wiring you already touched are preserved; only gaps are filled. Replace any prefab
    /// with real art later without touching code.
    /// </summary>
    public static class VfxSetup
    {
        private const string PrefabRoot = "Assets/_Project/Prefabs";
        private const string VfxFolder = PrefabRoot + "/Vfx";
        private const string DataFolder = "Assets/_Project/Data/Vfx";
        private const string LibraryPath = DataFolder + "/VfxLibrary.asset";
        private const string ParticleMatPath = VfxFolder + "/VfxParticle.mat";
        private const string RainbowMatPath = VfxFolder + "/VfxRainbow.mat";
        private const string SoftDotTexPath = VfxFolder + "/SoftDot.png";
        private const string RainbowTexPath = VfxFolder + "/RainbowArc.png";
        private const string FallbackScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Surf & Submerge/Setup/Vfx (prefabs + scene wiring)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            EnsureFolders();
            var mat = ParticleMaterial();

            var splashSmall = BuildSplash("Vfx_Splash_Small", mat, count: 14, minSpeed: 2.5f, maxSpeed: 4.5f, maxSize: 0.22f);
            var splashBig = BuildSplash("Vfx_Splash_Big", mat, count: 40, minSpeed: 4.5f, maxSpeed: 8f, maxSize: 0.38f);
            var splashCrash = BuildSplash("Vfx_Splash_Crash", mat, count: 60, minSpeed: 6f, maxSpeed: 11f, maxSize: 0.5f);
            var fireworks = BuildFireworks(mat);
            var foam = BuildFoamWake(mat);
            var sunGlitter = BuildSunGlitter(mat);
            var neon = BuildNeon(mat);
            var plankton = BuildPlankton(mat);
            var bubbles = BuildBubbles(mat);
            var rainbow = BuildRainbow();

            var library = CreateOrUpdateLibrary(splashSmall, splashBig, splashCrash, fireworks);
            WireScene(library, foam, sunGlitter, neon, plankton, bubbles, rainbow);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            Debug.Log($"[VfxSetup] Library: {LibraryPath} | Prefabs in {VfxFolder} | Scene wired " +
                      "(GameplayVfx + EnvironmentVfxController + BoardWake on the player). " +
                      "Placeholders — swap any prefab for real art whenever it's ready.",
                library);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(PrefabRoot))
                AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
            if (!AssetDatabase.IsValidFolder(VfxFolder))
                AssetDatabase.CreateFolder(PrefabRoot, "Vfx");
            if (!AssetDatabase.IsValidFolder(DataFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Vfx");
        }

        // ---------- Shared assets ----------

        private static Material ParticleMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
            if (mat != null)
                return mat;

            // Sprites/Default: vertex-colored, transparent, works in built-in RP and URP alike.
            mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoftDotTexture() };
            AssetDatabase.CreateAsset(mat, ParticleMatPath);
            return mat;
        }

        /// <summary>Radial soft dot — turns the default hard quad into a passable droplet/spark.</summary>
        private static Texture2D SoftDotTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftDotTexPath);
            if (existing != null)
                return existing;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float a = Mathf.Clamp01(1f - r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            return SaveTexture(tex, SoftDotTexPath);
        }

        /// <summary>Seven-band arc over a transparent sky, drawn pixel by pixel.</summary>
        private static Texture2D RainbowTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(RainbowTexPath);
            if (existing != null)
                return existing;

            Color[] bands =
            {
                new(1f, 0.2f, 0.2f), new(1f, 0.55f, 0.15f), new(1f, 0.95f, 0.25f),
                new(0.3f, 0.9f, 0.35f), new(0.25f, 0.6f, 1f), new(0.35f, 0.35f, 0.95f),
                new(0.65f, 0.35f, 0.95f),
            };

            const int width = 512, height = 256;
            const float outer = 244f, bandWidth = 11f;
            var center = new Vector2(width * 0.5f, 0f);

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), center);
                    float depth = (outer - r) / bandWidth; // 0 at the outer edge, grows inward
                    int band = Mathf.FloorToInt(depth);

                    if (band < 0 || band >= bands.Length)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Soft band borders + a fade toward the horizon line.
                    float inBand = depth - band;
                    float edge = Mathf.Clamp01(Mathf.Min(inBand, 1f - inBand) * 4f);
                    float horizon = Mathf.Clamp01(y / 24f);
                    var c = bands[band];
                    c.a = 0.45f * edge * horizon;
                    tex.SetPixel(x, y, c);
                }
            }

            return SaveTexture(tex, RainbowTexPath);
        }

        private static Texture2D SaveTexture(Texture2D tex, string path)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- Particle prefab builders (skipped when the asset already exists) ----------

        private static GameObject BuildSplash(string name, Material mat, int count, float minSpeed, float maxSpeed, float maxSize)
        {
            string path = $"{VfxFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject(name, mat, out var go);

            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(maxSize * 0.4f, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.95f, 1f), Color.white);
            main.gravityModifier = 1.4f;
            main.maxParticles = count + 8;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (float)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.25f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // spray upward

            FadeOut(ps, Color.white);
            return SavePrefab(go, path);
        }

        private static GameObject BuildFireworks(Material mat)
        {
            string path = VfxFolder + "/Vfx_Fireworks.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_Fireworks", mat, out var go);

            var main = ps.main;
            main.duration = 2f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.25f, 0.85f));
            main.gravityModifier = 0.35f;
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90f) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var trails = ps.trails;
            trails.enabled = true;
            trails.dieWithParticles = true;
            trails.lifetime = 0.25f;
            go.GetComponent<ParticleSystemRenderer>().trailMaterial = mat;

            FadeOut(ps, Color.white);
            return SavePrefab(go, path);
        }

        private static GameObject BuildFoamWake(Material mat)
        {
            string path = VfxFolder + "/Vfx_FoamWake.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_FoamWake", mat, out var go);

            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World; // foam stays behind on the water
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
            main.startColor = new Color(1f, 1f, 1f, 0.85f);
            main.maxParticles = 256;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 1f; // BoardWake drives the multiplier by state/speed

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            FadeOut(ps, Color.white);
            return SavePrefab(go, path);
        }

        private static GameObject BuildSunGlitter(Material mat)
        {
            string path = VfxFolder + "/Vfx_SunGlitter.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_SunGlitter", mat, out var go);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.98f, 0.85f), new Color(1f, 0.9f, 0.6f));
            main.maxParticles = 256;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 0.05f, 42f); // a carpet of sparkles on the water

            Twinkle(ps, Color.white);
            return SavePrefab(go, path);
        }

        private static GameObject BuildNeon(Material mat)
        {
            string path = VfxFolder + "/Vfx_Neon.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_Neon", mat, out var go);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.2f, 0.9f), new Color(0.2f, 0.9f, 1f));
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14f, 4f, 30f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;

            FadeOut(ps, Color.white);

            // Two colored point lights sell the synthwave look even where particles are sparse.
            NewNeonLight(go.transform, "NeonLight_Magenta", new Color(1f, 0.2f, 0.9f), new Vector3(-4f, 2.5f, 8f));
            NewNeonLight(go.transform, "NeonLight_Cyan", new Color(0.2f, 0.9f, 1f), new Vector3(4f, 2.5f, 16f));

            return SavePrefab(go, path);
        }

        private static void NewNeonLight(Transform parent, string name, Color color, Vector3 localPos)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = localPos;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 2.2f;
            light.range = 18f;
        }

        private static GameObject BuildPlankton(Material mat)
        {
            string path = VfxFolder + "/Vfx_Plankton.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_Plankton", mat, out var go);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 1f, 0.8f), new Color(0.5f, 0.95f, 1f));
            main.maxParticles = 256;

            var emission = ps.emission;
            emission.rateOverTime = 30f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 2.5f, 40f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.15f;
            noise.frequency = 0.3f;

            Twinkle(ps, Color.white); // slow glow-pulse in and out
            return SavePrefab(go, path);
        }

        private static GameObject BuildBubbles(Material mat)
        {
            string path = VfxFolder + "/Vfx_Bubbles.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var ps = NewParticleObject("Vfx_Bubbles", mat, out var go);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new Color(0.75f, 0.92f, 1f, 0.6f);
            main.gravityModifier = -0.18f; // negative gravity: bubbles rise
            main.maxParticles = 256;

            var emission = ps.emission;
            emission.rateOverTime = 18f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(10f, 1f, 24f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f; // wobbly rise
            noise.frequency = 0.6f;

            FadeOut(ps, Color.white);
            return SavePrefab(go, path);
        }

        private static GameObject BuildRainbow()
        {
            string path = VfxFolder + "/Vfx_Rainbow.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(RainbowMatPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = RainbowTexture() };
                AssetDatabase.CreateAsset(mat, RainbowMatPath);
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Vfx_Rainbow";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            return SavePrefab(go, path);
        }

        // ---------- Builder plumbing ----------

        private static ParticleSystem NewParticleObject(string name, Material mat, out GameObject go)
        {
            go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

            var main = ps.main;
            main.playOnAwake = true; // pooled reuse restarts the show on re-activation

            return ps;
        }

        /// <summary>Alpha holds, then dies over the last stretch of each particle's life.</summary>
        private static void FadeOut(ParticleSystem ps, Color color)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = BuildGradient(color,
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
        }

        /// <summary>Alpha swells in and back out — sparkle/glow-pulse for glitter and plankton.</summary>
        private static void Twinkle(ParticleSystem ps, Color color)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = BuildGradient(color,
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        }

        private static ParticleSystem.MinMaxGradient BuildGradient(Color color, GradientAlphaKey[] alphaKeys)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                alphaKeys);
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------- Library ----------

        private static VfxLibrary CreateOrUpdateLibrary(
            GameObject splashSmall, GameObject splashBig, GameObject splashCrash, GameObject fireworks)
        {
            var library = AssetDatabase.LoadAssetAtPath<VfxLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<VfxLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            var defaults = new Dictionary<VfxEvent, GameObject>
            {
                { VfxEvent.SplashSmall, splashSmall },
                { VfxEvent.SplashBig, splashBig },
                { VfxEvent.SplashCrash, splashCrash },
                { VfxEvent.Fireworks, fireworks },
            };

            // Existing rows win (user tuning survives re-runs); empty prefab slots are filled.
            var merged = new List<VfxLibrary.Entry>(library.Entries ?? new VfxLibrary.Entry[0]);
            foreach (var pair in defaults)
            {
                var row = merged.Find(r => r != null && r.Event == pair.Key);
                if (row == null)
                    merged.Add(new VfxLibrary.Entry { Event = pair.Key, Prefab = pair.Value, Lifetime = 3f });
                else if (row.Prefab == null)
                    row.Prefab = pair.Value;
            }

            library.EditorSetEntries(merged.ToArray());
            return library;
        }

        // ---------- Scene wiring ----------

        private static void WireScene(VfxLibrary library, GameObject foamPrefab, GameObject sunGlitter,
            GameObject neon, GameObject plankton, GameObject bubbles, GameObject rainbow)
        {
            // Root with both runtime components.
            var gameplay = Object.FindFirstObjectByType<GameplayVfx>(FindObjectsInactive.Include);
            GameObject root;
            if (gameplay == null)
            {
                root = new GameObject("Vfx");
                gameplay = root.AddComponent<GameplayVfx>();
                Undo.RegisterCreatedObjectUndo(root, "Create Vfx");
            }
            else
            {
                root = gameplay.gameObject;
            }

            var environment = root.GetComponent<EnvironmentVfxController>();
            if (environment == null)
                environment = Undo.AddComponent<EnvironmentVfxController>(root);

            var gameplaySerialized = new SerializedObject(gameplay);
            gameplaySerialized.FindProperty("_library").objectReferenceValue = library;
            gameplaySerialized.ApplyModifiedPropertiesWithoutUndo();

            var envSerialized = new SerializedObject(environment);
            AssignFeature(envSerialized, "_sunGlitter", sunGlitter, root.transform, new Vector3(0f, 0.05f, 18f), Vector3.one);
            AssignFeature(envSerialized, "_neon", neon, root.transform, new Vector3(0f, 0f, 12f), Vector3.one);
            AssignFeature(envSerialized, "_plankton", plankton, root.transform, new Vector3(0f, 0.6f, 14f), Vector3.one);
            AssignFeature(envSerialized, "_bubbles", bubbles, root.transform, new Vector3(0f, -1.5f, 8f), Vector3.one);
            AssignFeature(envSerialized, "_rainbow", rainbow, root.transform, new Vector3(0f, 18f, 110f), new Vector3(70f, 30f, 1f));
            envSerialized.ApplyModifiedPropertiesWithoutUndo();

            WirePlayerWake(foamPrefab);

            var scene = root.scene;
            EditorSceneManager.MarkSceneDirty(scene);

            if (string.IsNullOrEmpty(scene.path))
            {
                // Never-saved scene (fresh project): give it the gameplay scene's home.
                Directory.CreateDirectory(Path.GetDirectoryName(FallbackScenePath)!);
                EditorSceneManager.SaveScene(scene, FallbackScenePath);
            }
            else
            {
                EditorSceneManager.SaveScene(scene);
            }
        }

        /// <summary>Instantiates the feature prefab under the controller when the slot is empty.</summary>
        private static void AssignFeature(SerializedObject serialized, string property,
            GameObject prefab, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            var slot = serialized.FindProperty(property);
            if (slot.objectReferenceValue != null || prefab == null)
                return;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPos;
            instance.transform.localScale = localScale;
            slot.objectReferenceValue = instance;
        }

        private static void WirePlayerWake(GameObject foamPrefab)
        {
            var player = Object.FindFirstObjectByType<RunnerPlayerController>(FindObjectsInactive.Include);
            if (player == null)
                return;

            var wake = player.GetComponent<BoardWake>();
            if (wake == null)
                wake = Undo.AddComponent<BoardWake>(player.gameObject);

            var serialized = new SerializedObject(wake);
            var foamSlot = serialized.FindProperty("_foam");
            if (foamSlot.objectReferenceValue == null && foamPrefab != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(foamPrefab, player.gameObject.scene);
                instance.transform.SetParent(player.transform, false);
                instance.transform.localPosition = new Vector3(0f, 0.05f, -0.6f);
                foamSlot.objectReferenceValue = instance.GetComponent<ParticleSystem>();
            }
            serialized.FindProperty("_player").objectReferenceValue = player;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
