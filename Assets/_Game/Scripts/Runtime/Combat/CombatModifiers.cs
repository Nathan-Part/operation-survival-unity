namespace Game.Runtime
{
    /// Modificateurs de dégâts du web : adrénaline (#134, PV ≤ 25 % → ×1.2), précision (viser sans
    /// bouger → ×1.3), long shot (#, ≥ 30 m → +25$/+10 XP). SOLO-ONLY pour l'équilibrage PvP (phase 6).
    public static class CombatModifiers
    {
        public const float AdrenalineThreshold = 0.25f, AdrenalineMult = 1.2f, PrecisionMult = 1.3f, LongShotDist = 30f;
        public const int LongShotMoney = 25, LongShotXp = 10;
        public static bool IsAdrenaline(float hp, float maxHp) => maxHp > 0f && hp / maxHp <= AdrenalineThreshold;
        public static float DamageMult(bool adrenaline, bool precision) =>
            (adrenaline ? AdrenalineMult : 1f) * (precision ? PrecisionMult : 1f);
        /// Dispersion au mouvement (web #92) : ×1.5 en marchant, ×2.5 en courant ; viser ou « Visée stable » l'annule.
        public static float MoveSpread(bool aiming, bool moving, bool running, bool steady) =>
            aiming || steady || !moving ? 1f : running ? 2.5f : 1.5f;
        const float SpreadPerUnit = 0.011f; // web : (sp-1)×0.022 en NDC, soit la moitié en coordonnées d'écran Unity
        public static float SpreadRadius(float moveSpread) => (moveSpread - 1f) * SpreadPerUnit;

        /// Ricochet (web #101) : une balle qui rate et touche un mur peut rebondir vers un ennemi proche.
        public const float RicochetChance = 0.2f, RicochetDamageMult = 0.4f, RicochetRange = 15f, RicochetMinDot = 0.85f;
        public static bool InRicochetCone(UnityEngine.Vector3 from, UnityEngine.Vector3 reflected, UnityEngine.Vector3 target)
        {
            var to = target - from; to.y = 0f; reflected.y = 0f;
            float dist = to.magnitude;
            return dist > 0.01f && dist <= RicochetRange && UnityEngine.Vector3.Dot(to / dist, reflected.normalized) >= RicochetMinDot;
        }

        public static bool IsLongShot(float dist) => dist >= LongShotDist;
    }
}
