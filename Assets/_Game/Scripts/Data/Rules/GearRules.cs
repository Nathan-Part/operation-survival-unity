using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Data.Rules
{
    /// Cumul du personnage, du masque, du costume et du bonus d'ensemble. Pur : aucun accès à la scène.
    public static class GearRules
    {
        public static GearHero Hero(GearConfig config, string id) => config == null ? null : Array.Find(config.heroes, h => h.id == id);

        public static GearItem Item(GearConfig config, string id) =>
            config == null || string.IsNullOrEmpty(id) ? null : Array.Find(config.helmets, i => i.id == id) ?? Array.Find(config.costumes, i => i.id == id);

        /// Ensemble dont cet article fait partie.
        public static GearSet SetOf(GearConfig config, string itemId) =>
            config == null || string.IsNullOrEmpty(itemId) ? null : Array.Find(config.sets, s => s.helmet == itemId || s.costume == itemId);

        /// Ensemble complet porté, ou null.
        public static GearSet ActiveSet(GearConfig config, string helmetId, string costumeId) =>
            config == null ? null : Array.Find(config.sets, s => s.helmet == helmetId && s.costume == costumeId);

        /// Bonus à ajouter à la fiche du personnage, plafonds appliqués.
        public static GearStats Total(GearConfig config, string heroId, string helmetId, string costumeId)
        {
            var total = new GearStats();
            if (config == null) return total;
            total.Add(Hero(config, heroId)?.stats);
            total.Add(Item(config, helmetId)?.stats);
            total.Add(Item(config, costumeId)?.stats);
            total.Add(ActiveSet(config, helmetId, costumeId)?.stats);
            total.resistance = Mathf.Clamp(total.resistance, 0f, config.maxResistance);
            total.reload = Mathf.Clamp(total.reload, 0f, config.maxReload);
            total.precision = Mathf.Clamp(total.precision, 0f, config.maxPrecision);
            return total;
        }

        /// Vitesse initiale du saut pour atteindre une hauteur plus grande (hauteur proportionnelle au carré).
        public static float JumpMult(float extraHeight) => Mathf.Sqrt(Mathf.Max(0f, 1f + extraHeight));

        /// Texte affiché en boutique, une ligne par effet.
        public static List<string> Lines(GearStats s)
        {
            var lines = new List<string>();
            if (s == null) return lines;
            void Flat(float v, string unit) { if (Mathf.Abs(v) > 0.001f) lines.Add($"{(v > 0f ? "+" : "-")}{Mathf.Abs(v):0.#} {unit}"); }
            void Share(float v, string unit) { if (Mathf.Abs(v) > 0.0001f) lines.Add($"{(v > 0f ? "+" : "-")}{Mathf.RoundToInt(Mathf.Abs(v) * 100f)} % {unit}"); }
            Flat(s.health, "vie"); Flat(s.regen, "régén."); Share(s.speed, "vitesse"); Share(s.resistance, "résistance");
            Share(s.jump, "saut"); Share(s.reload, "recharge"); Share(s.precision, "précision");
            return lines;
        }
    }
}
