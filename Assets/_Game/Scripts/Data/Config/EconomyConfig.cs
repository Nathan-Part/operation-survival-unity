using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class DifficultySettings
    {
        public string id;
        public string displayName;
        public float enemyHpMult;
        public float enemyDmgMult;
        public float moneyMult;
    }

    [Serializable]
    public class RaritySettings
    {
        public Rarity rarity;
        public string displayName;
        public string colorHex;
        public int tier;
    }

    [Serializable]
    public class LoadoutThresholds
    {
        public int mine;
        public int dog;
        public int carepackage;
        public int turret;
        public int airstrike;
        public int raptor = 1500; // monture, absente du web
        public int exosuit = 2000; // robot à piloter, absent du web
    }

    /// Couleur proposée en boutique pour la zone principale d'un personnage ou d'une arme (absent du web).
    [Serializable]
    public class PaintColor
    {
        public string id;
        public string displayName;
        public string colorHex;
        public PaintColor() { }
        public PaintColor(string id, string displayName, string colorHex) { this.id = id; this.displayName = displayName; this.colorHex = colorHex; }
    }

    [CreateAssetMenu(menuName = "Game/Config/Economy Config", fileName = "EconomyConfig")]
    public class EconomyConfig : ScriptableObject
    {
        public int perKillMoney;
        public int vipMoneyMult;
        public int bossKillBonus;
        public int perWaveMoney = 25; // × n° de vague × difficulté
        public int maxLevel;
        public int leaderboardMaxEntries;
        public DifficultySettings[] difficulties = Array.Empty<DifficultySettings>();
        public RaritySettings[] rarities = Array.Empty<RaritySettings>();
        public LoadoutThresholds loadoutThresholds;
        public StreakPower streakPower = new StreakPower();

        [Header("Couleurs (prix à valider)")]
        public int characterPaintPrice = 250;
        public int weaponPaintPrice = 150;
        public PaintColor[] paints =
        {
            new PaintColor("black", "Noir", "#17181c"), new PaintColor("white", "Blanc", "#f0f1f3"), new PaintColor("grey", "Gris", "#7d838c"),
            new PaintColor("red", "Rouge", "#cf1f26"), new PaintColor("orange", "Orange", "#f06a12"), new PaintColor("yellow", "Jaune", "#f5c211"),
            new PaintColor("green", "Vert", "#2c9a3f"), new PaintColor("blue", "Bleu", "#1f5fd6"), new PaintColor("purple", "Violet", "#7a35d1"),
            new PaintColor("pink", "Rose", "#f0569f"),
        };

        [Header("Couleurs données seulement par les packs mystère")]
        public PaintColor[] packPaints =
        {
            new PaintColor("gold", "Or", "#d39a1c"), new PaintColor("neon", "Néon", "#35ff5a"), new PaintColor("lava", "Lave", "#ff3a0a"),
        };

        public PaintColor FindPaint(string id) => string.IsNullOrEmpty(id) ? null : Array.Find(paints, p => p.id == id) ?? Array.Find(packPaints, p => p.id == id);

        /// null = couleur d'origine (choix vide ou couleur retirée du catalogue).
        public string PaintHex(string id) => FindPaint(id)?.colorHex;
    }
}
