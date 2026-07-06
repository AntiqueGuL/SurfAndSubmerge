using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.UI.Menu;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// Menu scene health: it loads clean, all nine buttons exist, feature panels open with
    /// real content, music plays, PLAY enters the Game scene, and bouncing Menu → Game → Menu
    /// keeps every persistent manager alive (the duplicate-cull path).
    /// </summary>
    public sealed class MenuSceneTests
    {
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator Menu_Boots_Panels_Work_And_Play_Enters_The_Game()
        {
            SceneManager.LoadScene("Menu");
            yield return null;
            yield return null; // services registered in Awake, panels wired in Start

            // --- chrome ---
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuScreen>(), "MainMenuScreen missing.");
            string[] buttons =
            {
                "PlayButton", "CharactersButton", "BoardsButton", "TownButton", "MapsButton",
                "ShopButton", "DailyRewardButton", "AchievementsButton", "SettingsButton",
            };
            foreach (var name in buttons)
                Assert.IsNotNull(GameObject.Find(name), $"Button '{name}' missing from the menu.");

            // --- music ---
            var music = Object.FindFirstObjectByType<MenuMusic>();
            Assert.IsNotNull(music, "MenuMusic missing.");
            Assert.IsTrue(music.GetComponent<AudioSource>().isPlaying, "Menu music is not playing.");

            // --- services the panels depend on ---
            Assert.IsTrue(ServiceLocator.IsRegistered<ICharacterService>(), "ICharacterService not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IBoardService>(), "IBoardService not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<ITownService>(), "ITownService not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IMapService>(), "IMapService not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IDailyWheel>(), "IDailyWheel not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IAchievementService>(), "IAchievementService not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IPieceWallet>(), "IPieceWallet not registered.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IPendingPowerUp>(), "IPendingPowerUp not registered.");

            // --- a list panel opens and builds real rows ---
            yield return OpenAndClosePanel("CharactersButton", "CharactersPanel", expectRows: true);
            yield return OpenAndClosePanel("MapsButton", "MapsPanel", expectRows: true);
            yield return OpenAndClosePanel("SettingsButton", "SettingsPanel", expectRows: false);
            // Daily Spin: a wheel dial, not a scrolling list — no rows expected.
            yield return OpenAndClosePanel("DailyRewardButton", "DailyRewardPanel", expectRows: false);

            // --- PLAY enters the game ---
            GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("Game", SceneManager.GetActiveScene().name, "PLAY did not load the Game scene.");

            yield return null; // let GameBootstrap.Start run on the freshly loaded scene
            ServiceLocator.TryGet<IGameManager>(out var game);
            Assert.IsNotNull(game, "IGameManager lost after entering the game from the menu.");
            Assert.AreEqual(GameState.Playing, game.CurrentState, "Game never started playing after menu handoff.");

            // Run a few frames of live gameplay to prove the handoff produced a working scene
            // (obstacles spawning, systems ticking) — but don't gate on GameState here: with no
            // dodge input the player can legitimately take a hit and reach GameOver, which is
            // correct behavior, not a bug. RestartStressTests covers survival mechanics instead.
            for (int i = 0; i < 90; i++)
                yield return null;

            // --- back to the menu: persistent managers must survive the round-trip ---
            SceneManager.LoadScene("Menu");
            yield return null;
            yield return null;
            Assert.IsTrue(ServiceLocator.IsRegistered<IPoolManager>(), "IPoolManager lost on Game → Menu.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IAudioManager>(), "IAudioManager lost on Game → Menu.");
            Assert.IsNotNull(GameObject.Find("PlayButton"), "Menu did not rebuild after returning from the game.");
        }

        private static IEnumerator OpenAndClosePanel(string buttonName, string panelName, bool expectRows)
        {
            GameObject.Find(buttonName).GetComponent<Button>().onClick.Invoke();
            yield return null;

            var panel = FindPanel(panelName);
            Assert.IsNotNull(panel, $"Panel '{panelName}' not found.");
            Assert.IsTrue(panel.gameObject.activeSelf, $"Panel '{panelName}' did not open.");

            if (expectRows)
            {
                var content = panel.GetComponentInChildren<VerticalLayoutGroup>(true);
                Assert.IsNotNull(content, $"Panel '{panelName}' has no list container.");
                Assert.Greater(content.transform.childCount, 0, $"Panel '{panelName}' built no rows.");
            }

            panel.Close();
            for (int i = 0; i < 30 && panel.gameObject.activeSelf; i++)
                yield return null;
            Assert.IsFalse(panel.gameObject.activeSelf, $"Panel '{panelName}' did not close.");
        }

        private static MenuPanel FindPanel(string name)
        {
            foreach (var panel in Object.FindObjectsByType<MenuPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (panel.gameObject.name == name)
                    return panel;
            return null;
        }
    }
}
