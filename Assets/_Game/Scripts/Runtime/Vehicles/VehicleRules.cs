using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Règles des véhicules, pures et testables : percuter un ennemi, où descendre, rester dans la zone.
    public static class VehicleRules
    {
        public const float MinRamSpeed = 5f;
        public const float DamagePerSpeed = 10f; // un ennemi de la vague 1 a environ 100 PV : tué net à 10 m/s
        public const float RamCooldown = 0.7f;
        public const float MaxExitSpeed = 3f;

        public static int RamDamage(float speed)
        {
            speed = Mathf.Abs(speed);
            return speed < MinRamSpeed ? 0 : Mathf.RoundToInt(speed * DamagePerSpeed);
        }

        // Chocs : frôler un mur ou se garer contre un trottoir n'abîme rien.
        public const float SafeShock = 6f, DamagePerShock = 14f;
        public static float ShockDamage(float lostSpeed) => Mathf.Max(0f, lostSpeed - SafeShock) * DamagePerShock;

        /// En feu : on peut sauter en roulant un peu, ou de l'hélicoptère près du sol.
        public const float BurningExitSpeed = 9f, JumpHeight = 3f;

        /// Seul un ennemi situé du côté où l'on roule est percuté (pas celui qui frappe la portière).
        public static bool IsInTheWay(Vector3 toEnemy, Vector3 velocity)
        {
            toEnemy.y = velocity.y = 0f;
            return velocity.sqrMagnitude > 0.01f && Vector3.Dot(toEnemy, velocity) > 0f;
        }

        /// Première place libre ; null si toutes sont bouchées.
        public static Vector3? PickExit(IEnumerable<Vector3> candidates, Func<Vector3, bool> isFree)
        {
            foreach (var c in candidates)
                if (isFree(c)) return c;
            return null;
        }

        /// Annule la part de vitesse qui ferait sortir de la zone (bords et plafond).
        public static Vector3 KeepInside(Vector3 position, Vector3 velocity, Bounds area)
        {
            if (position.x <= area.min.x && velocity.x < 0f || position.x >= area.max.x && velocity.x > 0f) velocity.x = 0f;
            if (position.z <= area.min.z && velocity.z < 0f || position.z >= area.max.z && velocity.z > 0f) velocity.z = 0f;
            if (position.y >= area.max.y && velocity.y > 0f) velocity.y = 0f;
            return velocity;
        }
    }
}
