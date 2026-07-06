using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Gameplay.Audio;
using SurfAndSubmerge.Gameplay.Environment;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// One-click ambience setup: creates (or tops up) the beach AmbienceProfile (waves, wind,
    /// foam, gulls, children…) and the underwater profile (muffled sea, deep drone, bubbles,
    /// whale calls), auto-assigns any audio clips it can find by name, drops an
    /// AmbienceController into the open scene wired to both profiles, attaches the
    /// UnderwaterAudioFilter to the scene's AudioListener and hooks the controller to the
    /// MapEnvironmentController. Idempotent — re-running preserves rows and clips you already
    /// touched and only fills gaps. The audio mixer group has no scripting API, so routing
    /// stays a manual (optional) step; everything works without it.
    /// </summary>
    public static class AmbienceSetup
    {
        private const string AudioFolderParent = "Assets/_Project/Data";
        private const string AudioFolderName = "Audio";
        private const string SurfaceProfilePath = AudioFolderParent + "/" + AudioFolderName + "/AmbienceProfile_Beach.asset";
        private const string UnderwaterProfilePath = AudioFolderParent + "/" + AudioFolderName + "/AmbienceProfile_Underwater.asset";
        private const string FallbackScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Surf & Submerge/Setup/Ambience (profiles + scene wiring)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            var surface = CreateOrUpdateProfile(SurfaceProfilePath, SurfaceLoops(), SurfaceScatters());
            var underwater = CreateOrUpdateProfile(UnderwaterProfilePath, UnderwaterLoops(), UnderwaterScatters());
            int clipsFound = AutoAssignClips(surface) + AutoAssignClips(underwater);
            bool filterAdded = WireListener(); // before WireScene — that call saves the scene
            var controller = WireScene(surface, underwater);

            EditorUtility.SetDirty(surface);
            EditorUtility.SetDirty(underwater);
            AssetDatabase.SaveAssets();

            Debug.Log($"[AmbienceSetup] Profiles: {SurfaceProfilePath}, {UnderwaterProfilePath} | " +
                      $"Clips auto-assigned: {clipsFound} | " +
                      $"Controller: '{controller.gameObject.name}' in scene '{controller.gameObject.scene.name}' | " +
                      $"Underwater listener filter: {(filterAdded ? "wired" : "no AudioListener found")}. " +
                      "Optional: create an 'Ambience' mixer group and assign it to the controller's Output.",
                surface);
        }

        // ---------- Profiles ----------

        private static AmbienceProfile CreateOrUpdateProfile(
            string path, AmbienceProfile.LoopLayer[] defaultLoops, AmbienceProfile.ScatterSound[] defaultScatters)
        {
            if (!AssetDatabase.IsValidFolder(AudioFolderParent + "/" + AudioFolderName))
                AssetDatabase.CreateFolder(AudioFolderParent, AudioFolderName);

            var profile = AssetDatabase.LoadAssetAtPath<AmbienceProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<AmbienceProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            profile.Loops = MergeByLabel(profile.Loops, defaultLoops);
            profile.Scatters = MergeByLabel(profile.Scatters, defaultScatters);
            return profile;
        }

        private static AmbienceProfile.LoopLayer[] SurfaceLoops() => new[]
        {
            new AmbienceProfile.LoopLayer { Label = "Waves", Volume = 0.8f, Breathe = 0.2f, BreatheSpeed = 0.08f, RoughWeatherGain = 1.3f },
            new AmbienceProfile.LoopLayer { Label = "Wind", Volume = 0.35f, Breathe = 0.3f, BreatheSpeed = 0.12f, RoughWeatherGain = 2.5f },
            new AmbienceProfile.LoopLayer { Label = "Foam", Volume = 0.25f, Breathe = 0.4f, BreatheSpeed = 0.3f, RoughWeatherGain = 1f },
        };

        private static AmbienceProfile.ScatterSound[] SurfaceScatters() => new[]
        {
            new AmbienceProfile.ScatterSound
            {
                Label = "Gulls", MinInterval = 8f, MaxInterval = 20f,
                MinVolume = 0.5f, MaxVolume = 0.9f, MinPitch = 0.9f, MaxPitch = 1.1f,
                PanWidth = 0.8f, SurfaceOnly = true, DaytimeOnly = false
            },
            new AmbienceProfile.ScatterSound
            {
                Label = "Sea Birds", MinInterval = 15f, MaxInterval = 40f,
                MinVolume = 0.3f, MaxVolume = 0.6f, MinPitch = 0.9f, MaxPitch = 1.1f,
                PanWidth = 0.9f, SurfaceOnly = true, DaytimeOnly = false
            },
            new AmbienceProfile.ScatterSound
            {
                Label = "Distant Boats", MinInterval = 30f, MaxInterval = 90f,
                MinVolume = 0.15f, MaxVolume = 0.3f, MinPitch = 0.85f, MaxPitch = 1f,
                PanWidth = 0.6f, SurfaceOnly = true, DaytimeOnly = true
            },
            new AmbienceProfile.ScatterSound
            {
                Label = "Beach Children", MinInterval = 25f, MaxInterval = 60f,
                MinVolume = 0.2f, MaxVolume = 0.4f, MinPitch = 0.95f, MaxPitch = 1.05f,
                PanWidth = 0.5f, SurfaceOnly = true, DaytimeOnly = true
            },
        };

        private static AmbienceProfile.LoopLayer[] UnderwaterLoops() => new[]
        {
            new AmbienceProfile.LoopLayer { Label = "Muffled Sea", Volume = 0.7f, Breathe = 0.25f, BreatheSpeed = 0.06f, RoughWeatherGain = 1f },
            new AmbienceProfile.LoopLayer { Label = "Deep Sea Drone", Volume = 0.5f, Breathe = 0.35f, BreatheSpeed = 0.05f, RoughWeatherGain = 1f },
            new AmbienceProfile.LoopLayer { Label = "Bubbles", Volume = 0.45f, Breathe = 0.5f, BreatheSpeed = 0.4f, RoughWeatherGain = 1f },
        };

        private static AmbienceProfile.ScatterSound[] UnderwaterScatters() => new[]
        {
            new AmbienceProfile.ScatterSound
            {
                Label = "Whale", MinInterval = 18f, MaxInterval = 45f,
                MinVolume = 0.4f, MaxVolume = 0.7f, MinPitch = 0.85f, MaxPitch = 1.05f,
                PanWidth = 0.6f, SurfaceOnly = false, DaytimeOnly = false
            },
            new AmbienceProfile.ScatterSound
            {
                Label = "Bubble Bursts", MinInterval = 5f, MaxInterval = 14f,
                MinVolume = 0.3f, MaxVolume = 0.6f, MinPitch = 0.9f, MaxPitch = 1.15f,
                PanWidth = 0.8f, SurfaceOnly = false, DaytimeOnly = false
            },
        };

        /// <summary>Existing rows win (user tuning survives re-runs); missing defaults are appended.</summary>
        private static T[] MergeByLabel<T>(T[] existing, T[] defaults) where T : class
        {
            var merged = new List<T>(existing ?? new T[0]);
            foreach (var def in defaults)
                if (!merged.Exists(row => row != null && LabelOf(row) == LabelOf(def)))
                    merged.Add(def);
            return merged.ToArray();
        }

        private static string LabelOf(object row) => row switch
        {
            AmbienceProfile.LoopLayer loop => loop.Label,
            AmbienceProfile.ScatterSound scatter => scatter.Label,
            _ => null
        };

        // ---------- Clip discovery ----------

        private static readonly Dictionary<string, string[]> Keywords = new()
        {
            { "Waves", new[] { "wave", "dalga", "surf", "ocean", "sea" } },
            { "Wind", new[] { "wind", "ruzgar", "rüzgar", "breeze" } },
            { "Foam", new[] { "foam", "kopuk", "köpük", "fizz" } },
            { "Gulls", new[] { "gull", "marti", "martı" } },
            { "Sea Birds", new[] { "bird", "kus", "kuş", "tern" } },
            { "Distant Boats", new[] { "boat", "tekne", "motor", "engine" } },
            { "Beach Children", new[] { "child", "kid", "cocuk", "çocuk", "laugh", "crowd" } },
            { "Muffled Sea", new[] { "muffle", "boguk", "boğuk", "underwater", "sualti", "sualtı" } },
            { "Deep Sea Drone", new[] { "deep", "derin", "drone", "abyss" } },
            { "Bubbles", new[] { "bubble", "baloncuk" } },
            { "Whale", new[] { "whale", "balina" } },
            { "Bubble Bursts", new[] { "bubble", "baloncuk" } },
        };

        private static int AutoAssignClips(AmbienceProfile profile)
        {
            int assigned = 0;

            foreach (var loop in profile.Loops)
            {
                if (loop == null || loop.Clip != null || !Keywords.TryGetValue(loop.Label ?? "", out var words))
                    continue;

                var clips = FindClips(words, 1);
                if (clips.Length > 0)
                {
                    loop.Clip = clips[0];
                    assigned++;
                }
            }

            foreach (var scatter in profile.Scatters)
            {
                if (scatter == null || (scatter.Clips != null && scatter.Clips.Length > 0) ||
                    !Keywords.TryGetValue(scatter.Label ?? "", out var words))
                    continue;

                var clips = FindClips(words, 3);
                if (clips.Length > 0)
                {
                    scatter.Clips = clips;
                    assigned += clips.Length;
                }
            }

            return assigned;
        }

        private static AudioClip[] FindClips(string[] keywords, int max)
        {
            var results = new List<AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                foreach (var keyword in keywords)
                {
                    if (!file.Contains(keyword))
                        continue;

                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null)
                        results.Add(clip);
                    break;
                }

                if (results.Count >= max)
                    break;
            }

            return results.ToArray();
        }

        // ---------- Scene wiring ----------

        private static AmbienceController WireScene(AmbienceProfile surface, AmbienceProfile underwater)
        {
            var controller = Object.FindFirstObjectByType<AmbienceController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                var go = new GameObject("Ambience");
                controller = go.AddComponent<AmbienceController>();
                Undo.RegisterCreatedObjectUndo(go, "Create Ambience");
            }

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("_profile").objectReferenceValue = surface;
            serialized.FindProperty("_underwaterProfile").objectReferenceValue = underwater;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var map = Object.FindFirstObjectByType<MapEnvironmentController>(FindObjectsInactive.Include);
            if (map != null)
            {
                var mapSerialized = new SerializedObject(map);
                mapSerialized.FindProperty("_ambience").objectReferenceValue = controller;
                mapSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = controller.gameObject.scene;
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

            return controller;
        }

        /// <summary>Puts the muffle/reverb filter on the scene's AudioListener (usually the camera).</summary>
        private static bool WireListener()
        {
            if (Object.FindFirstObjectByType<UnderwaterAudioFilter>(FindObjectsInactive.Include) != null)
                return true;

            var listener = Object.FindFirstObjectByType<AudioListener>(FindObjectsInactive.Include);
            if (listener == null)
                return false;

            Undo.AddComponent<UnderwaterAudioFilter>(listener.gameObject);
            EditorSceneManager.MarkSceneDirty(listener.gameObject.scene);
            return true;
        }
    }
}
