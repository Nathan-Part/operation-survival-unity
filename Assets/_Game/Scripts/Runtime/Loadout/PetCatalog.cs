using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Familiers disponibles : réglages de Resources/PetConfig, modèles de PlaceholderLibrary ou de PetConfig.
    public static class PetCatalog
    {
        static PetConfig config;
        public static PetConfig Config => config != null ? config : config = Resources.Load<PetConfig>("PetConfig");

        /// Modèle et animations d'une forme ; null si le familier n'a encore aucun modèle.
        public static PetVariant Variant(PlaceholderLibrary library, PetEntry pet, int form)
        {
            if (pet == null) return null;
            PetVariant own = null;
            if (pet.model != null) own = new PetVariant { model = pet.model, animations = pet.animations, strideSpeed = pet.strideSpeed };
            else if (library != null)
            {
                own = library.ResolvePet(pet.id);
                if (own.id != (pet.id ?? "") || own.model == null) return null; // ResolvePet se rabat sur la Créature
            }
            if (own == null) return null;
            var f = FormOf(pet, form);
            bool special = f != null && f.model != null;
            return new PetVariant
            {
                id = pet.id, displayName = f != null && !string.IsNullOrEmpty(f.displayName) ? f.displayName : pet.displayName,
                model = special ? f.model : own.model,
                animations = special && f.animations != null ? f.animations : own.animations,
                strideSpeed = (special && f.strideSpeed > 0f ? f.strideSpeed : own.strideSpeed) * (f != null ? f.scale : 1f),
            };
        }

        public static PetForm FormOf(PetEntry pet, int form) => form >= 1 && form <= pet.forms.Length ? pet.forms[form - 1] : null;

        /// Familiers à montrer : seulement ceux qui ont un modèle 3D.
        public static List<PetEntry> Shown(PlaceholderLibrary library, PetConfig cfg = null)
        {
            if (cfg == null) cfg = Config;
            return cfg == null ? new List<PetEntry>() : cfg.pets.Where(p => p != null && Variant(library, p, 1) != null).ToList();
        }

        /// Familier choisi ; la Créature si le choix est inconnu, sans modèle ou non possédé.
        public static PetEntry Selected(SaveData save, PlaceholderLibrary library)
        {
            var shown = Shown(library);
            return shown.Find(p => p.id == (save.selectedPet ?? "") && PetRules.Owns(save, p)) ?? shown.Find(p => p.id == "");
        }

        public static string NextOwned(SaveData save, PlaceholderLibrary library)
        {
            var owned = Shown(library).Where(p => PetRules.Owns(save, p)).ToList();
            if (owned.Count == 0) return "";
            return owned[(owned.IndexOf(Selected(save, library)) + 1) % owned.Count].id;
        }

        public static float Glow(PetConfig cfg, PetEntry pet, int form, int level) =>
            (FormOf(pet, form)?.glow ?? 0f) + cfg.glowPerLevel * (level - 1);
    }
}
