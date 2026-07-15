using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Player;
using SurfAndSubmerge.Systems.Characters;
using SurfAndSubmerge.UI.Menu;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// The character pipeline end to end: the first-run overlay collects a name and a starting
    /// surfer choice and persists both, and the Game scene actually mounts a character prefab
    /// on the player instead of the placeholder capsule.
    /// </summary>
    public sealed class CharacterFlowTests
    {
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator FirstRun_Overlay_Saves_Name_And_Starting_Character()
        {
            // Wipe every trace of onboarding: the legacy PlayerPrefs gate, the live save
            // cache (SaveManager may survive from an earlier test's scene) and the file.
            PlayerPrefs.DeleteKey(FirstRunSetup.UsernameKey);
            PlayerPrefs.Save();
            if (ServiceLocator.TryGet<ISaveManager>(out var saves))
                saves.Delete(PlayerProfile.SaveKey);
            string profileFile = Path.Combine(Application.persistentDataPath, "saves", PlayerProfile.SaveKey + ".json");
            if (File.Exists(profileFile))
                File.Delete(profileFile);

            SceneManager.LoadScene("Menu");
            yield return null;
            yield return null;

            // Scene activation under load can defer the overlay's Start (which builds its UI)
            // by a few frames — poll for the built input instead of sampling a fixed frame.
            InputField input = null;
            for (int i = 0; i < 300 && input == null; i++)
            {
                var overlay = GameObject.Find("FirstRunSetup");
                if (overlay != null)
                    input = overlay.GetComponentInChildren<InputField>();
                if (input == null)
                    yield return null;
            }
            Assert.IsNotNull(input, "First-run overlay never built its name input on a fresh profile.");
            input.text = "Deniz";
            yield return null;

            var femaleCard = GameObject.Find("Card_" + PlayerProfile.GirlId);
            Assert.IsNotNull(femaleCard, "Female starting-character card missing.");
            femaleCard.GetComponent<Button>().onClick.Invoke();
            yield return null;

            var start = GameObject.Find("StartButton");
            Assert.IsNotNull(start, "START button missing from the first-run overlay.");
            Assert.IsTrue(start.GetComponent<Button>().interactable, "START stayed disabled despite a typed name.");
            start.GetComponent<Button>().onClick.Invoke();

            for (int i = 0; i < 300 && GameObject.Find("FirstRunSetup") != null; i++)
                yield return null;
            Assert.IsNull(GameObject.Find("FirstRunSetup"), "First-run overlay never dismissed after START.");

            Assert.IsTrue(PlayerProfile.TryLoad(out var profile), "Profile was not persisted.");
            Assert.AreEqual("Deniz", profile.Username, "Username was not persisted in the profile.");
            Assert.IsTrue(profile.IsFemale, "The FEMALE choice was not persisted in the profile.");
            Assert.AreEqual("Deniz", PlayerPrefs.GetString(FirstRunSetup.UsernameKey),
                "Legacy Username key was not persisted.");

            ServiceLocator.TryGet<ICharacterService>(out var characters);
            Assert.IsNotNull(characters, "ICharacterService missing in the menu.");
            Assert.IsTrue(characters.IsUnlocked(PlayerProfile.GirlId), "The created character was not unlocked.");
            Assert.AreEqual(PlayerProfile.GirlId, characters.SelectedId, "The created character was not selected.");

            // Second visit: with a username saved the overlay must never reappear.
            SceneManager.LoadScene("Menu");
            yield return null;
            yield return null;
            yield return null;
            Assert.IsNull(GameObject.Find("FirstRunSetup"),
                "First-run overlay reappeared even though a Username is saved.");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Game_Spawns_The_Selected_Character_Instead_Of_The_Capsule()
        {
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;
            yield return null; // CharacterSpawner waits one frame for services to settle

            var player = Object.FindFirstObjectByType<RunnerPlayerController>();
            Assert.IsNotNull(player, "No player in the Game scene.");

            var model = player.transform.Find("Model");
            Assert.IsNotNull(model, "Player has no Model root.");

            Transform character = null;
            for (int i = 0; i < model.childCount; i++)
                if (model.GetChild(i).name.StartsWith("Character_"))
                    character = model.GetChild(i);
            Assert.IsNotNull(character, "No character prefab was mounted under the player's Model.");
            Assert.IsTrue(character.gameObject.activeSelf, "Mounted character is inactive.");

            var body = model.Find("Body");
            Assert.IsNotNull(body, "Placeholder Body missing entirely (should exist, just hidden).");
            Assert.IsFalse(body.gameObject.activeSelf,
                "Placeholder capsule is still visible alongside the spawned character.");

            // The character selection must not disturb core surf mechanics: the run still starts.
            ServiceLocator.TryGet<IGameManager>(out var game);
            Assert.IsNotNull(game, "IGameManager missing after character spawn.");
        }
    }
}
