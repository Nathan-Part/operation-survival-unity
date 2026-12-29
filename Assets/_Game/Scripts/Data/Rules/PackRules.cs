using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data.Save;

namespace Game.Data.Rules
{
    /// Packs mystère. Pur : ne touche que SaveData. Les chances affichées et le tirage lisent les mêmes nombres.
    public static class PackRules
    {
        static readonly Rarity[] Ordinary = { Rarity.Common, Rarity.Rare, Rarity.Epic };

        // --- Chances

        /// Le prochain pack contient un légendaire quoi qu'il arrive.
        public static bool Forced(PackConfig cfg, SaveData save) => save.packs.sinceLegendary >= cfg.pityPacks - 1;

        /// Packs à ouvrir, celui-ci compris, avant le légendaire garanti.
        public static int UntilForced(PackConfig cfg, SaveData save) => Math.Max(1, cfg.pityPacks - save.packs.sinceLegendary);

        public static double LegendaryChance(PackDef pack, bool forced) =>
            forced || pack.guaranteed == Rarity.Legendary ? 1.0 : Math.Min(1.0, Math.Max(0.0, pack.legendaryChance));

        static double Weight(PackDef pack, Rarity r) => Math.Max(0f, r == Rarity.Common ? pack.common : r == Rarity.Rare ? pack.rare : pack.epic);

        static double SlotChance(PackDef pack, Rarity r)
        {
            double total = Ordinary.Sum(o => Weight(pack, o));
            return total > 0 ? Weight(pack, r) / total : r == Rarity.Common ? 1 : 0;
        }

        /// Chance d'avoir au moins un cadeau de cette rareté.
        public static double Chance(PackConfig cfg, PackDef pack, Rarity rarity, bool forced)
        {
            double legendary = LegendaryChance(pack, forced);
            if (rarity == Rarity.Legendary) return legendary;
            if (pack.guaranteed == rarity && rarity != Rarity.Common) return 1;
            double none = 1 - SlotChance(pack, rarity);
            int free = FreeSlots(cfg, pack);
            return legendary * (1 - Math.Pow(none, Math.Max(0, free - 1))) + (1 - legendary) * (1 - Math.Pow(none, free));
        }

        /// Places tirées au hasard quand il n'y a pas de légendaire ; un légendaire en prend une.
        static int FreeSlots(PackConfig cfg, PackDef pack) => cfg.giftsPerPack - (HasOrdinaryGuarantee(pack) ? 1 : 0);
        static bool HasOrdinaryGuarantee(PackDef pack) => pack.guaranteed == Rarity.Rare || pack.guaranteed == Rarity.Epic;

        /// Chance d'un personnage ou d'une arme rare, comprise dans celle du légendaire. Dépend de ce qui manque au joueur.
        public static double JackpotChance(PackConfig cfg, GameDatabase db, SaveData save, PackDef pack, bool forced)
        {
            double all = 0, jackpot = 0;
            foreach (var (source, _) in Sources(cfg, db, save, Rarity.Legendary, null))
            {
                all += source.weight;
                if (IsJackpot(source.kind)) jackpot += source.weight;
            }
            return all > 0 ? LegendaryChance(pack, forced) * jackpot / all : 0;
        }

        public static bool IsJackpot(PackGiftKind kind) => kind == PackGiftKind.Character || kind == PackGiftKind.Weapon;

        // --- Contenu

        /// Le joueur a déjà tout ce que cette rareté peut donner : il recevra des crédits.
        public static bool Complete(PackConfig cfg, GameDatabase db, SaveData save, Rarity rarity) => Sources(cfg, db, save, rarity, null).Count == 0;

        static List<(PackSource source, List<PackGift> pool)> Sources(PackConfig cfg, GameDatabase db, SaveData save, Rarity rarity, List<PackGift> taken)
        {
            var result = new List<(PackSource, List<PackGift>)>();
            foreach (var source in cfg.sources)
            {
                if (source.rarity != rarity || source.weight <= 0f) continue;
                var pool = Pool(cfg, db, save, source);
                if (taken != null) pool.RemoveAll(g => taken.Exists(t => t.kind == g.kind && t.id == g.id && t.target == g.target && t.amount == g.amount));
                if (pool.Count > 0) result.Add((source, pool));
            }
            return result;
        }

        /// Tout ce que cette source peut encore donner à ce joueur.
        public static List<PackGift> Pool(PackConfig cfg, GameDatabase db, SaveData save, PackSource source)
        {
            var pool = new List<PackGift>();
            void Add(string id, string target = null, int amount = 1)
            {
                if (Array.IndexOf(cfg.excluded, id) < 0) pool.Add(new PackGift { kind = source.kind, rarity = source.rarity, id = id, target = target, amount = amount });
            }
            switch (source.kind)
            {
                case PackGiftKind.Credits:
                    foreach (int amount in cfg.creditGifts) Add("credits", null, amount);
                    break;
                case PackGiftKind.Consumable:
                    foreach (var c in db.consumables) if (c != null && c.price > 0) Add(c.key, null, Math.Max(1, cfg.consumableValue / c.price));
                    break;
                case PackGiftKind.Boost:
                    foreach (var b in db.boosts) if (b != null && b.rarity == source.rarity && !save.ownedBoosts.Contains(b.id)) Add(b.id);
                    break;
                case PackGiftKind.Accessory:
                    foreach (var a in db.accessories) if (a != null && a.price > 0 && a.rarity == source.rarity && !save.ownedAccessories.Contains(a.id)) Add(a.id);
                    break;
                case PackGiftKind.WeaponPaint:
                    foreach (var w in save.ownedWeapons) AddPaints(db.economyConfig.paints, w);
                    break;
                case PackGiftKind.PackPaint:
                    foreach (var t in save.ownedWeapons.Concat(save.ownedCharacters)) AddPaints(db.economyConfig.packPaints, t);
                    break;
                case PackGiftKind.Character:
                    foreach (var c in db.characters) if (c != null && c.price > 0 && !save.ownedCharacters.Contains(c.id)) Add(c.id);
                    break;
                case PackGiftKind.Weapon:
                    foreach (var w in db.weapons) if (w != null && Array.IndexOf(cfg.jackpotWeapons, w.id) >= 0 && !save.ownedWeapons.Contains(w.id)) Add(w.id);
                    break;
            }
            return pool;

            void AddPaints(PaintColor[] paints, string target)
            {
                if (db.paintLibrary == null || !db.paintLibrary.Has(target)) return;
                foreach (var p in paints) if (!ShopRules.OwnsPaint(save, target, p.id)) Add(p.id, target);
            }
        }

        // --- Tirage

        /// Tire un pack sans rien donner. Le plus beau cadeau est le dernier de la liste.
        public static List<PackGift> Draw(PackConfig cfg, GameDatabase db, SaveData save, PackDef pack, bool forced, Random rng)
        {
            var rarities = new List<Rarity>();
            if (rng.NextDouble() < LegendaryChance(pack, forced)) rarities.Add(Rarity.Legendary);
            if (HasOrdinaryGuarantee(pack)) rarities.Add(pack.guaranteed);
            while (rarities.Count < cfg.giftsPerPack) rarities.Add(Pick(Ordinary, r => SlotChance(pack, r), rng));
            rarities.Sort();
            var gifts = new List<PackGift>();
            foreach (var rarity in rarities) gifts.Add(DrawGift(cfg, db, save, rarity, gifts, rng));
            return gifts;
        }

        static PackGift DrawGift(PackConfig cfg, GameDatabase db, SaveData save, Rarity rarity, List<PackGift> taken, Random rng)
        {
            var sources = Sources(cfg, db, save, rarity, taken);
            if (sources.Count == 0) return new PackGift { kind = PackGiftKind.Credits, rarity = rarity, id = "credits", amount = cfg.completeCredits[(int)rarity] };
            var pool = Pick(sources, s => s.source.weight, rng).pool;
            return pool[rng.Next(pool.Count)];
        }

        static T Pick<T>(IReadOnlyList<T> options, Func<T, double> weight, Random rng)
        {
            double roll = rng.NextDouble() * options.Sum(weight);
            foreach (var option in options)
            {
                roll -= weight(option);
                if (roll < 0) return option;
            }
            return options.Last(o => weight(o) > 0 || options.Count == 1);
        }

        // --- Ouverture

        public static bool CanOpen(SaveData save, PackDef pack, bool free, PackConfig cfg, long today) =>
            save != null && pack != null && save.packs.pending == null && (free ? FreeReady(save, cfg, pack.id, today) : save.money >= pack.price);

        /// Paie, tire et donne les cadeaux d'un seul coup : à enregistrer aussitôt, avant toute animation.
        /// Refuse tant que le résultat précédent n'a pas été montré (double appui).
        public static PackResult Open(SaveData save, PackConfig cfg, GameDatabase db, string packId, bool free, long today, Random rng)
        {
            var pack = cfg.Find(packId);
            if (!CanOpen(save, pack, free, cfg, today)) return null;
            var gifts = Draw(cfg, db, save, pack, Forced(cfg, save), rng);
            if (!free) save.money -= pack.price;
            else if (DailyReady(save, cfg, pack.id, today)) save.packs.dailyDay = today;
            else save.packs.bossPacks--;
            foreach (var gift in gifts) Give(save, gift);
            save.packs.opened++;
            save.packs.sinceLegendary = gifts.Exists(g => g.rarity == Rarity.Legendary) ? 0 : save.packs.sinceLegendary + 1;
            return save.packs.pending = new PackResult { pack = pack.id, gifts = gifts };
        }

        static void Give(SaveData save, PackGift gift)
        {
            switch (gift.kind)
            {
                case PackGiftKind.Credits: save.money += gift.amount; break;
                case PackGiftKind.Consumable:
                    save.consumables.TryGetValue(gift.id, out int stock);
                    save.consumables[gift.id] = stock + gift.amount;
                    break;
                case PackGiftKind.Boost: Own(save.ownedBoosts, gift.id); break;
                case PackGiftKind.Accessory: Own(save.ownedAccessories, gift.id); break;
                case PackGiftKind.Character: Own(save.ownedCharacters, gift.id); break;
                case PackGiftKind.Weapon: Own(save.ownedWeapons, gift.id); break;
                default:
                    if (!save.ownedPaints.TryGetValue(gift.target, out var list) || list == null) save.ownedPaints[gift.target] = list = new List<string>();
                    Own(list, gift.id);
                    break;
            }
        }

        static void Own(List<string> list, string id) { if (!list.Contains(id)) list.Add(id); }

        // --- Équiper un cadeau

        public static bool CanEquip(PackGift gift) => gift.kind != PackGiftKind.Credits && gift.kind != PackGiftKind.Consumable;

        public static bool Equipped(SaveData save, GameDatabase db, PackGift gift)
        {
            switch (gift.kind)
            {
                case PackGiftKind.Accessory: return save.equipped.ContainsValue(gift.id);
                case PackGiftKind.Boost: return save.equippedBoosts.ContainsValue(gift.id);
                case PackGiftKind.Character: return save.selectedCharacterId == gift.id;
                case PackGiftKind.Weapon: return save.selectedWeapon == gift.id;
                case PackGiftKind.WeaponPaint: case PackGiftKind.PackPaint: return ShopRules.PaintOf(save, gift.target) == gift.id;
                default: return false;
            }
        }

        public static bool Equip(SaveData save, GameDatabase db, PackGift gift)
        {
            if (Equipped(save, db, gift)) return false;
            switch (gift.kind)
            {
                case PackGiftKind.Accessory:
                    var item = Array.Find(db.accessories, a => a != null && a.id == gift.id);
                    return item != null && ShopRules.EquipAccessory(save, item.id, item.accessoryType);
                case PackGiftKind.Boost:
                    var boost = Array.Find(db.boosts, b => b != null && b.id == gift.id);
                    return boost != null && ShopRules.ToggleBoost(save, boost.id, boost.slot);
                case PackGiftKind.Character: return ShopRules.SelectCharacter(save, gift.id);
                case PackGiftKind.Weapon: return ShopRules.EquipWeapon(save, gift.id);
                case PackGiftKind.WeaponPaint: case PackGiftKind.PackPaint: return ShopRules.EquipPaint(save, gift.target, gift.id);
                default: return false;
            }
        }

        // --- Packs gratuits. Il faut un jour plus récent que le dernier : reculer l'horloge ne donne rien.

        public static bool DailyReady(SaveData save, PackConfig cfg, string packId, long today) => packId == cfg.dailyPack && today > save.packs.dailyDay;

        public static bool FreeReady(SaveData save, PackConfig cfg, string packId, long today) =>
            DailyReady(save, cfg, packId, today) || (packId == cfg.bossPack && save.packs.bossPacks > 0);

        public static int FreeCount(SaveData save, PackConfig cfg, long today) => (DailyReady(save, cfg, cfg.dailyPack, today) ? 1 : 0) + save.packs.bossPacks;

        /// Boss battu : un pack de plus, dans la limite du jour.
        public static bool BossBeaten(SaveData save, PackConfig cfg, long today)
        {
            var p = save.packs;
            if (today < p.bossDay) return false;
            if (today > p.bossDay) { p.bossDay = today; p.bossToday = 0; }
            if (p.bossToday >= cfg.bossPacksPerDay) return false;
            p.bossToday++; p.bossPacks++;
            return true;
        }
    }
}
