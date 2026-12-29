using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Mouvements en plus, en jeu, dans l'arène Slice (murs à ±19,5 m).
    public class EnemyMotionPlayTests
    {
        EnemySpawner spawner;
        AnimationLibrary library;
        MotionLibrary motions;

        [SetUp] public void Begin() { Time.timeScale = 1f; TestPulse.Begin(); }
        [TearDown] public void End() { Time.captureDeltaTime = 0f; if (library == null || motions == null) return; library.motions = motions; motions.carThrows = motions.blastThrows = true; }

        IEnumerator Load(bool throws = true)
        {
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            spawner = Object.FindAnyObjectByType<EnemySpawner>();
            library = spawner.context.database.animationLibrary; motions = library.motions;
            motions.carThrows = motions.blastThrows = throws;
            spawner.player.GetComponentInParent<PlayerHealth>().incomingMult = 0f;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var gun in Object.FindObjectsByType<WeaponController>(FindObjectsInactive.Exclude)) gun.enabled = false; // tir automatique : il tuerait les cobayes
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
        }

        EnemyHealth Spawn(string id, Vector3 at, float still = 30f)
        {
            var enemy = spawner.Spawn(spawner.context.database.enemies.First(e => e != null && e.id == id), at, 1);
            if (still > 0f) enemy.GetComponent<EnemyController>().Suppress(still);
            return enemy;
        }

        static string Last(EnemyHealth e) => e.GetComponentInChildren<EnemyAnimator>().LastMotion;
        static IEnumerator Until(System.Func<bool> done, float seconds, string why)
        {
            float limit = Time.time + seconds;
            while (!done() && Time.time < limit) yield return null;
            Assert.IsTrue(done(), why);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Deaths_Vary_AndStayInsideWalls()
        {
            yield return Load();
            var seen = new HashSet<string>();
            for (int i = 0; i < 14; i++)
            {
                var enemy = Spawn("shooter", new Vector3(0f, 0f, 18.6f)); // dos au mur du fond (19,5)
                enemy.transform.rotation = Quaternion.LookRotation(i % 2 == 0 ? Vector3.back : Vector3.forward);
                yield return new WaitForSeconds(0.1f);
                enemy.ApplyDamage(99999);
                yield return null; yield return null;
                seen.Add(Last(enemy));
                float end = Time.time + 1.6f;
                var head = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
                while (Time.time < end) yield return null;
                Assert.Less(head.position.z, 19.7f, $"{Last(enemy)} : tête dans le mur");
                Object.Destroy(enemy.gameObject);
            }
            for (int i = 0; i < 10; i++)
            {
                var enemy = Spawn("shooter", new Vector3(0f, 0f, 4f));
                yield return null;
                enemy.ApplyDamage(99999);
                yield return null; yield return null;
                seen.Add(Last(enemy));
                Object.Destroy(enemy.gameObject);
            }
            Debug.Log("[morts] " + string.Join(", ", seen));
            Assert.GreaterOrEqual(seen.Count(k => k != null), 3);
        }

        /// (cause, ennemi). Cause : clé d'une mort imposée, "commune" (aucun mouvement en plus), "voiture", "souffle", "souffle-loin", ou ce qu'il faisait en mourant.
        static readonly string[] Falls =
        {
            "commune/shooter", "death_back/shooter", "death_front/cryo", "death_drop/medic", "death_blown/grenadier", "death_belly/toxic", "death_slow/boss", "death_shock/shooter",
            "voiture/shooter", "souffle/shooter", "souffle-loin/shooter", "souffle/tank", "voiture/tank",
            "touché/shooter", "attaque/berserker", "attaque/shooter", "attaque/rusher", "choc/ghost", "marche/juggernaut", "marche/sniper"
        };

        [UnityTest, Timeout(60000)]
        public IEnumerator Dead_StaysDown_OnceTheClipIsOver([ValueSource(nameof(Falls))] string fall, [Values(20, 60)] int fps)
        {
            yield return Load();
            Time.captureDeltaTime = 1f / fps; // 20 images/s : téléphone à la peine
            string cause = fall.Split('/')[0], id = fall.Split('/')[1];
            if (cause == "commune") library.motions = null;
            else if (cause.StartsWith("death_"))
            {
                var some = ScriptableObject.CreateInstance<MotionLibrary>();
                some.motions = motions.motions.Where(m => m.key == cause || !m.key.StartsWith("death_")).ToArray();
                library.motions = some;
            }
            var at = cause == "attaque" ? spawner.player.position + Vector3.forward * (id == "shooter" ? 6f : 1.6f) : new Vector3(0f, 0f, 6f);
            var enemy = Spawn(id, at, 0f);
            var controller = enemy.GetComponent<EnemyController>();
            yield return new WaitForSeconds(1f); // il marche ou attaque déjà
            if (cause == "attaque") yield return Until(() => controller.State == EnemyState.Attack, 6f, "n'attaque pas");
            if (cause == "touché") { enemy.TakeHit(enemy.transform.position + Vector3.up, 0.05f); yield return new WaitForSeconds(0.1f); }
            if (cause == "choc" || cause == "death_shock") { controller.Suppress(8f, SuppressCause.Shock); yield return new WaitForSeconds(0.4f); }
            var centre = enemy.transform.position + enemy.transform.forward * (cause == "souffle-loin" ? 3f : 1f);
            if (cause.StartsWith("souffle")) AreaDamage.Apply(new[] { enemy }, centre, 4f, 9999999f);
            else enemy.ApplyDamage(9999999);
            Assert.IsTrue(enemy.IsDead);
            if (cause == "voiture") EnemyThrow.On(enemy).Launch(ImpactRules.Launch(Vector3.forward, 12f, 0f, ImpactRules.Weight(enemy.Data.scale), false), 0f, ImpactRules.Weight(enemy.Data.scale), null, new Bounds(Vector3.zero, Vector3.one * 38f));
            var hips = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Hips");
            var animator = enemy.GetComponentInChildren<Animator>();
            yield return Until(() => !animator.enabled, 9f, "jamais figé");
            string last = Last(enemy);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                Assert.Less(hips.position.y - enemy.transform.position.y, 0.55f * enemy.Data.scale, $"{last} : debout après sa mort");
                yield return null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Bullet_MakesHimFlinch_WithoutStoppingHim()
        {
            yield return Load();
            var enemy = Spawn("shooter", new Vector3(0f, 0f, 14f), 0f);
            yield return new WaitForSeconds(0.5f);
            enemy.TakeHit(enemy.transform.position + Vector3.up, 0.05f);
            yield return null;
            Assert.IsTrue(EnemyMotions.BodyHits.Contains(Last(enemy)), Last(enemy));
            Assert.IsFalse(enemy.GetComponent<EnemyController>().IsSuppressed);
            var driver = enemy.GetComponentInChildren<AnimationDriver>();
            yield return new WaitForSeconds(0.8f);
            yield return Until(() => !driver.IsGesturing, 3f, "réaction sans fin");
            enemy.TakeHit(enemy.transform.position + Vector3.up * 1.7f, 0.05f);
            yield return null;
            Assert.AreEqual(EnemyMotions.HitHead, Last(enemy));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Shocked_Trembles_AndDiesElectrocuted()
        {
            yield return Load();
            var enemy = Spawn("shooter", new Vector3(0f, 0f, 4f), 0f);
            yield return new WaitForSeconds(0.2f);
            enemy.GetComponent<EnemyController>().Suppress(4f, SuppressCause.Shock);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(EnemyMotions.Shock, Last(enemy));
            enemy.ApplyDamage(99999);
            yield return null; yield return null;
            Assert.AreEqual(EnemyMotions.ShockDeath, Last(enemy));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Blast_ThrowsTheDead_Only()
        {
            yield return Load();
            var dead = Spawn("shooter", new Vector3(2f, 0f, 4f));
            var alive = Spawn("shooter", new Vector3(-2f, 0f, 4f), 0f); // libre : un ennemi neutralisé ne bronche pas
            var tank = Spawn("tank", new Vector3(0f, 0f, 6.5f));
            typeof(EnemyHealth).GetProperty("Health").SetValue(alive, 5000);
            var from = dead.transform.position;
            yield return new WaitForSeconds(0.2f);
            tank.ApplyDamage(tank.Health - 1); // il mourra du souffle
            yield return null;
            AreaDamage.Apply(new[] { dead, alive, tank }, new Vector3(0f, 0f, 4f), 6f, 400f);
            Assert.IsTrue(dead.IsDead, "proche"); Assert.IsTrue(tank.IsDead, $"tank {tank.Health}"); Assert.IsFalse(alive.IsDead, "survivant");
            yield return null; yield return null;
            Assert.AreEqual(EnemyMotions.Flight, Last(dead));
            Assert.IsTrue(EnemyMotions.BodyHits.Contains(Last(alive)) || Last(alive) == EnemyMotions.HitHead, Last(alive));
            Assert.IsNull(tank.GetComponent<EnemyThrow>(), "un lourd ne décolle pas");
            Assert.IsNull(alive.GetComponent<EnemyThrow>(), "un survivant n'est pas mis au sol");
            float top = 0f;
            yield return Until(() => { top = Mathf.Max(top, dead.transform.position.y - from.y); return dead.GetComponent<EnemyThrow>().Phase == ThrowPhase.Lying; }, 4f, "ne retombe pas");
            Assert.Greater(dead.transform.position.x, from.x + 1.5f, "projeté à l'opposé du centre");
            Assert.Greater(top, 0.2f);
            Assert.AreEqual(from.y, dead.transform.position.y, 0.15f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Blast_FarFromTheCentre_BlowsHimBack_WithoutTakingOff()
        {
            yield return Load();
            var enemy = Spawn("shooter", new Vector3(0f, 0f, 4f));
            enemy.transform.rotation = Quaternion.LookRotation(Vector3.right);
            yield return new WaitForSeconds(0.2f);
            var centre = new Vector3(0f, 0f, 1f); // à 3 m sur un rayon de 4 m
            AreaDamage.Apply(new[] { enemy }, centre, 4f, 9999f);
            Assert.IsTrue(enemy.IsDead);
            yield return new WaitForSeconds(0.4f);
            Assert.IsNull(enemy.GetComponent<EnemyThrow>(), "ne décolle pas");
            Assert.AreEqual("death_blown", Last(enemy));
            Assert.Less(Vector3.Angle(enemy.transform.forward, Vector3.back), 5f, "face au centre, dos à la poussée");
            yield return new WaitForSeconds(1.4f);
            var hips = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Hips");
            Assert.Greater(hips.position.z, 4.5f, "petit recul");
            Assert.Less(hips.position.y - enemy.transform.position.y, 0.5f, "au sol");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Blast_NeverCrossesAWall_AndLimitsTheBodiesInTheAir()
        {
            yield return Load();
            var group = Enumerable.Range(0, 12).Select(i => Spawn("shooter", new Vector3(-6f + i, 0f, 18f))).ToArray();
            yield return null;
            AreaDamage.Apply(group, new Vector3(0f, 0f, 16f), 12f, 9999f);
            Assert.IsTrue(group.All(e => e.IsDead));
            int thrown = group.Count(e => e.GetComponent<EnemyThrow>() != null);
            Assert.AreEqual(EnemyThrow.MaxBlasted, thrown);
            float end = Time.time + 2.5f;
            while (Time.time < end)
            {
                foreach (var e in group) { Assert.Less(e.transform.position.z, 19.5f, "à travers le mur"); Assert.Greater(e.transform.position.y, -0.3f, "sous le sol"); }
                yield return null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Survivor_OfACar_GetsUpFromHisBack()
        {
            yield return Load();
            var enemy = Spawn("shooter", new Vector3(0f, 0f, 4f), 1f);
            enemy.transform.rotation = Quaternion.LookRotation(Vector3.back);
            yield return new WaitForSeconds(0.2f);
            var thrown = EnemyThrow.On(enemy);
            thrown.Launch(ImpactRules.Launch(Vector3.forward, 10f, 0f, 1f, true), 0.8f, 1f, null, new Bounds(Vector3.zero, Vector3.one * 38f));
            yield return null; yield return null;
            Assert.AreEqual(EnemyMotions.Flight, Last(enemy));
            var bones = enemy.GetComponentsInChildren<Transform>().Where(t => t.name == "Head" || t.name == "Hips" || t.name.EndsWith("Foot") || t.name.EndsWith("ToeBase")).ToArray();
            var hips = bones.First(b => b.name == "Hips");
            float limit = Time.time + 6f, under = 1f;
            while (thrown.Phase == ThrowPhase.Air && Time.time < limit) yield return null;
            Assert.Less(hips.position.y - enemy.transform.position.y, 0.55f, "flotte à l'atterrissage");
            while ((thrown.Phase == ThrowPhase.Slide || thrown.Phase == ThrowPhase.Lying) && Time.time < limit) { under = Mathf.Min(under, bones.Min(b => b.position.y - enemy.transform.position.y)); yield return null; }
            Assert.Greater(under, -0.12f, "s'enfonce dans le sol");
            Assert.AreEqual(ThrowPhase.Rising, thrown.Phase, "ne se relève pas");
            yield return null; yield return null;
            Assert.AreEqual(EnemyMotions.RiseBack, Last(enemy));
            yield return Until(() => thrown.Phase == ThrowPhase.None, 2f, "reste au sol");
            yield return new WaitForSeconds(0.4f);
            var head = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            Assert.Greater(head.position.y - enemy.transform.position.y, 1.2f, "pas debout");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SettingOff_KeepsTheOldFall_AndNobodyFliesFromABlast()
        {
            yield return Load(false);
            var enemy = Spawn("shooter", new Vector3(0f, 0f, 4f), 1f);
            var common = library.Get(AnimRole.Dead);
            yield return new WaitForSeconds(0.2f);
            var thrown = EnemyThrow.On(enemy);
            thrown.Launch(ImpactRules.Launch(Vector3.forward, 10f, 0f, 1f, true), 0.8f, 1f, null, new Bounds(Vector3.zero, Vector3.one * 38f));
            yield return null; yield return null;
            var driver = enemy.GetComponentInChildren<AnimationDriver>();
            Assert.IsNull(Last(enemy));
            Assert.AreEqual(common.length, driver.ClipLength(AnimRole.Dead), 1e-3f);
            yield return Until(() => thrown.Phase == ThrowPhase.Rising, 5f, "ne se relève pas");
            yield return null; yield return null;
            Assert.IsTrue(driver.IsPlaying(AnimRole.Dead), "se relève par la chute à l'envers");

            var other = Spawn("shooter", new Vector3(5f, 0f, 4f));
            yield return null;
            AreaDamage.Apply(new[] { other }, new Vector3(5f, 0f, 3f), 6f, 9999f);
            Assert.IsTrue(other.IsDead);
            Assert.IsNull(other.GetComponent<EnemyThrow>());
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Heavy_Shoved_ShowsTheHit()
        {
            yield return Load();
            var tank = Spawn("tank", new Vector3(0f, 0f, 4f));
            yield return new WaitForSeconds(0.2f);
            EnemyThrow.On(tank).Launch(Vector3.forward * 4f, 0.8f, ImpactRules.Weight(tank.Data.scale), null, new Bounds(Vector3.zero, Vector3.one * 38f));
            yield return null; yield return null;
            Assert.IsTrue(EnemyMotions.BodyHits.Contains(Last(tank)), Last(tank));
            Assert.IsFalse(tank.GetComponent<EnemyThrow>().IsDown);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Sniper_KneelsToShoot_AndHisHitBoxFollows()
        {
            yield return Load();
            var enemy = Spawn("sniper", spawner.player.position + new Vector3(0f, 0f, 12f), 0f);
            var body = enemy.GetComponent<CapsuleCollider>(); float standing = body.height;
            yield return Until(() => enemy.GetComponent<EnemyController>().State == EnemyState.Attack, 10f, "n'attaque pas");
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(EnemyMotions.Kneel, Last(enemy));
            Assert.Less(body.height, standing * 0.8f);
            var head = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            Assert.Less(Mathf.Abs(head.position.y + 0.1f - (enemy.transform.position.y + body.height)), 0.3f, "la zone touchable ne suit pas la tête");
            Assert.AreEqual(HitZone.Head, enemy.TakeHit(head.position + Vector3.up * 0.08f, 0.01f).zone);
        }

        // ------------------------------------------------------------------ actions entières

        PlayerHealth Hero => spawner.player.GetComponentInParent<PlayerHealth>();

        IEnumerator SlamAt(float distance, System.Action<float, float> check)
        {
            yield return Load();
            var boss = Spawn("boss", spawner.player.position + Vector3.forward * 4f, 0f);
            var actions = boss.GetComponent<EnemyActions>();
            yield return Until(() => actions.Current == EnemyActions.Slam, 14f, "ne frappe pas le sol");
            yield return null; yield return null;
            Assert.AreEqual(EnemyActions.Slam, Last(boss));
            var zone = Object.FindAnyObjectByType<SlamWarning>();
            Assert.IsNotNull(zone, "zone annoncée");
            var body = Hero.GetComponent<CharacterController>();
            body.enabled = false;
            var away = Hero.transform.position - boss.transform.position; away.y = 0f;
            Hero.transform.position = boss.transform.position + away.normalized * distance + Vector3.up * 0.05f;
            body.enabled = true;
            var at = boss.transform.position;
            Hero.incomingMult = 1f;
            float before = Hero.Health;
            yield return Until(() => Object.FindAnyObjectByType<SlamWarning>() == null, 4f, "la zone reste");
            yield return null; yield return null;
            Assert.Less((boss.transform.position - at).magnitude, 0.3f, "il avance pendant la frappe");
            check(before, Hero.Health);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Slam_HurtsInsideTheZone() { yield return SlamAt(2.5f, (before, after) => Assert.Less(after, before)); }

        [UnityTest, Timeout(60000)]
        public IEnumerator Slam_SparesWhoLeavesTheZone() { yield return SlamAt(6.5f, (before, after) => Assert.GreaterOrEqual(after, before)); }

        [UnityTest, Timeout(60000)]
        public IEnumerator Slam_StopsWhenTheBossDies()
        {
            yield return Load();
            var boss = Spawn("boss", spawner.player.position + Vector3.forward * 4f, 0f);
            yield return Until(() => boss.GetComponent<EnemyActions>().Current == EnemyActions.Slam, 14f, "ne frappe pas le sol");
            boss.ApplyDamage(9999999);
            yield return null; yield return null;
            Assert.IsNull(boss.GetComponent<EnemyActions>().Current);
            Assert.IsNull(Object.FindAnyObjectByType<SlamWarning>(), "zone d'un mort");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Tank_WalksUp_PunchesAndHurts_WithEmptyHands()
        {
            yield return Load();
            Hero.incomingMult = 1f;
            var tank = Spawn("tank", spawner.player.position + Vector3.forward * 8f, 0f);
            Assert.IsNull(tank.GetComponentInChildren<WeaponHolder>(), "rien dans les mains");
            var controller = tank.GetComponent<EnemyController>();
            float before = Hero.Health, struck = -1f, landed = -1f; bool hit = false; string blow = null;
            controller.Fired += () => Assert.Fail("il tire");
            controller.Struck += _ => { if (struck < 0f) struck = Time.time; };
            controller.PunchLanded += touched => { if (landed < 0f) { landed = Time.time; hit = touched; blow = Last(tank); } };
            yield return Until(() => struck >= 0f, 20f, "ne frappe pas");
            Assert.AreEqual(before, Hero.Health, 0.01f, "blessé avant que le poing arrive");
            Assert.Less(Vector3.Distance(tank.transform.position, spawner.player.position), 3.1f, "frappe de loin");
            yield return Until(() => landed >= 0f, 3f, "le poing n'arrive pas");
            Assert.IsTrue(hit); Assert.Less(Hero.Health, before);
            Assert.AreEqual(0.55f, landed - struck, 0.1f);
            CollectionAssert.Contains(new[] { "hammer", "hook", "uppercut" }, blow);
            tank.Kill();
            yield return null;
            Assert.IsNull(controller.DropWeaponId, "lâche une arme");
        }

        void MoveHero(Vector3 to)
        {
            var body = Hero.GetComponent<CharacterController>();
            body.enabled = false; Hero.transform.position = to; body.enabled = true;
            Physics.SyncTransforms();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Tank_MissesWhoStepsBack()
        {
            yield return Load();
            var tank = Spawn("tank", spawner.player.position + Vector3.forward * 4f, 0f);
            var controller = tank.GetComponent<EnemyController>();
            bool struck = false; controller.Struck += _ => struck = true;
            yield return Until(() => struck, 12f, "ne frappe pas");
            Hero.incomingMult = 1f; float before = Hero.Health;
            MoveHero(Hero.transform.position + Vector3.back * 1.2f); // un pas en arrière
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) yield return null;
            Assert.GreaterOrEqual(Hero.Health, before);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Tank_ThrowsABlock_WhenHeCannotReach()
        {
            yield return Load();
            var perch = GameObject.CreatePrimitive(PrimitiveType.Cube); // hors d'atteinte, à 5 m de haut
            perch.transform.position = new Vector3(0f, 4.5f, 0f); perch.transform.localScale = new Vector3(2f, 1f, 2f);
            MoveHero(new Vector3(0f, 5.1f, 0f));
            var tank = Spawn("tank", new Vector3(0f, 0f, 7f), 0f);
            Hero.incomingMult = 1f; float before = Hero.Health;
            yield return Until(() => Hero.Health < before, 25f, "inoffensif face à un joueur perché");
            Assert.IsFalse(tank.IsDead);
            Object.Destroy(perch);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EveryEnemy_HoldsItsOwnWeapon()
        {
            yield return Load();
            foreach (var data in spawner.context.database.enemies.Where(e => e != null))
            {
                var enemy = Spawn(data.id, new Vector3(0f, 0f, 6f));
                yield return null; yield return null;
                var holder = enemy.GetComponentInChildren<WeaponHolder>();
                Assert.AreEqual(data.bareHands, holder == null, data.id);
                if (holder != null) Assert.IsNotNull(holder.Weapon, data.id);
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Rusher_RollsAside_ThenStandsUp()
        {
            yield return Load();
            var enemy = Spawn("rusher", spawner.player.position + Vector3.forward * 11f, 0f);
            var body = enemy.GetComponent<CapsuleCollider>(); float standing = body.height;
            yield return new WaitForSeconds(0.4f);
            var from = enemy.transform.position; var actions = enemy.GetComponent<EnemyActions>();
            Assert.IsTrue(actions.TryRoll(1f));
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(EnemyActions.Roll, Last(enemy));
            Assert.Less(body.height, standing * 0.8f);
            yield return Until(() => actions.Current == null, 2f, "roule sans fin");
            Assert.Greater(Mathf.Abs(enemy.transform.position.x - from.x), 1.2f, "n'a pas bougé de côté");
            Assert.AreEqual(standing, body.height, 0.01f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Sniper_LiesDownToReload_FarOnly_AndTheZonesFollow()
        {
            yield return Load();
            var enemy = Spawn("sniper", spawner.player.position + Vector3.forward * 16f, 0f);
            var body = enemy.GetComponent<CapsuleCollider>(); float standing = body.height;
            var actions = enemy.GetComponent<EnemyActions>();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(actions.TryProne());
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(EnemyActions.Prone, Last(enemy));
            var head = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Head");
            Assert.Less(head.position.y - enemy.transform.position.y, 0.75f, "pas couché");
            Assert.Less(Vector3.Distance(body.ClosestPoint(head.position), head.position), 0.25f, "la tête sort de la zone touchable");
            Assert.AreEqual(HitZone.Head, enemy.TakeHit(head.position + Vector3.up * 0.08f, 0.01f).zone);
            yield return Until(() => actions.Current == null, 5f, "reste couché");
            Assert.AreEqual(1, body.direction); Assert.GreaterOrEqual(body.height, standing * 0.62f); // debout, ou à genou s'il vise déjà

            var near = Spawn("sniper", spawner.player.position + Vector3.forward * 6f, 0f);
            yield return null;
            Assert.IsFalse(near.GetComponent<EnemyActions>().TryProne(), "trop près");
        }

        // ------------------------------------------------------------------ glissade du héros

        [UnityTest, Timeout(60000)]
        public IEnumerator Slide_LowersTheBody_AndWaitsForHeadroom()
        {
            yield return Load();
            var motor = spawner.player.GetComponentInParent<PlayerMotor>();
            var bridge = motor.GetComponent<PlayerInputBridge>(); if (bridge != null) bridge.enabled = false;
            var body = motor.GetComponent<CharacterController>();
            float standing = body.height, feet = body.center.y - body.height * 0.5f;
            body.enabled = false; motor.transform.SetPositionAndRotation(new Vector3(0f, 0.1f, -4f), Quaternion.identity); body.enabled = true;
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube); // passage bas de 1,25 m
            beam.transform.position = new Vector3(0f, 2.25f, 3f); beam.transform.localScale = new Vector3(6f, 2f, 8f);
            Assert.IsFalse(motor.RequestSlide(), "à l'arrêt");
            motor.SetMoveInput(Vector2.up, true);
            yield return new WaitForSeconds(0.45f);
            Assert.IsTrue(motor.RequestSlide());
            Assert.IsFalse(motor.RequestSlide(), "délai");
            yield return null;
            Assert.Less(body.height, 1.2f);
            Assert.AreEqual(feet, body.center.y - body.height * 0.5f, 0.01f, "les pieds restent au sol");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(motor.CameraDrop, 0.5f);
            yield return Until(() => !motor.IsSliding, 3f, "glisse sans fin");
            yield return null;
            if (Mathf.Abs(motor.transform.position.z - 3f) < 3.5f) Assert.IsTrue(motor.IsLow, "se relève dans le plafond");
            Object.Destroy(beam);
            motor.SetMoveInput(Vector2.zero, false);
            yield return new WaitForSeconds(0.4f);
            Assert.IsFalse(motor.IsLow); Assert.AreEqual(standing, body.height, 0.01f);
            Assert.AreEqual(0f, motor.CameraDrop, 0.01f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WithoutAnyExtraClip_NothingBreaks()
        {
            yield return Load();
            library.motions = null;
            foreach (string id in new[] { "shooter", "sniper", "rusher", "tank", "boss" })
            {
                var enemy = Spawn(id, new Vector3(0f, 0f, 5f), 0f);
                yield return new WaitForSeconds(0.2f);
                enemy.TakeHit(enemy.transform.position + Vector3.up, 0.01f);
                enemy.GetComponent<EnemyController>().Suppress(0.3f, SuppressCause.Shock);
                yield return new WaitForSeconds(0.2f);
                AreaDamage.Apply(new[] { enemy }, enemy.transform.position + Vector3.right, 6f, 999999f);
                Assert.IsTrue(enemy.IsDead);
                yield return new WaitForSeconds(0.8f);
                Object.Destroy(enemy.gameObject);
            }
        }
    }
}
