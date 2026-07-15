using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Obstacles;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// Regression guard for the restart lifecycle: reloads the Game scene the same way the
    /// restart buttons do, many times in a row, and checks after every reload that the
    /// persistent services survived, the run actually starts, obstacles keep spawning, and no
    /// pooled instance leaks across runs as a ghost. Any MissingReferenceException thrown by
    /// a system mid-run fails the test through the default log assertion.
    /// </summary>
    public sealed class RestartStressTests
    {
        private const int Restarts = 21;
        private const int WarmupFrames = 90; // ~1.5s of gameplay per run at 60 FPS

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator Restarting_21_Times_Keeps_Services_And_Obstacle_Spawning_Alive()
        {
            SceneManager.LoadScene("Game");
            yield return null; // scene Awake/OnEnable/Start

            for (int run = 1; run <= Restarts; run++)
            {
                yield return AssertRunIsHealthy(run);

                // Restart exactly like GameOverScreen/PauseScreen do.
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                yield return null;
            }

            yield return AssertRunIsHealthy(Restarts + 1);
        }

        private static IEnumerator AssertRunIsHealthy(int run)
        {
            // The very first frames after a load: persistent services must still be resolvable
            // and the bootstrap must have pushed the state machine into Playing.
            Assert.IsTrue(ServiceLocator.IsRegistered<IPoolManager>(),
                $"Run {run}: IPoolManager lost its registration after restart.");
            Assert.IsTrue(ServiceLocator.IsRegistered<IGameManager>(),
                $"Run {run}: IGameManager lost its registration after restart.");

            yield return null; // let GameBootstrap.Start run on freshly loaded scenes
            ServiceLocator.TryGet<IGameManager>(out var game);
            Assert.AreEqual(GameState.Playing, game.CurrentState,
                $"Run {run}: game never entered Playing after restart.");

            for (int i = 0; i < WarmupFrames; i++)
                yield return null;

            // Track content must actually be spawning. Obstacles alone aren't a safe signal:
            // the un-piloted player can drift into an entrance whirlpool during warmup, and a
            // dive's rows roll hazards at only 20% each — ~15 rows can legitimately come up
            // all-pearls (~4% of dives). Pickups spawn far more densely in both biomes, so
            // obstacles+pickups together being empty is what actually means "spawner is dead".
            var obstacles = Object.FindObjectsByType<Obstacle>(FindObjectsSortMode.None);
            var pickups = Object.FindObjectsByType<SurfAndSubmerge.Gameplay.Collectibles.SpinAndBob>(FindObjectsSortMode.None);
            Assert.Greater(obstacles.Length + pickups.Length, 0,
                $"Run {run}: no active obstacles or pickups in the scene — spawning has stopped.");

            // Every live obstacle must belong to the gameplay scene. One parked in the
            // DontDestroyOnLoad scene would survive the next restart as a ghost.
            var active = SceneManager.GetActiveScene();
            foreach (var obstacle in obstacles)
                Assert.AreEqual(active, obstacle.gameObject.scene,
                    $"Run {run}: obstacle '{obstacle.name}' lives outside the gameplay scene.");
        }
    }
}
