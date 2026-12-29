using System;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Réglages des packs mystère (Resources/PackConfig), jour courant et noms des cadeaux.
    public static class PackCatalog
    {
        static PackConfig config;
        public static PackConfig Config => config != null ? config : config = Resources.Load<PackConfig>("PackConfig");

        /// Jour du téléphone ou du PC. Remplacé par les tests.
        public static Func<DateTime> Clock = () => DateTime.Now;
        public static long Today { get { var now = Clock(); return DailyContractRules.SeedFor(now.Year, now.Month, now.Day); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clock = () => DateTime.Now;

        public static Sprite Icon(string packId) => Resources.Load<Sprite>("Packs/icon-" + packId);

        public static WeaponData Weapon(GameDatabase db, string id) => Array.Find(db.weapons, w => w != null && w.id == id);
        public static CharacterData Character(GameDatabase db, string id) => Array.Find(db.characters, c => c != null && c.id == id);
        public static AccessoryData Accessory(GameDatabase db, string id) => Array.Find(db.accessories, a => a != null && a.id == id);

        public static string NameOf(GameDatabase db, PackGift gift)
        {
            switch (gift.kind)
            {
                case PackGiftKind.Credits: return gift.amount + " crédits";
                case PackGiftKind.Consumable:
                    var item = Array.Find(db.consumables, c => c != null && c.key == gift.id);
                    string name = item != null ? item.displayName : gift.id;
                    return gift.amount > 1 ? $"{gift.amount} × {name}" : name;
                case PackGiftKind.Boost: return Array.Find(db.boosts, b => b != null && b.id == gift.id)?.displayName ?? gift.id;
                case PackGiftKind.Accessory: return Accessory(db, gift.id)?.displayName ?? gift.id;
                case PackGiftKind.Character: return Character(db, gift.id)?.displayName ?? gift.id;
                case PackGiftKind.Weapon: return Weapon(db, gift.id)?.displayName ?? gift.id;
                default:
                    string target = Weapon(db, gift.target)?.displayName ?? Character(db, gift.target)?.displayName ?? gift.target;
                    return $"{db.economyConfig.FindPaint(gift.id)?.displayName ?? gift.id} · {target}";
            }
        }

        public static string KindOf(GameDatabase db, PackGift gift)
        {
            switch (gift.kind)
            {
                case PackGiftKind.Credits: return "Crédits";
                case PackGiftKind.Consumable: return "Consommable";
                case PackGiftKind.Boost: return "Boost";
                case PackGiftKind.Accessory: return Accessory(db, gift.id)?.accessoryType == AccessoryType.Costume ? "Costume" : "Masque";
                case PackGiftKind.Character: return "Personnage";
                case PackGiftKind.Weapon: return "Arme";
                default: return "Couleur";
            }
        }
    }
}
