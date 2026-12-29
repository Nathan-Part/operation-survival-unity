using UnityEngine;

namespace Game.Runtime
{
    /// Armement du HX-47, sans scène : canon qui surchauffe, roquettes par salves de deux.
    public class HelicopterArms
    {
        // Canon : cadence et dégâts sous ceux du fusil de base, qui n'a pas de surchauffe mais doit recharger.
        public const float GunInterval = 0.11f;
        public const float GunDamageMult = 0.8f;   // × dégâts de zone communs : 20 au torse, 48 à la tête
        public const float GunRange = 90f;
        public const float HeatPerShot = 0.028f;   // environ 4 s de tir continu
        public const float CoolingPerSecond = 0.3f;
        public const float ResumeHeat = 0.35f;     // après surchauffe, le canon attend de redescendre là

        public const int MaxRockets = 6;
        public const int Salvo = 2;
        public const float SalvoInterval = 0.9f;
        public const float SecondsPerRocket = 5f;  // rechargement complet : 30 s
        public const float RocketDamage = 90f;     // comme un baril explosif
        public const float RocketRadius = 4f;
        public const float RocketSpeed = 38f;

        float gunWait, salvoWait, reload;

        public float Heat { get; private set; }
        public bool Overheated { get; private set; }
        public int Rockets { get; private set; } = MaxRockets;

        public void Tick(float dt)
        {
            gunWait -= dt;
            salvoWait -= dt;
            Heat = Mathf.Max(0f, Heat - CoolingPerSecond * dt);
            if (Overheated && Heat <= ResumeHeat) Overheated = false;
            if (Rockets >= MaxRockets) { reload = 0f; return; }
            reload += dt;
            if (reload >= SecondsPerRocket) { reload -= SecondsPerRocket; Rockets++; }
        }

        public bool TryFireGun()
        {
            if (Overheated || gunWait > 0f) return false;
            gunWait = GunInterval;
            Heat = Mathf.Min(1f, Heat + HeatPerShot + CoolingPerSecond * GunInterval); // le refroidissement ne compte pas pendant le tir
            if (Heat >= 1f) Overheated = true;
            return true;
        }

        /// Nombre de roquettes parties : 2, 1 s'il n'en reste qu'une, 0 si vide ou trop tôt.
        public int TryFireRockets()
        {
            if (salvoWait > 0f || Rockets == 0) return 0;
            salvoWait = SalvoInterval;
            int fired = Mathf.Min(Salvo, Rockets);
            Rockets -= fired;
            return fired;
        }
    }
}
