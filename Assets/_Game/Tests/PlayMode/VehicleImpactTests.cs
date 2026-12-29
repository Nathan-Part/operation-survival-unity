using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Choc voiture contre ennemi, dans l'arène Slice (40 × 40 m, murs à ±19,5 m, couloir x = 0 dégagé).
    public class VehicleImpactTests
    {
        const float Lane = 0f;
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        Vehicle car;
        VehicleDriver driver;
        WaveManager waves;

        [SetUp] public void Begin() { Time.timeScale = 1f; TestPulse.Begin(); }
        [TearDown] public void End() => Time.timeScale = 1f;

        IEnumerator Load(float z = -14f)
        {
            void Place(Scene scene, LoadSceneMode mode) => car = VehicleBuilder.Build(VehicleKind.Car, null, new Vector3(Lane, 0f, z), Quaternion.identity,
                new Bounds(new Vector3(0f, 10f, 0f), new Vector3(38f, 20f, 38f)));
            SceneManager.sceneLoaded += Place;
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            SceneManager.sceneLoaded -= Place;
            driver = Object.FindAnyObjectByType<VehicleDriver>();
            driver.GetComponent<PlayerHealth>().incomingMult = 0f;
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            driver.Enter(car);
            yield return new WaitForSeconds(0.2f);
            Assert.AreSame(car, Vehicle.Occupied);
            driver.enabled = false; // le test tient le volant
        }

        /// Inscrit dans la vague avec le vrai traitement de mort (argent, combo, comptage).
        EnemyHealth Spawn(string id, Vector3 at, int hp, bool still = true)
        {
            var all = GameContext.Instance.database.enemies.Where(e => e != null);
            var data = id != null ? all.First(e => e.id == id) : all.First(e => !e.melee && e.scale == 1f && e.armor <= 0f && e.id != "shielder");
            var enemy = Object.FindAnyObjectByType<EnemySpawner>().Spawn(data, at, 1);
            typeof(EnemyHealth).GetProperty("Health").SetValue(enemy, hp);
            ((System.Collections.Generic.List<EnemyHealth>)typeof(WaveManager).GetField("alive", Hidden).GetValue(waves)).Add(enemy);
            var died = typeof(WaveManager).GetMethod("OnEnemyDied", Hidden);
            enemy.Died += (System.Action<EnemyHealth>)died.CreateDelegate(typeof(System.Action<EnemyHealth>), waves);
            if (still) enemy.GetComponent<EnemyController>().Suppress(30f);
            return enemy;
        }

        void Speed(float value)
        {
            typeof(CarModel).GetProperty("Speed").SetValue(car.Car, value);
            car.Body.linearVelocity = car.transform.forward * value; // sinon elle se croit arrêtée par un mur
            car.Input = new VehicleInput { forward = Mathf.Sign(value) };
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static EnemyThrow Throw(EnemyHealth e) => e.GetComponent<EnemyThrow>();

        IEnumerator Until(System.Func<bool> done, float seconds, string why)
        {
            float limit = Time.time + seconds;
            while (!done() && Time.time < limit) yield return null;
            Assert.IsTrue(done(), why);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Killed_FliesTheCarWay_FartherWhenFaster_LandsAndCountsOnce()
        {
            float previous = 0f, previousTop = 0f;
            foreach (float speed in new[] { 7f, 16f })
            {
                yield return Load();
                var enemy = Spawn(null, new Vector3(Lane, 0f, -9f), 1);
                int deaths = 0, counted = 0; enemy.Died += _ => deaths++; waves.EnemyKilled += (_, __) => counted++;
                int money = waves.Money;
                var from = enemy.transform.position;
                Speed(speed);
                yield return Until(() => enemy.IsDead, 3f, "pas de choc");
                car.Input = new VehicleInput { handbrake = true };
                float top = 0f;
                yield return Until(() => { top = Mathf.Max(top, enemy.transform.position.y); return Throw(enemy).Phase == ThrowPhase.Lying; }, 5f, "ne retombe pas");
                var moved = Flat(enemy.transform.position - from);
                Assert.Less(Vector3.Angle(moved, Vector3.forward), 20f, $"projeté de travers : {moved}");
                Assert.Greater(moved.z, previous + 0.8f, $"à {speed} m/s");
                Assert.Greater(top, previousTop + 0.03f, "pas plus haut en allant plus vite");
                Assert.AreEqual(from.y, enemy.transform.position.y, 0.15f, "reste en l'air ou s'enfonce");
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(1, deaths); Assert.AreEqual(1, counted);
                Assert.Greater(waves.Money, money);
                Debug.Log($"[choc] {speed} m/s : {moved.z:0.0} m, hauteur {top - from.y:0.00} m");
                previous = moved.z; previousTop = top;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OffCentre_AndReverse_ThrowTheRightWay()
        {
            yield return Load();
            var right = Spawn(null, new Vector3(Lane + 0.8f, 0f, -9f), 1);
            Speed(12f);
            yield return Until(() => right.IsDead && Throw(right).Phase == ThrowPhase.Lying, 5f, "choc décalé");
            Assert.Greater(right.transform.position.x, Lane + 1.8f, "doit partir à droite");

            yield return Load(8f);
            var behind = Spawn(null, new Vector3(Lane, 0f, 3f), 1);
            Speed(-CarModel.MaxReverse);
            yield return Until(() => behind.IsDead && Throw(behind).Phase == ThrowPhase.Lying, 5f, "marche arrière");
            Assert.Less(behind.transform.position.z, 2f, "doit partir vers l'arrière");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Survivor_IsNeverDrivenThrough_GetsUp_AndMovesAgain()
        {
            yield return Load();
            var enemy = Spawn(null, new Vector3(Lane, 0f, -9f), 5000, still: false);
            enemy.GetComponent<EnemyController>().Suppress(1f);
            var agent = enemy.GetComponent<NavMeshAgent>();
            Speed(10f);
            yield return Until(() => Throw(enemy) != null && Throw(enemy).IsDown, 3f, "pas mis à terre");
            Assert.IsFalse(agent.enabled);
            float deepest = 1f;
            yield return Until(() =>
            {
                var side = Quaternion.Inverse(car.transform.rotation) * (enemy.transform.position - car.transform.position);
                if (Throw(enemy).Phase != ThrowPhase.Air && Mathf.Abs(side.z) < 1.8f) deepest = Mathf.Min(deepest, Mathf.Abs(side.x));
                return Throw(enemy).Phase == ThrowPhase.None;
            }, 6f, "ne se relève pas");
            Assert.Greater(deepest, 0.7f, "la voiture lui est passée au travers");
            Assert.IsFalse(enemy.IsDead);
            Assert.IsTrue(agent.enabled && agent.isOnNavMesh, "hors navigation");
            var from = enemy.transform.position;
            yield return Until(() => Flat(enemy.transform.position - from).magnitude > 1f || enemy.GetComponent<EnemyController>().State == EnemyState.Attack, 8f, "ne repart pas");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Heavies_BarelyMove_SlowTheCarMore_AndNeverStopIt()
        {
            float light = 0f;
            foreach (string id in new[] { null, "tank", "juggernaut", "boss" })
            {
                yield return Load();
                var enemy = Spawn(id, new Vector3(Lane, 0f, -7f), 50000);
                var from = enemy.transform.position;
                float before = 0f, after = 0f;
                car.Rammed += (_, __) => { if (after == 0f) after = car.Car.Speed; };
                Speed(14f);
                yield return Until(() => { if (after == 0f) before = car.Car.Speed; return after != 0f; }, 3f, "pas de choc");
                float lost = 1f - after / before;
                if (id == null) { light = lost; continue; }
                Assert.Greater(lost, light * 2f, $"{id} : la voiture doit nettement ralentir");
                yield return new WaitForSeconds(0.35f);
                Assert.Less(Flat(enemy.transform.position - from).magnitude, 3f, $"{id} : trop poussé");
                Assert.Less(enemy.transform.position.y, from.y + 0.1f, $"{id} : ne décolle pas");
                Assert.IsFalse(Throw(enemy).IsDown, $"{id} : reste debout");
                float deepest = 9f;
                yield return Until(() =>
                {
                    var side = Quaternion.Inverse(car.transform.rotation) * (enemy.transform.position - car.transform.position);
                    if (Mathf.Abs(side.z) < 1.8f) deepest = Mathf.Min(deepest, Mathf.Abs(side.x));
                    return side.z < -2.5f;
                }, 8f, $"{id} : la voiture reste bloquée");
                Assert.Greater(deepest, 0.7f, $"{id} : traversé par la voiture");
                Debug.Log($"[choc] {id} : vitesse perdue {lost:P0}, déplacement total {Flat(enemy.transform.position - from).magnitude:0.0} m");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SlowCar_PushesGently_WithoutHurting()
        {
            yield return Load(-6f);
            var enemy = Spawn(null, new Vector3(Lane + 0.2f, 0f, -1f), 100);
            Speed(3f);
            float limit = Time.time + 4f;
            while (Time.time < limit && car.transform.position.z < 3f) { Speed(3f); yield return null; }
            Assert.AreEqual(100, enemy.Health);
            Assert.IsFalse(Throw(enemy) != null && Throw(enemy).IsDown);
            var side = Quaternion.Inverse(car.transform.rotation) * (enemy.transform.position - car.transform.position);
            Assert.IsTrue(Mathf.Abs(side.x) > 0.9f || side.z > 2f, $"traversé : {side}");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Walls_AndCorners_StopTheBody([Values(false, true)] bool dead)
        {
            // mur du fond (face à z = 19,5), mur mince posé en travers, et coin
            foreach (var (x, wallZ) in new[] { (0f, 0f), (0.7f, 14f), (-0.7f, 14f) })
            {
                yield return Load(wallZ > 0f ? 1f : 6f);
                if (wallZ > 0f)
                {
                    var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.transform.position = new Vector3(0f, 1.5f, wallZ); wall.transform.localScale = new Vector3(12f, 3f, 0.2f);
                }
                Physics.SyncTransforms();
                float face = wallZ > 0f ? wallZ - 0.1f : 19.5f;
                var enemy = Spawn(null, new Vector3(Lane + x, 0f, face - 5f), dead ? 1 : 5000);
                Speed(17f);
                yield return Until(() => Throw(enemy) != null, 3f, "pas de choc");
                float worst = 0f, end = Time.time + 3.5f;
                while (Time.time < end)
                {
                    var p = enemy.transform.position;
                    worst = Mathf.Max(worst, p.z);
                    Assert.Greater(p.y, -0.3f, "sous le sol"); Assert.Less(p.y, 4f, "trop haut");
                    Assert.Less(Mathf.Abs(p.x), 19.6f);
                    yield return null;
                }
                Assert.Less(worst, face, $"passé à travers le mur (x {x}, mur {face})");
                if (!dead) Assert.IsTrue(enemy.GetComponent<NavMeshAgent>().isOnNavMesh, "coincé hors navigation");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Hurt_OnTheGround_DiesThere_Once()
        {
            yield return Load();
            var enemy = Spawn(null, new Vector3(Lane, 0f, -9f), 5000);
            int deaths = 0; enemy.Died += _ => deaths++;
            Speed(10f);
            yield return Until(() => Throw(enemy) != null && Throw(enemy).Phase == ThrowPhase.Lying, 4f, "pas au sol");
            enemy.ApplyDamage(99999);
            yield return new WaitForSeconds(4f);
            Assert.AreEqual(1, deaths);
            Assert.AreEqual(ThrowPhase.None, Throw(enemy).Phase);
            Assert.IsFalse(enemy.GetComponent<NavMeshAgent>().enabled, "un mort s'est relevé");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TenInARow_AllCounted_CarKeepsGoing()
        {
            yield return Load(-17f);
            int counted = 0; waves.EnemyKilled += (_, __) => counted++;
            for (int i = 0; i < 10; i++) Spawn(null, new Vector3(Lane + (i % 3 - 1) * 0.6f, 0f, -11f + i * 1.6f), 1);
            yield return null;
            Speed(18f);
            float worst = 0f, end = Time.time + 2.2f; int frames = 0; float start = Time.realtimeSinceStartup;
            while (Time.time < end) { yield return null; frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            Debug.Log($"[choc] 10 ennemis : {counted} morts, image la plus longue {worst * 1000f:0} ms, moyenne {(Time.realtimeSinceStartup - start) / frames * 1000f:0.0} ms, z {car.transform.position.z:0.0}");
            Assert.AreEqual(10, counted);
            Assert.Greater(car.transform.position.z, 5f, "la voiture s'est arrêtée dans le groupe");
        }
    }
}
