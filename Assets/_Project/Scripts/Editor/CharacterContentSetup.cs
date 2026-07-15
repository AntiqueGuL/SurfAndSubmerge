using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurfAndSubmerge.Data.Characters;
using SurfAndSubmerge.Gameplay.Characters;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Systems.Characters;
using SurfAndSubmerge.UI.Menu;

namespace SurfAndSubmerge.EditorTools
{
    /// <summary>
    /// Gives the character roster an actual in-game presence. The catalog (Kai, Marina, Koa,
    /// Pearl) and its menu panel already existed, but every definition's Prefab slot was empty
    /// and the Game scene had neither an <see cref="CharacterService"/> (so the menu's SELECT
    /// choice never reached gameplay) nor a <see cref="CharacterSpawner"/> on the player (so
    /// the placeholder capsule always won). This setup builds one primitive surfer prefab per
    /// character in the project's low-poly style, assigns them to the definitions, and wires
    /// the Game scene so the selected character actually rides the board.
    /// Idempotent: existing prefabs/components are kept, only missing pieces are added.
    /// </summary>
    public static class CharacterContentSetup
    {
        private const string PrefabFolder = "Assets/_Project/Prefabs/Characters";
        private const string MaterialFolder = PrefabFolder + "/Materials";
        private const string DataFolder = "Assets/_Project/Data/Characters";
        private const string GameScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string MenuScenePath = "Assets/_Project/Scenes/Menu.unity";
        private const string CharacterModelRoot = "Assets/_Project/Characters";
        private const string CustomBoyFolder = CharacterModelRoot + "/BoyCharacter";
        private const string CustomGirlFolder = CharacterModelRoot + "/GirlCharacter";

        // The roster fit reads scrawny against the obstacles for the slim Meshy bodies;
        // both factors were tuned in-scene.
        private const float RosterScaleMultiplier = 1.4f;
        private const float CustomScaleMultiplier = 1.5f;

        [MenuItem("Surf & Submerge/Setup/Character Content", priority = -79)]
        public static void Run()
        {
            EnsureFolders();

            // Preferred source: one dedicated Meshy FBX per character (Kai's model lives in
            // TritonCharacter). The primitive surfers below remain only as the per-character
            // fallback when an FBX is absent. Prefabs are saved over the same paths either
            // way, so their GUIDs — and every CharacterDefinition/scene reference — survive
            // the visual upgrade untouched.
            var kai = TryBuildFbxSurfer("Character_Kai", $"{CharacterModelRoot}/TritonCharacter", RosterScaleMultiplier);
            var marina = TryBuildFbxSurfer("Character_Marina", $"{CharacterModelRoot}/MarinaCharacter", RosterScaleMultiplier);
            var koa = TryBuildFbxSurfer("Character_Koa", $"{CharacterModelRoot}/KoaCharacter", RosterScaleMultiplier);
            var pearl = TryBuildFbxSurfer("Character_Pearl", $"{CharacterModelRoot}/PearlCharacter", RosterScaleMultiplier);

            if (kai != null)
                AssignPrefab("character_kai", kai);
            if (marina != null)
                AssignPrefab("character_marina", marina);
            if (koa != null)
                AssignPrefab("character_koa", koa);
            if (pearl != null)
                AssignPrefab("character_pearl", pearl);

            if (kai == null)
                AssignPrefab("character_kai", BuildSurfer("Character_Kai",
                    skin: new Color(0.85f, 0.62f, 0.45f), hair: new Color(0.12f, 0.1f, 0.1f),
                    outfit: new Color(0.85f, 0.25f, 0.2f), torso: new Color(0.95f, 0.93f, 0.88f),
                    female: false, hairStyle: HairStyle.Short));

            if (marina == null)
                AssignPrefab("character_marina", BuildSurfer("Character_Marina",
                    skin: new Color(0.9f, 0.7f, 0.55f), hair: new Color(0.35f, 0.2f, 0.12f),
                    outfit: new Color(0.13f, 0.7f, 0.65f), torso: new Color(0.13f, 0.7f, 0.65f),
                    female: true, hairStyle: HairStyle.Long));

            if (koa == null)
                AssignPrefab("character_koa", BuildSurfer("Character_Koa",
                    skin: new Color(0.45f, 0.3f, 0.2f), hair: new Color(0.08f, 0.07f, 0.07f),
                    outfit: new Color(0.95f, 0.75f, 0.2f), torso: new Color(0.45f, 0.3f, 0.2f),
                    female: false, hairStyle: HairStyle.Topknot));

            if (pearl == null)
                AssignPrefab("character_pearl", BuildSurfer("Character_Pearl",
                    skin: new Color(0.95f, 0.8f, 0.7f), hair: new Color(0.9f, 0.8f, 0.5f),
                    outfit: new Color(0.6f, 0.4f, 0.85f), torso: new Color(0.6f, 0.4f, 0.85f),
                    female: true, hairStyle: HairStyle.Ponytail));

            BuildCustomCharacters();
            WireGameScene();
            WireMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterContentSetup] Character prefabs built and the Game scene now " +
                      "spawns the selected surfer instead of the placeholder capsule.");
        }

        /// <summary>
        /// Builds a surfer prefab from a Meshy character folder (base_basic_pbr.fbx plus its
        /// PBR textures), or returns null when the FBX isn't there. Always rebuilds: saving
        /// over the same path keeps the prefab GUID, so definition/scene references survive
        /// model swaps and fit fixes.
        /// </summary>
        private static GameObject TryBuildFbxSurfer(string prefabName, string folder, float scaleMultiplier)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/base_basic_pbr.fbx");
            if (fbx == null)
                return null;

            var material = CustomPbrMaterial(prefabName, folder);
            return BuildHumanSurfer(prefabName, fbx, clothesTint: null, skinTint: null, material,
                alwaysRebuild: true, scaleMultiplier: scaleMultiplier);
        }

        /// <summary>
        /// Rebuilds one character prefab around an imported humanoid model: the root keeps
        /// <see cref="ProceduralCharacterAnimator"/> (the movement binder's contract — it
        /// animates the transform, so no clips/controller are needed), the model rides as a
        /// nested-prefab child scaled to the placeholder capsule's silhouette (~1.6 units,
        /// feet just above the board). Optional tints clone the toon materials so Kai/Koa and
        /// Marina/Pearl don't look identical. Skipped when the prefab already carries the model.
        /// </summary>
        private static GameObject BuildHumanSurfer(string name, GameObject modelPrefab,
            Color? clothesTint, Color? skinTint, Material material = null, bool alwaysRebuild = false,
            float scaleMultiplier = 1f)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!alwaysRebuild && existing != null && existing.transform.Find(modelPrefab.name) != null)
                return existing;

            var root = new GameObject(name);
            root.AddComponent<ProceduralCharacterAnimator>();

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
            model.transform.SetParent(root.transform, false);

            // Fit to the capsule silhouette from measured bounds — not hardcoded per model.
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
                bounds.Encapsulate(r.bounds);
            const float targetHeight = 1.6f;
            const float feetY = 0.15f; // just above the board deck, same as the capsule's base
            // Relative factor, MULTIPLIED onto the import scale: some FBX roots (the Meshy
            // models) carry a large unit-conversion localScale that measured into the bounds —
            // replacing it instead of scaling it shrank the model ~80x (invisible surfer).
            // scaleMultiplier lets a caller size past the capsule silhouette (tuned in-scene).
            float scale = targetHeight / bounds.size.y * scaleMultiplier;
            model.transform.localScale *= scale;
            model.transform.localPosition = new Vector3(0f, feetY - bounds.min.y * scale, 0f);

            if (material != null)
            {
                foreach (var r in renderers)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = material;
                    r.sharedMaterials = mats;
                }
            }

            if (clothesTint.HasValue || skinTint.HasValue)
                TintModel(name, model, clothesTint, skinTint);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Clones the model's toon materials with a different _Color so palette variants (Koa,
        /// Pearl) read as their own person. Outline materials are left shared — only the toon
        /// slots are swapped.
        /// </summary>
        private static void TintModel(string name, GameObject model, Color? clothesTint, Color? skinTint)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var mats = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (mat == null || !mat.HasProperty("_Color"))
                        continue;

                    bool isClothes = mat.name.ToLowerInvariant().Contains("clothes");
                    bool isSkin = !isClothes && !mat.name.ToLowerInvariant().Contains("outline");
                    Color? tint = isClothes ? clothesTint : isSkin ? skinTint : null;
                    if (!tint.HasValue)
                        continue;

                    mats[i] = TintedMaterial($"{name}_{mat.name}", mat, tint.Value);
                    changed = true;
                }

                if (changed)
                    renderer.sharedMaterials = mats;
            }
        }

        private static Material TintedMaterial(string assetName, Material source, Color tint)
        {
            string path = $"{MaterialFolder}/{assetName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            mat = new Material(source);
            mat.SetColor("_Color", tint);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Batch-mode entry (-executeMethod): same setup, then exit with success.</summary>
        public static void BatchRun()
        {
            Run();
            EditorApplication.Exit(0);
        }

        // ==================== Custom (first-run) characters ====================

        /// <summary>
        /// The two bodies the first-run overlay offers (see <see cref="FirstRunSetup"/>): one
        /// prefab + definition per Meshy FBX. They join the catalog like any other character,
        /// but the roster panel hides whichever one the player didn't create, and shows the
        /// created one under the player's own name (<see cref="PlayerProfile"/>).
        /// </summary>
        private static void BuildCustomCharacters()
        {
            BuildCustom(PlayerProfile.BoyId, "character_custom_boy", "Character_CustomBoy",
                "Boy Surfer", CustomBoyFolder);
            BuildCustom(PlayerProfile.GirlId, "character_custom_girl", "Character_CustomGirl",
                "Girl Surfer", CustomGirlFolder);
        }

        private static void BuildCustom(string id, string defAsset, string prefabName,
            string displayName, string folder)
        {
            var prefab = TryBuildFbxSurfer(prefabName, folder, CustomScaleMultiplier);
            if (prefab == null)
            {
                Debug.LogWarning($"[CharacterContentSetup] '{folder}/base_basic_pbr.fbx' not found; custom character '{id}' skipped.");
                return;
            }

            EnsureDefinition(defAsset, id, displayName);
            AssignPrefab(defAsset, prefab);
            AddToDatabase(AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{DataFolder}/{defAsset}.asset"));
        }

        /// <summary>
        /// Free-but-not-starter definition: never auto-unlocked, so it stays invisible in the
        /// roster until the first-run overlay unlocks the body the player actually created.
        /// </summary>
        private static void EnsureDefinition(string assetName, string id, string displayName)
        {
            string path = $"{DataFolder}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path) != null)
                return;

            var def = ScriptableObject.CreateInstance<CharacterDefinition>();
            def.Id = id;
            def.DisplayName = displayName;
            def.Description = "Created by you on your first run.";
            def.IsStarter = false;
            def.UnlockCost = 0;
            AssetDatabase.CreateAsset(def, path);
        }

        /// <summary>Appends the definition to the catalog. At the END on purpose: the spawner's
        /// no-service fallback is Characters[0], which must stay a real starter (Kai).</summary>
        private static void AddToDatabase(CharacterDefinition def)
        {
            if (def == null)
                return;

            var database = AssetDatabase.LoadAssetAtPath<CharacterDatabase>($"{DataFolder}/CharacterDatabase.asset");
            if (database == null)
            {
                Debug.LogWarning("[CharacterContentSetup] CharacterDatabase.asset not found; custom character not registered.");
                return;
            }

            var so = new SerializedObject(database);
            var array = so.FindProperty("_characters");
            for (int i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == def)
                    return;

            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>One URP Lit material per custom body, built from the PBR textures sitting
        /// next to the FBX (whose own embedded materials have no textures wired).</summary>
        private static Material CustomPbrMaterial(string name, string folder)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            string normalPath = $"{folder}/texture_normal.png";
            if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer &&
                importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            mat = new Material(shader);

            var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/texture_diffuse.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/texture_metallic.png");

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", diffuse);
            else
                mat.mainTexture = diffuse;

            if (normal != null && mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (metallic != null && mat.HasProperty("_MetallicGlossMap"))
            {
                mat.SetTexture("_MetallicGlossMap", metallic);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Points the Menu scene's first-run overlay at the custom bodies (the scene
        /// was serialized back when it offered Kai/Marina).</summary>
        private static void WireMenuScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MenuScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(MenuScenePath);
            }

            var firstRun = Object.FindFirstObjectByType<FirstRunSetup>(FindObjectsInactive.Include);
            if (firstRun == null)
            {
                Debug.LogWarning("[CharacterContentSetup] No FirstRunSetup in the Menu scene; overlay not re-pointed.");
                return;
            }

            var so = new SerializedObject(firstRun);
            so.FindProperty("_maleId").stringValue = PlayerProfile.BoyId;
            so.FindProperty("_femaleId").stringValue = PlayerProfile.GirlId;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private enum HairStyle { Short, Long, Topknot, Ponytail }

        // ==================== Prefab construction ====================

        /// <summary>
        /// A stylized primitive surfer roughly matching the placeholder capsule's silhouette
        /// (feet just above the board at ~0.15, head top ~1.75) so the camera framing and the
        /// slide squash (which scales the whole Model root) read the same for every character.
        /// </summary>
        private static GameObject BuildSurfer(string name, Color skin, Color hair, Color outfit,
            Color torso, bool female, HairStyle hairStyle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");
            if (existing != null)
                return existing;

            var skinMat = Mat($"{name}_Skin", skin);
            var hairMat = Mat($"{name}_Hair", hair, 0.55f);
            var outfitMat = Mat($"{name}_Outfit", outfit);
            var torsoMat = Mat($"{name}_Torso", torso);

            var root = new GameObject(name);
            root.AddComponent<ProceduralCharacterAnimator>();

            float torsoWidth = female ? 0.34f : 0.4f;

            Part(root, PrimitiveType.Capsule, "Legs", new Vector3(0f, 0.45f, 0f),
                new Vector3(0.3f, 0.3f, 0.3f), Vector3.zero, skinMat);
            Part(root, PrimitiveType.Cube, "Shorts", new Vector3(0f, 0.72f, 0f),
                new Vector3(0.37f, 0.18f, 0.3f), Vector3.zero, outfitMat);
            Part(root, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.05f, 0f),
                new Vector3(torsoWidth, 0.28f, 0.32f), Vector3.zero, torsoMat);
            Part(root, PrimitiveType.Capsule, "Arm_L", new Vector3(-0.27f, 1.02f, 0f),
                new Vector3(0.11f, 0.24f, 0.11f), new Vector3(0f, 0f, 18f), skinMat);
            Part(root, PrimitiveType.Capsule, "Arm_R", new Vector3(0.27f, 1.02f, 0f),
                new Vector3(0.11f, 0.24f, 0.11f), new Vector3(0f, 0f, -18f), skinMat);
            Part(root, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.52f, 0f),
                new Vector3(0.3f, 0.3f, 0.3f), Vector3.zero, skinMat);

            switch (hairStyle)
            {
                case HairStyle.Short:
                    Part(root, PrimitiveType.Sphere, "Hair", new Vector3(0f, 1.6f, -0.02f),
                        new Vector3(0.31f, 0.18f, 0.31f), Vector3.zero, hairMat);
                    break;
                case HairStyle.Long:
                    Part(root, PrimitiveType.Sphere, "Hair", new Vector3(0f, 1.6f, -0.02f),
                        new Vector3(0.32f, 0.2f, 0.32f), Vector3.zero, hairMat);
                    Part(root, PrimitiveType.Capsule, "Hair_Back", new Vector3(0f, 1.35f, -0.14f),
                        new Vector3(0.22f, 0.22f, 0.12f), new Vector3(8f, 0f, 0f), hairMat);
                    break;
                case HairStyle.Topknot:
                    Part(root, PrimitiveType.Sphere, "Hair", new Vector3(0f, 1.6f, -0.02f),
                        new Vector3(0.31f, 0.16f, 0.31f), Vector3.zero, hairMat);
                    Part(root, PrimitiveType.Sphere, "Knot", new Vector3(0f, 1.74f, -0.04f),
                        new Vector3(0.13f, 0.13f, 0.13f), Vector3.zero, hairMat);
                    break;
                case HairStyle.Ponytail:
                    Part(root, PrimitiveType.Sphere, "Hair", new Vector3(0f, 1.6f, -0.02f),
                        new Vector3(0.32f, 0.19f, 0.32f), Vector3.zero, hairMat);
                    Part(root, PrimitiveType.Capsule, "Ponytail", new Vector3(0f, 1.5f, -0.2f),
                        new Vector3(0.1f, 0.2f, 0.1f), new Vector3(25f, 0f, 0f), hairMat);
                    break;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AssignPrefab(string definitionAsset, GameObject prefab)
        {
            var def = AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"{DataFolder}/{definitionAsset}.asset");
            if (def == null)
            {
                Debug.LogWarning($"[CharacterContentSetup] Definition '{definitionAsset}' not found; skipped.");
                return;
            }

            if (def.Prefab == prefab)
                return;

            def.Prefab = prefab;
            EditorUtility.SetDirty(def);
        }

        // ==================== Game scene wiring ====================

        private static void WireGameScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            bool opened = scene.path != GameScenePath;
            if (opened)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(GameScenePath);
            }

            var database = AssetDatabase.LoadAssetAtPath<CharacterDatabase>($"{DataFolder}/CharacterDatabase.asset");

            // The menu's CharacterService is scene-local, so the Game scene needs its own to
            // read the persisted selection (SaveManager already lives in this scene).
            var services = FindRoot("Services") ?? new GameObject("Services");
            var service = services.GetComponent<CharacterService>();
            if (service == null)
                service = services.AddComponent<CharacterService>();
            SetRef(service, "_database", database);

            var player = Object.FindFirstObjectByType<RunnerPlayerController>(FindObjectsInactive.Include);
            if (player == null)
            {
                Debug.LogWarning("[CharacterContentSetup] No RunnerPlayerController in the Game scene; spawner not wired.");
            }
            else
            {
                var spawner = player.GetComponent<CharacterSpawner>();
                if (spawner == null)
                    spawner = player.gameObject.AddComponent<CharacterSpawner>();

                var model = player.transform.Find("Model");
                var body = model != null ? model.Find("Body") : null;
                SetRef(spawner, "_database", database);
                SetRef(spawner, "_controller", player);
                SetRef(spawner, "_mountPoint", model);
                SetRef(spawner, "_placeholder", body != null ? body.gameObject : null);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // ==================== Helpers (same idiom as the other setup scripts) ====================

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Characters");
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder(PrefabFolder, "Materials");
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

        private static void Part(GameObject root, PrimitiveType type, string name,
            Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // visual only — the CharacterController is the hitbox
            go.name = name;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static GameObject FindRoot(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                    return root;
            return null;
        }

        private static void SetRef(Component target, string property, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(property).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
