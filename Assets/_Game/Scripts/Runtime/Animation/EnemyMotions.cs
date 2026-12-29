using System;
using System.Collections.Generic;

namespace Game.Runtime
{
    /// Quels mouvements pour quel ennemi (clés de MotionLibrary). Tout est facultatif : une clé sans clip laisse le mouvement commun.
    public class EnemyMotions
    {
        public string walk, run, guard, aim, entrance;
        public string[] attacks = Array.Empty<string>();
        public string[] deaths = CommonDeaths;
        /// Massif : il ne bronche pas sous les balles.
        public bool heavy;
        /// L'arme se tient d'une main, l'autre bras suit le mouvement (bouclier).
        public bool oneHanded;

        /// Instant du clip où le poing touche (s).
        public static float Contact(string key) => key == "hook" ? 0.2f : key == "uppercut" ? 0.3f : key == "hammer" ? 0.57f : 0f;

        public const string Shock = "shock", Dazed = "dazed", RiseFront = "rise_front", RiseBack = "rise_back",
            Parry = "parry", Throw = "pitch", Heal = "heal", Order = "order", HitHead = "hit_face", Kneel = "kneel_aim",
            Flight = "death_blast", ShockDeath = "death_shock";
        /// Instant du clip d'envol où le dos touche le sol (s).
        public const float FlightLanding = 0.63f;
        public static readonly string[] BodyHits = { "hit_chest", "hit_waist" };
        public static readonly string[] CommonDeaths = { "death_back", "death_front", "death_drop", "death_blown" };
        public static readonly string[] GroundDeaths = { "death_back", "death_front", "death_drop" };
        /// Soufflé sans être projeté (trop de corps en l'air à la fois).
        public static readonly string[] BlastDeaths = { "death_blown" };

        public static EnemyMotions For(string enemyId)
        {
            switch (enemyId)
            {
                case "toxic": return new EnemyMotions { walk = "rifle_walk", run = "rifle_run", deaths = new[] { "death_belly" } };
                case "sniper": return new EnemyMotions { aim = Kneel };
                case "rusher": return new EnemyMotions { run = "lean_run", attacks = new[] { "kick" } };
                case "berserker": return new EnemyMotions { run = "fast_run", attacks = new[] { "hook", "uppercut" } };
                case "bomber": return new EnemyMotions { run = "mad_run", deaths = BlastDeaths };
                case "juggernaut": return new EnemyMotions { walk = "heavy_walk", run = "heavy_walk", attacks = new[] { "hammer" }, deaths = GroundDeaths, heavy = true };
                case "tank": return new EnemyMotions { walk = "heavy_walk", run = "heavy_walk", attacks = new[] { "hammer", "hook", "uppercut" }, deaths = GroundDeaths, heavy = true };
                case "shielder": return new EnemyMotions { guard = "guard", oneHanded = true };
                case "ghost": return new EnemyMotions { walk = "sneak", run = "sneak" };
                case "boss": return new EnemyMotions { walk = "strut", run = "strut", entrance = "roar", deaths = new[] { "death_slow" }, heavy = true };
                case "grenadier": case "medic": case "commander": return new EnemyMotions();
                default: return new EnemyMotions { walk = "rifle_walk", run = "rifle_run" }; // shooter, stunner, cryo, générique
            }
        }

        /// Première clé jouable à partir d'un tirage au sort ; null si aucune ne convient (clip commun).
        public static string Pick(IReadOnlyList<string> keys, float roll, Func<string, bool> usable)
        {
            if (keys == null || keys.Count == 0) return null;
            int first = Math.Min(keys.Count - 1, (int)(Math.Max(0f, roll) * keys.Count));
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[(first + i) % keys.Count];
                if (usable(key)) return key;
            }
            return null;
        }

        /// Durée d'un coup : calée sur la cadence de frappe, un geste long s'étale sur plusieurs coups.
        public static float StrikeSeconds(float clipLength, float cooldown)
        {
            if (cooldown <= 0f) return clipLength;
            int beats = Math.Max(1, (int)Math.Round(clipLength / cooldown));
            return beats * cooldown;
        }
    }
}
