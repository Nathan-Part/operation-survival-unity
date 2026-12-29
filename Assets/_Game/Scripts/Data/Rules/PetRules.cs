using System.Collections.Generic;
using Game.Data.Save;
using UnityEngine;

namespace Game.Data.Rules
{
    /// Règles des familiers : niveaux, achat, choix, évolution. Aucune dépendance à la scène.
    public static class PetRules
    {
        /// Clé dans la sauvegarde : la Créature a un identifiant vide.
        public static string Key(string id) => string.IsNullOrEmpty(id) ? "creature" : id;

        /// Progression en lecture seule : un familier jamais joué ne crée pas d'entrée.
        public static PetProgress Of(SaveData save, string id) =>
            save.pets != null && save.pets.TryGetValue(Key(id), out var p) && p != null ? p : new PetProgress();

        static PetProgress Edit(SaveData save, string id)
        {
            if (save.pets == null) save.pets = new Dictionary<string, PetProgress>();
            if (!save.pets.TryGetValue(Key(id), out var p) || p == null) save.pets[Key(id)] = p = new PetProgress();
            return p;
        }

        // --- Niveaux
        public static int XpFor(PetConfig cfg, int level) => cfg.xpPerLevel * (level - 1) * level / 2;

        public static int Level(PetConfig cfg, int xp)
        {
            int level = 1;
            while (level < cfg.maxLevel && xp >= XpFor(cfg, level + 1)) level++;
            return level;
        }

        /// Avancement dans le niveau en cours : expérience gagnée et nécessaire (0 et 0 au niveau maximum).
        public static (int have, int need) Step(PetConfig cfg, int xp)
        {
            int level = Level(cfg, xp);
            return level >= cfg.maxLevel ? (0, 0) : (xp - XpFor(cfg, level), cfg.xpPerLevel * level);
        }

        public static float BiteMult(PetConfig cfg, int level) => 1f + cfg.bitePerLevel * (level - 1);
        public static float Health(PetConfig cfg, float start, int level) => start + cfg.healthPerLevel * (level - 1);

        public static float Seconds(PetConfig cfg, int level)
        {
            float seconds = 30f;
            foreach (var step in cfg.durations) if (level >= step.level) seconds = step.seconds;
            return seconds;
        }

        /// Ajoute de l'expérience ; vrai si le familier monte de niveau.
        public static bool AddXp(SaveData save, PetConfig cfg, string id, int amount)
        {
            if (amount <= 0) return false;
            var p = Edit(save, id);
            int before = Level(cfg, p.xp);
            p.xp = Mathf.Min(p.xp + amount, XpFor(cfg, cfg.maxLevel));
            return Level(cfg, p.xp) > before;
        }

        public static void CountKill(SaveData save, string id, bool byPet) { var p = Edit(save, id); p.killsWith++; if (byPet) p.killsBy++; }
        public static void CountWave(SaveData save, string id) => Edit(save, id).waves++;
        public static void CountBoss(SaveData save, string id) => Edit(save, id).bosses++;

        // --- Achat et choix
        public static bool Owns(SaveData save, PetEntry pet) => pet != null && (pet.price <= 0 || Of(save, pet.id).owned);

        public static bool Buy(SaveData save, PetEntry pet)
        {
            if (save == null || pet == null || Owns(save, pet) || save.money < pet.price) return false;
            save.money -= pet.price;
            Edit(save, pet.id).owned = true;
            return true;
        }

        public static bool Select(SaveData save, PetEntry pet)
        {
            if (save == null || !Owns(save, pet)) return false;
            save.selectedPet = pet.id;
            return true;
        }

        // --- Formes
        public static int Form(SaveData save, PetEntry pet) => Mathf.Clamp(Of(save, pet.id).form, 1, Mathf.Max(1, pet.forms.Length));

        /// Forme affichée : la plus haute, ou une ancienne remise par le joueur.
        public static int Look(SaveData save, PetEntry pet)
        {
            int form = Form(save, pet), look = Of(save, pet.id).look;
            return look >= 1 && look < form ? look : form;
        }

        public static bool SetLook(SaveData save, PetEntry pet, int look)
        {
            int form = Form(save, pet);
            if (!Owns(save, pet) || look < 1 || look > form) return false;
            Edit(save, pet.id).look = look == form ? 0 : look;
            return true;
        }

        public static bool Has(SaveData save, PetEntry pet, PetPower power)
        {
            for (int i = 0; i < Form(save, pet) && i < pet.forms.Length; i++) if (pet.forms[i].power == power) return true;
            return false;
        }

        /// Forme suivante à gagner, null si toutes sont obtenues.
        public static PetForm Next(SaveData save, PetEntry pet) => Form(save, pet) < pet.forms.Length ? pet.forms[Form(save, pet)] : null;

        public static int MissionDone(SaveData save, PetEntry pet, PetForm form)
        {
            var p = Of(save, pet.id);
            int done = form.mission switch
            {
                PetMission.KillsByPet => p.killsBy,
                PetMission.KillsWithPet => p.killsWith,
                PetMission.WavesWithPet => p.waves,
                PetMission.BossesWithPet => p.bosses,
                _ => form.missionCount,
            };
            return Mathf.Min(done, form.missionCount);
        }

        public static bool CanEvolve(SaveData save, PetConfig cfg, PetEntry pet)
        {
            var next = pet != null && Owns(save, pet) ? Next(save, pet) : null;
            return next != null && Level(cfg, Of(save, pet.id).xp) >= next.level
                && MissionDone(save, pet, next) >= next.missionCount && save.money >= next.price;
        }

        public static bool Evolve(SaveData save, PetConfig cfg, PetEntry pet)
        {
            if (!CanEvolve(save, cfg, pet)) return false;
            var next = Next(save, pet);
            int form = Form(save, pet) + 1;
            save.money -= next.price;
            var p = Edit(save, pet.id);
            p.form = form; p.look = 0;
            return true;
        }
    }
}
