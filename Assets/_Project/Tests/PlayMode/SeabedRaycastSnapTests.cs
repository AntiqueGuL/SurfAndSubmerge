using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Ambient;
using SurfAndSubmerge.Gameplay.Obstacles;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// The dive's visible world is the void BELOW the water tile: the camera drops ~2 units
    /// under the water line, so the tile's own collider at Y≈0 is the dive view's CEILING, not
    /// its floor. This pins the two regressions that came from treating that collider as a
    /// seabed: reef decoration must fill the authored depth band under the surface during a
    /// dive (not stick to the ceiling / drift at the player's level), and everything dive-only
    /// must be released the moment the run surfaces (not poke out of the open water).
    /// </summary>
    public sealed class UnderwaterBiomeLifecycleTests
    {
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Dive_Decoration_Fills_The_Depth_Band_And_Clears_On_Surfacing()
        {
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;

            // The un-piloted player can crash into a hazard mid-dive; GameOver freezes
            // Time.timeScale, which freezes both this test's game-time sampling AND the bonus
            // countdown — a guaranteed test timeout. A long Shield makes every hit a no-op
            // (the sensor's normal absorb path), keeping the run alive for the whole probe.
            if (ServiceLocator.TryGet<IPowerUpController>(out var powerUps))
                powerUps.Activate(PowerUpType.Shield, 600f, 1f);

            ServiceLocator.TryGet<IBonusMode>(out var bonus);
            Assert.IsNotNull(bonus, "IBonusMode was not registered after the scene loaded.");
            Assert.IsTrue(bonus.TryBegin(), "Could not start the underwater bonus.");
            Assert.IsTrue(bonus.IsActive, "Bonus did not report active immediately after TryBegin().");

            // Sample by GAME time, not frames (batch frame duration varies wildly), and stay
            // UNDER the bonus' 2s exit-girdap grace: an exit whirlpool the un-piloted player
            // happens to hit can legitimately end the dive any time after that, so a longer
            // window races RNG. 1.8s of travel still spawns plenty of reef rows to assert on.
            float elapsed = 0f;
            while (elapsed < 1.8f && bonus.IsActive)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
            Assert.IsTrue(bonus.IsActive, "Bonus ended within its guaranteed minimum window — something is wrong.");

            var creatures = ActiveCreatures();
            Assert.Greater(creatures.Count, 0, "No underwater ambient creatures spawned during the dive.");

            // Highest legit dive dweller: jellyfish band -4..-2 plus its 0.5 bob → -1.5.
            var ceilingHuggers = Offenders(creatures, c => c.y > -1f);
            Assert.IsEmpty(ceilingHuggers,
                "These dive decorations are at/above the water line — the dive view's ceiling — " +
                "instead of down in the visible depth band: " + ceilingHuggers);

            // The reef band only reads as "standing" because WaterSurface hangs a real sand
            // floor under each tile — make sure it exists and sits at the tuned depth.
            var floor = GameObject.Find("SeabedFloor");
            Assert.IsNotNull(floor, "No SeabedFloor quad was created under the water tiles.");
            Assert.AreEqual(-4.5f, floor.transform.position.y, 0.6f,
                "SeabedFloor is not at the depth the reef height bands are tuned for.");

            // Surface (RequestExit is honored once the bonus' minimum window has elapsed; the
            // frame cap also covers the 7-10s natural timeout, so this cannot hang).
            bonus.RequestExit();
            for (int i = 0; i < 20000 && bonus.IsActive; i++)
                yield return null;
            Assert.IsFalse(bonus.IsActive, "The bonus never ended after RequestExit().");
            yield return null; // one frame for the spawners' OnEnded cleanup + surface refill

            // Lowest legit surface creature: dolphin base -0.3 minus its 1.1 bob → -1.4.
            var sunkenLeftovers = Offenders(ActiveCreatures(), c => c.y < -2f);
            Assert.IsEmpty(sunkenLeftovers,
                "Dive-only decoration survived surfacing (it would poke out of the water as the " +
                "player runs on): " + sunkenLeftovers);

            var underwaterHazards = Object.FindObjectsByType<Obstacle>(FindObjectsSortMode.None)
                .Where(o => o.IsUnderwater && o.gameObject.activeInHierarchy)
                .Select(o => o.name)
                .ToList();
            Assert.IsEmpty(underwaterHazards,
                "Underwater hazards survived surfacing: " + string.Join(", ", underwaterHazards));
        }

        private static List<AmbientCreatureMotion> ActiveCreatures() =>
            Object.FindObjectsByType<AmbientCreatureMotion>(FindObjectsSortMode.None)
                .Where(m => m.gameObject.scene.IsValid())
                .ToList();

        private static string Offenders(
            IEnumerable<AmbientCreatureMotion> creatures,
            System.Func<(string name, float y), bool> isOffender) =>
            string.Join(", ", creatures
                .Select(m => (name: m.name, y: m.transform.position.y))
                .Where(isOffender)
                .Select(c => $"{c.name}@Y={c.y:F2}"));
    }
}
