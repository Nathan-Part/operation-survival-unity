using UnityEngine;

namespace Game.Runtime
{
    /// Choc voiture contre ennemi, règles pures : poids, projection, vitesse perdue, temps au sol, force ressentie.
    /// Les dégâts restent dans VehicleRules.RamDamage.
    public static class ImpactRules
    {
        public const float Gravity = 14f;        // m/s² : retombe un peu plus vite que nature, plus lisible
        public const float SlideFriction = 12f;  // m/s² perdus en glissant au sol
        public const float HeavyWeight = 2f;     // à partir de là, l'ennemi ne décolle pas
        const float TopSpeed = CarModel.MaxSpeed;

        /// Le poids suit le volume (échelle au cube, déjà dans les données) : 1 pour un ennemi courant,
        /// 2,4 pour le Tank, 3,4 pour le Juggernaut, 6,9 pour le Boss.
        public static float Weight(float scale) => scale <= 0f ? 1f : Mathf.Max(1f, scale * scale * scale);
        public static bool IsHeavy(float weight) => weight >= HeavyWeight;

        /// Vitesse donnée à l'ennemi. travel : sens de déplacement réel (marche arrière comprise), à plat et normé.
        /// offset : côté touché, de -1 (bord gauche du sens de marche) à 1 (bord droit).
        /// survivor : toujours poussé d'un côté, pour quitter le passage.
        public static Vector3 Launch(Vector3 travel, float speed, float offset, float weight, bool survivor)
        {
            speed = Mathf.Abs(speed);
            if (speed < VehicleRules.MinRamSpeed) return Vector3.zero;
            weight = Mathf.Max(1f, weight);
            offset = Mathf.Clamp(offset, -1f, 1f);
            float side = offset * speed * 0.45f;
            if (survivor && Mathf.Abs(side) < 3f) side = offset < 0f ? -3f : 3f;
            var right = Vector3.Cross(Vector3.up, travel);
            var velocity = (travel * (speed * (1f - 0.35f * Mathf.Abs(offset))) + right * side) / weight;
            if (!IsHeavy(weight)) velocity.y = Mathf.Clamp(speed * 0.25f, 1.2f, 4.5f) / weight;
            return velocity;
        }

        /// Vitesse d'un corps soufflé par une explosion, à l'opposé du centre et plus forte près de lui. fallback : si le centre est sur lui.
        public static Vector3 BlastLaunch(Vector3 centre, Vector3 at, float radius, Vector3 fallback)
        {
            var away = at - centre; away.y = 0f;
            float near = 1f - Mathf.Clamp01(away.magnitude / Mathf.Max(0.1f, radius));
            var way = away.sqrMagnitude > 0.01f ? away.normalized : new Vector3(fallback.x, 0f, fallback.z).normalized;
            return way * Mathf.Lerp(3f, 7.5f, near) + Vector3.up * Mathf.Lerp(2.6f, 4.3f, near);
        }

        /// Part de vitesse perdue par la voiture : 12 % contre un ennemi courant, 75 % au plus.
        public static float SpeedLost(float weight) => Mathf.Min(0.75f, 0.12f * Mathf.Pow(Mathf.Max(1f, weight), 1.2f));

        /// Vitesse maximale tant qu'un lourd est encore devant : la voiture le pousse, elle ne le traverse pas.
        public static float PushSpeed(float weight) => IsHeavy(weight) ? TopSpeed / weight : float.PositiveInfinity;

        public static float DownSeconds(float speed) =>
            Mathf.Lerp(0.5f, 1.3f, Mathf.InverseLerp(VehicleRules.MinRamSpeed, TopSpeed, Mathf.Abs(speed)));

        /// Force ressentie (bruit, secousse), de 0 à 1.
        public static float Force(float speed, float weight)
        {
            speed = Mathf.Abs(speed);
            if (speed < VehicleRules.MinRamSpeed) return 0f;
            return Mathf.Clamp01(0.25f + 0.55f * speed / TopSpeed + (IsHeavy(weight) ? 0.2f : 0f));
        }
    }

    /// Secousse de caméra : brève, faible, et jamais cumulée quand on percute un groupe.
    public class ImpactShake
    {
        public const float MaxDegrees = 1.1f, Seconds = 0.28f, Pause = 0.4f;
        float start = float.NegativeInfinity, strength;

        public bool Hit(float force, float now)
        {
            if (force <= 0f || now < start + Pause) return false;
            start = now;
            strength = Mathf.Clamp01(force) * MaxDegrees;
            return true;
        }

        /// Tangage en degrés à cet instant.
        public float Sample(float now)
        {
            float k = (now - start) / Seconds;
            return k < 0f || k >= 1f ? 0f : strength * (1f - k) * (1f - k) * Mathf.Cos(k * Mathf.PI * 3f);
        }
    }
}
