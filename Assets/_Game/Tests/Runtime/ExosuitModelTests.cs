using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class ExosuitModelTests
    {
        const float Dt = 0.02f;

        [Test]
        public void Battery_LastsItsTime_ThenEverythingStops()
        {
            var m = new ExosuitModel();
            for (float t = 0f; t < ExosuitModel.Seconds - 0.5f; t += Dt) m.Tick(Dt);
            Assert.IsFalse(m.Expired);
            for (float t = 0f; t < 1f; t += Dt) m.Tick(Dt);
            Assert.IsTrue(m.Expired);
            Assert.IsFalse(m.TryFire());
            Assert.IsFalse(m.TryPunch());
        }

        [Test]
        public void Cannon_OverheatsThenResumes()
        {
            var m = new ExosuitModel();
            int shots = 0;
            float t = 0f;
            for (; !m.Overheated && t < 20f; t += Dt) { m.Tick(Dt); if (m.TryFire()) shots++; }
            Assert.That(shots, Is.InRange(8, 20));
            Assert.That(t, Is.InRange(3f, 8f));
            for (float w = 0f; w < 1f; w += Dt) m.Tick(Dt);
            Assert.IsFalse(m.TryFire(), "encore trop chaud");
            for (float w = 0f; w < 1.5f; w += Dt) m.Tick(Dt);
            Assert.IsTrue(m.TryFire());
        }

        [Test]
        public void Punch_HasACooldown()
        {
            var m = new ExosuitModel();
            Assert.IsTrue(m.TryPunch());
            Assert.IsFalse(m.TryPunch());
            m.Tick(ExosuitModel.PunchInterval + 0.01f);
            Assert.IsTrue(m.TryPunch());
        }

        [Test]
        public void Calls_AreRefused_WhenTheyWouldStackOrRepeat()
        {
            Assert.IsNull(ExosuitModel.Refusal(true, false, false, 3, 2));
            Assert.IsNotNull(ExosuitModel.Refusal(true, false, false, 3, 3), "un seul par vague");
            Assert.IsNotNull(ExosuitModel.Refusal(true, true, false, 3, 2), "déjà sur une monture ou transformé");
            Assert.IsNotNull(ExosuitModel.Refusal(true, false, true, 3, 2), "un robot est déjà là");
            Assert.IsNotNull(ExosuitModel.Refusal(false, false, false, 3, 2), "mort");
        }

        [Test]
        public void Boss_Resists() { Assert.Less(ExosuitModel.Against("boss"), ExosuitModel.Against("shooter")); }

        [Test]
        public void Armor_TakesTheHits_AndStopsHealing()
        {
            var go = new GameObject("p");
            try
            {
                var health = go.AddComponent<PlayerHealth>();
                var character = ScriptableObject.CreateInstance<Game.Data.CharacterData>();
                character.baseHealth = 100;
                health.Init(character, ScriptableObject.CreateInstance<Game.Data.MovementConfig>());
                health.TakeDamage(30f);
                float before = health.Health, taken = 0f;
                health.Armor = a => taken += a;
                health.TakeDamage(50f, Vector3.zero);
                health.Heal(20f);
                Assert.AreEqual(before, health.Health);
                Assert.AreEqual(50f, taken);
                health.Armor = null;
                health.Heal(5f);
                Assert.Greater(health.Health, before);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
