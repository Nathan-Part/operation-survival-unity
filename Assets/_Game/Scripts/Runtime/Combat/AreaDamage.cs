using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Applique des dégâts d'explosion (falloff linéaire, web: SpecialRules.ExplosionDamage)
    /// à tous les ennemis vivants dans un rayon. Renvoie le nombre de kills.
    public static class AreaDamage
    {
        public static int Apply(IReadOnlyList<EnemyHealth> enemies, Vector3 center, float radius, float damage)
        {
            Wreckable.ApplyBlast(center, radius, damage); // véhicules et voitures garées à portée
            return Apply(enemies, center, radius, _ => damage);
        }

        /// Dégâts au centre propres à chaque ennemi ; les véhicules sont à la charge de l'appelant.
        public static int Apply(IReadOnlyList<EnemyHealth> enemies, Vector3 center, float radius, System.Func<EnemyHealth, float> damage)
        {
            int killed = 0;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                int dmg = SpecialRules.ExplosionDamage(Vector3.Distance(center, e.transform.position), radius, damage(e));
                if (dmg <= 0) continue;
                e.ApplyDamage(dmg, blast: true);
                if (!e.IsDead) continue;
                killed++;
                EnemyThrow.Blast(e, center, radius);
            }
            return killed;
        }
    }
}
