using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Power-ups (web #34+) : effets temporisés + instantanés, ramassés sur des orbes lâchés par les
    /// ennemis (DropChance=0.12, PickupR=1.6m, durée défaut 8s). Composant unique posé sur le joueur
    /// (cf. SliceBootstrap) ; les multiplicateurs sont lus par les autres systèmes chaque frame
    /// (WeaponController, PlayerMotor, KillstreakController → PlayerHealth.incomingMult).
    /// 23 effets sur 24 agissent. money_magnet attend les orbes d'argent (purement décoratives sur le web).
    public class PowerUpRuntime : MonoBehaviour
    {
        public const float DropChance = 0.12f, PickupR = 1.6f, DefaultDuration = 8f; // web: DROP_CHANCE/PICKUP_R/durée défaut

        readonly Dictionary<string, float> until = new Dictionary<string, float>(); // id → instant d'expiration (Time.time)

        public PlayerHealth health;
        public WaveManager waves;

        public float DamageMult => Has("dmgx2") ? 2f : 1f;
        public float CooldownMult => Has("rapid") ? 1f / 1.8f : 1f;         // web: cadence × 1.8 → cooldown / 1.8
        public float MoveMult => Has(BeastForm.Id) ? 1.25f : Has("speed_boost") ? 2f : 1f; // transformé : pas de cumul
        public bool Transformed => Has(BeastForm.Id);
        public float IncomingMult => Has("kevlar") ? 0.7f : Transformed ? 0.8f : 1f;             // compose avec le ×0.5 killstreak (KillstreakController)
        public float EnemyTimeScale => Has("slowmo") ? 0.4f : 1f;          // web #42: tout l'ennemi (déplacement, tir, animation) à 40%
        public float MeleeMult => Has("berserk") ? 2f : 1f;                // web #171: couteau ×2
        public float XpMult => Has("xp_boost") ? 2f : 1f;                  // web #122
        public float RadarRangeMult => Has("radar_boost") ? 2f : 1f;       // web #179
        public float DropMult => Has("loot_master") ? 2f : 1f;             // web #188
        public int MagMult => Has("extended_mag") ? 2 : 1;                 // web #95
        public bool FullAuto => Has("full_auto");                          // web #154
        public bool Piercing => Has("piercing_rounds");                    // web #150
        public bool Explosive => Has("explosive_ammo");                    // web #123
        public bool SteadyAim => Has("steady_aim");                       // web #145
        public bool Incendiary => Has("incendiary_ammo");                 // web #152
        public float RicochetMult => Has("ricochet_boost") ? 2f : 1f;      // web #189
        public const float ExplosiveRadius = 2f;
        public const int ExplosiveDamage = 40;
        public const float LuckyChance = 0.25f, LuckyMult = 2f;            // web #153
        public bool RollLucky() => Has("lucky_shot") && Random.value < LuckyChance;
        const float VampireShare = 0.2f;                                   // web #133

        /// Vol de vie : 20 % des dégâts infligés (jamais en hardcore).
        public void OnDamageDealt(int amount)
        {
            if (amount > 0 && Has("vampire") && health != null && !health.hardcore) health.Heal(Mathf.Round(amount * VampireShare));
        }

        void Update()
        {
            if (health != null) health.regenMult = Has("regen_boost") ? 2f : 1f; // web #147
        }

        /// Refus de ramassage (transformation déjà en cours ou joueur monté) : le bonus reste au sol.
        public System.Func<string, bool> Refuses;
        public bool CanTake(string id) => Refuses == null || !Refuses(id);
        public bool IsActive(string id) => Has(id);
        public void Cancel(string id) => until.Remove(id);

        bool Has(string id) => until.TryGetValue(id, out float t) && Time.time < t;

        /// Active un effet : temporisé (stocke l'instant d'expiration) ou instantané (dispatché tout de suite,
        /// jamais stocké). Un id inconnu (les 15 power-ups de suivi) est accepté sans effet : pas de crash.
        public void Activate(string id, float duration, bool instant)
        {
            if (instant) { Instant(id); return; }
            until[id] = Time.time + (duration > 0f ? duration : DefaultDuration);
        }

        void Instant(string id)
        {
            switch (id)
            {
                case "instant_heal": if (health != null && !health.hardcore) health.Heal(40f); break;               // web: INSTANT_HEAL_AMOUNT=40 ; hardcore: pas de soin de pickup
                case "shield_orb": if (health != null && !health.hardcore) health.shield?.Refill(); break;         // web: bouclier rechargé au max ; hardcore: pas de régén bouclier
                case "nova_blast": if (waves != null) AreaDamage.Apply(waves.Alive, transform.position, 8f, 80f); break; // web: NOVA_RADIUS=8, NOVA_DAMAGE=80
                case "second_wind_refill": if (health != null && !health.hardcore) health.RefillSecondWind(); break; // web #181
            }
        }

        /// Effets actifs (id, instant d'expiration Time.time) — le HUD calcule le temps restant.
        public IEnumerable<KeyValuePair<string, float>> Active => until;
    }
}
