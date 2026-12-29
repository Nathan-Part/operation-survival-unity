#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Puissance réelle des séries aux vagues 5, 10 et 20 : cibles immobiles, aussitôt remplacées. Relevé dans Logs/batch/series-mesure.txt
    public class StreakPowerPlayTests
    {
        const string Report = "Logs/batch/series-mesure.txt";

        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        PlayerMotor motor; PlayerHealth health; WaveManager waves; List<EnemyHealth> alive; LoadoutController loadout;
        int wave, kills;

        [SetUp]
        public void Plug()
        {
            Time.timeScale = 1f;
            TestPulse.Begin();
            Time.captureDeltaTime = 1f / 30f; // pas fixe : le relevé ne dépend pas de la vitesse de la machine
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void Unplug()
        {
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            if (MetaProgress.PathOverride != null) File.Delete(MetaProgress.PathOverride);
        }

        IEnumerator Load(int atWave)
        {
            wave = atWave; kills = 0;
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new SaveData { selectedLoadout = new List<string> { "raptor", "exosuit", "dog" } };
            save.settings.defaultView = "third";
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            motor = Object.FindAnyObjectByType<PlayerMotor>(); health = motor.GetComponent<PlayerHealth>();
            loadout = motor.GetComponent<LoadoutController>();
            health.incomingMult = 0f;
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            alive = (List<EnemyHealth>)typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(waves);
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return new WaitForSeconds(0.3f);
        }

        EnemyHealth Spawn(Vector3 at, string id = "shooter")
        {
            var enemy = Object.FindAnyObjectByType<EnemySpawner>().Spawn(GameContext.Instance.database.enemies.First(e => e != null && e.id == id), at, wave);
            Assert.IsNotNull(enemy, "pas de sol ici");
            enemy.GetComponent<EnemyController>().Suppress(9999f);
            enemy.Died += _ => kills++;
            alive.Add(enemy);
            return enemy;
        }

        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        void Note(string line) { Directory.CreateDirectory("Logs/batch"); File.AppendAllText(Report, $"vague {wave,2} · {line}\n"); }

        /// Garde `spots.Length` cibles debout jusqu'à ce que `done` réponde vrai.
        IEnumerator Feed(System.Func<Vector3>[] spots, System.Func<bool> done)
        {
            var targets = new EnemyHealth[spots.Length];
            while (!done())
            {
                for (int i = 0; i < spots.Length; i++)
                    if (targets[i] == null || targets[i].IsDead)
                    {
                        if (targets[i] != null) { alive.Remove(targets[i]); Object.Destroy(targets[i].gameObject); }
                        targets[i] = Spawn(spots[i]());
                    }
                yield return null;
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Turret_KillsSeveral([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var at = motor.transform.position + motor.transform.forward * 2f;
            var turret = Turret.Deploy(at, waves);
            float start = Time.time;
            yield return Feed(new System.Func<Vector3>[] { () => at + motor.transform.forward * 4f }, () => turret == null);
            Note($"tourelle : {kills} éliminations en {Time.time - start:0.0} s");
            Assert.AreEqual(25f, Time.time - start, 0.3f);
            Assert.That(kills, Is.InRange(6, 8));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Pet_KillsSeveral([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var at = motor.transform.position + motor.transform.forward * 3f;
            var pet = PetController.Summon(at, motor.transform, waves, (GameObject)null);
            Assert.AreEqual(250f, pet.Hp);
            yield return Feed(new System.Func<Vector3>[] { () => at + motor.transform.forward * 1.5f }, () => pet == null);
            Note($"familier : {kills} éliminations");
            Assert.That(kills, Is.InRange(4, 7));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Mine_KillsWhoeverTriggersIt([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var at = motor.transform.position + motor.transform.forward * 5f;
            var mine = ProximityMine.Place(at, waves);
            yield return new WaitForSeconds(1.1f);
            var far = Spawn(at + Vector3.right * 4.5f);
            var near = Spawn(at + Vector3.forward * 1.95f);
            var tank = Spawn(at + Vector3.left * 1.9f, "tank");
            yield return null; yield return null;
            Assert.IsTrue(mine == null);
            Assert.IsTrue(near.IsDead, "tue net celui qui la déclenche");
            Assert.IsFalse(tank.IsDead, "un Tank survit");
            Assert.IsFalse(far.IsDead);
            Assert.Less(far.Health, far.MaxHealth, "rayon de 5 m");
            Note($"mine : ennemi ordinaire tué à 2 m, Tank à {100f * tank.Health / tank.MaxHealth:0} % de vie");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Airstrike_ClearsAGroup_ButNotTheBoss([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var center = Airstrike.AimPoint(Camera.main);
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(center, out var ground, 4f, UnityEngine.AI.NavMesh.AllAreas));
            Airstrike.CallOnAim(loadout, Camera.main, waves); // avant de placer les cibles : sinon le réticule tombe sur la première
            var group = new List<EnemyHealth>();
            for (int i = 0; i < 6; i++)
            {
                var wanted = ground.position + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 3.5f;
                if (UnityEngine.AI.NavMesh.SamplePosition(wanted, out var hit, 1f, UnityEngine.AI.NavMesh.AllAreas) && Vector3.Distance(hit.position, center) < 5.5f) group.Add(Spawn(hit.position));
            }
            Assert.GreaterOrEqual(group.Count, 3);
            var boss = Spawn(ground.position, "boss");
            yield return new WaitForSeconds(1.2f);
            Note($"frappe : {group.Count(e => e.IsDead)} éliminations sur {group.Count} à moins de 5,5 m, Boss à {100f * boss.Health / boss.MaxHealth:0} % de vie");
            Assert.IsTrue(group.All(e => e.IsDead));
            Assert.Greater(boss.Health, boss.MaxHealth * 0.7f);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Raptor_BitesTwo([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var ride = motor.GetComponent<RaptorRide>();
            Assert.IsTrue(ride.TrySummon());
            Object.FindAnyObjectByType<WeaponController>().enabled = false; // la morsure seule
            yield return null;
            var root = ride.Raptor;
            loadout.StartCoroutine(Bite(ride));
            yield return Feed(new System.Func<Vector3>[] { () => root.position + root.forward * 1.9f + root.right * 0.7f, () => root.position + root.forward * 1.9f - root.right * 0.7f }, () => !ride.IsRiding);
            Press();
            Note($"raptor : {kills} éliminations à la morsure seule");
            Assert.That(kills, Is.InRange(16, 20)); // 40 % : trois morsures par ennemi (deux à 50 %, soit 28)
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Raptor_AgainstTheBoss([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var ride = motor.GetComponent<RaptorRide>();
            Assert.IsTrue(ride.TrySummon());
            Object.FindAnyObjectByType<WeaponController>().enabled = false;
            yield return null;
            var boss = Spawn(ride.Raptor.position + ride.Raptor.forward * 2f, "boss");
            loadout.StartCoroutine(Bite(ride));
            float bitten = 0f;
            while (ride.IsRiding && !boss.IsDead) { bitten += Time.deltaTime; yield return null; }
            Press();
            float lost = 1f - (float)boss.Health / boss.MaxHealth;
            Note(boss.IsDead ? $"raptor contre le Boss : tué en {bitten:0.0} s à la morsure seule"
                : $"raptor contre le Boss : il garde {100f - lost * 100f:0} % de vie après une monture ; {bitten / lost:0} s de morsure pour le tuer");
            Assert.IsFalse(boss.IsDead, "une monture seule ne tue pas le Boss");
            Assert.Greater(lost, 0.6f);
        }

        IEnumerator Bite(RaptorRide ride)
        {
            while (ride.IsRiding) { Press(Key.X); yield return null; yield return null; Press(); yield return null; yield return null; }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Robot_KillsWithItsCannon([Values(5, 10, 20)] int atWave)
        {
            yield return Load(atWave);
            var pilot = motor.GetComponent<ExosuitPilot>();
            Assert.IsTrue(pilot.TryCall());
            yield return new WaitForSeconds(2f);
            pilot.Board();
            Assert.IsTrue(pilot.IsPiloting);
            Assert.AreEqual(500f, pilot.Suit.Wreck.Model.Max * (1f - WreckModel.FireAt), 0.5f, "blindage");
            var suit = pilot.Suit;
            yield return null;
            Press(Key.E);
            var spot = suit.transform.position + Quaternion.Euler(0f, suit.AimYaw, 0f) * Vector3.forward * 7f;
            loadout.StartCoroutine(KeepAim(pilot, spot + Vector3.up * 1.1f));
            yield return Feed(new System.Func<Vector3>[] { () => spot }, () => !pilot.IsPiloting);
            Press();
            Note($"robot : {kills} éliminations au canon seul");
            Assert.Greater(kills, 5);
        }

        /// Le joueur garde la cible au réticule.
        IEnumerator KeepAim(ExosuitPilot pilot, Vector3 point)
        {
            var mount = motor.GetComponent<PlayerMount>();
            while (pilot.IsPiloting)
            {
                var cam = Camera.main.transform;
                var want = Quaternion.LookRotation(point - cam.position).eulerAngles;
                mount.OrbitPitch += Mathf.DeltaAngle(cam.eulerAngles.x, want.x) * 0.5f;
                pilot.Suit.AimYaw += Mathf.DeltaAngle(cam.eulerAngles.y, want.y) * 0.5f;
                yield return null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Crate_GivesTheNewAmounts()
        {
            yield return Load(5);
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            int money = meta.Data.money;
            CarePackage.Spawn(motor.transform.position, motor.transform, meta, health, 0);
            yield return null; yield return null;
            Assert.AreEqual(250, meta.Data.money - money);
            int Stock(string k) => meta.Data.consumables.TryGetValue(k, out int n) ? n : 0;
            int frag = Stock("frag"), flash = Stock("flashbang"), smoke = Stock("smoke");
            CarePackage.Spawn(motor.transform.position, motor.transform, meta, health, 1);
            yield return null; yield return null;
            Assert.AreEqual((frag + 3, flash + 3, smoke + 3), (Stock("frag"), Stock("flashbang"), Stock("smoke")));
            health.shield = null; health.incomingMult = 1f; health.TakeDamage(80f); health.incomingMult = 0f;
            float hp = health.Health; int kits = Stock("medkit");
            CarePackage.Spawn(motor.transform.position, motor.transform, meta, health, 2);
            yield return null; yield return null;
            Assert.AreEqual(50f, health.Health - hp, 1f);
            Assert.AreEqual(kits + 2, Stock("medkit"));
        }
    }
}
#endif
