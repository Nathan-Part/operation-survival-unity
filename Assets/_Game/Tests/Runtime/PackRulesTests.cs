using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEditor;

namespace Game.Runtime.Tests
{
    /// Packs mystère sur les vrais réglages et le vrai catalogue : chances, garanties, doublons, gratuits, sauvegarde.
    public class PackRulesTests
    {
        const int Runs = 100000;
        const long Day = 20300115;
        static PackConfig Cfg => PackCatalog.Config;
        static GameDatabase db;
        static readonly Rarity[] Rarities = { Rarity.Common, Rarity.Rare, Rarity.Epic, Rarity.Legendary };

        [OneTimeSetUp] public void Load() => db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        static SaveData Everything()
        {
            var save = new SaveData { money = 1000000000 };
            save.ownedWeapons = db.weapons.Where(w => w != null).Select(w => w.id).ToList();
            save.ownedCharacters = db.characters.Where(c => c != null).Select(c => c.id).ToList();
            save.ownedAccessories = db.accessories.Where(a => a != null).Select(a => a.id).ToList();
            save.ownedBoosts = db.boosts.Where(b => b != null).Select(b => b.id).ToList();
            foreach (var t in save.ownedWeapons.Concat(save.ownedCharacters)) save.ownedPaints[t] = db.economyConfig.paints.Concat(db.economyConfig.packPaints).Select(p => p.id).ToList();
            return save;
        }

        static PackResult Open(SaveData save, string pack, Random rng, bool free = false, long day = Day)
        {
            save.packs.pending = null;
            return PackRules.Open(save, Cfg, db, pack, free, day, rng);
        }

        [Test]
        public void Table_IsTheOneApproved()
        {
            CollectionAssert.AreEqual(new[] { ("recrue", 300, Rarity.Common, 0.01f), ("commando", 800, Rarity.Rare, 0.04f), ("elite", 1500, Rarity.Epic, 0.12f), ("legende", 2500, Rarity.Legendary, 1f) },
                Cfg.packs.Select(p => (p.id, p.price, p.guaranteed, p.legendaryChance)).ToArray());
            Assert.AreEqual((3, 20), (Cfg.giftsPerPack, Cfg.pityPacks));
        }

        [TestCase("recrue")] [TestCase("commando")] [TestCase("elite")] [TestCase("legende")]
        public void Draw_MatchesTheShownChances_AndKeepsTheGuarantee(string id)
        {
            var pack = Cfg.Find(id); var rng = new Random(12345); var save = new SaveData();
            var seen = new int[4]; int jackpots = 0;
            for (int i = 0; i < Runs; i++)
            {
                var gifts = PackRules.Draw(Cfg, db, save, pack, false, rng);
                Assert.AreEqual(3, gifts.Count);
                foreach (var r in Rarities) if (gifts.Exists(g => g.rarity == r)) seen[(int)r]++;
                if (gifts.Exists(g => PackRules.IsJackpot(g.kind))) jackpots++;
                if (pack.guaranteed != Rarity.Common) Assert.IsTrue(gifts.Exists(g => g.rarity == pack.guaranteed), "garantie");
            }
            string report = id;
            foreach (var r in Rarities) report += Check(r.ToString(), PackRules.Chance(Cfg, pack, r, false), seen[(int)r]);
            report += Check("Jackpot", PackRules.JackpotChance(Cfg, db, save, pack, false), jackpots);
            TestContext.WriteLine(report);
            Assert.AreEqual(pack.legendaryChance, PackRules.Chance(Cfg, pack, Rarity.Legendary, false), 1e-6);

            string Check(string name, double shown, int count)
            {
                double real = count / (double)Runs, margin = 5 * Math.Sqrt(Math.Max(shown * (1 - shown), 1e-9) / Runs) + 1e-9;
                Assert.AreEqual(shown, real, margin, $"{id} {name}");
                return $" | {name} affiché {shown:P2}, tiré {real:P2}";
            }
        }

        /// Pire cas : le joueur a tout et ne reçoit que des crédits et des consommables, garantie du 20e comprise.
        [TestCase("recrue")] [TestCase("commando")] [TestCase("elite")] [TestCase("legende")]
        public void Credits_AverageLessThanThePrice_EvenWhenEverythingIsOwned(string id)
        {
            var pack = Cfg.Find(id);
            foreach (var save in new[] { Everything(), new SaveData() })
            {
                var rng = new Random(777); double credits = 0; int gap = 0;
                for (int i = 0; i < Runs; i++)
                {
                    var gifts = PackRules.Draw(Cfg, db, save, pack, PackRules.Forced(Cfg, save), rng);
                    credits += gifts.Where(g => g.kind == PackGiftKind.Credits).Sum(g => g.amount);
                    bool legendary = gifts.Exists(g => g.rarity == Rarity.Legendary);
                    save.packs.sinceLegendary = legendary ? 0 : save.packs.sinceLegendary + 1;
                    Assert.Less(gap = legendary ? 0 : gap + 1, 20, "jamais 20 packs sans légendaire");
                }
                double average = credits / Runs;
                TestContext.WriteLine($"{id} : {average:0} CR rendus en moyenne pour {pack.price} CR ({(save.ownedWeapons.Count > 10 ? "tout possédé" : "début de partie")})");
                Assert.Less(average, pack.price);
            }
        }

        [Test]
        public void Opening_NeverGivesADuplicate_UntilTheShopIsEmpty()
        {
            var rng = new Random(5); var save = new SaveData { money = 100000000 };
            for (int i = 0; i < 4000; i++)
            {
                var before = Owned(save);
                var gifts = Open(save, Cfg.packs[i % 4].id, rng).gifts;
                var keys = gifts.Where(PackRules.CanEquip).Select(Key).ToList();
                CollectionAssert.AllItemsAreUnique(keys);
                Assert.IsFalse(keys.Exists(before.Contains), "doublon");
            }
            CollectionAssert.AllItemsAreUnique(save.ownedAccessories); CollectionAssert.AllItemsAreUnique(save.ownedWeapons); CollectionAssert.AllItemsAreUnique(save.ownedBoosts);
            foreach (var r in Rarities.Skip(1)) Assert.IsTrue(PackRules.Complete(Cfg, db, save, r), r + " vidée");
            foreach (var a in db.accessories.Where(a => a != null && a.price > 0)) CollectionAssert.Contains(save.ownedAccessories, a.id, "toute tenue payante est dans les packs");
            CollectionAssert.Contains(save.ownedWeapons, "aeterna");
            Assert.AreEqual(0, PackRules.JackpotChance(Cfg, db, save, Cfg.Find("legende"), false));

            int money = save.money;
            var last = Open(save, "legende", rng).gifts.Last();
            Assert.AreEqual((PackGiftKind.Credits, Rarity.Legendary, 1500), (last.kind, last.rarity, last.amount), "crédits à la place");
            Assert.Less(save.money, money);

            static string Key(PackGift g) => g.target + "|" + g.id;
            static HashSet<string> Owned(SaveData s) => new HashSet<string>(s.ownedAccessories.Concat(s.ownedBoosts).Concat(s.ownedCharacters).Concat(s.ownedWeapons).Select(x => "|" + x)
                .Concat(s.ownedPaints.SelectMany(p => p.Value.Select(c => p.Key + "|" + c))));
        }

        [Test]
        public void ANewOutfit_EntersThePacksByDataAlone()
        {
            var item = UnityEngine.ScriptableObject.CreateInstance<AccessoryData>();
            item.id = "cost:test"; item.price = 10; item.rarity = Rarity.Epic;
            var copy = UnityEngine.Object.Instantiate(db);
            copy.accessories = copy.accessories.Append(item).ToArray();
            var save = Everything();
            Assert.IsTrue(PackRules.Complete(Cfg, db, save, Rarity.Epic));
            Assert.AreEqual("cost:test", PackRules.Draw(Cfg, copy, save, Cfg.Find("elite"), false, new Random(1)).First(g => g.rarity == Rarity.Epic && g.kind == PackGiftKind.Accessory).id);
            UnityEngine.Object.DestroyImmediate(copy); UnityEngine.Object.DestroyImmediate(item);
        }

        [Test]
        public void TwentiethPack_IsLegendary_AndTheCounterStartsAgain()
        {
            var save = new SaveData { money = 100000 }; save.packs.sinceLegendary = 18;
            Assert.AreEqual(2, PackRules.UntilForced(Cfg, save)); Assert.IsFalse(PackRules.Forced(Cfg, save));
            save.packs.sinceLegendary = 19;
            Assert.AreEqual(1, PackRules.UntilForced(Cfg, save));
            Assert.AreEqual(1.0, PackRules.Chance(Cfg, Cfg.Find("recrue"), Rarity.Legendary, PackRules.Forced(Cfg, save)), "la chance affichée suit");
            Assert.AreEqual(Rarity.Legendary, Open(save, "recrue", new Random(3)).gifts.Last().rarity);
            Assert.AreEqual(0, save.packs.sinceLegendary);
        }

        [Test]
        public void NotEnoughCredits_OrDoubleTap_ChangesNothing()
        {
            var save = new SaveData { money = 299 };
            string before = SaveMigration.ToJson(save);
            Assert.IsNull(PackRules.Open(save, Cfg, db, "recrue", false, Day, new Random(1)));
            Assert.IsNull(PackRules.Open(save, Cfg, db, "commando", true, Day, new Random(1)), "pas de pack Boss en attente");
            Assert.IsNull(PackRules.Open(save, Cfg, db, "inconnu", false, Day, new Random(1)));
            Assert.AreEqual(before, SaveMigration.ToJson(save));

            save.money = 5000;
            Assert.IsNotNull(PackRules.Open(save, Cfg, db, "elite", false, Day, new Random(1)));
            before = SaveMigration.ToJson(save);
            Assert.IsNull(PackRules.Open(save, Cfg, db, "elite", false, Day, new Random(2)), "second appui");
            Assert.AreEqual(before, SaveMigration.ToJson(save));
        }

        [Test]
        public void ClosingTheGame_KeepsThePaymentTheGiftsAndTheResult()
        {
            var save = new SaveData { money = 2500 };
            var result = PackRules.Open(save, Cfg, db, "legende", false, Day, new Random(9));
            var again = SaveMigration.FromJson(SaveMigration.ToJson(save));
            Assert.AreEqual(save.money, again.money);
            CollectionAssert.AreEqual(result.gifts.Select(g => (g.kind, g.rarity, g.id, g.target, g.amount)), again.packs.pending.gifts.Select(g => (g.kind, g.rarity, g.id, g.target, g.amount)));
            foreach (var g in again.packs.pending.gifts.Where(PackRules.CanEquip)) { Assert.IsTrue(PackRules.Equip(again, db, g), g.id); Assert.IsTrue(PackRules.Equipped(again, db, g)); }
            Assert.IsNull(PackRules.Open(again, Cfg, db, "recrue", false, Day, new Random(1)), "le résultat d'abord");
        }

        [Test]
        public void FreePacks_OncePerDay_AndTheClockCannotGoBack()
        {
            var save = new SaveData { money = 0 }; var rng = new Random(4);
            Assert.AreEqual(1, PackRules.FreeCount(save, Cfg, Day));
            Assert.IsNotNull(Open(save, "recrue", rng, true));
            Assert.IsNull(Open(save, "recrue", rng, true), "un par jour");
            Assert.IsNull(Open(save, "recrue", rng, true, Day - 1), "horloge reculée");
            Assert.AreEqual(0, PackRules.FreeCount(save, Cfg, Day - 30));
            Assert.IsNotNull(Open(save, "recrue", rng, true, Day + 1), "jour suivant");
            Assert.IsNull(Open(save, "recrue", rng, true, Day), "revenir en arrière ne redonne rien");

            Assert.IsTrue(PackRules.BossBeaten(save, Cfg, Day));
            Assert.IsFalse(PackRules.BossBeaten(save, Cfg, Day), "un par jour");
            Assert.IsFalse(PackRules.BossBeaten(save, Cfg, Day - 1), "horloge reculée");
            Assert.IsTrue(PackRules.BossBeaten(save, Cfg, Day + 1));
            Assert.AreEqual(2, save.packs.bossPacks, "gardés jusqu'à l'ouverture");
            Assert.IsNotNull(Open(save, "commando", rng, true, Day + 1));
            Assert.IsNotNull(Open(save, "commando", rng, true, Day + 1));
            Assert.IsNull(Open(save, "commando", rng, true, Day + 1));
        }

        [Test]
        public void OldSave_Loads_WithOneFreePackWaiting()
        {
            foreach (var json in new[] { "{\"money\":420,\"ownedAccessories\":[\"helm:lion\"]}", "{\"money\":420,\"packs\":null}" })
            {
                var save = SaveMigration.FromJson(json);
                Assert.AreEqual((420, 0), (save.money, save.packs.opened));
                Assert.AreEqual(1, PackRules.FreeCount(save, Cfg, Day));
            }
        }

        [Test]
        public void PackColours_AreExclusive()
        {
            foreach (var p in db.economyConfig.packPaints)
            {
                Assert.IsNotNull(db.economyConfig.PaintHex(p.id));
                Assert.IsFalse(Array.Exists(db.economyConfig.paints, q => q.id == p.id), "pas en vente");
            }
        }
    }
}
