using UnityEngine;

namespace Game.Runtime
{
    /// Règles de l'EXOSUIT MK-II, sans scène : autonomie, canon qui surchauffe, coup de poing.
    public class ExosuitModel
    {
        public const float Seconds = 25f;          // autonomie, comptée seulement aux commandes
        public const float WaitSeconds = 20f;      // repart si personne ne monte
        public const float MoveSpeed = 3.6f;       // entre la marche (2,4) et la course (5,4) du joueur

        public const float CannonInterval = 0.4f;
        public const float CannonVehicleMult = 3f; // contre les véhicules, en balles de fusil ; dégâts aux ennemis : StreakPower
        public const float CannonRange = 70f;
        public const float HeatPerShot = 0.08f;    // une douzaine de coups, soit 5 s
        public const float CoolingPerSecond = 0.35f;
        public const float ResumeHeat = 0.3f;

        public const float PunchReach = 2.8f;
        public const float PunchInterval = 1.4f;

        float shotWait, punchWait;

        public float TimeLeft { get; private set; } = Seconds;
        public float Heat { get; private set; }
        public bool Overheated { get; private set; }
        public bool Expired => TimeLeft <= 0f;
        public bool PunchReady => punchWait <= 0f;

        public void Tick(float dt)
        {
            TimeLeft = Mathf.Max(0f, TimeLeft - dt);
            shotWait -= dt;
            punchWait -= dt;
            Heat = Mathf.Max(0f, Heat - CoolingPerSecond * dt);
            if (Overheated && Heat <= ResumeHeat) Overheated = false;
        }

        public bool TryFire()
        {
            if (Overheated || Expired || shotWait > 0f) return false;
            shotWait = CannonInterval;
            Heat = Mathf.Min(1f, Heat + HeatPerShot + CoolingPerSecond * CannonInterval); // refroidit seulement entre les rafales
            if (Heat >= 1f) Overheated = true;
            return true;
        }

        public bool TryPunch()
        {
            if (Expired || punchWait > 0f) return false;
            punchWait = PunchInterval;
            return true;
        }

        /// Un seul robot par vague, jamais sur une autre monture ni une fois mort. Null si l'appel est permis.
        public static string Refusal(bool alive, bool busy, bool present, int wave, int lastWave)
        {
            if (!alive) return "";
            if (busy) return "Impossible pour l'instant";
            if (present) return "Un robot est déjà là";
            return wave == lastWave ? "Un seul robot par vague" : null;
        }
    }
}
