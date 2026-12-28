using Game.Data;

namespace Game.Runtime
{
    /// État FSM + vitesse réelle → clip (parité web setEnemyLoco) : marche en patrouille, course en
    /// chasse, coup répété pour la mêlée, tir debout sans coup de poing pour les autres.
    /// La vitesse réelle évite de courir sur place contre un mur ou de glisser sans bouger les jambes.
    public static class EnemyLocoMap
    {
        public const float MovingSpeed = 0.25f;

        public static AnimRole RoleFor(EnemyState state, float speed, float runSpeed, bool melee, bool suppressed = false)
        {
            if (state == EnemyState.Dead) return AnimRole.Dead;
            if (suppressed) return AnimRole.Idle; // aveuglé ou EMP (web : idle)
            if (state == EnemyState.Attack) return melee ? AnimRole.Attack : AnimRole.Idle;
            if (speed < MovingSpeed) return AnimRole.Idle;
            return state == EnemyState.Chase && speed > runSpeed * 0.55f ? AnimRole.Run : AnimRole.Walk;
        }

        /// Cadence des jambes : le clip est calé sur `clipSpeed`, bornée pour rester naturelle.
        public static float LegRate(float speed, float clipSpeed) =>
            clipSpeed <= 0f ? 1f : UnityEngine.Mathf.Clamp(speed / clipSpeed, 0.6f, 1.7f);
    }
}
