#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Runtime.PlayTests
{
    /// Rayon Packs dans la vraie scène d'accueil, puis pack du Boss en partie. Sauvegarde isolée.
    public class PackPlayTests
    {
        [SetUp] public void Prepare() { Time.timeScale = 1f; DevMode.Exit(); TestPulse.Begin(); PackCatalog.Clock = () => new DateTime(2030, 1, 15); }
        [TearDown] public void Clean() { Time.timeScale = 1f; PackCatalog.Clock = () => DateTime.Now; if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride); }

        static SaveData OnDisk => SaveMigration.FromJson(File.ReadAllText(MetaProgress.PathOverride));
        static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        static ShopPacksTab Tab => Object.FindAnyObjectByType<ShopScreenController>().Packs;
        static bool Shown(VisualElement e) => e.resolvedStyle.display == DisplayStyle.Flex && e.resolvedStyle.visibility == Visibility.Visible;

        static IEnumerator OpenShop()
        {
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.4f);
            PetShopPlayTests.Click(Root.Q("shop-tab-packs"));
            yield return new WaitForSeconds(0.3f);
        }

        static IEnumerator Reveal()
        {
            float limit = Time.realtimeSinceStartup + 20f;
            while (Tab.Stage.Opening && Time.realtimeSinceStartup < limit) yield return null;
            yield return null; yield return null;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_ShowsFourCrates_OpensOnce_AndKeepsTheResult()
        {
            yield return PetShopPlayTests.Load("Home", new SaveData { money = 4000 });
            Assert.AreEqual("1", Root.Q<Label>("packs-badge").text, "un pack gratuit attend");
            Assert.IsFalse(Root.Q("packs-badge").ClassListContains("hidden"));
            yield return OpenShop();
            Assert.AreEqual(4, Tab.Stage.CrateCount);
            Assert.AreEqual("OUVRIR · GRATUIT", Root.Q<Label>("packs-open-label").text);
            PetShopPlayTests.Click(Root.Q("pack-legende")); yield return null; yield return null;
            Assert.AreEqual("OUVRIR · 2500 CR", Root.Q<Label>("packs-open-label").text);

            var at = Root.Q("packs-open"); // deux appuis dans la même image
            PetShopPlayTests.Click(at); PetShopPlayTests.Click(at);
            var saved = OnDisk;
            Assert.AreEqual(1, saved.packs.opened, "un seul pack");
            Assert.AreEqual(3, saved.packs.pending.gifts.Count, "enregistré avant l'animation");
            Assert.AreEqual(1500 + saved.packs.pending.gifts.Where(g => g.kind == PackGiftKind.Credits).Sum(g => g.amount), saved.money);
            Assert.IsTrue(Tab.Showing && Tab.Stage.Opening);
            Assert.LessOrEqual(PackStage.End, 4f);

            // Jeu fermé au milieu : au retour, mêmes cadeaux, rien de repayé.
            yield return new WaitForSecondsRealtime(0.5f);
            yield return PetShopPlayTests.Load("Home", saved);
            yield return OpenShop();
            Assert.IsTrue(Tab.Showing && Tab.Stage.LegendPlaying, "au retour, seulement le moment du légendaire");
            PetShopPlayTests.Click(Root.Q("packs-opening")); yield return null; yield return null;
            Assert.IsFalse(Tab.Stage.Opening, "un appui le passe");
            Assert.AreEqual(3, Tab.Stage.GiftsShown);
            Assert.AreEqual((saved.money, 1), (OnDisk.money, OnDisk.packs.opened));

            int last = 2; // le légendaire, au milieu
            var gift = saved.packs.pending.gifts[last];
            if (PackRules.CanEquip(gift))
            {
                PetShopPlayTests.Click(Root.Q("gift-equip-" + last)); yield return null;
                Assert.IsTrue(PackRules.Equipped(OnDisk, null, gift));
                Assert.AreEqual("✓ ÉQUIPÉ", Root.Q("gift-equip-" + last).Q<Label>().text);
            }
            PetShopPlayTests.Click(Root.Q("packs-finish")); yield return null; yield return null;
            Assert.IsFalse(Tab.Showing);
            Assert.IsNull(OnDisk.packs.pending);
            Assert.AreEqual(4, Tab.Stage.CrateCount);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator FreePack_TapSkips_ThenOpenAgainPays()
        {
            yield return PetShopPlayTests.Load("Home", new SaveData { money = 350 });
            yield return OpenShop();
            PetShopPlayTests.Click(Root.Q("packs-open"));
            while (Tab.Stage.Elapsed < 0.5f) yield return null;
            PetShopPlayTests.Click(Root.Q("packs-opening")); yield return null; yield return null;
            if (Tab.Stage.LegendPlaying) { PetShopPlayTests.Click(Root.Q("packs-opening")); yield return null; yield return null; }
            Assert.IsFalse(Tab.Stage.Opening, "un appui passe l'animation");
            Assert.AreEqual(20300115, OnDisk.packs.dailyDay);
            Assert.IsTrue(Shown(Root.Q("packs-again")));
            Assert.AreEqual("OUVRIR ENCORE · 300 CR", Root.Q<Label>("packs-again-label").text, "le gratuit du jour est pris");
            int money = OnDisk.money;
            PetShopPlayTests.Click(Root.Q("packs-again")); yield return null;
            Assert.AreEqual(2, OnDisk.packs.opened);
            Assert.AreEqual(money - 300 + OnDisk.packs.pending.gifts.Where(g => g.kind == PackGiftKind.Credits).Sum(g => g.amount), OnDisk.money);
            yield return Reveal();
            Object.FindAnyObjectByType<ShopScreenController>().Close();
            yield return null; yield return null;
            Assert.AreEqual(0, Tab.Stage.CrateCount, "modèles libérés");
            Assert.IsTrue(Root.Q("packs-badge").ClassListContains("hidden"), "plus de pack gratuit");
            Assert.AreNotEqual(DisplayStyle.None, Root.Q("shop-rail").style.display.value);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Gifts_LegendaryTurnsAlone_OthersFloat_AndTheSuitIsEmptyAndStill()
        {
            yield return PetShopPlayTests.Load("Home", new SaveData { money = 100 });
            yield return OpenShop();
            var save = Object.FindAnyObjectByType<MetaProgress>().Data;
            PackGift Gift(PackGiftKind kind, Rarity rarity, string id) => new PackGift { kind = kind, rarity = rarity, id = id, amount = 1 };
            foreach (string suit in new[] { "cost:camo", "cost:lion" })
            {
                bool legend = suit == "cost:lion";
                save.packs.pending = new PackResult { pack = "elite", gifts = new System.Collections.Generic.List<PackGift>
                    { Gift(PackGiftKind.Consumable, Rarity.Common, "frag"), Gift(PackGiftKind.Accessory, Rarity.Rare, "helm:tele"), Gift(PackGiftKind.Accessory, legend ? Rarity.Legendary : Rarity.Epic, suit) } };
                Tab.Preview();
                Assert.AreEqual(legend, Tab.Stage.HasLegend);
                Assert.LessOrEqual(Tab.Stage.Length, legend ? 5.75f : 4f);
                yield return Reveal();
                var stage = Tab.Stage; var body = stage.GiftAt(2);
                Assert.AreEqual(3, stage.GiftsShown);
                Assert.IsFalse(body.GetComponentsInChildren<Transform>(true).Any(t => t.name == SuitedModel.HeadName), "pas de tête");
                Assert.IsFalse(body.GetComponentsInChildren<Animator>(true).Any(a => a.enabled), "pas d'animation");
                Assert.IsEmpty(body.GetComponentsInChildren<AnimationDriver>(true));
                float Height(string bone) => Camera.main.WorldToViewportPoint(body.GetComponentsInChildren<Transform>(true).First(t => t.name == bone).position).y;
                Assert.That(Height("LeftArm") - Height("LeftFoot"), Is.InRange(0.3f, 0.52f), "costume entier et bien visible");
                var hand = body.GetComponentsInChildren<Transform>(true).First(t => t.name == "LeftHand"); var still = body.InverseTransformPoint(hand.position);
                var turn = new Quaternion[3]; var height = new float[3];
                for (int i = 0; i < 3; i++) { turn[i] = stage.GiftAt(i).rotation; height[i] = stage.GiftAt(i).position.y; }
                yield return new WaitForSecondsRealtime(0.6f);
                for (int i = 0; i < 3; i++)
                {
                    bool turns = legend && i == 2;
                    Assert.AreEqual(turns, Quaternion.Angle(turn[i], stage.GiftAt(i).rotation) > 5f, $"cadeau {i}");
                    Assert.AreNotEqual(height[i], stage.GiftAt(i).position.y, "il flotte");
                }
                Assert.Less(Vector3.Distance(still, body.InverseTransformPoint(hand.position)), 0.002f, "costume figé");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_WithoutCredits_SaysWhatIsMissing_AndTheOddsAreTheRealOnes()
        {
            var save = new SaveData { money = 100 }; save.packs.dailyDay = 20300115; save.packs.sinceLegendary = 7;
            yield return PetShopPlayTests.Load("Home", save);
            yield return OpenShop();
            PetShopPlayTests.Click(Root.Q("pack-elite")); yield return null; yield return null;
            Assert.AreEqual("1500 CR · IL TE MANQUE 1400 CR", Root.Q<Label>("packs-open-label").text);
            Assert.IsFalse(Root.Q<Button>("packs-open").enabledSelf);
            Assert.AreEqual("Légendaire garanti dans 13 packs au plus tard", Root.Q<Label>("packs-pity").text);
            PetShopPlayTests.Click(Root.Q("packs-odds-button")); yield return null; yield return null;
            Assert.IsTrue(Shown(Root.Q("packs-odds")));
            CollectionAssert.AreEqual(new[] { "1 %", "4 %", "12 %", "100 %" }, PackCatalog.Config.packs.Select(p => Root.Q<Label>($"odds-{p.id}-Légendaire").text).ToArray());
            PetShopPlayTests.Click(Root.Q("packs-odds-close")); yield return null; yield return null;
            Assert.IsFalse(Shown(Root.Q("packs-odds")));
            for (int i = 0; i < 10; i++)
            {
                PetShopPlayTests.Click(Root.Q("shop-tab-weapons")); yield return null; yield return null;
                Assert.AreEqual(0, Tab.Stage.CrateCount);
                PetShopPlayTests.Click(Root.Q("shop-tab-packs")); yield return null; yield return null;
                Assert.AreEqual(4, Tab.Stage.CrateCount);
            }
        }

        static IEnumerator Fight(bool training)
        {
            LaunchParams.Training = training;
            yield return PetShopPlayTests.Load("Slice", new SaveData());
            Object.FindAnyObjectByType<PlayerHealth>().incomingMult = 0f;
            Object.FindAnyObjectByType<WeaponController>().enabled = false;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.StopWaves();
            yield return new WaitForSeconds(0.3f);
        }

        static EnemyHealth Boss()
        {
            var at = Object.FindAnyObjectByType<PlayerMotor>().transform;
            return Object.FindAnyObjectByType<WaveManager>().SpawnExtra(GameContext.Instance.database.enemies.First(e => e != null && e.id == "boss"), at.position + at.forward * 4f);
        }

        /// Crédits de la sauvegarde sans ceux de l'élimination elle-même.
        static int Money => Object.FindAnyObjectByType<MetaProgress>().Data.money;

        [UnityTest, Timeout(120000)]
        public IEnumerator Game_BossPaysItsBonusEachTime_AndOnePackPerDay()
        {
            yield return Fight(false);
            var waves = Object.FindAnyObjectByType<WaveManager>();
            int kills = 0; waves.EnemyKilled += (_, gained) => kills += gained;
            for (int i = 1; i <= 2; i++)
            {
                var boss = Boss(); Assert.IsNotNull(boss);
                boss.Kill(); boss.Kill(); // le même Boss ne paie qu'une fois
                yield return null;
                Assert.AreEqual(300 * i + kills, Money);
                Assert.AreEqual(Money, waves.Money, "affiché dans les gains de la partie");
                Assert.AreEqual(1, OnDisk.packs.bossPacks, "un par jour, enregistré aussitôt");
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Training_BossGivesNoBonusAndNoPack()
        {
            yield return Fight(true);
            int kills = 0; Object.FindAnyObjectByType<WaveManager>().EnemyKilled += (_, gained) => kills += gained;
            var boss = Boss(); Assert.IsNotNull(boss);
            boss.Kill(); yield return null;
            Assert.Greater(kills, 0);
            Assert.AreEqual(kills, Money, "seulement l'élimination");
            Assert.AreEqual(0, Object.FindAnyObjectByType<MetaProgress>().Data.packs.bossPacks);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Game_WavePaysItsBonusOnce()
        {
            yield return Fight(false);
            var waves = Object.FindAnyObjectByType<WaveManager>();
            int kills = 0, cleared = 0; waves.EnemyKilled += (_, gained) => kills += gained; waves.WaveCleared += _ => cleared++;
            IEnumerator Clear(int wave)
            {
                int before = cleared; waves.JumpTo(wave);
                float limit = Time.realtimeSinceStartup + 40f;
                while (cleared == before && Time.realtimeSinceStartup < limit)
                {
                    foreach (var enemy in waves.Alive.ToArray()) enemy.Kill();
                    yield return null;
                }
                waves.StopWaves();
                Assert.AreEqual(before + 1, cleared);
            }
            yield return Clear(2);
            Assert.AreEqual(50 + kills, Money, "25 x vague 2");
            yield return Clear(2);
            Assert.AreEqual(50 + kills, Money, "la même vague ne paie pas deux fois");
            yield return Clear(3);
            Assert.AreEqual(125 + kills, Money);
        }
    }
}
#endif
