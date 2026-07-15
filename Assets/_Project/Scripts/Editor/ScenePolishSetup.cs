using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Ambient;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Gameplay.Ambient;
using SurfAndSubmerge.Gameplay.Characters;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Gameplay.Track;
using SurfAndSubmerge.UI;
using SurfAndSubmerge.UI.Screens;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// The audit's action arm — connects everything that existed but wasn't wired, and fills
    /// what didn't: animated ocean surface on the water tiles (world-phase waves, generated
    /// foam texture), the Gold collectible, spin/bob on every pickup, the sea-life catalog
    /// (gull, dolphin, turtle, jellyfish) feeding the existing AmbientLifeSpawner, the
    /// procedural character animator hooked into the existing PlayerAnimationBinder, the
    /// pickup→wallet bridge, and the missing HUD pieces (coin counter + pause flow).
    /// Idempotent — re-running only fills gaps.
    /// </summary>
    public static class ScenePolishSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string DataRoot = "Assets/_Project/Data";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Gameplay";
        private const string MaterialFolder = PrefabFolder + "/Materials";
        private const string SfxLibraryPath = DataRoot + "/Audio/SfxLibrary.asset";

        [MenuItem("Surf & Submerge/Setup/Scene Polish (water, sea life, gold, pause UI)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            if (!OpenGameScene())
                return;

            EnsureFolder(DataRoot, "Ambient");

            UpgradeWater();
            AddGoldCollectible();
            AddSpinToPickups();
            BuildSeaLife();
            WirePlayerAnimation();
            UpgradeHud();

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[ScenePolishSetup] Water animated, Gold added, pickups spin, sea life spawns, " +
                      "player animates, coins + pause wired. Press Play to verify.");
        }

        private static bool OpenGameScene()
        {
            if (EditorSceneManager.GetActiveScene().path == ScenePath)
                return true;
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[ScenePolishSetup] Game scene not found — run 'Playable Game Scene (FULL setup)' first.");
                return false;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(ScenePath);
            return true;
        }

        // ==================== Water ====================

        private static void UpgradeWater()
        {
            var water = FindRoot("Water");
            if (water == null)
                return;

            var previewMesh = WaterPreviewMesh();
            var waterMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Water.mat");
            if (waterMat != null && waterMat.GetTexture("_BaseMap") == null)
            {
                waterMat.SetTexture("_BaseMap", FoamTexture());
                EditorUtility.SetDirty(waterMat);
            }

            foreach (Transform tile in water.transform)
            {
                if (!tile.name.StartsWith("Tile_") || tile.GetComponent<WaterSurface>() != null)
                    continue;

                // The scaled cube becomes a flat collider + an animated grid on top.
                var position = tile.position;
                position.y = 0f;
                tile.position = position;
                tile.localScale = Vector3.one;

                var box = tile.GetComponent<BoxCollider>();
                if (box == null)
                    box = tile.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(24f, 0.4f, 40f);
                box.center = new Vector3(0f, -0.2f, 0f); // top face stays the y=0 water line

                var filter = tile.GetComponent<MeshFilter>();
                if (filter != null)
                    filter.sharedMesh = previewMesh; // edit-time look; WaterSurface rebuilds at runtime

                tile.gameObject.AddComponent<WaterSurface>();
            }
        }

        private static Mesh WaterPreviewMesh()
        {
            const string path = PrefabFolder + "/WaterGridPreview.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            // A flat 24×40 quad is enough for the scene view; runtime meshes are per-tile.
            mesh = new Mesh { name = "WaterGridPreview" };
            mesh.vertices = new[]
            {
                new Vector3(-12f, 0f, -20f), new Vector3(12f, 0f, -20f),
                new Vector3(-12f, 0f, 20f), new Vector3(12f, 0f, 20f),
            };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Tileable foam blotches from crossed sines — periodic, so edges never seam.</summary>
        private static Texture2D FoamTexture()
        {
            const string path = MaterialFolder + "/WaterFoam.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * 2f * Mathf.PI / size;
                    float v = y * 2f * Mathf.PI / size;
                    float n = Mathf.Sin(u * 3f) * Mathf.Sin(v * 4f)
                            + 0.6f * Mathf.Sin(u * 7f + v * 2f)
                            + 0.4f * Mathf.Sin(u * 5f - v * 6f);
                    float foam = Mathf.SmoothStep(0.55f, 1f, Mathf.InverseLerp(-2f, 2f, n));
                    var color = Color.Lerp(new Color(0.75f, 0.9f, 1f), Color.white, foam);
                    color.a = 1f;
                    tex.SetPixel(x, y, Color.Lerp(new Color(1f, 1f, 1f, 1f), color, 0.65f));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ==================== Collectibles ====================

        private static void AddGoldCollectible()
        {
            var db = AssetDatabase.LoadAssetAtPath<CollectibleDatabase>(DataRoot + "/Collectibles/CollectibleDatabase.asset");
            if (db == null)
                return;

            foreach (var existing in db.Collectibles)
                if (existing != null && existing.Kind == CollectibleKind.Gold)
                    return; // already in the catalog

            var gold = Asset<CollectibleDefinition>(DataRoot + "/Collectibles/collectible_gold.asset", d =>
            {
                d.Id = "collectible_gold";
                d.DisplayName = "Altın";
                d.Kind = CollectibleKind.Gold;
                d.Value = 3;
                d.CanBeMagnetized = true;
            });

            if (gold.Prefab == null)
            {
                string path = PrefabFolder + "/Collectible_Gold.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    var root = new GameObject("Collectible_Gold");
                    var sphere = root.AddComponent<SphereCollider>();
                    sphere.isTrigger = true;
                    sphere.radius = 0.55f;
                    root.AddComponent<Collectible>().Configure(gold);
                    var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(visual.GetComponent<Collider>());
                    visual.name = "Visual";
                    visual.transform.SetParent(root.transform, false);
                    visual.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                    visual.transform.localRotation = Quaternion.Euler(45f, 45f, 0f); // gem-cut look
                    visual.GetComponent<MeshRenderer>().sharedMaterial =
                        Mat("Collectible_Gold", new Color(1f, 0.72f, 0.1f), 0.85f);
                    prefab = SavePrefab(root, path);
                }
                gold.Prefab = prefab;
                EditorUtility.SetDirty(gold);
            }

            var list = new List<Object>();
            foreach (var def in db.Collectibles)
                list.Add(def);
            list.Add(gold);
            SetObjectArray(db, "_collectibles", list);
            EditorUtility.SetDirty(db);
        }

        private static void AddSpinToPickups()
        {
            var prefabs = new HashSet<GameObject>();

            var collectibles = AssetDatabase.LoadAssetAtPath<CollectibleDatabase>(DataRoot + "/Collectibles/CollectibleDatabase.asset");
            if (collectibles != null)
                foreach (var def in collectibles.Collectibles)
                    if (def != null) prefabs.Add(def.Prefab);

            var powerUps = AssetDatabase.LoadAssetAtPath<PowerUpDatabase>(DataRoot + "/PowerUps/PowerUpDatabase.asset");
            if (powerUps != null)
                foreach (var def in powerUps.PowerUps)
                    if (def != null) prefabs.Add(def.Prefab);

            foreach (var prefab in prefabs)
            {
                if (prefab == null)
                    continue;
                string path = AssetDatabase.GetAssetPath(prefab);
                if (string.IsNullOrEmpty(path))
                    continue;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<SpinAndBob>() != null)
                        continue;
                    root.AddComponent<SpinAndBob>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        // ==================== Sea life ====================

        private static void BuildSeaLife()
        {
            var gull = Creature("creature_gull", "Martı", AmbientZone.Sky, 1f, 6f, 14f, 5f, 9f,
                BuildGullPrefab, speed: 5f, jitter: 2f, bobAmp: 0.5f, bobFreq: 0.8f, pitchWithBob: false, sway: 4f, swayFreq: 0.6f);
            var dolphin = Creature("creature_dolphin", "Yunus", AmbientZone.Surface, 0.8f, 6f, 12f, -0.3f, 0.6f,
                BuildDolphinPrefab, speed: 6f, jitter: 2f, bobAmp: 1.1f, bobFreq: 0.9f, pitchWithBob: true, sway: 2f, swayFreq: 0.3f);
            // Surface-only: its -0.3..0.1 band hugs the water line, which during a dive is the
            // camera's ceiling — a "both zones" turtle swims overhead through the reef view.
            var turtle = Creature("creature_turtle", "Kaplumbağa", AmbientZone.Surface, 0.7f, 5f, 10f, -0.3f, 0.1f,
                BuildTurtlePrefab, speed: 1.2f, jitter: 0.5f, bobAmp: 0.15f, bobFreq: 0.4f, pitchWithBob: false, sway: 5f, swayFreq: 0.3f);
            var jellyfish = Creature("creature_jellyfish", "Denizanası", AmbientZone.Underwater, 1f, 4f, 9f, -4f, -2f,
                BuildJellyfishPrefab, speed: 0.3f, jitter: 0.2f, bobAmp: 0.5f, bobFreq: 0.35f, pitchWithBob: false, sway: 8f, swayFreq: 0.5f);

            var db = Asset<AmbientCreatureDatabase>(DataRoot + "/Ambient/AmbientCreatureDatabase.asset");
            if (db.Creatures == null || db.Creatures.Count == 0)
            {
                SetObjectArray(db, "_creatures", new List<Object> { gull, dolphin, turtle, jellyfish });
                EditorUtility.SetDirty(db);
            }

            var player = Object.FindFirstObjectByType<RunnerPlayerController>(FindObjectsInactive.Include);
            var spawner = Ensure<AmbientLifeSpawner>(FindRoot("AmbientLife") ?? new GameObject("AmbientLife"));
            if (player != null)
                SetRefs(spawner, ("_player", player.transform), ("_creatures", db));
            else
                SetRefs(spawner, ("_creatures", db));
        }

        private static AmbientCreatureDefinition Creature(string id, string display, AmbientZone zones,
            float weight, float minSide, float maxSide, float minHeight, float maxHeight,
            System.Func<GameObject> buildPrefab,
            float speed, float jitter, float bobAmp, float bobFreq, bool pitchWithBob, float sway, float swayFreq)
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

                // Tune the motion on the saved prefab.
                var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
                try
                {
                    var motion = root.GetComponent<AmbientCreatureMotion>();
                    var so = new SerializedObject(motion);
                    so.FindProperty("_speed").floatValue = speed;
                    so.FindProperty("_speedJitter").floatValue = jitter;
                    so.FindProperty("_bobAmplitude").floatValue = bobAmp;
                    so.FindProperty("_bobFrequency").floatValue = bobFreq;
                    so.FindProperty("_pitchWithBob").boolValue = pitchWithBob;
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

        private static GameObject BuildGullPrefab()
        {
            var root = CreatureRoot("Creature_Gull", out var existing);
            if (root == null) return existing;

            var white = Mat("Creature_Gull", new Color(0.95f, 0.95f, 0.95f));
            Part(root, PrimitiveType.Capsule, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.25f, 0.25f, 0.55f), new Vector3(90f, 0f, 0f), white);
            Part(root, PrimitiveType.Cube, "Wings", new Vector3(0f, 0.05f, 0f), new Vector3(1.2f, 0.03f, 0.28f), Vector3.zero, white);
            return SavePrefab(root, $"{PrefabFolder}/Creature_Gull.prefab");
        }

        private static GameObject BuildDolphinPrefab()
        {
            var root = CreatureRoot("Creature_Dolphin", out var existing);
            if (root == null) return existing;

            var gray = Mat("Creature_Dolphin", new Color(0.45f, 0.55f, 0.65f), 0.6f);
            Part(root, PrimitiveType.Capsule, "Body", Vector3.zero, new Vector3(0.45f, 0.45f, 1.3f), new Vector3(90f, 0f, 0f), gray);
            Part(root, PrimitiveType.Cube, "Fin", new Vector3(0f, 0.35f, -0.1f), new Vector3(0.06f, 0.35f, 0.3f), Vector3.zero, gray);
            return SavePrefab(root, $"{PrefabFolder}/Creature_Dolphin.prefab");
        }

        private static GameObject BuildTurtlePrefab()
        {
            var root = CreatureRoot("Creature_Turtle", out var existing);
            if (root == null) return existing;

            var shell = Mat("Creature_TurtleShell", new Color(0.25f, 0.45f, 0.25f));
            var skin = Mat("Creature_TurtleSkin", new Color(0.45f, 0.6f, 0.35f));
            Part(root, PrimitiveType.Sphere, "Shell", Vector3.zero, new Vector3(0.7f, 0.28f, 0.9f), Vector3.zero, shell);
            Part(root, PrimitiveType.Sphere, "Head", new Vector3(0f, 0f, 0.55f), new Vector3(0.22f, 0.18f, 0.28f), Vector3.zero, skin);
            return SavePrefab(root, $"{PrefabFolder}/Creature_Turtle.prefab");
        }

        private static GameObject BuildJellyfishPrefab()
        {
            var root = CreatureRoot("Creature_Jellyfish", out var existing);
            if (root == null) return existing;

            var glow = Mat("Creature_Jellyfish", new Color(0.85f, 0.55f, 0.9f), 0.8f);
            Part(root, PrimitiveType.Sphere, "Bell", Vector3.zero, new Vector3(0.5f, 0.45f, 0.5f), Vector3.zero, glow);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f;
                Part(root, PrimitiveType.Cube, $"Tentacle_{i}",
                    new Vector3(Mathf.Cos(angle) * 0.14f, -0.45f, Mathf.Sin(angle) * 0.14f),
                    new Vector3(0.05f, 0.5f, 0.05f), Vector3.zero, glow);
            }
            return SavePrefab(root, $"{PrefabFolder}/Creature_Jellyfish.prefab");
        }

        private static void Part(GameObject root, PrimitiveType type, string name,
            Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // cosmetic only — never on the lanes
            go.name = name;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // ==================== Player animation + economy ====================

        private static void WirePlayerAnimation()
        {
            var player = Object.FindFirstObjectByType<RunnerPlayerController>(FindObjectsInactive.Include);
            if (player == null)
                return;

            var binder = Ensure<PlayerAnimationBinder>(player.gameObject);
            SetRefs(binder, ("_controller", player));
            Ensure<CollectibleCurrencyReporter>(player.gameObject);

            // The animator poses the Body under the Model; the controller's slide squash on
            // the Model root and these leans then compose instead of fighting.
            var body = player.transform.Find("Model/Body") ?? player.transform.Find("Model");
            if (body != null && body.GetComponent<ProceduralCharacterAnimator>() == null)
                body.gameObject.AddComponent<ProceduralCharacterAnimator>();
        }

        // ==================== HUD: coins + pause ====================

        private static void UpgradeHud()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (canvas == null)
                return;

            var safe = canvas.transform.Find("SafeArea") != null ? canvas.transform.Find("SafeArea") : canvas.transform;
            var hud = safe.Find("Hud");
            if (hud == null)
                return;

            // Coin counter (top right).
            var coins = hud.Find("CoinsText") as RectTransform;
            if (coins == null)
            {
                var coinsText = MakeText(hud, "CoinsText", "0", 44,
                    new Vector2(1f, 1f), new Vector2(-150f, -70f), new Vector2(280f, 60f), new Color(1f, 0.85f, 0.25f));
                MakeText(hud, "CoinsLabel", "COIN", 22,
                    new Vector2(1f, 1f), new Vector2(-150f, -112f), new Vector2(280f, 30f), new Color(1f, 0.85f, 0.25f, 0.8f));

                var hudScreen = hud.GetComponent<HudScreen>();
                if (hudScreen != null)
                    SetRefs(hudScreen, ("_coinsText", coinsText));
            }

            // Pause flow.
            if (canvas.GetComponentInChildren<PauseScreen>(true) != null)
                return;

            var pauseButton = MakeButton(hud, "PauseButton", "II", new Vector2(0f, 1f), new Vector2(110f, -70f), new Vector2(120f, 84f));

            var panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safe, false);
            Stretch((RectTransform)panel.transform);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            MakeText(panel.transform, "Title", "DURAKLATILDI", 72,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(900f, 100f), Color.white);
            var resume = MakeButton(panel.transform, "ResumeButton", "DEVAM", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(460f, 110f));
            var restart = MakeButton(panel.transform, "RestartButton", "YENİDEN BAŞLA", new Vector2(0.5f, 0.5f), new Vector2(0f, -130f), new Vector2(460f, 110f));

            var pause = canvas.gameObject.AddComponent<PauseScreen>(); // always-active host
            SetRefs(pause,
                ("_panel", panel),
                ("_pauseButton", pauseButton),
                ("_resumeButton", resume),
                ("_restartButton", restart));
            panel.SetActive(false);

            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);
            if (library != null)
                foreach (var click in canvas.GetComponentsInChildren<ButtonClickSound>(true))
                    SetRefs(click, ("_library", library));
        }

        private static Button MakeButton(Transform parent, string name, string label,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);
            go.AddComponent<ButtonClickSound>();

            var text = MakeText(go.transform, "Label", label, Mathf.RoundToInt(size.y * 0.38f),
                new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(20f, 20f), new Color(0.1f, 0.1f, 0.15f));
            text.GetComponent<Shadow>().enabled = false;
            return go.GetComponent<Button>();
        }

        // ==================== Shared plumbing ====================

        private static GameObject FindRoot(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                    return root;
            return null;
        }

        private static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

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

        private static void SetRefs(Component target, params (string prop, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (prop, value) in refs)
                so.FindProperty(prop).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Text MakeText(Transform parent, string name, string content, int size,
            Vector2 anchor, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;

            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            go.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            return text;
        }
    }
}
