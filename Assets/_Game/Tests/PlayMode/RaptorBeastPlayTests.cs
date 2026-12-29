using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Raptor (Série de points) et « Forme bestiale » : obtention, commandes, fin, mort, murs, retour exact à l'état d'avant.
    public class RaptorBeastPlayTests
    {
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        PlayerMotor motor;
        PlayerHealth health;
        WeaponController weapon;
        PlayerViewController view;
        WaveManager waves;
        RaptorRide ride;
        BeastForm beast;
        PowerUpRuntime powerups;
        LoadoutController loadout;

        [SetUp]
        public void Plug()
        {
            Time.timeScale = 1f;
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
            if (MetaProgress.PathOverride != null) File.Delete(MetaProgress.PathOverride); // les autres tests repartent d'une sauvegarde neuve
        }

        /// Sauvegarde isolée (jamais la vraie) avec le raptor choisi, arène vide.
        IEnumerator Load(bool withRaptor = true)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new SaveData();
            if (withRaptor) save.selectedLoadout[0] = "raptor";
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            health = motor.GetComponent<PlayerHealth>();
            view = motor.GetComponent<PlayerViewController>();
            ride = motor.GetComponent<RaptorRide>();
            beast = motor.GetComponent<BeastForm>();
            powerups = motor.GetComponent<PowerUpRuntime>();
            loadout = motor.GetComponent<LoadoutController>();
            weapon = Object.FindAnyObjectByType<WeaponController>();
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return new WaitForSeconds(0.2f);
        }

        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        IEnumerator Tap(Key key) { Press(key); yield return null; yield return null; Press(); yield return null; yield return null; }
        IEnumerator Hold(float seconds, params Key[] keys) { Press(keys); yield return new WaitForSeconds(seconds); Press(); yield return null; }
        void Fill(int points = 1500) { for (int i = 0; i < points / LoadoutModel.PointsPerKill; i++) loadout.Model.OnKill(); }

        EnemyHealth SpawnAt(Vector3 at, string id = null)
        {
            var db = GameContext.Instance.database;
            var data = id != null ? db.enemies.First(e => e != null && e.id == id)
                : db.enemies.First(e => e != null && !e.melee && e.id != "shielder" && e.armor <= 0f && e.id != "boss" && Mathf.Approximately(e.hpMult, 1f));
            var enemy = Object.FindAnyObjectByType<EnemySpawner>().Spawn(data, at, 1);
            var alive = typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((System.Collections.Generic.List<EnemyHealth>)alive.GetValue(waves)).Add(enemy);
            enemy.GetComponent<EnemyController>().Suppress(30f);
            return enemy;
        }

        void AssertAsBefore(ViewMode mode)
        {
            Assert.IsNull(PlayerMount.Carrier);
            Assert.IsFalse(motor.GetComponent<PlayerMount>().Locked);
            Assert.IsTrue(motor.enabled && weapon.enabled && view.enabled && motor.GetComponent<CharacterController>().enabled);
            Assert.AreEqual(mode, view.Mode);
            Assert.IsFalse(view.HideBody);
            Assert.AreEqual(~0, weapon.hitMask.value, "le raptor ne doit pas changer les tirs une fois parti");
            Assert.IsNull(motor.GetComponentInChildren<RiderPose>(true));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Raptor_OnlyFromTheStreak_OncePerWave()
        {
            yield return Load();
            Assert.IsFalse(GameContext.Instance.database.powerUps.Any(p => p != null && p.id.Contains("raptor")), "jamais en bonus au sol");
            yield return Tap(Key.Digit5);
            Assert.IsFalse(ride.IsRiding, "sans les points, rien");
            Fill(1400);
            yield return Tap(Key.Digit5);
            Assert.IsFalse(ride.IsRiding, "1 400 points ne suffisent pas");
            Fill(100);
            yield return Tap(Key.Digit5);
            Assert.IsTrue(ride.IsRiding, "à 1 500 points la touche 5 l'appelle");
            Assert.AreEqual(0f, loadout.Model.Fill("raptor"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Key.Digit5);
            Assert.IsFalse(ride.IsRiding, "la même touche fait descendre");
            Fill();
            yield return Tap(Key.Digit5);
            Assert.IsFalse(ride.IsRiding, "une seule fois par vague");
            Assert.AreEqual(1f, loadout.Model.Fill("raptor"), "les points restent acquis");
            loadout.Model.Unlock("raptor"); // ce que fait WaveStarted
            yield return Tap(Key.Digit5);
            Assert.IsTrue(ride.IsRiding);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Raptor_NotSelected_NeverComes()
        {
            yield return Load(false);
            Fill(5000);
            yield return Tap(Key.Digit5);
            Assert.IsFalse(ride.IsRiding);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Raptor_RunsTurnsJumpsShootsBites_ThenGivesEverythingBack()
        {
            yield return Load();
            var before = view.Mode;
            float hp = health.Health;
            Assert.IsTrue(ride.TrySummon());
            Assert.IsTrue(weapon.enabled, "on tire depuis la selle");
            Assert.IsFalse(motor.enabled);
            yield return new WaitForSeconds(0.7f);
            var from = ride.Raptor.position;
            yield return Hold(1f, Key.W);
            Assert.Greater(Vector3.Distance(from, ride.Raptor.position), 4f, "il doit avancer");
            Assert.LessOrEqual(ride.CurrentSpeed, RaptorRide.Speed + 0.1f);
            Assert.Less(Vector3.Distance(motor.transform.position, ride.Raptor.position), 0.5f, "le joueur suit");
            float yaw = ride.Raptor.eulerAngles.y;
            yield return Hold(0.4f, Key.D);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, ride.Raptor.eulerAngles.y)), 20f, "il doit tourner");
            yield return new WaitForSeconds(0.6f);
            float ground = ride.Raptor.position.y, top = ground;
            Press(Key.Space); yield return null; yield return null; Press();
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { top = Mathf.Max(top, ride.Raptor.position.y); yield return null; }
            Assert.Greater(top - ground, 0.8f, "il doit sauter");
            yield return new WaitForSeconds(0.6f);

            var enemy = SpawnAt(ride.Raptor.position + ride.Raptor.forward * 2f);
            yield return null;
            weapon.enabled = false; // seule la morsure blesse
            int full = enemy.Health;
            yield return Tap(Key.X);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(full - Mathf.CeilToInt(full * StreakRules.Power.raptorShare), enemy.Health, 1, "une morsure = la moitié d'un ennemi de base");
            weapon.enabled = true;
            health.TakeDamage(80f, enemy.transform.position); // le bouclier en absorbe une partie
            Assert.Less(health.Health, hp, "le cavalier reste vulnérable");
            ride.End();
            yield return null; yield return null;
            AssertAsBefore(before);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator Raptor_EndsByItself_AndPauseDoesNotSpendTime()
        {
            yield return Load();
            var before = view.Mode;
            Assert.IsTrue(ride.TrySummon());
            float left = ride.TimeLeft;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(left, ride.TimeLeft, 0.05f);
            Time.timeScale = 20f;
            yield return new WaitForSeconds(RaptorRide.Duration + 0.5f);
            Time.timeScale = 1f;
            Assert.IsFalse(ride.IsRiding);
            yield return null;
            AssertAsBefore(before);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Raptor_StopsAtWalls_NeverLeavesThePlayerInside_AndNeedsRoom()
        {
            yield return Load();
            Assert.IsTrue(ride.TrySummon());
            yield return Hold(9f, Key.W);
            var p = ride.Raptor.position;
            Assert.IsTrue(Mathf.Abs(p.x) < 20f && Mathf.Abs(p.z) < 20f && p.y > -0.5f, $"mur traversé : {p}");
            ride.End();
            yield return null;
            var body = motor.GetComponent<CharacterController>();
            var at = motor.transform.position;
            var hits = Physics.OverlapCapsule(at + Vector3.up * (body.radius + 0.12f), at + Vector3.up * (body.height - body.radius), body.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore);
            Assert.IsEmpty(hits.Where(c => !c.transform.IsChildOf(motor.transform)).Select(c => c.name), "descendu dans un mur");
            yield return new WaitForSeconds(1f);

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube); // plafond bas : le joueur passe, pas le raptor
            roof.transform.position = motor.transform.position + Vector3.up * 2.3f; roof.transform.localScale = new Vector3(4f, 0.6f, 4f);
            Physics.SyncTransforms();
            Fill();
            loadout.TryTrigger("raptor");
            Assert.IsFalse(ride.IsRiding, "pas la place");
            Assert.IsTrue(loadout.Model.IsReady("raptor"), "les points ne sont pas perdus");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Raptor_And_Beast_GiveUpOnDeath([Values(true, false)] bool raptor)
        {
            yield return Load();
            health.DisableSecondWind();
            if (raptor) Assert.IsTrue(ride.TrySummon());
            else powerups.Activate(BeastForm.Id, 10f, false);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(!raptor, beast.Active);
            health.TakeDamage(100000f, motor.transform.position + Vector3.forward);
            yield return null; yield return null;
            Assert.IsFalse(ride.IsRiding || beast.Active);
            Assert.IsNull(PlayerMount.Carrier);
            Assert.IsFalse(motor.GetComponent<PlayerMount>().Locked);
            Assert.IsTrue(view.IsDead);
            Assert.IsFalse(weapon.enabled, "mort : l'arme reste coupée");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Beast_ClawsWithoutWeapon_NoStacking_ThenGivesEverythingBack()
        {
            yield return Load();
            var before = view.Mode;
            powerups.Activate("berserk", 30f, false); powerups.Activate("speed_boost", 30f, false); powerups.Activate("kevlar", 30f, false);
            powerups.Activate(BeastForm.Id, 3f, false);
            yield return null; yield return null;
            Assert.IsTrue(beast.Active);
            Assert.IsFalse(weapon.enabled);
            Assert.AreEqual(ViewMode.Third, view.Mode);
            Assert.AreEqual(1.25f, powerups.MoveMult, 0.001f, "pas de cumul avec la vitesse");
            Assert.AreEqual(0.7f, health.incomingMult, 0.001f, "gilet et transformation ne se multiplient pas");
            Assert.IsFalse(powerups.CanTake(BeastForm.Id), "ni prolongation");
            Assert.IsFalse(ride.TrySummon(), "jamais raptor et transformation");

            var boss = SpawnAt(motor.transform.position - motor.transform.forward * 12f, "boss");
            var enemy = SpawnAt(motor.transform.position + motor.transform.forward * 1.6f);
            int full = enemy.Health;
            float limit = Time.time + 1.2f;
            while (enemy.Health == full && Time.time < limit) yield return null;
            Assert.AreEqual(full - Mathf.CeilToInt(full * 0.5f), enemy.Health, 1, "un coup = la moitié, berserk compris");
            while (!enemy.IsDead && Time.time < limit) yield return null;
            Assert.IsTrue(enemy.IsDead, "deux coups suffisent");
            Assert.LessOrEqual(MeleeArc.ShareOfBaseHp(boss, 0.25f), boss.MaxHealth / 8, "boss peu sensible");
            while (beast.Active) yield return null;
            yield return null;
            AssertAsBefore(before);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Beast_Leap_MovesForward_AndStaysOnTheGround()
        {
            yield return Load();
            powerups.Activate(BeastForm.Id, 5f, false);
            yield return null; yield return null;
            var from = motor.transform.position;
            Press(Key.W, Key.C); yield return null; yield return null; Press();
            yield return new WaitForSeconds(2f);
            var moved = motor.transform.position - from;
            Assert.Greater(new Vector2(moved.x, moved.z).magnitude, 1.5f);
            var own = motor.GetComponentsInChildren<Collider>();
            Assert.IsTrue(Physics.SphereCastAll(motor.transform.position + Vector3.up * 0.6f, 0.3f, Vector3.down, 0.5f, ~0, QueryTriggerInteraction.Ignore)
                .Any(h => !own.Contains(h.collider)), "retombé au sol ou sur un décor");
            Assert.Less(Mathf.Abs(moved.y), 1.2f);
        }

#if UNITY_EDITOR
        /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.RaptorBeastPlayTests.Captures -> tools/work/cap/raptor-jeu-*.jpg, transformation-jeu-*.jpg
        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator Captures()
        {
            LogAssert.ignoreFailingMessages = true;
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(new SaveData()));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            motor = Object.FindAnyObjectByType<PlayerMotor>(); health = motor.GetComponent<PlayerHealth>(); view = motor.GetComponent<PlayerViewController>();
            ride = motor.GetComponent<RaptorRide>(); beast = motor.GetComponent<BeastForm>(); powerups = motor.GetComponent<PowerUpRuntime>();
            waves = Object.FindAnyObjectByType<WaveManager>(); waves.StopAllCoroutines(); weapon = Object.FindAnyObjectByType<WeaponController>();
            yield return new WaitForSeconds(0.5f);
            bool open = OpenGround(out var spot, out var heading, out float length);
            Assert.IsTrue(open, "aucun terrain plat dégagé");
            Debug.Log($"CHECK terrain {spot} longueur {length}");
            motor.enabled = false; motor.GetComponent<CharacterController>().enabled = false;
            motor.transform.SetPositionAndRotation(spot + Vector3.up * 0.05f, Quaternion.LookRotation(heading));
            Physics.SyncTransforms();
            motor.GetComponent<CharacterController>().enabled = true; motor.enabled = true;
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(ride.TrySummon());
            yield return new WaitForSeconds(0.6f); Shoot("raptor-jeu-arrivee", 3.6f, 4.4f);
            yield return new WaitForSeconds(1.2f); Shoot("raptor-jeu-arret", 3.6f, 4.4f); Screen("raptor-jeu-ecran");
            var toes = ride.Raptor.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Toe_")).ToArray();
            var last = toes.Select(t => t.position).ToArray(); var drift = Vector3.zero; float time = 0f, speed = 0f, run = 0f;
            float rest = toes.Min(t => t.position.y - ride.Raptor.position.y); // hauteur d'un pied posé
            Press(Key.W);
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < toes.Length; i++)
                {
                    var move = toes[i].position - last[i]; float height = toes[i].position.y - ride.Raptor.position.y; last[i] = toes[i].position;
                    if (t < 1f || height > rest + 0.02f || Mathf.Abs(move.y) > 0.1f * Time.deltaTime) continue; // pied levé
                    move.y = 0f; drift += move; time += Time.deltaTime; // les écarts d'une image à l'autre s'annulent
                }
                if (t >= 1f) { speed += ride.CurrentSpeed * Time.deltaTime; run += Time.deltaTime; }
            }
            Shoot("raptor-jeu-course", 3.8f, 4.4f); Screen("raptor-jeu-course-ecran");
            Debug.Log($"CHECK raptor vitesse={speed / Mathf.Max(run, 1e-3f):F2} m/s glisse pied posé={drift.magnitude / Mathf.Max(time, 1e-3f):F2} m/s (posé {time:F2} s) sol={ride.Raptor.position.y:F2} doigts={toes.Min(t => t.position.y) - ride.Raptor.position.y:F2}");
            yield return new WaitForSeconds(0.13f); for (int i = 0; i < 4; i++) yield return null; // laisse passer l'image longue des captures
            float gap = Vector3.Distance(motor.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Hips")).position, ride.Raptor.GetComponentsInChildren<Transform>().First(t => t.name == "Seat").position);
            Debug.Log($"CHECK raptor bassin-selle={gap:F2} m");
            Shoot("raptor-jeu-course2", 3.8f, 4.4f);
            Press(); yield return new WaitForSeconds(0.8f);
            Press(Key.X); yield return null; yield return null; Press(); yield return new WaitForSeconds(0.2f); Shoot("raptor-jeu-morsure", 3.6f, 4.4f);
            yield return new WaitForSeconds(0.8f);
            Press(Key.Q); yield return new WaitForSeconds(0.5f); Shoot("raptor-jeu-visee", 3.4f, 3.8f); Press();
            ride.End(); yield return new WaitForSeconds(1.5f);
            powerups.Activate(BeastForm.Id, 20f, false);
            yield return new WaitForSeconds(0.8f); Shoot("transformation-jeu-arret", 2.6f, 4.2f); Screen("transformation-jeu-ecran");
            Press(Key.W); yield return new WaitForSeconds(0.9f); Shoot("transformation-jeu-marche", 2.6f, 4.2f); Press();
            var foe = SpawnAt(motor.transform.position + motor.transform.forward * 1.9f); yield return new WaitForSeconds(0.17f);
            Shoot("transformation-jeu-griffes", 2.8f, 4.6f); Screen("transformation-jeu-griffes-ecran");
            Debug.Log($"CHECK beast PV {foe.Health}/{foe.MaxHealth} vue={view.Mode}");
        }

        /// Départ et direction : 18 m plats, sans obstacle, avec de la place pour la caméra à droite.
        bool OpenGround(out Vector3 spot, out Vector3 heading, out float length)
        {
            spot = heading = Vector3.zero; length = 0f;
            var origin = motor.transform.position;
            for (float ring = 0f; ring < 90f; ring += 3f)
                for (int a = 0; a < 24; a++)
                {
                    var p = origin + Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward * ring;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    for (int d = 0; d < 12; d++)
                    {
                        var turn = Quaternion.Euler(0f, d * 30f, 0f);
                        bool flat = true; float reach = 0f;
                        for (float z = -1f; flat && z <= 17f; z += 1f, reach = flat ? z : reach)
                            for (float x = 0f; flat && x <= 4.8f; x += 1.6f)
                                flat = Physics.Raycast(hit.position + turn * new Vector3(x, 4f, z), Vector3.down, out var ground, 8f, ~0, QueryTriggerInteraction.Ignore)
                                    && Mathf.Abs(ground.point.y - hit.position.y) < 0.12f;
                        if (reach <= length) continue;
                        length = reach; spot = hit.position; heading = turn * Vector3.forward;
                        if (length >= 16f) return true;
                    }
                }
            return length >= 9f;
        }

        void Shoot(string name, float forward, float side)
        {
            Physics.SyncTransforms();
            var root = ride.IsRiding ? ride.Raptor : motor.transform;
            var center = root.position + Vector3.up * (ride.IsRiding ? 1.25f : 0.7f);
            var cam = new GameObject("CheckCamera").AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 36f; cam.nearClipPlane = 0.05f;
            cam.transform.position = center + root.right * side + root.forward * forward + Vector3.up * 0.8f;
            cam.transform.LookAt(center);
            Save(cam, name); Object.Destroy(cam.gameObject);
        }

        /// Ce que voit le joueur (sans l'interface).
        void Screen(string name) => Save(view.playerCamera, name);

        static void Save(Camera cam, string name)
        {
            var previous = cam.targetTexture;
            var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = previous;
            Directory.CreateDirectory("tools/work/cap");
            File.WriteAllBytes($"tools/work/cap/{name}.jpg", tex.EncodeToJPG(90));
            Object.Destroy(tex); Object.Destroy(rt);
        }
#endif
    }
}
