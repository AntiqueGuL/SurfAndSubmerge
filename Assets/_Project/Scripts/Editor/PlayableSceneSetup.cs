using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Data.Collectibles;
using SurfAndSubmerge.Data.Configs;
using SurfAndSubmerge.Data.Missions;
using SurfAndSubmerge.Data.Obstacles;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Weather;
using SurfAndSubmerge.Gameplay.Audio;
using SurfAndSubmerge.Gameplay.Bonus;
using SurfAndSubmerge.Gameplay.Cameras;
using SurfAndSubmerge.Gameplay.Collectibles;
using SurfAndSubmerge.Gameplay.Flow;
using SurfAndSubmerge.Gameplay.Missions;
using SurfAndSubmerge.Gameplay.Obstacles;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Gameplay.PowerUps;
using SurfAndSubmerge.Gameplay.Score;
using SurfAndSubmerge.Gameplay.Track;
using SurfAndSubmerge.Gameplay.Tsunami;
using SurfAndSubmerge.Gameplay.Weather;
using SurfAndSubmerge.Managers;
using SurfAndSubmerge.Systems.Combo;
using SurfAndSubmerge.Systems.Economy;
using SurfAndSubmerge.Systems.Input;
using SurfAndSubmerge.Systems.Missions;
using SurfAndSubmerge.Systems.PowerUps;
using SurfAndSubmerge.UI;
using SurfAndSubmerge.UI.Screens;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// The master one-click bootstrap: builds the entire playable Game scene from nothing —
    /// tuning/config assets, obstacle/collectible/power-up catalogs with primitive placeholder
    /// prefabs, weather schedule, camera shot profiles, managers, services, the player rig,
    /// camera, endless water, track spawner, tsunami/bonus flow and a working HUD + game-over
    /// UI — then chains every other setup tool (placeholder audio, VFX, UI scaling, optimize)
    /// and registers the scene in Build Settings. Idempotent: existing objects, assets and
    /// hand-tuned values are found and kept; only gaps are filled.
    /// </summary>
    public static class PlayableSceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string DataRoot = "Assets/_Project/Data";
        private const string PrefabFolder = "Assets/_Project/Prefabs/Gameplay";
        private const string MaterialFolder = "Assets/_Project/Prefabs/Gameplay/Materials";
        private const string SfxLibraryPath = DataRoot + "/Audio/SfxLibrary.asset";

        [MenuItem("Surf & Submerge/Setup/Playable Game Scene (FULL setup)", priority = -100)]
        private static void Setup() => Run();

        internal static void Run()
        {
            if (!OpenGameScene())
                return;

            EnsureFolders();

            // ---------- 1) Data assets ----------
            var playerConfig = Asset<RunnerPlayerConfig>(DataRoot + "/Configs/RunnerPlayerConfig.asset");
            var shotRun = ShotProfile("CameraShot_Run", new Vector3(0f, 5f, -7f), new Vector3(0f, 1.5f, 6f), 60f, 0.25f, 0.15f, 0.6f);
            var shotTsunami = ShotProfile("CameraShot_Tsunami", new Vector3(0f, 6.5f, -11f), new Vector3(0f, 2f, 8f), 72f, 0.3f, 0.2f, 0.8f);
            var shotUnderwater = ShotProfile("CameraShot_Underwater", new Vector3(0f, -2.2f, -6.5f), new Vector3(0f, -0.8f, 6f), 66f, 0.35f, 0.25f, 1.2f);

            var obstacleDb = BuildObstacleCatalog();
            var collectibleDb = BuildCollectibleCatalog();
            var powerUpDb = BuildPowerUpCatalog();
            var whirlpool = BuildWhirlpoolPrefab();
            var weatherSchedule = BuildWeatherSchedule();
            var missionDb = BuildMissionCatalog();

            // ---------- 2) Scene skeleton ----------
            BuildManagers();
            var player = BuildPlayer(playerConfig);
            var cameraGo = BuildCamera(player.transform, shotRun, shotTsunami, shotUnderwater);
            BuildServices(player.transform, missionDb);
            BuildWater(player.transform);
            BuildTrack(player.transform, obstacleDb, collectibleDb, powerUpDb, whirlpool);
            BuildWeather(weatherSchedule, cameraGo.transform);
            BuildFlow(player);
            var audioRoot = SceneRoot("Audio");
            Ensure<GameplaySfx>(audioRoot);
            BuildUi();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            // ---------- 3) Chain the other setup tools ----------
            PlaceholderAudioSetup.Run();   // WAVs + SfxLibrary + Ambience/Music setup + listener filter
            AssignSfxLibraryConsumers();
            VfxSetup.Run();                // particle prefabs + GameplayVfx/EnvironmentVfx + BoardWake
            UiSetup.Run();                 // canvas scalers
            ScenePolishSetup.Run();        // animated water, sea life, gold, spin, coins + pause UI
            UnderwaterContentSetup.Run();  // coral/seaweed, light shafts, fish school, uw hazards, exit girdap, chest
            OptimizationSetup.RunAll();    // instancing, LOD, import settings, MemoryOptimizer, occlusion
            RenderPipelineSetup.Run();     // URP assigned + broken materials repaired + skybox/lighting

            // ---------- 4) Save + Build Settings ----------
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            RegisterInBuildSettings();

            Debug.Log("[PlayableSceneSetup] Game scene is playable: press Play. " +
                      "Swipe / arrow keys: lanes, up/space: jump, down: slide. " +
                      "All placeholder assets live under Assets/_Project/Prefabs and Assets/_Project/Audio — swap freely.");
        }

        // ==================== Scene / folders ====================

        private static bool OpenGameScene()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == ScenePath)
                return true;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false; // user cancelled — don't stomp their open scene

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            return true;
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/_Project", "Data");
            EnsureFolder(DataRoot, "Configs");
            EnsureFolder(DataRoot, "Obstacles");
            EnsureFolder(DataRoot, "Collectibles");
            EnsureFolder(DataRoot, "PowerUps");
            EnsureFolder(DataRoot, "Weather");
            EnsureFolder(DataRoot, "Missions");
            EnsureFolder("Assets/_Project", "Prefabs");
            EnsureFolder("Assets/_Project/Prefabs", "Gameplay");
            EnsureFolder(PrefabFolder, "Materials");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        // ==================== Small helpers ====================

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

        private static GameObject SceneRoot(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                    return root;
            return new GameObject(name);
        }

        private static T Ensure<T>(GameObject go) where T : Component =>
            go.TryGetComponent(out T existing) ? existing : go.AddComponent<T>();

        private static void SetRefs(Component target, params (string prop, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (prop, value) in refs)
                so.FindProperty(prop).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Component target, string prop, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(prop).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(Component target, string prop, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(prop).intValue = value;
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

        /// <summary>
        /// Adds any candidate not already present, keeping existing entries (and their order)
        /// untouched — so re-running a catalog builder after adding new entries can't drop a
        /// hand-added one the way a blind overwrite would.
        /// </summary>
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

        /// <summary>Primitive without its collider — pure visual child.</summary>
        private static GameObject Visual(PrimitiveType type, Transform parent, string name,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ==================== Data: camera / weather ====================

        private static CameraShotProfile ShotProfile(string name, Vector3 follow, Vector3 look,
            float fov, float posDamp, float rotDamp, float blend) =>
            Asset<CameraShotProfile>($"{DataRoot}/Configs/{name}.asset", p =>
            {
                p.FollowOffset = follow;
                p.LookAtOffset = look;
                p.FieldOfView = fov;
                p.PositionDamping = posDamp;
                p.RotationDamping = rotDamp;
                p.DefaultBlendDuration = blend;
            });

        private static WeatherSchedule BuildWeatherSchedule()
        {
            var day = Weather("Weather_Day", WeatherType.Day, new Color(1f, 0.97f, 0.9f), 1.1f,
                new Vector3(50f, -30f, 0f), new Color(0.55f, 0.6f, 0.65f), false, Color.gray, 0f, 0f);
            var sunset = Weather("Weather_Sunset", WeatherType.Sunset, new Color(1f, 0.62f, 0.35f), 0.9f,
                new Vector3(12f, -40f, 0f), new Color(0.5f, 0.4f, 0.42f), true, new Color(0.9f, 0.6f, 0.45f), 0.006f, 0f);
            var night = Weather("Weather_Night", WeatherType.Night, new Color(0.55f, 0.65f, 1f), 0.45f,
                new Vector3(35f, -30f, 0f), new Color(0.16f, 0.2f, 0.32f), true, new Color(0.08f, 0.1f, 0.2f), 0.012f, 0f);
            var rain = Weather("Weather_Rain", WeatherType.Rain, new Color(0.75f, 0.8f, 0.85f), 0.7f,
                new Vector3(55f, -20f, 0f), new Color(0.4f, 0.44f, 0.5f), true, new Color(0.55f, 0.6f, 0.66f), 0.018f, 0.6f);
            var storm = Weather("Weather_Storm", WeatherType.Storm, new Color(0.6f, 0.65f, 0.75f), 0.5f,
                new Vector3(60f, -15f, 0f), new Color(0.25f, 0.28f, 0.34f), true, new Color(0.3f, 0.34f, 0.4f), 0.028f, 1f);
            // Sits between Rain and Storm: the rain clears into a lingering mist before the storm builds.
            var fog = Weather("Weather_Fog", WeatherType.Fog, new Color(0.8f, 0.82f, 0.85f), 0.6f,
                new Vector3(45f, -25f, 0f), new Color(0.5f, 0.52f, 0.55f), true, new Color(0.75f, 0.77f, 0.8f), 0.05f, 0f);

            var schedule = Asset<WeatherSchedule>(DataRoot + "/Weather/WeatherSchedule.asset");
            var so = new SerializedObject(schedule);
            var stages = so.FindProperty("_stages");

            var existingProfiles = new HashSet<Object>();
            for (int i = 0; i < stages.arraySize; i++)
                existingProfiles.Add(stages.GetArrayElementAtIndex(i).FindPropertyRelative("Profile").objectReferenceValue);

            (int score, WeatherProfile profile)[] plan = stages.arraySize == 0
                ? new[] { (0, day), (800, sunset), (2000, night), (4000, rain), (5500, fog), (7000, storm) }
                : new[] { (5500, fog) }; // schedule already exists — only the new stage is missing

            foreach (var (score, profile) in plan)
            {
                if (profile == null || existingProfiles.Contains(profile))
                    continue;

                int index = stages.arraySize;
                stages.arraySize++;
                var stage = stages.GetArrayElementAtIndex(index);
                stage.FindPropertyRelative("ScoreThreshold").intValue = score;
                stage.FindPropertyRelative("Profile").objectReferenceValue = profile;
                existingProfiles.Add(profile);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(schedule);

            return schedule;
        }

        private static WeatherProfile Weather(string name, WeatherType type, Color sun, float sunIntensity,
            Vector3 sunEuler, Color ambient, bool fog, Color fogColor, float fogDensity, float rainIntensity) =>
            Asset<WeatherProfile>($"{DataRoot}/Weather/{name}.asset", p =>
            {
                p.Type = type;
                p.SunColor = sun;
                p.SunIntensity = sunIntensity;
                p.SunEuler = sunEuler;
                p.AmbientColor = ambient;
                p.FogEnabled = fog;
                p.FogColor = fogColor;
                p.FogDensity = fogDensity;
                p.RainIntensity = rainIntensity;
                p.BlendDuration = 4f;
            });

        // ==================== Data: catalogs + prefabs ====================

        private static ObstacleDatabase BuildObstacleCatalog()
        {
            var rockMat = Mat("Obstacle_Rock", new Color(0.45f, 0.42f, 0.4f));
            var beamMat = Mat("Obstacle_Beam", new Color(0.55f, 0.35f, 0.2f));
            var waveMat = Mat("Obstacle_Wave", new Color(0.25f, 0.55f, 0.8f), 0.7f);
            var buoyMat = Mat("Obstacle_Buoy", new Color(1f, 0.35f, 0.15f), 0.5f);
            var pierMat = Mat("Obstacle_Pier", new Color(0.5f, 0.35f, 0.22f));
            var boatMat = Mat("Obstacle_Boat", new Color(0.45f, 0.16f, 0.14f), 0.3f);
            var bridgeMat = Mat("Obstacle_Bridge", new Color(0.5f, 0.5f, 0.55f), 0.2f);
            var reefMat = Mat("Obstacle_Reef", new Color(0.35f, 0.3f, 0.28f));
            var mineMat = Mat("Obstacle_Mine", new Color(0.18f, 0.19f, 0.2f), 0.6f);
            var swordfishMat = Mat("Obstacle_Swordfish", new Color(0.55f, 0.68f, 0.8f), 0.75f);

            var rock = ObstacleDef("obstacle_rock", "Kaya", ObstacleClear.Jump, 1);
            var beam = ObstacleDef("obstacle_beam", "İskele Kirişi", ObstacleClear.Slide, 1);
            var wave = ObstacleDef("obstacle_wave_wall", "Dev Dalga", ObstacleClear.Jump, 3);
            var buoy = ObstacleDef("obstacle_buoy", "Duba", ObstacleClear.Jump, 1);
            var pier = ObstacleDef("obstacle_pier_post", "İskele Direği", ObstacleClear.Jump, 1);
            var boat = ObstacleDef("obstacle_boat", "Tekne", ObstacleClear.Jump, 2);
            var bridge = ObstacleDef("obstacle_bridge", "Köprü", ObstacleClear.Slide, 3);
            var reef = ObstacleDef("obstacle_reef", "Kayalık", ObstacleClear.None, 1);
            // damage 2 — more punishing than a bump, worth the higher clear risk
            var mine = ObstacleDef("obstacle_mine", "Deniz Mayını", ObstacleClear.Jump, 1, damage: 2);
            var swordfish = ObstacleDef("obstacle_swordfish", "Kılıç Balığı", ObstacleClear.Slide, 1);

            LinkObstaclePrefab(rock, "Obstacle_Rock", PrimitiveType.Cube,
                new Vector3(1.6f, 1.2f, 1.2f), new Vector3(0f, 0.6f, 0f), rockMat);
            LinkObstaclePrefab(beam, "Obstacle_Beam", PrimitiveType.Cube,
                new Vector3(2.2f, 0.5f, 0.7f), new Vector3(0f, 1.5f, 0f), beamMat);
            LinkObstaclePrefab(wave, "Obstacle_WaveWall", PrimitiveType.Cube,
                new Vector3(8f, 1.4f, 0.8f), new Vector3(0f, 0.7f, 0f), waveMat);
            LinkObstaclePrefab(buoy, "Obstacle_Buoy", PrimitiveType.Cylinder,
                new Vector3(0.9f, 0.6f, 0.9f), new Vector3(0f, 0.3f, 0f), buoyMat);
            LinkObstaclePrefab(pier, "Obstacle_PierPost", PrimitiveType.Cylinder,
                new Vector3(0.4f, 1.8f, 0.4f), new Vector3(0f, 0.9f, 0f), pierMat);
            LinkObstaclePrefab(boat, "Obstacle_Boat", PrimitiveType.Cube,
                new Vector3(3.5f, 1f, 1.4f), new Vector3(0f, 0.5f, 0f), boatMat);
            LinkObstaclePrefab(bridge, "Obstacle_Bridge", PrimitiveType.Cube,
                new Vector3(8f, 0.6f, 0.8f), new Vector3(0f, 1.5f, 0f), bridgeMat);
            LinkObstaclePrefab(reef, "Obstacle_Reef", PrimitiveType.Cube,
                new Vector3(1.8f, 1f, 1.3f), new Vector3(0f, 0.5f, 0f), reefMat);
            LinkObstaclePrefab(mine, "Obstacle_Mine", PrimitiveType.Sphere,
                new Vector3(1f, 1f, 1f), new Vector3(0f, 0.9f, 0f), mineMat);
            LinkObstaclePrefab(swordfish, "Obstacle_Swordfish", PrimitiveType.Capsule,
                new Vector3(0.5f, 1f, 0.5f), new Vector3(0f, 1f, 0f), swordfishMat);

            var db = Asset<ObstacleDatabase>(DataRoot + "/Obstacles/ObstacleDatabase.asset");
            AppendMissingToArray(db, "_obstacles", new Object[]
                { rock, beam, wave, buoy, pier, boat, bridge, reef, mine, swordfish });
            EditorUtility.SetDirty(db);
            return db;
        }

        private static ObstacleDefinition ObstacleDef(string id, string display, ObstacleClear clear, int span, int damage = 1) =>
            Asset<ObstacleDefinition>($"{DataRoot}/Obstacles/{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = display;
                d.ClearMethods = clear;
                d.LaneSpan = span;
                d.Damage = damage;
            });

        private static void LinkObstaclePrefab(ObstacleDefinition def, string name,
            PrimitiveType shape, Vector3 size, Vector3 center, Material mat)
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
                box.size = size;
                box.center = center;
                root.AddComponent<Obstacle>().Configure(def);
                Visual(shape, root.transform, "Visual", center, size, mat);
                prefab = SavePrefab(root, path);
            }

            def.Prefab = prefab;
            EditorUtility.SetDirty(def);
        }

        private static CollectibleDatabase BuildCollectibleCatalog()
        {
            var shellMat = Mat("Collectible_Shell", new Color(1f, 0.85f, 0.25f), 0.7f);
            var pearlMat = Mat("Collectible_Pearl", new Color(0.95f, 0.95f, 1f), 0.9f);

            var shell = CollectibleDef("collectible_shell", "Deniz Kabuğu", CollectibleKind.Shell, 1);
            var pearl = CollectibleDef("collectible_pearl", "İnci", CollectibleKind.Pearl, 5);

            LinkCollectiblePrefab(shell, "Collectible_Shell", 0.55f, shellMat);
            LinkCollectiblePrefab(pearl, "Collectible_Pearl", 0.45f, pearlMat);

            var db = Asset<CollectibleDatabase>(DataRoot + "/Collectibles/CollectibleDatabase.asset");
            if (db.Collectibles == null || db.Collectibles.Count == 0)
                SetObjectArray(db, "_collectibles", new Object[] { shell, shell, shell, pearl }); // shells 3x as common
            EditorUtility.SetDirty(db);
            return db;
        }

        private static CollectibleDefinition CollectibleDef(string id, string display, CollectibleKind kind, int value) =>
            Asset<CollectibleDefinition>($"{DataRoot}/Collectibles/{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = display;
                d.Kind = kind;
                d.Value = value;
                d.CanBeMagnetized = true;
            });

        private static void LinkCollectiblePrefab(CollectibleDefinition def, string name, float diameter, Material mat)
        {
            if (def.Prefab != null)
                return;

            string path = $"{PrefabFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                var root = new GameObject(name);
                var sphere = root.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = diameter; // generous trigger, forgiving pickups
                root.AddComponent<Collectible>().Configure(def);
                Visual(PrimitiveType.Sphere, root.transform, "Visual", Vector3.zero, Vector3.one * diameter, mat);
                prefab = SavePrefab(root, path);
            }

            def.Prefab = prefab;
            EditorUtility.SetDirty(def);
        }

        private static PowerUpDatabase BuildPowerUpCatalog()
        {
            var speed = PowerUpDef("powerup_speed", "Yunus Sürati", PowerUpType.Speed, 5f, 1.5f, new Color(1f, 0.35f, 0.3f));
            var magnet = PowerUpDef("powerup_magnet", "Mıknatıs", PowerUpType.Magnet, 6f, 5f, new Color(0.3f, 0.5f, 1f));
            var shield = PowerUpDef("powerup_shield", "Kaplumbağa Kalkanı", PowerUpType.Shield, 8f, 1f, new Color(0.3f, 0.9f, 0.45f));
            var doubleScore = PowerUpDef("powerup_double_score", "x2 Skor", PowerUpType.DoubleScore, 8f, 2f, new Color(1f, 0.84f, 0.2f));
            var doubleCoins = PowerUpDef("powerup_double_coins", "x2 Para", PowerUpType.DoubleCoins, 8f, 2f, new Color(1f, 0.65f, 0.1f));

            var db = Asset<PowerUpDatabase>(DataRoot + "/PowerUps/PowerUpDatabase.asset");
            AppendMissingToArray(db, "_powerUps", new Object[] { speed, magnet, shield, doubleScore, doubleCoins });
            EditorUtility.SetDirty(db);
            return db;
        }

        private static PowerUpDefinition PowerUpDef(string id, string display, PowerUpType type,
            float duration, float magnitude, Color color)
        {
            var def = Asset<PowerUpDefinition>($"{DataRoot}/PowerUps/{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = display;
                d.Type = type;
                d.Duration = duration;
                d.Magnitude = magnitude;
            });

            if (def.Prefab == null)
            {
                string path = $"{PrefabFolder}/PowerUp_{type}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    var root = new GameObject($"PowerUp_{type}");
                    var box = root.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.size = new Vector3(1f, 1.2f, 1f);
                    box.center = new Vector3(0f, 0.6f, 0f);
                    root.AddComponent<PowerUpPickup>().Configure(def);
                    Visual(PrimitiveType.Capsule, root.transform, "Visual",
                        new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.6f, 0.6f), Mat($"PowerUp_{type}", color, 0.6f));
                    prefab = SavePrefab(root, path);
                }

                def.Prefab = prefab;
                EditorUtility.SetDirty(def);
            }

            return def;
        }

        private static MissionDatabase BuildMissionCatalog()
        {
            var shells = MissionDef("mission_collect_shells", "Kabuk topla", MissionObjective.CollectShells, 20, 100);
            var pearls = MissionDef("mission_collect_pearls", "İnci topla", MissionObjective.CollectPearls, 5, 150);
            var bonus = MissionDef("mission_enter_bonus", "Bonus bölüme gir", MissionObjective.EnterBonus, 1, 120);
            var tsunami = MissionDef("mission_escape_tsunami", "Tsunami kaç", MissionObjective.EscapeTsunami, 1, 200);
            var survive = MissionDef("mission_survive_3min", "3 dakika yaşa", MissionObjective.SurviveSeconds, 180, 150);

            var db = Asset<MissionDatabase>(DataRoot + "/Missions/MissionDatabase.asset");
            AppendMissingToArray(db, "_pool", new Object[] { shells, pearls, bonus, tsunami, survive });
            EditorUtility.SetDirty(db);
            return db;
        }

        private static MissionDefinition MissionDef(string id, string title, MissionObjective objective, int target, int reward) =>
            Asset<MissionDefinition>($"{DataRoot}/Missions/{id}.asset", d =>
            {
                d.Id = id;
                d.Title = title;
                d.Objective = objective;
                d.Target = target;
                d.Reward = reward;
            });

        private static GameObject BuildWhirlpoolPrefab()
        {
            string path = $"{PrefabFolder}/Whirlpool.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
                return prefab;

            var root = new GameObject("Whirlpool");
            var box = root.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(2.6f, 2f, 2.6f);
            box.center = new Vector3(0f, 1f, 0f);
            root.AddComponent<WhirlpoolTrigger>();
            Visual(PrimitiveType.Cylinder, root.transform, "Visual",
                new Vector3(0f, 0.03f, 0f), new Vector3(2.6f, 0.05f, 2.6f), Mat("Whirlpool", new Color(0.1f, 0.75f, 0.85f), 0.8f));
            return SavePrefab(root, path);
        }

        // ==================== Scene: managers / services ====================

        private static void BuildManagers()
        {
            Ensure<GameManager>(SceneRoot("GameManager"));
            Ensure<PoolManager>(SceneRoot("PoolManager"));
            Ensure<SaveManager>(SceneRoot("SaveManager"));
            Ensure<UIManager>(SceneRoot("UIManager"));

            var audio = SceneRoot("AudioManager");
            var manager = Ensure<AudioManager>(audio);
            var musicChild = audio.transform.Find("MusicSource");
            if (musicChild == null)
            {
                musicChild = new GameObject("MusicSource").transform;
                musicChild.SetParent(audio.transform, false);
                var source = musicChild.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                SetRefs(manager, ("_musicSource", source));
            }
        }

        private static void BuildServices(Transform player, MissionDatabase missionDb)
        {
            var services = SceneRoot("Services");
            Ensure<SwipeInputService>(services);
            Ensure<WalletService>(services);
            Ensure<RewardService>(services);
            Ensure<ComboSystem>(services);
            Ensure<PowerUpController>(services);

            var score = Ensure<ScoreService>(services);
            SetRefs(score, ("_player", player));

            var missions = Ensure<MissionService>(services);
            SetRefs(missions, ("_database", missionDb));
        }

        // ==================== Scene: player / camera ====================

        private static RunnerPlayerController BuildPlayer(RunnerPlayerConfig config)
        {
            var player = SceneRoot("Player");
            player.transform.position = new Vector3(0f, 0.1f, 0f);

            var cc = Ensure<CharacterController>(player);
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var rb = Ensure<Rigidbody>(player); // kinematic body so trigger callbacks fire
            rb.isKinematic = true;
            rb.useGravity = false;

            var controller = Ensure<RunnerPlayerController>(player);
            Ensure<PlayerObstacleSensor>(player);
            Ensure<PlayerHealth>(player);
            Ensure<CollectibleCollector>(player);
            Ensure<ScoreReporter>(player);
            Ensure<PowerUpEffectBinder>(player);
            Ensure<CollectibleMissionReporter>(player);

            var magnet = Ensure<CollectibleMagnet>(player);
            SetInt(magnet, "_collectibleLayer", ~0); // everything — the component filters by type

            var model = player.transform.Find("Model");
            if (model == null)
            {
                model = new GameObject("Model").transform;
                model.SetParent(player.transform, false);
                Visual(PrimitiveType.Capsule, model, "Body",
                    new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.8f, 0.7f), Mat("Player_Body", new Color(1f, 0.6f, 0.3f)));
                Visual(PrimitiveType.Cube, model, "Board",
                    new Vector3(0f, 0.06f, 0.2f), new Vector3(0.55f, 0.1f, 1.7f), Mat("Player_Board", new Color(0.9f, 0.25f, 0.35f), 0.6f));
            }

            SetRefs(controller, ("_config", config), ("_model", model));
            return controller;
        }

        private static GameObject BuildCamera(Transform player,
            CameraShotProfile run, CameraShotProfile tsunami, CameraShotProfile underwater)
        {
            var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            GameObject go;
            if (camera == null)
            {
                go = new GameObject("Main Camera");
                camera = go.AddComponent<Camera>();
            }
            else
            {
                go = camera.gameObject;
            }

            go.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.Skybox; // RenderPipelineSetup provides the ocean skybox
            camera.backgroundColor = new Color(0.45f, 0.75f, 0.95f); // fallback if the skybox is removed
            camera.farClipPlane = 300f;
            go.transform.position = player.position + new Vector3(0f, 5f, -7f);

            Ensure<AudioListener>(go);
            var director = Ensure<CameraDirector>(go);
            SetRefs(director, ("_target", player));

            var so = new SerializedObject(director);
            var shots = so.FindProperty("_shots");
            if (shots.arraySize == 0)
            {
                (CameraShot shot, CameraShotProfile profile)[] bindings =
                    { (CameraShot.Run, run), (CameraShot.Tsunami, tsunami), (CameraShot.Underwater, underwater) };
                shots.arraySize = bindings.Length;
                for (int i = 0; i < bindings.Length; i++)
                {
                    var element = shots.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("Shot").intValue = (int)bindings[i].shot;
                    element.FindPropertyRelative("Profile").objectReferenceValue = bindings[i].profile;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return go;
        }

        // ==================== Scene: world ====================

        private static void BuildWater(Transform player)
        {
            var water = SceneRoot("Water");
            var scroller = Ensure<GroundScroller>(water);
            var waterMat = Mat("Water", new Color(0.15f, 0.5f, 0.7f), 0.85f);

            var tiles = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                var tile = water.transform.Find($"Tile_{i}");
                if (tile == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube); // collider stays: it IS the ground
                    go.name = $"Tile_{i}";
                    go.transform.SetParent(water.transform, false);
                    go.transform.localScale = new Vector3(24f, 0.2f, 40f);
                    go.transform.position = new Vector3(0f, -0.1f, i * 40f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
                    tile = go.transform;
                }
                tiles.Add(tile);
            }

            SetRefs(scroller, ("_player", player));
            SetObjectArray(scroller, "_tiles", tiles);
            SetFloat(scroller, "_tileLength", 40f);
        }

        private static void BuildTrack(Transform player, ObstacleDatabase obstacles,
            CollectibleDatabase collectibles, PowerUpDatabase powerUps, GameObject whirlpool)
        {
            var spawner = Ensure<TrackSpawner>(SceneRoot("Track"));
            SetRefs(spawner,
                ("_player", player),
                ("_obstacles", obstacles),
                ("_collectibles", collectibles),
                ("_powerUps", powerUps),
                ("_whirlpoolPrefab", whirlpool));
        }

        private static void BuildWeather(WeatherSchedule schedule, Transform cameraTransform)
        {
            var sunGo = SceneRoot("Sun");
            var sun = Ensure<Light>(sunGo);
            sun.type = LightType.Directional;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;

            // Rain rides with the camera so the shower always falls around the player.
            var rainT = cameraTransform.Find("Rain");
            ParticleSystem rain;
            if (rainT == null)
            {
                var go = new GameObject("Rain");
                go.transform.SetParent(cameraTransform, false);
                go.transform.localPosition = new Vector3(0f, 14f, 18f);
                rain = go.AddComponent<ParticleSystem>();

                var main = rain.main;
                main.loop = true;
                main.playOnAwake = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = 1.2f;
                main.startSpeed = 0f;
                main.gravityModifier = 3f;
                main.startSize = 0.06f;
                main.startColor = new Color(0.75f, 0.85f, 1f, 0.55f);
                main.maxParticles = 1024;

                var emission = rain.emission;
                emission.rateOverTime = 0f; // the weather system drives this

                var shape = rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(30f, 0.5f, 44f);

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 4f;
                var sprites = Shader.Find("Sprites/Default");
                var rainMatPath = MaterialFolder + "/RainParticle.mat";
                var rainMat = AssetDatabase.LoadAssetAtPath<Material>(rainMatPath);
                if (rainMat == null)
                {
                    rainMat = new Material(sprites);
                    AssetDatabase.CreateAsset(rainMat, rainMatPath);
                }
                renderer.sharedMaterial = rainMat;
            }
            else
            {
                rain = rainT.GetComponent<ParticleSystem>();
            }

            var weather = Ensure<WeatherSystem>(SceneRoot("Weather"));
            SetRefs(weather, ("_schedule", schedule), ("_sun", sun), ("_rain", rain));
        }

        private static void BuildFlow(RunnerPlayerController player)
        {
            var flow = SceneRoot("Flow");
            Ensure<GameBootstrap>(flow);
            Ensure<GameOverController>(flow);

            var tsunami = Ensure<TsunamiBossController>(flow);
            SetInt(tsunami, "_minInterval", 2500);  // demo pacing — a wave every few minutes
            SetInt(tsunami, "_maxInterval", 4000);

            var bonus = Ensure<UnderwaterBonusController>(flow);
            SetRefs(bonus, ("_controller", player));

            Ensure<RunMissionReporter>(flow);
        }

        // ==================== Scene: UI ====================

        private static void BuildUi()
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var uiRoot = SceneRoot("UI");
            if (uiRoot.GetComponentInChildren<Canvas>(true) != null)
                return; // hand-built UI — leave it alone

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(uiRoot.transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var safe = new GameObject("SafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)safe.transform);
            safe.AddComponent<SafeAreaFitter>();

            // HUD
            var hudGo = new GameObject("Hud", typeof(RectTransform));
            hudGo.transform.SetParent(safe.transform, false);
            Stretch((RectTransform)hudGo.transform);
            var score = MakeText(hudGo.transform, "ScoreText", "0", 72,
                new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(700f, 90f), Color.white);
            var best = MakeText(hudGo.transform, "BestText", "BEST 0", 34,
                new Vector2(0.5f, 1f), new Vector2(0f, -135f), new Vector2(700f, 50f), new Color(1f, 0.9f, 0.4f));
            var hud = hudGo.AddComponent<HudScreen>();
            SetRefs(hud, ("_scoreText", score), ("_bestText", best));

            // Game over panel
            var panel = new GameObject("GameOverPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safe.transform, false);
            Stretch((RectTransform)panel.transform);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

            MakeText(panel.transform, "Title", "OYUN BİTTİ", 84,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(900f, 110f), Color.white);
            var finalScore = MakeText(panel.transform, "FinalScore", "0", 64,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(700f, 90f), Color.white);
            var finalBest = MakeText(panel.transform, "Best", "BEST 0", 38,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(700f, 60f), new Color(1f, 0.9f, 0.4f));

            var buttonGo = new GameObject("RestartButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGo.transform.SetParent(panel.transform, false);
            var buttonRt = (RectTransform)buttonGo.transform;
            buttonRt.anchorMin = buttonRt.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRt.anchoredPosition = new Vector2(0f, -160f);
            buttonRt.sizeDelta = new Vector2(460f, 120f);
            buttonGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);
            var buttonLabel = MakeText(buttonGo.transform, "Label", "YENİDEN BAŞLA", 42,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 100f), new Color(0.1f, 0.1f, 0.15f));
            buttonLabel.GetComponent<Shadow>().enabled = false;
            buttonGo.AddComponent<ButtonClickSound>(); // library wired after placeholder audio runs

            var gameOver = canvasGo.AddComponent<GameOverScreen>(); // lives on an always-active object
            SetRefs(gameOver,
                ("_panel", panel),
                ("_finalScoreText", finalScore),
                ("_bestScoreText", finalBest),
                ("_restartButton", buttonGo.GetComponent<Button>()));
            panel.SetActive(false); // hidden until the GameOver state shows it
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

        // ==================== Post-audio wiring / build settings ====================

        private static void AssignSfxLibraryConsumers()
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);
            if (library == null)
                return;

            foreach (var sfx in Object.FindObjectsByType<GameplaySfx>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetRefs(sfx, ("_library", library));
            foreach (var click in Object.FindObjectsByType<ButtonClickSound>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetRefs(click, ("_library", library));
        }

        private static void RegisterInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
