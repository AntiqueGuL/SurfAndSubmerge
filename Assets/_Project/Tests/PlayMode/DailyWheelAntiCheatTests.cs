using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using SurfAndSubmerge.Core.Services;
using SurfAndSubmerge.Data.Wheel;
using SurfAndSubmerge.Systems.DailyWheel;

namespace SurfAndSubmerge.Tests.PlayMode
{
    /// <summary>
    /// DailyWheelService has no server time source, so its only defense against device-clock
    /// manipulation is a persisted "high-water mark" of the latest time it has ever observed.
    /// This verifies that guard directly: winding the injected clock backwards after a spin must
    /// never reopen it, while letting real time pass 24h must.
    /// </summary>
    public sealed class DailyWheelAntiCheatTests
    {
        [UnityTest]
        public IEnumerator Rolling_The_Clock_Back_After_A_Spin_Does_Not_Reopen_It()
        {
            // Isolation: fixtures that ran earlier in this session may have loaded scenes whose
            // persistent SaveManager (and a live menu wheel observing the REAL clock) persisted
            // wheel state — to this test's 2026-01-01 fake clock that reads as a rollback and
            // blocks the "fresh" first spin. Wipe the key so this service truly starts fresh.
            if (ServiceLocator.TryGet<ISaveManager>(out var save))
                save.Delete("daily_wheel");

            var wheelDef = ScriptableObject.CreateInstance<WheelDefinition>();
            SetPrivateField(wheelDef, "_segments", new[]
            {
                new WheelDefinition.Segment { Label = "Test", Weight = 1f, Reward = Reward.Coins(100) },
            });

            var go = new GameObject("DailyWheelUnderTest");
            var wheel = go.AddComponent<DailyWheelService>();
            SetPrivateField(wheel, "_wheel", wheelDef);

            var fakeNow = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            wheel.NowUtc = () => fakeNow;

            yield return null; // let Start() run with the fake clock already installed

            Assert.IsTrue(wheel.CanSpin, "A fresh wheel should always allow the first spin.");
            Assert.IsTrue(wheel.TrySpin(out _, out _), "The first spin should succeed.");
            Assert.IsFalse(wheel.CanSpin, "Spinning again immediately should be blocked.");

            // Roll the device clock back an hour — must NOT reopen the spin.
            fakeNow = fakeNow.AddHours(-1);
            Assert.IsFalse(wheel.CanSpin, "Rolling the clock backward must not reopen a spin already taken.");
            Assert.IsFalse(wheel.TrySpin(out _, out _), "TrySpin must still refuse right after a clock rollback.");

            // Let 24h of real time pass (from the original spin) — now it should open normally.
            fakeNow = fakeNow.AddHours(25);
            Assert.IsTrue(wheel.CanSpin, "A full 24h after the spin, a new spin should be available.");

            UnityEngine.Object.Destroy(go);
            UnityEngine.Object.Destroy(wheelDef);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name} — did it get renamed?");
            field.SetValue(target, value);
        }
    }
}
