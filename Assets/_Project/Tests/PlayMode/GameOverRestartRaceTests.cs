using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// Investigation probe: drives a real death (PlayerHealth.Damage, same as an obstacle hit)
    /// instead of RestartStressTests' direct SceneManager.LoadScene, then reloads immediately —
    /// same frame gap the Restart button gives a fast tap — to check whether a system reacting to
    /// GameState.GameOver (MemoryOptimizer's Resources.UnloadUnusedAssets cleanup) can still be
    /// in flight when the reload happens, and whether that leaves the Hierarchy stuck on only
    /// DontDestroyOnLoad objects.
    /// </summary>
    public sealed class GameOverRestartRaceTests
    {
        private const int Iterations = 15;

        [UnityTest]
        public IEnumerator Dying_Then_Immediately_Restarting_Reloads_The_Scene()
        {
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null; // let GameBootstrap.Start push the state machine into Playing

            for (int i = 1; i <= Iterations; i++)
            {
                ServiceLocator.TryGet<IHealth>(out var health);
                Assert.IsNotNull(health, $"Iter {i}: IHealth was not registered after the scene loaded.");
                health.Damage(health.MaxLives);
                yield return null; // OnDied -> GameOverController.OnStateChanged(GameOver) broadcast,
                                    // MemoryOptimizer starts its Resources.UnloadUnusedAssets coroutine here

                // Restart exactly like GameOverScreen.Restart() does, without waiting for that
                // cleanup coroutine (or its AsyncOperation) to finish.
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

                for (int f = 0; f < 5; f++)
                    yield return null;

                Assert.IsTrue(ServiceLocator.IsRegistered<IGameManager>(),
                    $"Iter {i}: IGameManager lost its registration after the death->restart reload.");
                ServiceLocator.TryGet<IGameManager>(out var game);
                Assert.AreEqual(GameState.Playing, game.CurrentState,
                    $"Iter {i}: Game never returned to Playing after the death->restart reload.");

                var active = SceneManager.GetActiveScene();
                Assert.IsTrue(active.IsValid() && active.isLoaded && active.rootCount > 0,
                    $"Iter {i}: Active scene '{active.name}' has no root objects after the death->restart reload " +
                    "(Hierarchy left with only DontDestroyOnLoad).");
            }
        }
    }
}
