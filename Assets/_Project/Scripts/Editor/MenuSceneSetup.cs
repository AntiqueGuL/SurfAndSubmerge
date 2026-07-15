using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Achievements;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Data.Boards;
using SurfAndSubmerge.Data.Characters;
using SurfAndSubmerge.Data.Iap;
using SurfAndSubmerge.Data.Maps;
using SurfAndSubmerge.Data.PowerUps;
using SurfAndSubmerge.Data.Town;
using SurfAndSubmerge.Data.Treasure;
using SurfAndSubmerge.Data.Wheel;
using SurfAndSubmerge.Managers;
using SurfAndSubmerge.Systems.Achievements;
using SurfAndSubmerge.Systems.Boards;
using SurfAndSubmerge.Systems.Characters;
using SurfAndSubmerge.Systems.DailyWheel;
using SurfAndSubmerge.Systems.Economy;
using SurfAndSubmerge.Systems.Maps;
using SurfAndSubmerge.Systems.PowerUps;
using SurfAndSubmerge.Systems.Town;
using SurfAndSubmerge.UI;
using SurfAndSubmerge.UI.Menu;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// One-click builder for the Main Menu scene: an animated tropical backdrop (living
    /// reflective ocean with sun glitter, palm island, gliding gulls, drifting clouds, soft
    /// shadows), a rounded-corner mobile UI with drop shadows, the full button stack with
    /// working Characters/Boards/Town/Shop/Daily Reward/Achievements/Settings panels, relaxing
    /// menu music, and the managers + meta services those panels talk to. Generates its own
    /// 9-slice sprites under Resources/MenuUi. Seeds any missing catalogs. Never touches the
    /// Game scene. Re-running rebuilds the generated UI and Environment roots from scratch;
    /// data assets and everything else are kept.
    /// </summary>
    public static class MenuSceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Menu.unity";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string DataRoot = "Assets/_Project/Data";
        private const string MaterialFolder = "Assets/_Project/Prefabs/Menu";
        private const string SpriteFolder = "Assets/_Project/Resources/MenuUi";
        private const string MenuMusicPath = "Assets/_Project/Audio/Placeholders/placeholder_menu_music.wav";
        private const string SfxLibraryPath = DataRoot + "/Audio/SfxLibrary.asset";

        // Menu palette (3D props; the UI palette lives in MenuUiFactory).
        private static readonly Color SandColor = new(0.93f, 0.85f, 0.6f);
        private static readonly Color OceanColor = new(0.03f, 0.38f, 0.5f);
        private static readonly Color TrunkColor = new(0.5f, 0.33f, 0.2f);
        private static readonly Color LeafColor = new(0.13f, 0.55f, 0.27f);

        [MenuItem("Surf & Submerge/Setup/Main Menu Scene", priority = -99)]
        private static void Setup() => Run();

        internal static void Run()
        {
            if (!OpenMenuScene())
                return;

            EnsureFolders();
            GenerateSprites();

            var characters = BuildCharacterCatalog();
            var boards = BuildBoardCatalog();
            var town = BuildTownCatalog();
            var maps = BuildMapCatalog();
            var achievements = BuildAchievementCatalog();
            var powerUps = Asset<PowerUpDatabase>($"{DataRoot}/PowerUps/PowerUpDatabase.asset");
            var chests = BuildTreasureChestCatalog();
            var wheel = BuildWheelDefinition(powerUps);
            var iap = BuildIapCatalog();

            BuildManagers(iap);
            BuildServices(characters, boards, town, maps, achievements, wheel, powerUps, chests);

            // The backdrop and UI are fully generated — rebuild them clean every run so layout
            // polish actually lands instead of being skipped by "already exists" checks.
            DestroyRoot("Environment");
            DestroyRoot("UI");

            BuildEnvironment();
            BuildUi(characters, boards, town, maps, achievements, iap, wheel);
            BuildMusic();
            WireClickSounds();

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            RegisterInBuildSettings();
            AssetDatabase.SaveAssets();

            Debug.Log("[MenuSceneSetup] Main Menu scene is ready: press Play in Menu.unity. " +
                      "PLAY loads the Game scene; every other button opens its live panel.");
        }

        // ==================== Scene / folders ====================

        private static bool OpenMenuScene()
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
            EnsureFolder(DataRoot, "Characters");
            EnsureFolder(DataRoot, "Boards");
            EnsureFolder(DataRoot, "Town");
            EnsureFolder(DataRoot, "Maps");
            EnsureFolder(DataRoot, "Achievements");
            EnsureFolder(DataRoot, "Wheel");
            EnsureFolder(DataRoot, "Iap");
            EnsureFolder(DataRoot, "Treasure");
            EnsureFolder("Assets/_Project", "Prefabs");
            EnsureFolder("Assets/_Project/Prefabs", "Menu");
            EnsureFolder("Assets/_Project", "Resources");
            EnsureFolder("Assets/_Project/Resources", "MenuUi");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void DestroyRoot(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                    return;
                }
        }

        // ==================== Generated UI sprites ====================

        /// <summary>
        /// The menu's look depends on three tiny generated 9-slice sprites: a rounded rect
        /// (cards/buttons), a blurred rounded rect (drop shadows) and a circle (handles, close
        /// buttons). Living under Resources lets runtime-built rows use them too.
        /// </summary>
        private static void GenerateSprites()
        {
            WriteSprite("ui_rounded", 64, new Vector4(24f, 24f, 24f, 24f), (x, y) =>
                RoundedAlpha(x, y, 64f, 18f));

            WriteSprite("ui_shadow", 128, new Vector4(56f, 56f, 56f, 56f), (x, y) =>
            {
                float dist = RoundedDistance(x, y, 128f, 34f, inset: 30f);
                return Mathf.Pow(Mathf.Clamp01(1f - (dist + 26f) / 52f), 2.2f);
            });

            WriteSprite("ui_circle", 64, Vector4.zero, (x, y) =>
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f)) - 30f;
                return Mathf.Clamp01(0.5f - dist / 1.5f);
            });

            WriteSprite("ui_glow", 128, Vector4.zero, (x, y) =>
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64f, 64f)) / 64f;
                float a = Mathf.Clamp01(1f - r);
                return a * a;
            });

            // Thin rounded-rect stroke for the glassmorphism cards' border — same rounding as
            // ui_rounded so it lines up exactly when stacked on top of it.
            WriteSprite("ui_ring", 64, new Vector4(24f, 24f, 24f, 24f), (x, y) =>
            {
                float dist = RoundedDistance(x, y, 64f, 18f, inset: 1.5f);
                return Mathf.Clamp01(1f - Mathf.Abs(dist) / 2.2f);
            });

            // Right-pointing PLAY glyph.
            WriteSprite("ui_triangle", 64, Vector4.zero, TriangleAlpha);

            // Crisp full-bleed circle for the Daily Spin wheel — ui_circle's soft edge (built for
            // small handles) would blur badly stretched to wheel size, so this one keeps the AA
            // band to a couple of pixels regardless of final on-screen scale.
            WriteSprite("ui_wheel_disc", 256, Vector4.zero, (x, y) =>
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(128f, 128f)) - 126f;
                return Mathf.Clamp01(0.5f - dist / 1.2f);
            });
        }

        private static readonly Vector2 TriA = new(16f, 48f);
        private static readonly Vector2 TriB = new(16f, 16f);
        private static readonly Vector2 TriC = new(50f, 32f);

        /// <summary>3x3 supersampled coverage of a fixed right-pointing triangle — cheap, winding-safe AA.</summary>
        private static float TriangleAlpha(int x, int y)
        {
            const int samples = 3;
            int hits = 0;
            for (int sy = 0; sy < samples; sy++)
                for (int sx = 0; sx < samples; sx++)
                {
                    var p = new Vector2(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples);
                    if (InsideTriangle(p))
                        hits++;
                }
            return hits / (float)(samples * samples);
        }

        private static bool InsideTriangle(Vector2 p)
        {
            float d1 = Cross(p - TriA, TriB - TriA);
            float d2 = Cross(p - TriB, TriC - TriB);
            float d3 = Cross(p - TriC, TriA - TriC);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        private static float RoundedAlpha(int x, int y, float size, float radius) =>
            Mathf.Clamp01(0.5f - RoundedDistance(x, y, size, radius, 1.5f) / 1.5f);

        /// <summary>Signed distance from a pixel center to a rounded rect inset from the texture edge.</summary>
        private static float RoundedDistance(int x, int y, float size, float radius, float inset)
        {
            float half = size * 0.5f;
            float px = x + 0.5f - half;
            float py = y + 0.5f - half;
            float extent = half - inset - radius;
            float dx = Mathf.Abs(px) - extent;
            float dy = Mathf.Abs(py) - extent;
            var outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
        }

        private static void WriteSprite(string name, int size, Vector4 border, System.Func<int, int, float> alpha)
        {
            string path = $"{SpriteFolder}/{name}.png";
            if (File.Exists(path))
                return; // regenerating identical pixels would only churn the importer

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
            tex.SetPixels32(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static Sprite SpriteAsset(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");

        // ==================== Data: catalogs ====================

        private static CharacterDatabase BuildCharacterCatalog()
        {
            var defs = new[]
            {
                Character("kai", "Kai", "Grew up on this beach. Always ready.", true, UnlockMethod.Starter, 0),
                Character("marina", "Marina", "Free-diver with fins for feet.", false, UnlockMethod.Coins, 750),
                Character("koa", "Koa", "Big-wave veteran, bigger grin.", false, UnlockMethod.Pieces, 20),
                Character("pearl", "Pearl", "Rumored to sleep in the reef.", false, UnlockMethod.Pearls, 45),
            };

            var db = Asset<CharacterDatabase>($"{DataRoot}/Characters/CharacterDatabase.asset");
            FillObjectArrayIfEmpty(db, "_characters", defs);
            return db;
        }

        private static CharacterDefinition Character(string id, string name, string desc, bool starter,
            UnlockMethod method, int cost)
        {
            var c = Asset<CharacterDefinition>($"{DataRoot}/Characters/character_{id}.asset");
            // Re-applied every run (like Mat()) so the economy redesign's tiers actually land on
            // catalogs that were already generated by an earlier setup pass.
            c.Id = id;
            c.DisplayName = name;
            c.Description = desc;
            c.IsStarter = starter;
            c.Method = method;
            c.UnlockCost = cost;
            EditorUtility.SetDirty(c);
            return c;
        }

        private static BoardDatabase BuildBoardCatalog()
        {
            var defs = new[]
            {
                Board("driftwood", "Driftwood", "The trusty starter plank.", true, UnlockMethod.Starter, 0, BoardPerk.None, 0f, 1f),
                Board("coral_cruiser", "Coral Cruiser", "Pulls nearby coins to you.", false, UnlockMethod.Coins, 600, BoardPerk.Magnet, 2.5f, 1f),
                Board("wave_blade", "Wave Blade", "Cuts the water a touch faster.", false, UnlockMethod.Pieces, 15, BoardPerk.Speed, 0.08f, 1.08f),
                Board("golden_curl", "Golden Curl", "Score shines +25% brighter.", false, UnlockMethod.Pearls, 50, BoardPerk.Score, 1.25f, 1f),
            };

            var db = Asset<BoardDatabase>($"{DataRoot}/Boards/BoardDatabase.asset");
            FillObjectArrayIfEmpty(db, "_boards", defs);
            return db;
        }

        private static BoardDefinition Board(string id, string name, string desc, bool starter,
            UnlockMethod method, int cost, BoardPerk perk, float perkValue, float speed)
        {
            var b = Asset<BoardDefinition>($"{DataRoot}/Boards/board_{id}.asset");
            // Re-applied every run (like Mat()) so the economy redesign's tiers actually land on
            // catalogs that were already generated by an earlier setup pass.
            b.Id = id;
            b.DisplayName = name;
            b.Description = desc;
            b.IsStarter = starter;
            b.Method = method;
            b.UnlockCost = cost;
            b.Perk = perk;
            b.PerkValue = perkValue;
            b.SpeedMultiplier = speed;
            EditorUtility.SetDirty(b);
            return b;
        }

        private static TownDatabase BuildTownCatalog()
        {
            var defs = new[]
            {
                Building("surf_shack", "Surf Shack", "Coins earned in runs +5% per level.",
                    TownPerk.CoinBonus, (400, 0.05f), (1200, 0.1f), (3000, 0.15f), (8000, 0.25f)),
                Building("lighthouse", "Lighthouse", "Score earned in runs +5% per level.",
                    TownPerk.ScoreBonus, (500, 0.05f), (1500, 0.1f), (4000, 0.15f), (10000, 0.25f)),
                Building("tiki_bar", "Tiki Bar", "Power-ups last longer.",
                    TownPerk.PowerUpDuration, (800, 0.1f), (2400, 0.2f), (6000, 0.35f)),
                Building("pier", "Fishing Pier", "A little extra coin from every catch.",
                    TownPerk.CoinBonus, (1000, 0.05f), (3000, 0.1f), (9000, 0.2f)),
            };

            var db = Asset<TownDatabase>($"{DataRoot}/Town/TownDatabase.asset");
            FillObjectArrayIfEmpty(db, "_buildings", defs);
            return db;
        }

        private static TownBuildingDefinition Building(string id, string name, string desc,
            TownPerk perk, params (int cost, float value)[] levels) =>
            Asset<TownBuildingDefinition>($"{DataRoot}/Town/building_{id}.asset", b =>
            {
                b.Id = id;
                b.DisplayName = name;
                b.Description = desc;
                b.Perk = perk;
                b.Levels = new TownBuildingDefinition.Level[levels.Length];
                for (int i = 0; i < levels.Length; i++)
                    b.Levels[i] = new TownBuildingDefinition.Level { Cost = levels[i].cost, PerkValue = levels[i].value };
            });

        private static MapDatabase BuildMapCatalog()
        {
            var defs = new[]
            {
                Map("tropical_cove", "Tropical Cove", "The home reef. Warm water, easy lines.", true, 0),
                Map("pirate_bay", "Pirate Bay", "Wrecks and sandbars off a smuggler's cove.", false, 1500),
                Map("ice_fjord", "Ice Fjord", "Cold water, glassy swells, drifting bergs.", false, 3500),
                Map("coral_abyss", "Coral Abyss", "Where the reef drops into the deep blue.", false, 6000),
            };

            var db = Asset<MapDatabase>($"{DataRoot}/Maps/MapDatabase.asset");
            FillObjectArrayIfEmpty(db, "_maps", defs);
            return db;
        }

        private static MapDefinition Map(string id, string name, string desc, bool starter, int cost) =>
            Asset<MapDefinition>($"{DataRoot}/Maps/map_{id}.asset", m =>
            {
                m.Id = id;
                m.DisplayName = name;
                m.Description = desc;
                m.IsStarter = starter;
                m.UnlockCost = cost;
            });

        private static AchievementDatabase BuildAchievementCatalog()
        {
            var db = Asset<AchievementDatabase>($"{DataRoot}/Achievements/AchievementDatabase.asset");
            if (db.Achievements == null || db.Achievements.Count == 0) // keep hand-tuned catalogs
            {
                db.EditorSetAchievements(AchievementSeeder.BuildCatalog());
                EditorUtility.SetDirty(db);
            }
            return db;
        }

        /// <summary>
        /// Daily Spin reward table: Coin (high odds) → PowerUp (medium) → shard Pieces (low) →
        /// Pearl (lower) → Mystery Chest (lowest), per the economy redesign. Always rebuilt
        /// (unlike the other seed catalogs) since this is an intentional redesign of the whole
        /// table, not organic hand-tuning to preserve.
        /// </summary>
        private static WheelDefinition BuildWheelDefinition(PowerUpDatabase powerUps)
        {
            var wheel = Asset<WheelDefinition>($"{DataRoot}/Wheel/WheelDefinition.asset");

            (string label, RewardKind kind, int amount, string itemId, float weight)[] plan =
            {
                ("100", RewardKind.Coins, 100, null, 20f),
                ("250", RewardKind.Coins, 250, null, 16f),
                ("500", RewardKind.Coins, 500, null, 12f),
                ("1000", RewardKind.Coins, 1000, null, 7f),
                ("x2 COIN", RewardKind.PowerUp, 0, PowerUpId(powerUps, PowerUpType.DoubleCoins), 7f),
                ("x2 SCORE", RewardKind.PowerUp, 0, PowerUpId(powerUps, PowerUpType.DoubleScore), 7f),
                ("MAGNET", RewardKind.PowerUp, 0, PowerUpId(powerUps, PowerUpType.Magnet), 6f),
                ("SHIELD", RewardKind.PowerUp, 0, PowerUpId(powerUps, PowerUpType.Shield), 6f),
                ("CHAR PIECE", RewardKind.CharacterPieces, 3, null, 6f),
                ("BOARD PIECE", RewardKind.BoardPieces, 3, null, 6f),
                ("1 PEARL", RewardKind.Pearls, 1, null, 3f),
                ("3 PEARLS", RewardKind.Pearls, 3, null, 2f),
                ("5 PEARLS", RewardKind.Pearls, 5, null, 1f),
                ("10 PEARLS", RewardKind.Pearls, 10, null, 0.5f),
                ("CHEST", RewardKind.MysteryChest, 0, null, 0.5f),
            };

            var so = new SerializedObject(wheel);
            var segments = so.FindProperty("_segments");
            segments.arraySize = plan.Length;
            for (int i = 0; i < plan.Length; i++)
            {
                var seg = segments.GetArrayElementAtIndex(i);
                seg.FindPropertyRelative("Label").stringValue = plan[i].label;
                seg.FindPropertyRelative("Weight").floatValue = plan[i].weight;
                seg.FindPropertyRelative("Color").colorValue =
                    Color.HSVToRGB(i / (float)plan.Length, 0.55f, 0.95f);
                var reward = seg.FindPropertyRelative("Reward");
                reward.FindPropertyRelative("Kind").enumValueIndex = (int)plan[i].kind;
                reward.FindPropertyRelative("Amount").intValue = plan[i].amount;
                reward.FindPropertyRelative("ItemId").stringValue = plan[i].itemId ?? string.Empty;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wheel);
            return wheel;
        }

        private static string PowerUpId(PowerUpDatabase database, PowerUpType type) =>
            database != null ? database.GetByType(type)?.Id : null;

        private static IapCatalog BuildIapCatalog()
        {
            var catalog = Asset<IapCatalog>($"{DataRoot}/Iap/IapCatalog.asset");

            // Always rebuilt: the Gems→Pearls rebrand is an intentional redesign, not hand-tuning
            // to preserve (same reasoning as the wheel table).
            catalog.EditorSetProducts(new[]
            {
                Product("com.surfsubmerge.remove_ads", IapProductType.NonConsumable, "Remove Ads",
                    "No more banners or interstitials. Ever.", removesAds: true),
                Product("com.surfsubmerge.coins_small", IapProductType.Consumable, "Pouch of Coins",
                    "2,500 coins for the beach fund.", Reward.Coins(2500)),
                Product("com.surfsubmerge.coins_large", IapProductType.Consumable, "Chest of Coins",
                    "15,000 coins. Build the whole town.", Reward.Coins(15000)),
                Product("com.surfsubmerge.pearls_pack", IapProductType.Consumable, "Pearl Cache",
                    "25 pearls, straight from the reef.", Reward.Pearls(25)),
            });
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static IapProduct Product(string id, IapProductType type, string name, string desc,
            Reward? reward = null, bool removesAds = false) => new()
        {
            ProductId = id,
            Type = type,
            DisplayName = name,
            Description = desc,
            Rewards = reward.HasValue ? new[] { reward.Value } : System.Array.Empty<Reward>(),
            RemovesAds = removesAds,
        };

        /// <summary>
        /// Seeds a single varied "Mystery Chest" for the Daily Spin's rarest prize to resolve
        /// into — RewardService rolls it directly (no world-pickup prefab needed for this path).
        /// </summary>
        private static TreasureChestDatabase BuildTreasureChestCatalog()
        {
            var chest = Asset<TreasureChestDefinition>($"{DataRoot}/Treasure/chest_mystery.asset");
            var so = new SerializedObject(chest);

            (string label, RewardKind kind, int amount, float weight)[] plan =
            {
                ("1000 Coins", RewardKind.Coins, 1000, 30f),
                ("2000 Coins", RewardKind.Coins, 2000, 15f),
                ("5 Pearls", RewardKind.Pearls, 5, 15f),
                ("15 Pearls", RewardKind.Pearls, 15, 5f),
                ("5 Character Pieces", RewardKind.CharacterPieces, 5, 15f),
                ("5 Board Pieces", RewardKind.BoardPieces, 5, 15f),
            };

            var loot = so.FindProperty("_loot");
            loot.arraySize = plan.Length;
            for (int i = 0; i < plan.Length; i++)
            {
                var entry = loot.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Label").stringValue = plan[i].label;
                entry.FindPropertyRelative("Weight").floatValue = plan[i].weight;
                var reward = entry.FindPropertyRelative("Reward");
                reward.FindPropertyRelative("Kind").enumValueIndex = (int)plan[i].kind;
                reward.FindPropertyRelative("Amount").intValue = plan[i].amount;
                reward.FindPropertyRelative("ItemId").stringValue = string.Empty;
            }
            so.FindProperty("_spawnWeight").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(chest);

            var db = Asset<TreasureChestDatabase>($"{DataRoot}/Treasure/TreasureChestDatabase.asset");
            FillObjectArrayIfEmpty(db, "_chests", new Object[] { chest });
            return db;
        }

        // ==================== Scene: managers / services ====================

        private static void BuildManagers(IapCatalog iap)
        {
            Ensure<GameManager>(SceneRoot("GameManager"));
            Ensure<PoolManager>(SceneRoot("PoolManager"));
            Ensure<SaveManager>(SceneRoot("SaveManager"));
            Ensure<UIManager>(SceneRoot("UIManager"));

            var audio = SceneRoot("AudioManager");
            var manager = Ensure<AudioManager>(audio);
            if (audio.transform.Find("MusicSource") == null)
            {
                var musicChild = new GameObject("MusicSource").transform;
                musicChild.SetParent(audio.transform, false);
                var source = musicChild.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                SetRefs(manager, ("_musicSource", source));
            }

            var iapManager = Ensure<IapManager>(SceneRoot("IapManager"));
            SetRefs(iapManager, ("_catalog", iap));
        }

        private static void BuildServices(CharacterDatabase characters, BoardDatabase boards,
            TownDatabase town, MapDatabase maps, AchievementDatabase achievements, WheelDefinition wheel,
            PowerUpDatabase powerUps, TreasureChestDatabase chests)
        {
            var services = SceneRoot("Services");
            Ensure<WalletService>(services);
            Ensure<PieceWalletService>(services);
            Ensure<PendingPowerUpService>(services);
            SetRefs(Ensure<RewardService>(services), ("_powerUps", powerUps), ("_chests", chests));
            SetRefs(Ensure<CharacterService>(services), ("_database", characters));
            SetRefs(Ensure<BoardService>(services), ("_database", boards));
            SetRefs(Ensure<TownService>(services), ("_database", town));
            SetRefs(Ensure<MapService>(services), ("_database", maps));
            SetRefs(Ensure<AchievementService>(services), ("_database", achievements));
            SetRefs(Ensure<DailyWheelService>(services), ("_wheel", wheel));
        }

        // ==================== Scene: tropical backdrop ====================

        private static void BuildEnvironment()
        {
            BuildSkyAndLight();
            BuildCamera();

            var env = SceneRoot("Environment");
            BuildOcean(env.transform);
            BuildIsland(env.transform);
            BuildBirds(env.transform);
            BuildDolphins(env.transform);
            BuildClouds(env.transform);
            BuildSunGlitter(env.transform);
        }

        private static void BuildSkyAndLight()
        {
            var skybox = MaterialAsset($"{MaterialFolder}/MenuSkybox.mat", () =>
            {
                var mat = new Material(Shader.Find("Skybox/Procedural"));
                mat.SetFloat("_AtmosphereThickness", 0.85f);
                mat.SetFloat("_Exposure", 1.35f);
                mat.SetColor("_SkyTint", new Color(0.45f, 0.7f, 0.85f));
                mat.SetColor("_GroundColor", new Color(0.35f, 0.55f, 0.6f));
                return mat;
            });
            RenderSettings.skybox = skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.65f, 0.85f, 0.92f);
            RenderSettings.fogDensity = 0.007f;

            var sunGo = SceneRoot("Sun");
            var sun = Ensure<Light>(sunGo);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.82f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            sunGo.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            RenderSettings.sun = sun;
        }

        private static void BuildCamera()
        {
            var camGo = SceneRoot("MenuCamera");
            var cam = Ensure<Camera>(camGo);
            camGo.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 55f;
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 3.2f, -12f), Quaternion.Euler(6f, 0f, 0f));
            Ensure<AudioListener>(camGo);
            Ensure<MenuCameraDrift>(camGo);
        }

        private static void BuildOcean(Transform env)
        {
            var ocean = new GameObject("Ocean", typeof(MeshFilter), typeof(MeshRenderer), typeof(MenuOcean));
            ocean.transform.SetParent(env, false);
            // High smoothness + a hint of metallic = the sky and sun mirror in the swells.
            var mat = Mat("MenuOcean", OceanColor, smoothness: 0.94f);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0.18f);
            ocean.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Slower, slightly taller swells read calmer and more premium than the default choppy roll.
            var waves = ocean.GetComponent<MenuOcean>();
            var so = new SerializedObject(waves);
            so.FindProperty("_swellHeight").floatValue = 0.4f;
            so.FindProperty("_rippleHeight").floatValue = 0.1f;
            so.FindProperty("_speed").floatValue = 0.6f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A soft warm streak on the water under the sun — a cheap specular glitter band.</summary>
        private static void BuildSunGlitter(Transform env)
        {
            var glitter = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glitter.name = "SunGlitter";
            Object.DestroyImmediate(glitter.GetComponent<Collider>());
            glitter.transform.SetParent(env, false);
            glitter.transform.SetPositionAndRotation(new Vector3(4.5f, 0.55f, 9f), Quaternion.Euler(90f, 0f, 15f));
            glitter.transform.localScale = new Vector3(11f, 4f, 1f);

            var mat = MaterialAsset($"{MaterialFolder}/MenuSunGlitter.mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetFloat("_Surface", 1f); // transparent
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.One); // additive: pure light on the water
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)RenderQueue.Transparent;
                m.color = new Color(1f, 0.9f, 0.65f, 0.28f);
                return m;
            });
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpriteFolder}/ui_glow.png");
            if (glowTex != null && mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", glowTex);
            glitter.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var sway = glitter.AddComponent<SwayAnimator>();
            var so = new SerializedObject(sway);
            so.FindProperty("_rotationAmplitude").vector3Value = Vector3.zero;
            so.FindProperty("_positionAmplitude").vector3Value = new Vector3(0.6f, 0.05f, 0.4f);
            so.FindProperty("_positionSpeed").floatValue = 0.25f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildIsland(Transform env)
        {
            var island = new GameObject("Island");
            island.transform.SetParent(env, false);
            island.transform.position = new Vector3(0f, 0f, 15f);

            BuildFoamRing(island.transform);

            var sand = Mat("MenuSand", SandColor, 0.1f);
            Visual(PrimitiveType.Sphere, island.transform, "Sand", new Vector3(0f, -0.4f, 0f),
                new Vector3(18f, 1.6f, 10f), sand);

            BuildPalm(island.transform, new Vector3(-4.5f, 0.35f, -1.5f), 7f, 0f);
            BuildPalm(island.transform, new Vector3(0.8f, 0.45f, 1.5f), -5f, 2.1f);
            BuildPalm(island.transform, new Vector3(5.2f, 0.3f, -0.5f), 10f, 4.4f);
        }

        /// <summary>A soft, pale halo just below the sand's waterline that reads as shallow-water foam.</summary>
        private static void BuildFoamRing(Transform island)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.name = "FoamRing";
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(island, false);
            ring.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            ring.transform.localScale = new Vector3(21f, 0.4f, 12.5f);

            var mat = MaterialAsset($"{MaterialFolder}/MenuFoamRing.mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                var m = new Material(shader);
                m.SetFloat("_Surface", 1f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)RenderQueue.Transparent;
                m.color = new Color(0.88f, 0.97f, 0.97f, 0.45f);
                return m;
            });
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void BuildPalm(Transform island, Vector3 position, float leanDegrees, float phase)
        {
            var trunkMat = Mat("MenuTrunk", TrunkColor, 0.05f);
            var leafMat = Mat("MenuLeaf", LeafColor, 0.15f);

            var palm = new GameObject("Palm");
            palm.transform.SetParent(island, false);
            palm.transform.localPosition = position;
            palm.transform.localRotation = Quaternion.Euler(0f, 0f, leanDegrees);

            // Two tapered segments (thick base, thinner crown) read as a real palm trunk instead
            // of a uniform pole.
            Visual(PrimitiveType.Cylinder, palm.transform, "TrunkLower", new Vector3(0f, 0.75f, 0f),
                new Vector3(0.36f, 0.75f, 0.36f), trunkMat);
            Visual(PrimitiveType.Cylinder, palm.transform, "TrunkUpper", new Vector3(0f, 2.15f, 0f),
                new Vector3(0.24f, 0.65f, 0.24f), trunkMat);

            var head = new GameObject("Head");
            head.transform.SetParent(palm.transform, false);
            head.transform.localPosition = new Vector3(0f, 2.85f, 0f);
            var sway = head.AddComponent<SwayAnimator>();
            SetFloat(sway, "_phase", phase);

            const int fronds = 7;
            for (int i = 0; i < fronds; i++)
            {
                var frondRot = Quaternion.Euler(-24f, i * (360f / fronds), 0f);
                var frondPos = frondRot * new Vector3(0f, 0f, 1.05f);

                // Two thin blades splayed into a shallow V read more like a real frond than one
                // flat plank.
                var bladeA = Visual(PrimitiveType.Cube, head.transform, $"Frond_{i}_A",
                    frondPos, new Vector3(0.16f, 0.045f, 2.1f), leafMat);
                bladeA.transform.localRotation = frondRot * Quaternion.Euler(0f, 6f, 0f);

                var bladeB = Visual(PrimitiveType.Cube, head.transform, $"Frond_{i}_B",
                    frondPos, new Vector3(0.16f, 0.045f, 2.1f), leafMat);
                bladeB.transform.localRotation = frondRot * Quaternion.Euler(0f, -6f, 0f);
            }

            Visual(PrimitiveType.Sphere, head.transform, "Coconut_A", new Vector3(0.22f, -0.18f, 0.1f),
                Vector3.one * 0.3f, trunkMat);
            Visual(PrimitiveType.Sphere, head.transform, "Coconut_B", new Vector3(-0.18f, -0.2f, -0.12f),
                Vector3.one * 0.3f, trunkMat);
        }

        private static void BuildBirds(Transform env)
        {
            var white = Mat("MenuBirdWhite", new Color(0.97f, 0.97f, 0.95f), 0.2f);
            var flock = new GameObject("Birds");
            flock.transform.SetParent(env, false);

            for (int i = 0; i < 4; i++)
            {
                var bird = new GameObject($"Gull_{i}");
                bird.transform.SetParent(flock.transform, false);

                Visual(PrimitiveType.Capsule, bird.transform, "Body", Vector3.zero,
                    new Vector3(0.16f, 0.28f, 0.16f), white)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var leftWing = new GameObject("LeftWing").transform;
                leftWing.SetParent(bird.transform, false);
                Visual(PrimitiveType.Cube, leftWing, "Feathers", new Vector3(-0.42f, 0f, 0f),
                    new Vector3(0.8f, 0.03f, 0.24f), white);

                var rightWing = new GameObject("RightWing").transform;
                rightWing.SetParent(bird.transform, false);
                Visual(PrimitiveType.Cube, rightWing, "Feathers", new Vector3(0.42f, 0f, 0f),
                    new Vector3(0.8f, 0.03f, 0.24f), white);

                var flight = bird.AddComponent<MenuBird>();
                var so = new SerializedObject(flight);
                so.FindProperty("_center").vector3Value = new Vector3(i * 2f - 3f, 8.5f + i, 14f);
                so.FindProperty("_radius").floatValue = 11f + i * 2.5f;
                so.FindProperty("_speed").floatValue = 0.05f + i * 0.012f;
                so.FindProperty("_phase").floatValue = i * 1.7f;
                so.FindProperty("_leftWing").objectReferenceValue = leftWing;
                so.FindProperty("_rightWing").objectReferenceValue = rightWing;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// A small pod of dolphins that spend most of their time hidden below the opaque ocean
        /// surface and occasionally breach in a short arcing leap — "arada bir geçen yunuslar".
        /// </summary>
        private static void BuildDolphins(Transform env)
        {
            var skin = Mat("MenuDolphinSkin", new Color(0.4f, 0.5f, 0.58f), 0.5f);
            var pod = new GameObject("Dolphins");
            pod.transform.SetParent(env, false);

            (Vector3 center, float phase)[] plan =
            {
                (new Vector3(-6f, -2.5f, 11f), 0f),
                (new Vector3(5f, -2.5f, 13f), 6f),
            };

            for (int i = 0; i < plan.Length; i++)
            {
                var dolphin = new GameObject($"Dolphin_{i}");
                dolphin.transform.SetParent(pod.transform, false);

                Visual(PrimitiveType.Capsule, dolphin.transform, "Body", Vector3.zero,
                    new Vector3(0.5f, 1f, 0.5f), skin)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var dorsal = Visual(PrimitiveType.Cube, dolphin.transform, "DorsalFin",
                    new Vector3(0f, 0.55f, 0f), new Vector3(0.06f, 0.4f, 0.35f), skin);
                dorsal.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

                var tail = new GameObject("Tail").transform;
                tail.SetParent(dolphin.transform, false);
                tail.localPosition = new Vector3(-1.05f, 0f, 0f);
                Visual(PrimitiveType.Cube, tail, "Fluke", Vector3.zero,
                    new Vector3(0.5f, 0.06f, 0.45f), skin);

                var leap = dolphin.AddComponent<MenuDolphin>();
                var so = new SerializedObject(leap);
                so.FindProperty("_center").vector3Value = plan[i].center;
                so.FindProperty("_travelDirection").vector3Value = Vector3.right;
                so.FindProperty("_span").floatValue = 7f;
                so.FindProperty("_cycleDuration").floatValue = 12f;
                so.FindProperty("_leapDuration").floatValue = 1.6f;
                so.FindProperty("_leapHeight").floatValue = 1.1f;
                so.FindProperty("_diveDepth").floatValue = 2.5f;
                so.FindProperty("_phase").floatValue = plan[i].phase;
                so.FindProperty("_tail").objectReferenceValue = tail;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildClouds(Transform env)
        {
            var white = Mat("MenuCloud", new Color(1f, 1f, 1f, 1f), 0f);
            var clouds = new GameObject("Clouds");
            clouds.transform.SetParent(env, false);

            for (int i = 0; i < 4; i++)
            {
                var cloud = new GameObject($"Cloud_{i}");
                cloud.transform.SetParent(clouds.transform, false);
                cloud.transform.localPosition = new Vector3(i * 13f - 20f, 11f + (i % 2) * 3.5f, 32f + i * 7f);
                cloud.transform.localScale = Vector3.one * (0.8f + i % 3 * 0.35f);

                Visual(PrimitiveType.Sphere, cloud.transform, "Puff_A", Vector3.zero, new Vector3(6f, 1.6f, 2.6f), white);
                Visual(PrimitiveType.Sphere, cloud.transform, "Puff_B", new Vector3(2.4f, 0.4f, 0f), new Vector3(3.6f, 1.9f, 2.2f), white);
                Visual(PrimitiveType.Sphere, cloud.transform, "Puff_C", new Vector3(-2.6f, 0.3f, 0.4f), new Vector3(3.2f, 1.5f, 2f), white);

                var drift = cloud.AddComponent<SwayAnimator>();
                var so = new SerializedObject(drift);
                so.FindProperty("_rotationAmplitude").vector3Value = Vector3.zero;
                so.FindProperty("_positionAmplitude").vector3Value = new Vector3(3f, 0.3f, 0f);
                so.FindProperty("_positionSpeed").floatValue = 0.07f;
                so.FindProperty("_phase").floatValue = i * 2.3f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ==================== Scene: UI ====================

        private static void BuildUi(CharacterDatabase characters, BoardDatabase boards,
            TownDatabase town, MapDatabase maps, AchievementDatabase achievements, IapCatalog iap,
            WheelDefinition wheel)
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var uiRoot = SceneRoot("UI");
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(uiRoot.transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Match = 0 (width-locked): this is a portrait-only phone game, so devices only ever
            // differ from the reference by being a *taller* aspect ratio (1080x2340, x2400, ...).
            // Locking to width keeps the canvas exactly 1080 units wide on every device — side-by-
            // side buttons can never overflow past the screen edge — and any extra device height
            // just adds breathing room below Settings instead of squeezing the layout.
            scaler.matchWidthOrHeight = 0f;

            var safe = new GameObject("SafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)safe.transform);
            safe.AddComponent<SafeAreaFitter>();

            BuildWalletHeader(safe.transform);
            BuildLogo(safe.transform);

            // Vertical rhythm below the logo (logo bottom edge sits at y=1330 from the bottom,
            // i.e. 1920 - (400 - 380/2) — see BuildLogo). Every row height + gap is accounted
            // for explicitly so nothing can drift into the next row, and the 1920 reference
            // height is the *worst case*: match=0 means taller devices only add margin below
            // the last grid row, they never compress this stack.
            var playGlow = new GameObject("PlayGlow", typeof(RectTransform), typeof(Image));
            playGlow.transform.SetParent(safe.transform, false);
            var playGlowRt = (RectTransform)playGlow.transform;
            playGlowRt.anchorMin = playGlowRt.anchorMax = new Vector2(0.5f, 0f);
            playGlowRt.anchoredPosition = new Vector2(0f, 1210f);
            playGlowRt.sizeDelta = new Vector2(760f, 300f);
            var playGlowImg = playGlow.GetComponent<Image>();
            playGlowImg.sprite = MenuUiFactory.Glow;
            playGlowImg.color = new Color(MenuUiFactory.Accent.r, MenuUiFactory.Accent.g, MenuUiFactory.Accent.b, 0.25f);
            playGlowImg.raycastTarget = false;
            playGlow.AddComponent<GlowPulse>();

            // Big, elegant CTA: opaque (not glass, unlike the grid) so it stays the clear focal
            // point. pixelsPerUnitMultiplier < 1 enlarges the 9-slice corners so a short, wide
            // button reads as a rounded stadium/pill rather than a rounded rectangle.
            var play = BigButton(safe.transform, "PlayButton", "PLAY", new Vector2(0.5f, 0f),
                new Vector2(0f, 1210f), new Vector2(620f, 160f), MenuUiFactory.Accent, 64);
            play.GetComponent<Image>().pixelsPerUnitMultiplier = 0.3f;

            var playIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            playIcon.transform.SetParent(play.transform, false);
            var playIconRt = (RectTransform)playIcon.transform;
            playIconRt.anchorMin = playIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            playIconRt.anchoredPosition = new Vector2(-150f, 0f);
            playIconRt.sizeDelta = new Vector2(46f, 46f);
            var playIconImg = playIcon.GetComponent<Image>();
            playIconImg.sprite = SpriteAsset("ui_triangle");
            playIconImg.raycastTarget = false;

            var playLabel = play.GetComponentInChildren<Text>();
            if (playLabel != null)
                ((RectTransform)playLabel.transform).anchoredPosition += new Vector2(28f, 0f);

            // Secondary buttons: a single 2×4 glassmorphism card grid (Settings now lives in the
            // grid instead of on its own row). 495 wide at ±263 offset keeps the right edge at
            // 510.5 — inside the guaranteed 540-unit half-width (canvas is always exactly 1080
            // units wide with match=0). Each card gets a small tinted badge glyph for quick
            // category recognition without needing real icon art.
            var skyBlue = new Color(0.55f, 0.75f, 1f);
            var coral = new Color(1f, 0.55f, 0.45f);
            (string name, string label, string badge, Color tint)[] grid =
            {
                ("CharactersButton", "CHARACTERS", "C", MenuUiFactory.Accent),
                ("BoardsButton", "BOARDS", "B", MenuUiFactory.Gold),
                ("TownButton", "TOWN", "T", skyBlue),
                ("MapsButton", "MAPS", "M", coral),
                ("ShopButton", "SHOP", "$", MenuUiFactory.Gold),
                ("DailyRewardButton", "DAILY REWARD", "R", MenuUiFactory.Accent),
                ("AchievementsButton", "ACHIEVEMENTS", "A", skyBlue),
                ("SettingsButton", "SETTINGS", "S", coral),
            };
            float[] rowY = { 1046f, 1046f, 892f, 892f, 738f, 738f, 584f, 584f };
            var cardTint = new Color(0.04f, 0.16f, 0.26f, 0.34f);
            var buttons = new Button[grid.Length];
            for (int i = 0; i < grid.Length; i++)
            {
                float x = i % 2 == 0 ? -263f : 263f;
                buttons[i] = BigButton(safe.transform, grid[i].name, grid[i].label, new Vector2(0.5f, 0f),
                    new Vector2(x, rowY[i]), new Vector2(495f, 130f), cardTint, 32,
                    glass: true, badgeLabel: grid[i].badge, badgeTint: grid[i].tint);
            }

            // Panels.
            var charactersPanel = ListPanel<CharacterSelectPanel>(safe.transform, "CharactersPanel", "CHARACTERS",
                p => SetRefs(p, ("_database", characters)));
            var boardsPanel = ListPanel<BoardSelectPanel>(safe.transform, "BoardsPanel", "BOARDS",
                p => SetRefs(p, ("_database", boards)));
            var townPanel = ListPanel<TownPanel>(safe.transform, "TownPanel", "TOWN",
                p => SetRefs(p, ("_database", town)), withHeader: true);
            var mapsPanel = ListPanel<MapSelectPanel>(safe.transform, "MapsPanel", "MAPS",
                p => SetRefs(p, ("_database", maps)));
            var shopPanel = ListPanel<ShopPanel>(safe.transform, "ShopPanel", "SHOP",
                p => SetRefs(p, ("_catalog", iap)));
            var dailyPanel = BuildDailySpinPanel(safe.transform, wheel);
            var achievementsPanel = ListPanel<AchievementsPanel>(safe.transform, "AchievementsPanel", "ACHIEVEMENTS",
                p => SetRefs(p, ("_database", achievements)), withHeader: true);
            var settingsPanel = BuildSettingsPanel(safe.transform);

            // First-run onboarding: name + starting-surfer overlay. It builds its own UI at
            // runtime and self-destructs instantly when a Username is already saved, so this
            // is just the (empty) host object; last sibling keeps it above the whole menu.
            var firstRun = new GameObject("FirstRunSetup", typeof(RectTransform));
            firstRun.transform.SetParent(safe.transform, false);
            Stretch((RectTransform)firstRun.transform);
            SetRefs(firstRun.AddComponent<FirstRunSetup>(), ("_database", characters));

            // Hub wiring.
            var menu = canvasGo.AddComponent<MainMenuScreen>();
            var so = new SerializedObject(menu);
            so.FindProperty("_playButton").objectReferenceValue = play;
            var entries = so.FindProperty("_panels");
            (Button button, MenuPanel panel)[] pairs =
            {
                (buttons[0], charactersPanel), (buttons[1], boardsPanel),
                (buttons[2], townPanel), (buttons[3], mapsPanel),
                (buttons[4], shopPanel), (buttons[5], dailyPanel),
                (buttons[6], achievementsPanel), (buttons[7], settingsPanel),
            };
            entries.arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Button").objectReferenceValue = pairs[i].button;
                entry.FindPropertyRelative("Panel").objectReferenceValue = pairs[i].panel;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWalletHeader(Transform safe)
        {
            var header = new GameObject("WalletHeader", typeof(RectTransform));
            header.transform.SetParent(safe, false);
            var rt = (RectTransform)header.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -28f);
            rt.sizeDelta = new Vector2(0f, 92f);

            var coins = WalletPill(header.transform, "Coins", "COINS", MenuUiFactory.Gold,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f));
            var pearls = WalletPill(header.transform, "Pearls", "PEARL", MenuUiFactory.Pearl,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f));

            var hud = header.AddComponent<WalletHud>();
            SetRefs(hud, ("_coinsText", coins), ("_pearlsText", pearls));
        }

        private static Text WalletPill(Transform header, string name, string label, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            var pill = new GameObject(name + "Pill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(header, false);
            var rt = (RectTransform)pill.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(290f, 92f);
            MenuUiFactory.GlassCard(pill, new Color(0.04f, 0.14f, 0.22f, 0.4f));
            AddShadow(rt, 10f, new Vector2(0f, -5f));

            const float badgeDiameter = 60f;
            var badge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(pill.transform, false);
            var badgeRt = (RectTransform)badge.transform;
            badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(18f + badgeDiameter * 0.5f, 0f);
            badgeRt.sizeDelta = new Vector2(badgeDiameter, badgeDiameter);
            var badgeImg = badge.GetComponent<Image>();
            badgeImg.sprite = SpriteAsset("ui_circle");
            badgeImg.color = color;
            badgeImg.raycastTarget = false;

            MakeText(pill.transform, "Label", label, 20, new Color(color.r, color.g, color.b, 0.85f),
                new Vector2(1f, 1f), new Vector2(-16f, -22f), new Vector2(180f, 26f), TextAnchor.MiddleRight);
            return MakeText(pill.transform, "Value", "0", 38, Color.white,
                new Vector2(1f, 0f), new Vector2(-16f, 26f), new Vector2(180f, 46f), TextAnchor.MiddleRight);
        }

        private static void BuildLogo(Transform safe)
        {
            var logo = new GameObject("Logo", typeof(RectTransform));
            logo.transform.SetParent(safe, false);
            var rt = (RectTransform)logo.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -400f);
            rt.sizeDelta = new Vector2(1000f, 380f);
            logo.AddComponent<LogoPulse>();

            // Soft backlight glow behind the wordmark for a premium, "lit from within" look.
            var glow = new GameObject("TitleGlow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(logo.transform, false);
            var glowRt = (RectTransform)glow.transform;
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.anchoredPosition = new Vector2(0f, 90f);
            glowRt.sizeDelta = new Vector2(900f, 320f);
            var glowImg = glow.GetComponent<Image>();
            glowImg.sprite = MenuUiFactory.Glow;
            glowImg.color = new Color(MenuUiFactory.Accent.r, MenuUiFactory.Accent.g, MenuUiFactory.Accent.b, 0.28f);
            glowImg.raycastTarget = false;

            var title = MakeText(logo.transform, "Title", "SURF & SUBMERGE", 82, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1000f, 110f), TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;

            var bar = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(logo.transform, false);
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(0f, 16f);
            barRt.sizeDelta = new Vector2(360f, 8f);
            RoundedImage(bar, MenuUiFactory.Accent);

            var pill = new GameObject("SubtitlePill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(logo.transform, false);
            var pillRt = (RectTransform)pill.transform;
            pillRt.anchorMin = pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(0f, -66f);
            pillRt.sizeDelta = new Vector2(430f, 76f);
            MenuUiFactory.GlassCard(pill, new Color(MenuUiFactory.Gold.r, MenuUiFactory.Gold.g, MenuUiFactory.Gold.b, 0.4f));
            AddShadow(pillRt, 14f, new Vector2(0f, -6f));

            var subtitle = MakeText(pill.transform, "Subtitle", "D E E P  B L U E", 38, MenuUiFactory.Gold,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430f, 76f), TextAnchor.MiddleCenter);
            subtitle.fontStyle = FontStyle.Bold;
        }

        /// <summary>
        /// A card-style button. <paramref name="glass"/> selects the fake-glassmorphism chrome
        /// (translucent tint + thin border + soft shine, via <see cref="MenuUiFactory.GlassCard"/>)
        /// used for secondary menu cards; the primary CTA (PLAY) stays opaque for legibility and
        /// pop. An optional left-aligned icon badge (<paramref name="badgeLabel"/>/<paramref name="badgeTint"/>)
        /// gives the grid cards a quick category glyph without needing real icon art.
        /// </summary>
        private static Button BigButton(Transform parent, string name, string label, Vector2 anchor,
            Vector2 pos, Vector2 size, Color background, int fontSize,
            bool glass = false, string badgeLabel = null, Color badgeTint = default)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            AddShadow(rt, 16f, new Vector2(0f, -8f));

            if (glass)
                MenuUiFactory.GlassCard(go, background);
            else
                RoundedImage(go, background);

            go.AddComponent<MenuButtonFx>();
            go.AddComponent<ButtonClickSound>();

            if (!glass)
            {
                // A soft light strip along the top edge sells the rounded pill as a 3D surface —
                // glass cards already get an equivalent shine from GlassCard.
                var highlight = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
                highlight.transform.SetParent(go.transform, false);
                var hlRt = (RectTransform)highlight.transform;
                hlRt.anchorMin = new Vector2(0f, 0.55f);
                hlRt.anchorMax = new Vector2(1f, 1f);
                hlRt.offsetMin = new Vector2(10f, 0f);
                hlRt.offsetMax = new Vector2(-10f, -8f);
                RoundedImage(highlight, new Color(1f, 1f, 1f, 0.12f));
                highlight.GetComponent<Image>().raycastTarget = false;
            }

            float badgeDiameter = size.y - 46f;
            if (!string.IsNullOrEmpty(badgeLabel))
            {
                var badge = new GameObject("Badge", typeof(RectTransform), typeof(Image));
                badge.transform.SetParent(go.transform, false);
                var badgeRt = (RectTransform)badge.transform;
                badgeRt.anchorMin = badgeRt.anchorMax = new Vector2(0f, 0.5f);
                badgeRt.anchoredPosition = new Vector2(28f + badgeDiameter * 0.5f, 0f);
                badgeRt.sizeDelta = new Vector2(badgeDiameter, badgeDiameter);
                var badgeImg = badge.GetComponent<Image>();
                badgeImg.sprite = SpriteAsset("ui_circle");
                badgeImg.color = badgeTint;
                badgeImg.raycastTarget = false;

                var badgeText = MakeText(badge.transform, "Label", badgeLabel, Mathf.RoundToInt(badgeDiameter * 0.5f),
                    Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(badgeDiameter, badgeDiameter),
                    TextAnchor.MiddleCenter);
                badgeText.fontStyle = FontStyle.Bold;
                badgeText.GetComponent<Shadow>().enabled = false;
            }

            var text = MakeText(go.transform, "Label", label, fontSize, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, size,
                badgeLabel != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            text.fontStyle = FontStyle.Bold;
            if (badgeLabel != null)
            {
                var textRt = (RectTransform)text.transform;
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = new Vector2(28f + badgeDiameter + 24f, 0f);
                textRt.offsetMax = new Vector2(-24f, 0f);
            }
            return go.GetComponent<Button>();
        }

        /// <summary>Panel chrome: dim backdrop, rounded shadowed window, title, close, scrolling list.</summary>
        private static MenuPanel ListPanel<T>(Transform safe, string name, string title,
            System.Action<T> wire, bool withHeader = false) where T : Component
        {
            var (panel, window) = PanelChrome(safe, name, title, new Vector2(1000f, 1560f));

            Text header = null;
            if (withHeader)
                header = MakeText(window, "Header", "", 32, MenuUiFactory.TextDim,
                    new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(800f, 44f), TextAnchor.MiddleCenter);

            float top = withHeader ? -196f : -156f;
            var content = ScrollList(window, top);

            var feature = panel.gameObject.AddComponent<T>();
            SetRefs(feature, ("_content", content));
            if (header != null)
                SetRefs(feature, ("_headerText", header));
            wire(feature);
            return panel;
        }

        private static (MenuPanel panel, RectTransform window) PanelChrome(Transform safe, string name,
            string title, Vector2 windowSize)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            root.transform.SetParent(safe, false);
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = new Color(0f, 0.03f, 0.06f, 0.65f);

            var windowGo = new GameObject("Window", typeof(RectTransform), typeof(Image));
            windowGo.transform.SetParent(root.transform, false);
            var window = (RectTransform)windowGo.transform;
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.sizeDelta = windowSize;
            RoundedImage(windowGo, MenuUiFactory.PanelColor);
            AddShadow(window, 26f, new Vector2(0f, -12f));

            var titleText = MakeText(window, "Title", title, 54, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(800f, 80f), TextAnchor.MiddleCenter);
            titleText.fontStyle = FontStyle.Bold;

            var closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(window, false);
            var closeRt = (RectTransform)closeGo.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-72f, -72f);
            closeRt.sizeDelta = new Vector2(84f, 84f);
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.sprite = SpriteAsset("ui_circle");
            closeImg.color = new Color(1f, 1f, 1f, 0.14f);
            closeGo.AddComponent<MenuButtonFx>();
            closeGo.AddComponent<ButtonClickSound>();
            MakeText(closeGo.transform, "Label", "✕", 42, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f), TextAnchor.MiddleCenter);

            var panel = root.AddComponent<MenuPanel>();
            SetRefs(panel, ("_closeButton", closeGo.GetComponent<Button>()), ("_window", windowGo));
            root.SetActive(false); // MainMenuScreen opens it
            return (panel, window);
        }

        private static RectTransform ScrollList(RectTransform window, float topOffset)
        {
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(window, false);
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(34f, 34f);
            scrollRt.offsetMax = new Vector2(-34f, topOffset);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)viewportGo.transform);
            viewportGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // raycast target for drag

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var content = (RectTransform)contentGo.transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.padding = new RectOffset(0, 0, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = (RectTransform)viewportGo.transform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            return content;
        }

        /// <summary>
        /// The Daily Spin screen — GameObject name stays "DailyRewardPanel" (same menu button,
        /// same panel slot as before; only the on-screen title/content is now Daily Spin).
        /// </summary>
        private static MenuPanel BuildDailySpinPanel(Transform safe, WheelDefinition wheel)
        {
            var (panel, window) = PanelChrome(safe, "DailyRewardPanel", "DAILY SPIN", new Vector2(1000f, 1400f));

            var streak = MakeText(window, "Streak", "STREAK: 0 DAYS", 40, MenuUiFactory.Gold,
                new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(700f, 50f), TextAnchor.MiddleCenter);

            // Bigger than before and pushed down a touch more from the streak text — a 15-segment
            // wheel needs the extra diameter (and the wider arcs it gives each slice) to keep
            // labels legible.
            var wheelRoot = new GameObject("WheelRoot", typeof(RectTransform));
            wheelRoot.transform.SetParent(window, false);
            var wheelRootRt = (RectTransform)wheelRoot.transform;
            wheelRootRt.anchorMin = wheelRootRt.anchorMax = new Vector2(0.5f, 1f);
            wheelRootRt.anchoredPosition = new Vector2(0f, -610f);
            wheelRootRt.sizeDelta = new Vector2(640f, 640f);

            var dialGo = new GameObject("Dial", typeof(RectTransform), typeof(DailyWheelDial));
            dialGo.transform.SetParent(wheelRoot.transform, false);
            var dialRt = (RectTransform)dialGo.transform;
            dialRt.anchorMin = dialRt.anchorMax = new Vector2(0.5f, 0.5f);
            dialRt.sizeDelta = new Vector2(640f, 640f);
            var dial = dialGo.GetComponent<DailyWheelDial>();
            SetRefs(dial, ("_wheel", wheel));
            SetFloat(dial, "_radius", 300f);

            // ui_triangle points right by default; rotated to point down into the wheel.
            var pointer = new GameObject("Pointer", typeof(RectTransform), typeof(Image));
            pointer.transform.SetParent(wheelRoot.transform, false);
            var pointerRt = (RectTransform)pointer.transform;
            pointerRt.anchorMin = pointerRt.anchorMax = new Vector2(0.5f, 1f);
            pointerRt.anchoredPosition = new Vector2(0f, 14f);
            pointerRt.sizeDelta = new Vector2(56f, 56f);
            pointerRt.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var pointerImg = pointer.GetComponent<Image>();
            pointerImg.sprite = SpriteAsset("ui_triangle");
            pointerImg.color = MenuUiFactory.Gold;
            pointerImg.raycastTarget = false;

            var confettiGo = new GameObject("Confetti", typeof(RectTransform), typeof(ConfettiBurst));
            confettiGo.transform.SetParent(wheelRoot.transform, false);
            var confettiRt = (RectTransform)confettiGo.transform;
            confettiRt.anchorMin = confettiRt.anchorMax = new Vector2(0.5f, 0.5f);
            confettiRt.sizeDelta = Vector2.zero;
            var confetti = confettiGo.GetComponent<ConfettiBurst>();

            var spin = BigButton(window, "SpinButton", "FREE SPIN", new Vector2(0.5f, 0f),
                new Vector2(0f, 170f), new Vector2(620f, 160f), MenuUiFactory.Accent, 44);
            var spinLabel = spin.GetComponentInChildren<Text>();

            var (rewardCard, rewardText, rewardSubText) = BuildRewardCard(window);

            var cameraDrift = SceneRoot("MenuCamera").GetComponent<MenuCameraDrift>();
            var sfx = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);

            var feature = panel.gameObject.AddComponent<DailySpinPanel>();
            SetRefs(feature,
                ("_streakText", streak),
                ("_spinButton", spin),
                ("_spinLabel", spinLabel),
                ("_dial", dial),
                ("_confetti", confetti),
                ("_cameraDrift", cameraDrift),
                ("_rewardCard", rewardCard),
                ("_rewardText", rewardText),
                ("_rewardSubText", rewardSubText),
                ("_sfx", sfx));
            return panel;
        }

        /// <summary>The win-reveal popup: a dim tap-outside-to-dismiss backdrop, glass card, pulsing glow and reward text.</summary>
        private static (MenuPanel panel, Text rewardText, Text subText) BuildRewardCard(Transform parent)
        {
            var root = new GameObject("RewardCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Button));
            root.transform.SetParent(parent, false);
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = new Color(0f, 0.03f, 0.06f, 0.55f);

            var windowGo = new GameObject("Window", typeof(RectTransform), typeof(Image));
            windowGo.transform.SetParent(root.transform, false);
            var window = (RectTransform)windowGo.transform;
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(760f, 420f);
            MenuUiFactory.GlassCard(windowGo, new Color(0.05f, 0.16f, 0.24f, 0.82f));
            AddShadow(window, 26f, new Vector2(0f, -12f));

            var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            glow.transform.SetParent(windowGo.transform, false);
            var glowRt = (RectTransform)glow.transform;
            glowRt.anchorMin = glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(700f, 700f);
            var glowImg = glow.GetComponent<Image>();
            glowImg.sprite = MenuUiFactory.Glow;
            glowImg.color = new Color(MenuUiFactory.Gold.r, MenuUiFactory.Gold.g, MenuUiFactory.Gold.b, 0.3f);
            glowImg.raycastTarget = false;
            glow.AddComponent<GlowPulse>();

            var rewardText = MakeText(windowGo.transform, "Reward", "", 56, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(700f, 100f), TextAnchor.MiddleCenter);
            rewardText.fontStyle = FontStyle.Bold;

            var subText = MakeText(windowGo.transform, "Sub", "", 30, MenuUiFactory.Gold,
                new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(700f, 50f), TextAnchor.MiddleCenter);

            var panel = root.AddComponent<MenuPanel>();
            SetRefs(panel, ("_closeButton", root.GetComponent<Button>()), ("_window", windowGo));
            root.SetActive(false);
            return (panel, rewardText, subText);
        }

        private static MenuPanel BuildSettingsPanel(Transform safe)
        {
            var (panel, window) = PanelChrome(safe, "SettingsPanel", "SETTINGS", new Vector2(920f, 880f));

            var music = MakeSlider(window, "MusicSlider", "MUSIC", -260f);
            var sfx = MakeSlider(window, "SfxSlider", "SOUND FX", -450f);
            var mute = MakeToggle(window, "MuteToggle", "MUTE ALL AUDIO", -620f);

            var feature = panel.gameObject.AddComponent<SettingsPanel>();
            SetRefs(feature, ("_musicSlider", music), ("_sfxSlider", sfx), ("_muteToggle", mute));
            return panel;
        }

        private static Slider MakeSlider(RectTransform window, string name, string label, float y)
        {
            MakeText(window, name + "Label", label, 32, MenuUiFactory.TextDim,
                new Vector2(0.5f, 1f), new Vector2(0f, y + 62f), new Vector2(720f, 40f), TextAnchor.MiddleLeft);

            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(window, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(720f, 56f);

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(go.transform, false);
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.offsetMin = new Vector2(0f, -16f);
            bgRt.offsetMax = new Vector2(0f, 16f);
            RoundedImage(bgGo, MenuUiFactory.RowColor);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRt = (RectTransform)fillArea.transform;
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.offsetMin = new Vector2(6f, -10f);
            fillAreaRt.offsetMax = new Vector2(-6f, 10f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            Stretch((RectTransform)fillGo.transform);
            RoundedImage(fillGo, MenuUiFactory.Accent);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(go.transform, false);
            var handleRt = (RectTransform)handleGo.transform;
            handleRt.sizeDelta = new Vector2(56f, 56f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = SpriteAsset("ui_circle");
            handleImg.color = Color.white;

            var slider = go.GetComponent<Slider>();
            slider.fillRect = (RectTransform)fillGo.transform;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static Toggle MakeToggle(RectTransform window, string name, string label, float y)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(window, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(720f, 70f);

            var boxGo = new GameObject("Box", typeof(RectTransform), typeof(Image));
            boxGo.transform.SetParent(go.transform, false);
            var boxRt = (RectTransform)boxGo.transform;
            boxRt.anchorMin = boxRt.anchorMax = new Vector2(0f, 0.5f);
            boxRt.anchoredPosition = new Vector2(35f, 0f);
            boxRt.sizeDelta = new Vector2(64f, 64f);
            RoundedImage(boxGo, MenuUiFactory.RowColor);

            var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            checkGo.transform.SetParent(boxGo.transform, false);
            var checkRt = (RectTransform)checkGo.transform;
            checkRt.anchorMin = Vector2.zero;
            checkRt.anchorMax = Vector2.one;
            checkRt.offsetMin = new Vector2(14f, 14f);
            checkRt.offsetMax = new Vector2(-14f, -14f);
            var checkImg = checkGo.GetComponent<Image>();
            checkImg.sprite = SpriteAsset("ui_circle");
            checkImg.color = MenuUiFactory.Accent;

            MakeText(go.transform, "Label", label, 32, MenuUiFactory.TextDim,
                new Vector2(0f, 0.5f), new Vector2(430f, 0f), new Vector2(560f, 60f), TextAnchor.MiddleLeft);

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = boxGo.GetComponent<Image>();
            toggle.graphic = checkImg;
            toggle.isOn = false;
            return toggle;
        }

        // ==================== Scene: audio / build settings ====================

        private static void BuildMusic()
        {
            var musicGo = SceneRoot("MenuMusic");
            Ensure<AudioSource>(musicGo);
            var music = Ensure<MenuMusic>(musicGo);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusicPath);
            if (clip != null)
                SetRefs(music, ("_clip", clip));
            else
                Debug.LogWarning("[MenuSceneSetup] Menu music clip not found — run 'Placeholder Audio' setup, then this again.");
        }

        private static void WireClickSounds()
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);
            if (library == null)
                return;

            foreach (var click in Object.FindObjectsByType<ButtonClickSound>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                SetRefs(click, ("_library", library));
        }

        private static void RegisterInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); // menu boots first
            if (!scenes.Exists(s => s.path == GameScenePath))
                scenes.Add(new EditorBuildSettingsScene(GameScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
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

        private static Material MaterialAsset(string path, System.Func<Material> make)
        {
            var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (asset != null)
                return asset;

            asset = make();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material Mat(string name, Color color, float smoothness = 0.35f)
        {
            var mat = MaterialAsset($"{MaterialFolder}/{name}.mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");
                return new Material(shader);
            });

            // Re-apply the intended look every run so polish passes actually land.
            mat.color = color;
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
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

        private static void FillObjectArrayIfEmpty(Object target, string prop, IReadOnlyList<Object> items)
        {
            var so = new SerializedObject(target);
            var array = so.FindProperty(prop);
            if (array.arraySize > 0)
                return; // keep hand-tuned catalogs

            array.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Image RoundedImage(GameObject go, Color color)
        {
            var img = go.GetComponent<Image>();
            img.sprite = SpriteAsset("ui_rounded");
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        /// <summary>Soft drop shadow behind a fixed-size element (inserted as an earlier sibling).</summary>
        private static void AddShadow(RectTransform target, float grow, Vector2 offset)
        {
            var go = new GameObject(target.name + "Shadow", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(target.parent, false);
            go.transform.SetSiblingIndex(target.GetSiblingIndex());
            var rt = (RectTransform)go.transform;
            rt.anchorMin = target.anchorMin;
            rt.anchorMax = target.anchorMax;
            rt.pivot = target.pivot;
            rt.anchoredPosition = target.anchoredPosition + offset;
            rt.sizeDelta = target.sizeDelta + new Vector2(grow * 2f, grow * 2f);

            var img = go.GetComponent<Image>();
            img.sprite = SpriteAsset("ui_shadow");
            img.type = Image.Type.Sliced;
            img.color = new Color(0f, 0f, 0f, 0.45f);
            img.raycastTarget = false;
        }

        private static Text MakeText(Transform parent, string name, string content, int size, Color color,
            Vector2 anchor, Vector2 pos, Vector2 dims, TextAnchor align = TextAnchor.MiddleCenter)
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
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            go.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
            return text;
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
    }
}
