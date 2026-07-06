using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Audio;
using SurfAndSubmerge.Gameplay.Audio;
using SurfAndSubmerge.Gameplay.Environment;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// One-click adaptive-music setup: creates (or tops up) the MusicLibrary with one row per
    /// <see cref="MusicTrack"/>, auto-assigns any music clips it can find by name (a clip
    /// whose name also hints "music"/"theme"/"bgm" wins over a bare keyword match, so ambience
    /// one-shots don't get drafted), drops a MusicDirector into the open scene and wires it to
    /// the MapEnvironmentController. Idempotent — re-running preserves rows and clips you
    /// already touched and only fills gaps. The audio mixer group has no scripting API, so
    /// routing stays a manual (optional) step; everything works without it.
    /// </summary>
    public static class MusicSetup
    {
        private const string AudioFolderParent = "Assets/_Project/Data";
        private const string AudioFolderName = "Audio";
        private const string LibraryPath = AudioFolderParent + "/" + AudioFolderName + "/MusicLibrary.asset";
        private const string FallbackScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Surf & Submerge/Setup/Music (library + scene wiring)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            var library = CreateOrUpdateLibrary();
            int clipsFound = AutoAssignClips(library);
            var director = WireScene(library);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MusicSetup] Library: {LibraryPath} | Clips auto-assigned: {clipsFound} | " +
                      $"Director: '{director.gameObject.name}' in scene '{director.gameObject.scene.name}'. " +
                      "Optional: create a 'Music' mixer group (with the MusicVolume param) and assign it to the director's Output.",
                library);
        }

        // ---------- Library ----------

        private static MusicLibrary CreateOrUpdateLibrary()
        {
            if (!AssetDatabase.IsValidFolder(AudioFolderParent + "/" + AudioFolderName))
                AssetDatabase.CreateFolder(AudioFolderParent, AudioFolderName);

            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<MusicLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            // Existing rows win (user tuning survives re-runs); missing tracks are appended.
            var merged = new List<MusicLibrary.Entry>(library.Entries ?? new MusicLibrary.Entry[0]);
            foreach (var def in DefaultEntries())
                if (!merged.Exists(row => row != null && row.Track == def.Track))
                    merged.Add(def);

            library.EditorSetEntries(merged.ToArray());
            return library;
        }

        private static MusicLibrary.Entry[] DefaultEntries() => new[]
        {
            new MusicLibrary.Entry { Track = MusicTrack.MainMenu, Volume = 0.7f },   // rahatlatıcı tropikal
            new MusicLibrary.Entry { Track = MusicTrack.Day, Volume = 0.75f },       // enerjik yaz
            new MusicLibrary.Entry { Track = MusicTrack.Sunset, Volume = 0.65f },    // sakin elektronik
            new MusicLibrary.Entry { Track = MusicTrack.Night, Volume = 0.7f },      // neon synthwave
            new MusicLibrary.Entry { Track = MusicTrack.Storm, Volume = 0.8f },      // gerilim
            new MusicLibrary.Entry { Track = MusicTrack.Tsunami, Volume = 0.9f },    // yüksek tempo aksiyon
            new MusicLibrary.Entry { Track = MusicTrack.Underwater, Volume = 0.6f }, // boğuk, gizemli ambient
        };

        // ---------- Clip discovery ----------

        private static readonly Dictionary<MusicTrack, string[]> Keywords = new()
        {
            { MusicTrack.MainMenu, new[] { "menu", "menü", "tropical", "tropik", "title" } },
            { MusicTrack.Day, new[] { "day", "gunduz", "gündüz", "summer", "yaz", "energetic" } },
            { MusicTrack.Sunset, new[] { "sunset", "gunbatimi", "günbatımı", "chill", "calm" } },
            { MusicTrack.Night, new[] { "night", "gece", "synthwave", "synth", "neon" } },
            { MusicTrack.Storm, new[] { "storm", "firtina", "fırtına", "tension", "gerilim" } },
            { MusicTrack.Tsunami, new[] { "tsunami", "action", "aksiyon", "chase", "boss" } },
            { MusicTrack.Underwater, new[] { "underwater", "sualti", "sualtı", "mystery", "gizem", "abyss" } },
        };

        // A name that also carries one of these is clearly a music track, not an ambience
        // one-shot — "underwater_music" beats "underwater_bubbles" for the Underwater row.
        private static readonly string[] MusicHints = { "music", "muzik", "müzik", "theme", "bgm", "track", "loop", "song" };

        private static int AutoAssignClips(MusicLibrary library)
        {
            int assigned = 0;

            foreach (var entry in library.Entries)
            {
                if (entry == null || entry.Clip != null || !Keywords.TryGetValue(entry.Track, out var words))
                    continue;

                var clip = FindClip(words);
                if (clip != null)
                {
                    entry.Clip = clip;
                    assigned++;
                }
            }

            return assigned;
        }

        private static AudioClip FindClip(string[] keywords)
        {
            AudioClip bareMatch = null;

            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

                bool hasKeyword = false;
                foreach (var keyword in keywords)
                {
                    if (file.Contains(keyword))
                    {
                        hasKeyword = true;
                        break;
                    }
                }
                if (!hasKeyword)
                    continue;

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                    continue;

                foreach (var hint in MusicHints)
                    if (file.Contains(hint))
                        return clip; // keyword + music hint — best possible match

                if (bareMatch == null)
                    bareMatch = clip; // remember, but keep hunting for a hinted one
            }

            return bareMatch;
        }

        // ---------- Scene wiring ----------

        private static MusicDirector WireScene(MusicLibrary library)
        {
            var director = Object.FindFirstObjectByType<MusicDirector>(FindObjectsInactive.Include);
            if (director == null)
            {
                var go = new GameObject("Music");
                director = go.AddComponent<MusicDirector>();
                Undo.RegisterCreatedObjectUndo(go, "Create Music");
            }

            var serialized = new SerializedObject(director);
            serialized.FindProperty("_library").objectReferenceValue = library;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var map = Object.FindFirstObjectByType<MapEnvironmentController>(FindObjectsInactive.Include);
            if (map != null)
            {
                var mapSerialized = new SerializedObject(map);
                mapSerialized.FindProperty("_music").objectReferenceValue = director;
                mapSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = director.gameObject.scene;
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

            return director;
        }
    }
}
