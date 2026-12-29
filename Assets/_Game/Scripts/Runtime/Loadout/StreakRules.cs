using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Dégâts des séries de points, d'après EconomyConfig.streakPower.
    public static class StreakRules
    {
        static readonly StreakPower fallback = new StreakPower(); // hors partie (captures, tests sans base)

        public static StreakPower Power
        {
            get
            {
                return PowerOf(GameContext.Instance != null ? GameContext.Instance.database : null);
            }
        }

        /// Hors partie (boutique) : la base est donnée.
        public static StreakPower PowerOf(GameDatabase db) =>
            db != null && db.economyConfig != null && db.economyConfig.streakPower != null ? db.economyConfig.streakPower : fallback;

        /// Le plus grand entre `min` et une part des PV d'un ennemi ordinaire de la vague ; réduit contre le Boss.
        public static int Damage(EnemyHealth enemy, float share, int min = 1)
        {
            float damage = Mathf.Max(min, MeleeArc.ShareOfBaseHp(enemy, share));
            if (enemy.Data != null && enemy.Data.id == "boss") damage *= Power.bossMult;
            return Mathf.Max(1, Mathf.RoundToInt(damage));
        }
    }
}
