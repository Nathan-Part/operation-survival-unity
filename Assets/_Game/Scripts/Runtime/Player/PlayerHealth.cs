using System;
using Game.Data;
using Game.Data.Rules;
using UnityEngine;

namespace Game.Runtime
{
    public class PlayerHealth : MonoBehaviour
    {
        // Playtest Phase 5.1 (2026-07-09) : valeur reelle web (REGEN_DELAY, main.js:3524) — remplace
        // le TODO(spec-web) (3f par defaut, deux fois trop court, contribuait au ressenti "on meurt
        // trop vite"). regenRate (ligne ~36, StatFormulas.RegenRate) etait deja correctement derive
        // de character.baseRegen + upgrades, PAS une valeur en dur a corriger.
        [SerializeField] float regenDelaySeconds = 6f;

        public Func<float> timeSource = () => Time.time; // seam de test (assembly de tests séparé)

        float regenRate;
        float lastDamageTime = float.NegativeInfinity;
        float invulnerableUntil = float.NegativeInfinity;
        int secondWindRemaining;
        float secondWindInvulnSeconds;
        FallDamageSettings fallDamage;

        public float Health { get; private set; }
        public float MaxHealth { get; private set; }

        /// Posé par une monture blindée (robot) : encaisse toute attaque à la place du joueur ; ni soin ni régénération pendant ce temps.
        [NonSerialized] public Action<float> Armor;

        [System.NonSerialized] public ShieldModel shield; // objet plain C# (pas de MonoBehaviour/ScriptableObject), posé en code
        public float incomingMult = 1f;      // killstreak ×0.5, kevlar ×0.7, difficulté (posé par les autres systèmes)
        [NonSerialized] public bool invincible; // mode développeur
        [NonSerialized] public float petGuard = 1f; // familier Rempart à côté : la meilleure des deux protections compte
        [NonSerialized] public float resistance; // personnage et tenue : part des dégâts en moins, en plus des protections
        public bool hardcore;                // posé au Lot 7 (gèle régén PV + bouclier)

        public event Action<float, float> HealthChanged;
        public event Action Died;
        public event Action<float, Vector3> DamagedFrom; // dégâts subis + position monde de l'attaquant (indicateurs directionnels)
        public event Action<float> Attacked;               // attaque reçue, avant bouclier et réductions (la carrosserie encaisse aussi)
        public event Action<float> HealthLost;            // PV réellement perdus (hors bouclier et dernier souffle, web dmgThisWave)
        public event Action SecondWind;                   // « dernier souffle » : flash de soin HUD

        public void Init(CharacterData character, MovementConfig movement, int healthUpgradeLevel = 0, int regenUpgradeLevel = 0,
            float bonusHealth = 0f, float bonusRegen = 0f)
        {
            MaxHealth = StatFormulas.MaxHealth(character.baseHealth, healthUpgradeLevel, bonusHealth);
            regenRate = StatFormulas.RegenRate(character.baseRegen, regenUpgradeLevel, bonusRegen);
            Health = MaxHealth;
            secondWindRemaining = movement.secondWindUsesPerRun;
            secondWindInvulnSeconds = movement.secondWindInvulnSeconds;
            fallDamage = movement.fallDamage;
            HealthChanged?.Invoke(Health, MaxHealth);
        }

        /// Power-up « Second souffle ravivé » (web #181) : réarme le dernier souffle.
        public void RefillSecondWind(int uses = 1) => secondWindRemaining = Mathf.Max(secondWindRemaining, uses);

        [NonSerialized] public float regenMult = 1f; // power-up regen_boost ×2 (web #147)

        /// Hardcore (Lot 7, T24) : pas de dernier souffle — appelé après Init une fois le mode connu.
        public void DisableSecondWind() => secondWindRemaining = 0;

        public void TakeDamage(float amount, Vector3 sourceWorldPos)
        {
            Attacked?.Invoke(amount);
            float before = Health;
            TakeDamage(amount);
            if (Health < before) DamagedFrom?.Invoke(amount, sourceWorldPos);
        }

        public void TakeDamage(float amount)
        {
            if (Armor != null) { Armor(amount); return; }
            if (invincible) return;
            float now = timeSource();
            if (amount <= 0f || Health <= 0f || now < invulnerableUntil) return;
            lastDamageTime = now;
            amount *= Mathf.Min(incomingMult, petGuard) * (1f - resistance);                                   // web: kevlar/ks/difficulté
            if (shield != null) { shield.NoteDamage(now); amount = shield.Absorb(amount); }
            if (amount <= 0f) { HealthChanged?.Invoke(Health, MaxHealth); return; } // tout absorbé
            Health -= amount;
            if (Health > 0f || secondWindRemaining <= 0) HealthLost?.Invoke(amount);
            if (Health <= 0f)
            {
                if (secondWindRemaining > 0)
                {
                    secondWindRemaining--;
                    Health = 1f;
                    invulnerableUntil = now + secondWindInvulnSeconds;
                    SecondWind?.Invoke();
                }
                else
                {
                    Health = 0f;
                    HealthChanged?.Invoke(Health, MaxHealth);
                    Died?.Invoke();
                    return;
                }
            }
            HealthChanged?.Invoke(Health, MaxHealth);
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || Health <= 0f || Armor != null) return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            HealthChanged?.Invoke(Health, MaxHealth);
        }

        public void ApplyFallDamage(float fallHeight)
        {
            if (fallDamage == null) return;
            int damage = FallDamageRule.Damage(fallHeight, fallDamage);
            if (damage > 0) TakeDamage(damage);
        }

        void Update()
        {
            if (Armor != null) return;
            shield?.Tick(timeSource(), Time.deltaTime, hardcore);
            TickRegen(Time.deltaTime);
        }

        /// Régén de vie (web : REGEN_DELAY 6 s puis regenRate PV/s) — extraite d'Update pour être
        /// testable en EditMode via le seam `timeSource` (même mécanique que le second wind).
        public void TickRegen(float deltaSeconds)
        {
            if (hardcore || Health <= 0f || Health >= MaxHealth) return; // hardcore: pas de régén PV
            if (timeSource() - lastDamageTime < regenDelaySeconds) return;
            Health = Mathf.Min(MaxHealth, Health + regenRate * regenMult * deltaSeconds);
            HealthChanged?.Invoke(Health, MaxHealth);
        }
    }
}
