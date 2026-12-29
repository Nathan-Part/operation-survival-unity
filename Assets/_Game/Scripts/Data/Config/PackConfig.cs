using System;
using UnityEngine;

namespace Game.Data
{
    public enum PackGiftKind { Credits, Consumable, Boost, Accessory, WeaponPaint, PackPaint, Character, Weapon }

    [Serializable]
    public class PackDef
    {
        public string id, displayName;
        public int price;
        [Tooltip("Rareté toujours donnée. Commun : aucune garantie")]
        public Rarity guaranteed;
        [Tooltip("Chance d'avoir un légendaire dans le pack, telle qu'affichée"), Range(0f, 1f)]
        public float legendaryChance;
        [Tooltip("Poids des places sans garantie")]
        public float common, rare, epic;
    }

    /// Ce qu'on peut trouver dans une rareté. Les sources vides (le joueur a tout) sont ignorées.
    [Serializable]
    public class PackSource
    {
        public Rarity rarity;
        public PackGiftKind kind;
        public float weight;
    }

    /// Tous les chiffres des packs mystère. Les masques, costumes et boosts sont pris dans GameDatabase selon leur
    /// rareté : un nouvel article payant entre dans les packs sans rien changer ici.
    [CreateAssetMenu(menuName = "Game/Config/Pack Config", fileName = "PackConfig")]
    public class PackConfig : ScriptableObject
    {
        public PackDef[] packs = Array.Empty<PackDef>();
        public PackSource[] sources = Array.Empty<PackSource>();
        public int giftsPerPack = 3;
        [Tooltip("Légendaire garanti au plus tard à ce pack")]
        public int pityPacks = 20;

        [Header("Crédits et consommables")]
        public int[] creditGifts = Array.Empty<int>();
        [Tooltip("À la place d'un article quand le joueur a tout : commun, rare, épique, légendaire")]
        public int[] completeCredits = new int[4];
        [Tooltip("Nombre donné : l'article vaut au plus ce total de crédits, un au minimum")]
        public int consumableValue = 150;

        [Header("Gratuit")]
        public string dailyPack = "recrue";
        public string bossPack = "commando";
        public int bossPacksPerDay = 1;

        [Header("Contenu")]
        public string[] jackpotWeapons = Array.Empty<string>();
        [Tooltip("Articles jamais donnés par un pack")]
        public string[] excluded = Array.Empty<string>();

        public PackDef Find(string id) => Array.Find(packs, p => p.id == id);
    }
}
