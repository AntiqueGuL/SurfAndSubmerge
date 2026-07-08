using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Gameplay.Ambient;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// Investigation probe: confirms AmbientLifeSpawner's seabed raycast actually snaps
    /// underwater creatures onto the real ground collider (top face at world Y ~0) instead of
    /// silently falling back to the old hand-guessed -4.2..-4.4 depth band (which would happen,
    /// with no compile-time or log-visible signal, if the raycast never hits anything).
    /// </summary>
    public sealed class SeabedRaycastSnapTests
    {
        [UnityTest]
        public IEnumerator Underwater_Creatures_Snap_Near_The_Seabed_Collider()
        {
            SceneManager.LoadScene("Game");
            yield return null;
            yield return null;

            ServiceLocator.TryGet<IBonusMode>(out var bonus);
            Assert.IsNotNull(bonus, "IBonusMode was not registered after the scene loaded.");
            Assert.IsTrue(bonus.TryBegin(), "Could not start the underwater bonus.");
            Assert.IsTrue(bonus.IsActive, "Bonus did not report active immediately after TryBegin().");

            for (int i = 0; i < 120; i++)
                yield return null;

            var creatures = Object.FindObjectsByType<AmbientCreatureMotion>(FindObjectsSortMode.None)
                .Where(m => m.gameObject.scene.IsValid())
                .ToList();

            Assert.Greater(creatures.Count, 0, "No underwater ambient creatures spawned during the dive.");

            var offenders = creatures
                .Select(m => (name: m.name, y: m.transform.position.y))
                .Where(c => c.y < -1.5f || c.y > 1.5f)
                .ToList();

            Assert.IsEmpty(offenders,
                "These creatures are nowhere near the seabed collider (top face ~Y=0), meaning the raycast " +
                "missed and silently fell back to the old fixed depth band: " +
                string.Join(", ", offenders.Select(o => $"{o.name}@Y={o.y:F2}")));
        }
    }
}
