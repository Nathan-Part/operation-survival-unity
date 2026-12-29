using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Monter, conduire, voler, tirer, descendre et mourir à bord, au clavier, dans l'arène Slice (40 × 40 m).
    /// Les véhicules sont des cubes portant les mêmes noms de nœuds que les vrais modèles.
    public class VehiclePlayTests
    {
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        Vehicle vehicle;
        VehicleDriver driver;
        PlayerHealth health;
        PlayerMotor motor;
        WeaponController weapon;
        WaveManager waves;

        [SetUp]
        public void Plug()
        {
            Time.timeScale = 1f;
            TestPulse.Begin();
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void Unplug()
        {
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator Load(VehicleKind? kind, bool keepEnemies = false)
        {
            vehicle = null;
            void Place(Scene scene, LoadSceneMode mode) // avant le Start de SliceBootstrap
            {
                if (kind == null) return;
                var at = Object.FindAnyObjectByType<PlayerMotor>().transform.position;
                vehicle = VehicleBuilder.Build(kind.Value, null, new Vector3(at.x + 2.8f, 0f, at.z), Quaternion.identity,
                    new Bounds(new Vector3(0f, 10f, 0f), new Vector3(38f, 20f, 38f)));
            }
            SceneManager.sceneLoaded += Place;
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            SceneManager.sceneLoaded -= Place;
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            driver = motor.GetComponent<VehicleDriver>();
            health = motor.GetComponent<PlayerHealth>();
            weapon = Object.FindAnyObjectByType<WeaponController>();
            waves = Object.FindAnyObjectByType<WaveManager>();
            if (!keepEnemies) { waves.enabled = false; waves.StopAllCoroutines(); }
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return new WaitForSeconds(0.2f);
        }

        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        IEnumerator Tap(Key key)
        {
            Press(key); yield return null; yield return null;
            Press(); yield return null; yield return null;
        }

        IEnumerator Hold(float seconds, params Key[] keys) { Press(keys); yield return new WaitForSeconds(seconds); Press(); yield return null; }

        IEnumerator TakeOff()
        {
            yield return Tap(Key.Tab);
            Assert.IsTrue(driver.IsDriving, "Tab doit faire monter");
            yield return Hold(HelicopterModel.SpoolSeconds + 2f, Key.Space);
            Assert.IsTrue(vehicle.Flying, "l'hélicoptère ne décolle pas");
        }

        EnemyHealth SpawnAt(Vector3 at)
        {
            var db = GameContext.Instance.database;
            var data = db.enemies.First(e => e != null && !e.melee && e.id != "shielder" && e.armor <= 0f && e.id != "boss");
            var enemy = Object.FindAnyObjectByType<EnemySpawner>().Spawn(data, at, 1);
            Assert.IsNotNull(enemy, "ennemi non créé");
            // inscrit dans la vague, comme en jeu : les explosions ne touchent que les vivants de la vague
            var alive = typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((System.Collections.Generic.List<EnemyHealth>)alive.GetValue(waves)).Add(enemy);
            return enemy;
        }

        void AssertOnFoot()
        {
            Assert.IsNull(Vehicle.Occupied);
            Assert.IsTrue(motor.enabled && weapon.enabled && motor.GetComponent<CharacterController>().enabled);
            Assert.IsTrue(motor.GetComponent<PlayerViewController>().enabled);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator MapWithoutVehicle_AddsNothing()
        {
            yield return Load(null);
            Assert.IsNull(driver);
            Assert.IsNull(motor.GetComponent<PlayerInputBridge>().driver);
            Assert.IsNull(GameObject.Find("VehicleHud"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Car_EnterDriveAndLeave()
        {
            yield return Load(VehicleKind.Car);
            yield return Tap(Key.Tab);
            Assert.IsTrue(driver.IsDriving, "Tab doit faire monter");
            Assert.IsFalse(weapon.enabled, "l'arme à pied reste active au volant");
            var from = vehicle.transform.position;
            yield return Hold(1.2f, Key.W);
            Assert.Greater(Vector3.Distance(from, vehicle.transform.position), 3f, "la voiture n'avance pas");
            Assert.Less(Mathf.Abs(vehicle.transform.position.y), 0.2f, "la voiture quitte le sol");
            Assert.Less(Vector3.Distance(motor.transform.position, vehicle.transform.position), 2.5f, "le joueur ne suit pas le siège");
            yield return Tap(Key.Tab);
            Assert.IsTrue(driver.IsDriving, "on ne saute pas en marche");
            yield return Hold(1.5f, Key.Space);
            yield return Tap(Key.Tab);
            Assert.IsFalse(driver.IsDriving, "Tab doit faire descendre");
            AssertOnFoot();
            float hp = health.Health;
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(hp, health.Health, "descendre ne doit pas blesser");
            Assert.IsTrue(vehicle.Body.isKinematic);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Car_TurnsAndStopsAgainstAWall()
        {
            yield return Load(VehicleKind.Car);
            yield return Tap(Key.Tab);
            yield return Hold(0.8f, Key.W, Key.D);
            Assert.Greater(Mathf.DeltaAngle(0f, vehicle.transform.eulerAngles.y), 5f, "D doit tourner à droite");
            yield return Hold(6f, Key.W);
            var p = vehicle.transform.position;
            Assert.IsTrue(Mathf.Abs(p.x) < 20f && Mathf.Abs(p.z) < 20f, $"la voiture a traversé le mur : {p}");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Leaving_NeverPutsThePlayerInAWall()
        {
            yield return Load(VehicleKind.Car);
            yield return Tap(Key.Tab);
            var walls = new Collider[2];
            for (int i = 0; i < 2; i++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = vehicle.transform.position + new Vector3(i == 0 ? -1.7f : 1.7f, 1.5f, 0f);
                wall.transform.localScale = new Vector3(0.6f, 3f, 7f);
                walls[i] = wall.GetComponent<Collider>();
            }
            Physics.SyncTransforms();
            Assert.IsTrue(driver.TryLeave());
            yield return null;
            var side = motor.transform.position - vehicle.transform.position;
            Assert.Less(Mathf.Abs(side.x), 1.7f, "sorti derrière un mur");
            foreach (var wall in walls) Assert.IsFalse(wall.bounds.Contains(motor.transform.position + Vector3.up));
            AssertOnFoot();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Car_RammingHurtsTheEnemy_AndEnemiesReachTheDriver()
        {
            yield return Load(VehicleKind.Car);
            yield return Tap(Key.Tab);
            var enemy = SpawnAt(vehicle.transform.position + new Vector3(0f, 0f, 9f));
            enemy.GetComponent<EnemyController>().Suppress(3f);
            int hp = enemy.Health;
            yield return Hold(1.8f, Key.W);
            Assert.Less(enemy.Health, hp, "percuter un ennemi doit le blesser");
            yield return Hold(1f, Key.Space);

            var shooter = SpawnAt(vehicle.transform.position + new Vector3(-6f, 0f, 0f));
            bool hit = false;
            health.DamagedFrom += (_, __) => hit = true;
            float limit = Time.time + 12f;
            while (!hit && Time.time < limit) yield return null;
            Assert.IsTrue(hit, "un ennemi doit pouvoir blesser le conducteur");
            Assert.IsFalse(shooter.IsDead);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_FliesHoversLandsAndLeaves()
        {
            yield return Load(VehicleKind.Helicopter);
            yield return TakeOff();
            float height = vehicle.transform.position.y;
            Assert.Greater(height, 2f);
            yield return new WaitForSeconds(1.5f);
            float hover = vehicle.transform.position.y;
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(hover, vehicle.transform.position.y, 0.3f, "commandes lâchées, il doit rester en place");
            Assert.IsFalse(driver.TryLeave(), "on ne descend pas en vol");
            yield return Hold(8f, Key.Space);
            Assert.Less(vehicle.transform.position.y, 21f, "le plafond doit l'arrêter");
            float limit = Time.time + 15f;
            Press(Key.C);
            while (!vehicle.Landed && Time.time < limit) yield return null;
            Press();
            Assert.IsTrue(vehicle.Landed, "il doit se poser");
            yield return Tap(Key.Tab);
            Assert.IsFalse(driver.IsDriving);
            AssertOnFoot();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_GunKills_RocketsHurt_AndWallsProtect()
        {
            yield return Load(VehicleKind.Helicopter);
            yield return TakeOff();
            var arms = vehicle.Weapons;
            var ahead = vehicle.transform.position + vehicle.transform.forward * 14f;
            var enemy = SpawnAt(new Vector3(ahead.x, 0f, ahead.z));
            enemy.GetComponent<EnemyController>().Suppress(60f);
            driver.enabled = false; // la visée est posée par le test
            Ray At(Vector3 p) { var from = vehicle.transform.position + Vector3.up * 2f; return new Ray(from, p - from); }

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = new Vector3(8f, 12f, 0.5f);
            wall.transform.position = enemy.transform.position + Vector3.back * 1.5f + Vector3.up * 4f;
            Physics.SyncTransforms();
            int hp = enemy.Health;
            arms.AimRay = At(enemy.transform.position + Vector3.up);
            arms.GunHeld = true; arms.RocketsPressed = true;
            yield return new WaitForSeconds(1.2f);
            arms.GunHeld = false;
            Assert.AreEqual(hp, enemy.Health, "le mur doit arrêter balles et souffle");
            Object.Destroy(wall);
            yield return null; yield return null;

            arms.RocketsPressed = true;
            yield return new WaitForSeconds(1.2f);
            Assert.Less(enemy.Health, hp, "les roquettes doivent blesser");
            arms.GunHeld = true;
            yield return new WaitForSeconds(2.5f);
            arms.GunHeld = false;
            Assert.IsTrue(enemy.IsDead, "le canon doit tuer");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_ShootingStops_InPause_OnTheGround_AndWhenEmpty()
        {
            yield return Load(VehicleKind.Helicopter);
            yield return Tap(Key.Tab);
            yield return Hold(0.4f, Key.E);
            Assert.AreEqual(0f, vehicle.Weapons.Arms.Heat, "armes verrouillées au sol");
            yield return Hold(HelicopterModel.SpoolSeconds + 2f, Key.Space);
            Press(Key.E); yield return new WaitForSeconds(0.4f);
            Assert.Greater(vehicle.Weapons.Arms.Heat, 0f, "E doit tirer");
            Time.timeScale = 0f;
            yield return null; yield return null;
            float heat = vehicle.Weapons.Arms.Heat;
            Assert.IsFalse(vehicle.Weapons.GunHeld);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(heat, vehicle.Weapons.Arms.Heat);
            Time.timeScale = 1f;
            Press(); yield return null;
            int rockets = vehicle.Weapons.Arms.Rockets;
            yield return Tap(Key.Q);
            Assert.AreEqual(rockets - HelicopterArms.Salvo, vehicle.Weapons.Arms.Rockets);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_CanBeShotDownFromTheGround()
        {
            yield return Load(VehicleKind.Helicopter);
            yield return TakeOff();
            yield return Hold(1f, Key.Space);
            Assert.Greater(vehicle.transform.position.y, 9f, "hors de la portée normale des tireurs");
            SpawnAt(new Vector3(vehicle.transform.position.x - 4f, 0f, vehicle.transform.position.z));
            bool hit = false;
            health.DamagedFrom += (_, __) => hit = true;
            float limit = Time.time + 12f;
            while (!hit && Time.time < limit) yield return null;
            Assert.IsTrue(hit, "voler ne doit pas rendre intouchable");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator DyingAtTheWheel_AndInFlight_LeavesNothingStuck()
        {
            foreach (var kind in new[] { VehicleKind.Car, VehicleKind.Helicopter })
            {
                yield return Load(kind);
                if (kind == VehicleKind.Car) { yield return Tap(Key.Tab); yield return Hold(0.5f, Key.W); }
                else { yield return TakeOff(); Press(Key.E); yield return new WaitForSeconds(0.2f); }
                health.DisableSecondWind();
                health.TakeDamage(1000000f);
                health.TakeDamage(1000000f);
                yield return null;
                Assert.IsNull(Vehicle.Occupied);
                Assert.IsFalse(driver.IsDriving);
                Assert.IsTrue(motor.GetComponent<PlayerViewController>().IsDead);
                Assert.IsFalse(motor.enabled, "mort : plus de déplacement");
                Assert.Less(motor.transform.position.y, 1f, "le corps doit être au sol");
                if (kind == VehicleKind.Helicopter)
                {
                    Assert.IsFalse(vehicle.Weapons.GunHeld, "le tir doit s'arrêter");
                    float limit = Time.realtimeSinceStartup + 25f;
                    while (!vehicle.Body.isKinematic && Time.realtimeSinceStartup < limit && Time.timeScale > 0f) yield return null;
                    if (Time.timeScale > 0f) Assert.IsTrue(vehicle.Body.isKinematic, "l'appareil doit se poser seul");
                }
                Press();
                Time.timeScale = 1f;
            }
        }

        Wreckable ParkedCar(Vector3 at)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = at + Vector3.up * 0.75f;
            cube.transform.localScale = new Vector3(1.8f, 1.5f, 4f);
            return cube.AddComponent<Wreckable>();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ParkedCar_ShotUntilItBlows_Once_AndSetsOffItsNeighbourLater()
        {
            yield return Load(null);
            motor.GetComponent<PlayerHealth>().incomingMult = 0f;
            motor.transform.rotation = Quaternion.identity;
            var car = ParkedCar(motor.transform.position + new Vector3(0f, 0f, 7f));
            var neighbour = ParkedCar(motor.transform.position + new Vector3(2.6f, 0f, 7f));
            int first = 0, frame1 = 0, frame2 = 0;
            car.Exploding += () => { first++; frame1 = Time.frameCount; };
            neighbour.Exploding += () => frame2 = Time.frameCount;
            var enemy = SpawnAt(car.transform.position + new Vector3(-2.5f, 0f, 0f));
            enemy.GetComponent<EnemyController>().Suppress(30f);
            int hp = enemy.Health;
            var look = motor.GetComponent<PlayerLook>();
            void Aim() // la portière est plus basse que les yeux, et le recul relève la visée à chaque coup
            {
                var to = car.transform.position - Camera.main.transform.position;
                float wanted = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                look.AddLook(new Vector2(0f, (look.Pitch - wanted) / look.sensitivity));
            }
            float limit = Time.time + 25f;
            while (!car.Model.Burning && Time.time < limit) { Aim(); yield return null; yield return Tap(Key.E); } // coup par coup : marche dans tous les modes de tir
            var eye = Camera.main.transform;
            string seen = Physics.Raycast(eye.position, eye.forward, out var first_, 100f) ? $"{first_.collider.name} à {first_.distance:F1} m" : "rien";
            Assert.IsTrue(car.Model.Burning, $"les balles doivent abîmer la voiture : {car.Model.Health} PV, visée sur {seen}, arme {weapon.Weapon?.id}");
            while (!neighbour.Exploded && Time.time < limit + 8f) yield return null;
            Assert.IsTrue(car.Exploded && neighbour.Exploded, "réaction en chaîne");
            Assert.Greater(frame2, frame1, "jamais deux explosions dans la même image");
            Assert.Less(enemy.Health, hp, "l'explosion doit blesser les ennemis");
            car.TakeDamage(1000f); car.Explode();
            Assert.AreEqual(1, first, "une seule explosion");
            Assert.IsTrue(car.GetComponent<Collider>().enabled, "la carcasse reste en place");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BurningCar_LeavingInTimeSaves_StayingKills()
        {
            foreach (bool leaves in new[] { true, false })
            {
                yield return Load(VehicleKind.Car);
                health.DisableSecondWind();
                yield return Tap(Key.Tab);
                vehicle.Wreck.TakeDamage(10000f);
                yield return new WaitForSeconds(1f);
                Assert.IsFalse(vehicle.Wreck.Exploded, "il faut le temps de sortir");
                if (leaves)
                {
                    yield return Tap(Key.Tab);
                    Assert.IsFalse(driver.IsDriving);
                    motor.GetComponent<CharacterController>().enabled = false;
                    motor.transform.position = vehicle.transform.position + new Vector3(-12f, 0.05f, 0f);
                    motor.GetComponent<CharacterController>().enabled = true;
                }
                float limit = Time.time + 8f;
                while (!vehicle.Wreck.Exploded && Time.time < limit) yield return null;
                Assert.IsTrue(vehicle.Wreck.Exploded);
                yield return null;
                Assert.IsNull(Vehicle.Occupied);
                Assert.IsFalse(driver.IsDriving);
                Assert.AreEqual(leaves, health.Health > 0f);
                Assert.AreEqual(!leaves, motor.GetComponent<PlayerViewController>().IsDead);
                if (leaves) { yield return Tap(Key.Tab); Assert.IsFalse(driver.IsDriving, "on ne monte pas dans une carcasse"); }
                Time.timeScale = 1f;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_DestroyedInFlight_FallsThenExplodes()
        {
            foreach (bool jumps in new[] { false, true })
            {
                yield return Load(VehicleKind.Helicopter);
                health.DisableSecondWind();
                yield return TakeOff();
                yield return Hold(1.2f, Key.Space);
                float top = vehicle.transform.position.y;
                Assert.Greater(top, VehicleRules.JumpHeight + 2f);
                vehicle.Wreck.TakeDamage(10000f);
                yield return null;
                Assert.IsFalse(driver.TryLeave(), "trop haut pour sauter");
                float limit = Time.time + 15f;
                while (!vehicle.Falling && Time.time < limit) yield return null;
                Assert.IsTrue(vehicle.Falling);
                Assert.IsFalse(vehicle.Wreck.Exploded, "il explose au sol, pas en l'air");
                bool out_ = false;
                while (!vehicle.Wreck.Exploded && Time.time < limit)
                {
                    if (jumps && !out_ && vehicle.HeightAboveGround <= VehicleRules.JumpHeight) out_ = driver.TryLeave();
                    yield return null;
                }
                Assert.IsTrue(vehicle.Wreck.Exploded, "il doit exploser en touchant le sol");
                Assert.AreEqual(jumps, out_);
                Assert.Less(vehicle.transform.position.y, 1.5f);
                yield return null;
                Assert.IsNull(Vehicle.Occupied);
                Assert.IsFalse(driver.IsDriving);
                if (!jumps) Assert.IsTrue(motor.GetComponent<PlayerViewController>().IsDead, "resté à bord : mort normale");
                Time.timeScale = 1f;
            }
        }

        /// Vraie carte : engins posés sans toucher une limite, et accessibles à pied aux ennemis des deux côtés.
        [UnityTest, Timeout(120000)]
        public IEnumerator Orion_VehiclesStandClear_AndCanBeReached()
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Orion.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            var vehicles = Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude);
            Assert.AreEqual(2, vehicles.Length, "R-79 et HX-47");
            var player = Object.FindAnyObjectByType<PlayerMotor>().transform.position;
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(player, out var from, 3f, UnityEngine.AI.NavMesh.AllAreas));
            yield return new WaitForSeconds(1.5f); // trous de navigation découpés
            foreach (var v in vehicles)
            {
                foreach (var box in v.GetComponents<BoxCollider>())
                    foreach (var hit in Physics.OverlapBox(v.transform.TransformPoint(box.center), box.size * 0.49f, v.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        Assert.IsFalse(hit.name.StartsWith("Limite"), $"{v.name} touche {hit.name}");
                foreach (float side in new[] { -1f, 1f })
                {
                    var at = v.transform.position + v.transform.right * side * (v.kind == VehicleKind.Car ? 2.6f : 3.6f);
                    Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(at, out var to, 1.5f, UnityEngine.AI.NavMesh.AllAreas), $"{v.name} : pas de sol praticable à côté");
                    var path = new UnityEngine.AI.NavMeshPath();
                    UnityEngine.AI.NavMesh.CalculatePath(from.position, to.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status, $"{v.name} injoignable");
                }
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Helicopter_ExplodingAboveTheGround_ItsWreckFallsDown()
        {
            yield return Load(VehicleKind.Helicopter);
            yield return TakeOff();
            yield return Hold(1.2f, Key.Space);
            health.incomingMult = 0f;
            Assert.Greater(vehicle.transform.position.y, 4f);
            vehicle.Wreck.Explode(); // comme arrêté par une antenne
            yield return new WaitForSeconds(4f);
            Assert.Less(vehicle.transform.position.y, 1.5f, "la carcasse ne reste pas suspendue");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Wreck_ComesBackNextWave_OnlyWhenThePlaceIsFree()
        {
            yield return Load(VehicleKind.Car);
            health.incomingMult = 0f;
            var home = vehicle.transform.position;
            vehicle.Wreck.Explode();
            yield return null;
            Assert.IsFalse(vehicle.GetComponent<UnityEngine.AI.NavMeshObstacle>().carving, "la carcasse ne coupe pas la navigation");
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(vehicle.Wreck.Exploded, "pas de retour avant la vague suivante");
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = home + Vector3.up;
            Physics.SyncTransforms();
            vehicle.OnWaveStarted();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(vehicle.Wreck.Exploded, "place occupée : il attend");
            Object.Destroy(box);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(vehicle.Wreck.Exploded);
            Assert.AreEqual(vehicle.Wreck.Model.Max, vehicle.Wreck.Model.Health);
            Assert.Less(Vector3.Distance(home, vehicle.transform.position), 0.1f);
            yield return Tap(Key.Tab);
            Assert.IsTrue(driver.IsDriving, "le nouveau véhicule doit se conduire");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EnemyShotsAndCrashes_DamageTheVehicle()
        {
            yield return Load(VehicleKind.Car);
            health.incomingMult = 0f;
            yield return Tap(Key.Tab);
            var hull = vehicle.Wreck.Model;
            health.TakeDamage(10f, Vector3.zero);
            Assert.AreEqual(hull.Max - 20f, hull.Health, 0.01f);
            yield return Hold(3f, Key.W);
            Assert.Less(hull.Health, hull.Max - 60f, "un gros choc doit abîmer");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator GameOverDuringTheFire_LeavesNothingStuck()
        {
            yield return Load(VehicleKind.Car);
            health.DisableSecondWind();
            yield return Tap(Key.Tab);
            vehicle.Wreck.TakeDamage(10000f);
            yield return new WaitForSeconds(0.5f);
            health.TakeDamage(1000000f); health.TakeDamage(1000000f);
            yield return new WaitForSecondsRealtime(5f);
            Assert.IsNull(Vehicle.Occupied);
            Assert.IsFalse(driver.IsDriving);
            Assert.IsTrue(motor.GetComponent<PlayerViewController>().IsDead);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ReloadingTheSceneWhileDriving_StartsClean()
        {
            yield return Load(VehicleKind.Car);
            yield return Tap(Key.Tab);
            Press(Key.W);
            yield return Load(VehicleKind.Car);
            Press();
            Assert.IsNull(Vehicle.Occupied);
            AssertOnFoot();
        }
    }
}
