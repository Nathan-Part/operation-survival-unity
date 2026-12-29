using System.Collections.Generic;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    /// Mouvements en plus : choix par ennemi, règles pures, contenu de la bibliothèque.
    public class EnemyMotionsTests
    {
        static MotionLibrary Library => AssetDatabase.LoadAssetAtPath<MotionLibrary>("Assets/_Game/Data/Config/MotionLibrary.asset");
        static IEnumerable<EnemyData> Enemies => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset").enemies.Where(e => e != null);

        static IEnumerable<string> Keys(EnemyMotions m) =>
            new[] { m.walk, m.run, m.guard, m.aim, m.entrance }.Where(k => k != null).Concat(m.attacks).Concat(m.deaths);

        /// Seuls ceux-là tournent sans fin. Un clip joué une fois mais resté en boucle remet le corps à sa première pose.
        static readonly string[] Looping = { "shock", "dazed", "airborne", "guard", "back_fire", "strafe_left", "strafe_right", "rifle_run", "rifle_walk",
            "lean_run", "fast_run", "mad_run", "heavy_walk", "sneak", "strut" };

        [Test]
        public void OnlyLocomotionAndStates_Loop()
        {
            Assert.Greater(Library.motions.Length, 40);
            foreach (var motion in Library.motions)
            {
                bool loops = System.Array.IndexOf(Looping, motion.key) >= 0;
                Assert.AreEqual(loops, motion.loop, motion.key);
                Assert.AreEqual(loops, AnimationUtility.GetAnimationClipSettings(motion.clip).loopTime, $"{motion.key} : réglage du clip");
            }
        }

        [Test]
        public void Slide_NeedsARun_LastsThenCools()
        {
            var slide = new SlideModel(new SlideSettings { seconds = 0.8f, startSpeed = 7f, endSpeed = 4f, cooldown = 2f });
            Assert.IsFalse(slide.TryStart(0f, false, true));
            Assert.IsFalse(slide.TryStart(0f, true, false));
            Assert.IsTrue(slide.TryStart(0f, true, true));
            Assert.AreEqual(7f, slide.Speed(0f), 1e-3f); Assert.AreEqual(4f, slide.Speed(0.8f), 1e-3f);
            Assert.IsTrue(slide.IsActive(0.79f)); Assert.IsFalse(slide.IsActive(0.81f));
            Assert.IsFalse(slide.TryStart(1.9f, true, true)); Assert.IsTrue(slide.TryStart(2.1f, true, true));
        }

        [Test]
        public void Actions_HaveAClip_AndAvoidableValues()
        {
            foreach (var key in new[] { EnemyActions.Slam, EnemyActions.Roll, EnemyActions.Prone, "slide" }) Assert.IsNotNull(Library.Find(key), key);
            var config = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset").enemyCombatConfig;
            foreach (var slam in new[] { config.bossSlam, config.juggernautSlam })
            {
                Assert.GreaterOrEqual(slam.windup, 1.2f); Assert.Less(slam.radius / slam.windup, 5.4f, "sortir de la zone en courant doit rester possible");
                Assert.Greater(slam.cooldown, slam.windup + slam.recover + 3f);
            }
            Assert.Less(config.dodgeRoll.chance, 0.5f);
        }

        [Test]
        public void EveryKeyUsedByAnEnemy_HasAClip()
        {
            var common = new[] { EnemyMotions.Shock, EnemyMotions.Dazed, EnemyMotions.RiseFront, EnemyMotions.RiseBack, EnemyMotions.Parry, EnemyMotions.Throw,
                EnemyMotions.Heal, EnemyMotions.Order, EnemyMotions.HitHead, EnemyMotions.Flight, EnemyMotions.ShockDeath }.Concat(EnemyMotions.BodyHits).Concat(EnemyMotions.BlastDeaths);
            foreach (var key in Enemies.SelectMany(e => Keys(EnemyMotions.For(e.id))).Concat(common).Distinct())
                Assert.IsNotNull(Library.Find(key), key);
        }

        [Test]
        public void EveryClip_OnlyMovesBonesOfTheGameSkeleton_AndNeverScalesThem()
        {
            foreach (var enemy in Enemies.Where(e => e.modelPrefab != null).Take(3))
            {
                var bones = new HashSet<string>(enemy.modelPrefab.GetComponentsInChildren<Transform>(true).Select(t => AnimationUtility.CalculateTransformPath(t, enemy.modelPrefab.transform)));
                foreach (var motion in Library.motions)
                    foreach (var curve in AnimationUtility.GetCurveBindings(motion.clip))
                    {
                        Assert.IsTrue(bones.Contains(curve.path), $"{motion.key} : os inconnu {curve.path}");
                        StringAssert.DoesNotContain("Scale", curve.propertyName, motion.key);
                    }
            }
        }

        [Test]
        public void Throws_AreOn_ForCarsAndBlasts() { Assert.IsTrue(Library.carThrows); Assert.IsTrue(Library.blastThrows); Assert.AreEqual(0.5f, Library.blastNear, 0.2f); }

        [Test]
        public void Heavies_NeverGetAFlyingDeath()
        {
            foreach (var enemy in Enemies)
            {
                var motions = EnemyMotions.For(enemy.id);
                Assert.AreEqual(ImpactRules.IsHeavy(ImpactRules.Weight(enemy.scale)), motions.heavy, enemy.id);
                if (motions.heavy) Assert.IsFalse(motions.deaths.Any(d => d == EnemyMotions.Flight || EnemyMotions.BlastDeaths.Contains(d)), enemy.id);
            }
        }

        [Test]
        public void Pick_CoversEveryChoice_SkipsTheUnusable_AndAcceptsNone()
        {
            var keys = new[] { "a", "b", "c" };
            CollectionAssert.AreEquivalent(keys, Enumerable.Range(0, 30).Select(i => EnemyMotions.Pick(keys, i / 30f, _ => true)).Distinct());
            Assert.AreEqual("c", EnemyMotions.Pick(keys, 1f, _ => true));
            Assert.AreEqual("b", EnemyMotions.Pick(keys, 0f, k => k == "b"));
            Assert.IsNull(EnemyMotions.Pick(keys, 0.5f, _ => false));
            Assert.IsNull(EnemyMotions.Pick(null, 0.5f, _ => true));
        }

        [Test]
        public void StrikeSeconds_FollowsTheRealAttackRate()
        {
            Assert.AreEqual(1f, EnemyMotions.StrikeSeconds(0.8f, 1f), 1e-4f);
            Assert.AreEqual(1f, EnemyMotions.StrikeSeconds(0.97f, 0.5f), 1e-4f);
            Assert.AreEqual(0.8f, EnemyMotions.StrikeSeconds(0.8f, 0f), 1e-4f);
        }

        [Test]
        public void MissingLibrary_OrClip_GivesNothing()
        {
            var library = ScriptableObject.CreateInstance<AnimationLibrary>();
            Assert.IsNull(library.Motion("death_back"));
            library.motions = ScriptableObject.CreateInstance<MotionLibrary>();
            Assert.IsNull(library.Motion("death_back"));
            library.motions.motions = new[] { new MotionClip { key = "death_back" } };
            Assert.IsNull(library.Motion("death_back"));
            Assert.IsNull(library.Motion(null));
            Object.DestroyImmediate(library.motions); Object.DestroyImmediate(library);
        }

        [Test]
        public void Blast_PushesAwayFromTheCentre_HarderWhenNear()
        {
            var near = ImpactRules.BlastLaunch(Vector3.zero, new Vector3(1f, 0f, 0f), 6f, Vector3.forward);
            var far = ImpactRules.BlastLaunch(Vector3.zero, new Vector3(5f, 0f, 0f), 6f, Vector3.forward);
            Assert.Greater(near.x, far.x); Assert.Greater(far.x, 0f);
            Assert.Greater(near.y, far.y); Assert.Greater(far.y, 0f);
            Assert.AreEqual(0f, near.z, 1e-4f);
            Assert.Greater(ImpactRules.BlastLaunch(Vector3.zero, Vector3.zero, 6f, Vector3.forward).z, 1f, "au centre : sens de secours");
        }
    }
}
