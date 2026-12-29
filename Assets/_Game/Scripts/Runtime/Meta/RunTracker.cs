using System;
using Game.Data;
using Game.Data.Rules;
using UnityEngine;

namespace Game.Runtime
{
    /// Suivi d'une partie (Lot 6) : alimente `RunStats` à partir des events de
    /// `WaveManager`, évalue succès/contrats à chaque event et notifie les
    /// passages de niveau. Émet des toasts consommés par `HudToasts` — les
    /// annonces de combat (BLOQUÉ!/VIP/mêlée...) restent sur `CalloutEvents`.
    ///
    /// Contrats "wave" (ex. wave5/wave10, web #62) : `DailyContractRules.Advance`
    /// ne renvoie que le DERNIER contrat franchi si un seul appel fait franchir
    /// simultanément plusieurs seuils du même type (limite connue, tâche 21).
    /// `WaveManager.WaveCleared` étant levé une fois par vague nettoyée, dans
    /// l'ordre (jamais de saut de numéro), on avance le contrat "wave" de +1 à
    /// chaque event plutôt qu'en valeur absolue : un seul seuil peut alors être
    /// franchi par appel, donc wave5 et wave10 ne peuvent jamais se marquer
    /// "done" dans le même appel — aucun signal de complétion n'est perdu.
    public class RunTracker : MonoBehaviour
    {
        public event Action<string> Toast;

        MetaProgress meta;
        GameDatabase db;
        WaveManager waves;
        WeaponController weapon;
        PlayerMelee melee;
        RunStats run;
        readonly RunFeats feats = new RunFeats();
        PlayerHealth health;
        Vector3 lastPosition;
        float distance;
        int lastLevel;
        float waveStartTime;
        bool training;
        int paidWave; // dernière vague payée : la rejouer ne paie pas deux fois
        readonly System.Collections.Generic.HashSet<EnemyHealth> paidBosses = new System.Collections.Generic.HashSet<EnemyHealth>();

        /// Snapshot en lecture seule des stats de la run en cours — consommé par GameOverScreen
        /// (Phase 5.1, 2026-07-09). `run` reste un champ privé, ceci n'expose qu'une copie (struct).
        public RunStats CurrentStats => run;

        public void Init(MetaProgress meta, GameDatabase db, WaveManager waves, WeaponController weapon, PlayerMelee melee = null, PlayerHealth health = null, bool training = false)
        {
            this.training = training;
            this.meta = meta;
            this.db = db;
            this.waves = waves;
            this.weapon = weapon;
            this.melee = melee;
            this.health = health;
            lastPosition = transform.position;
            lastLevel = meta.Level;
            waveStartTime = Time.time;

            var now = DateTime.Now;
            DailyContractRules.EnsureToday(meta.Data.daily,
                DailyContractRules.SeedFor(now.Year, now.Month, now.Day), db.contracts);

            waves.EnemyKilled += OnKill;
            waves.WaveCleared += OnWaveCleared;
            waves.WaveStarted += OnWaveStarted;
            if (melee != null) melee.MeleeKill += OnMeleeKill;
            if (health != null) health.HealthLost += feats.Hurt;
            ExplosiveBarrel.Chained += OnBarrelChained;
            if (weapon != null)
            {
                weapon.ReloadingChanged += OnReloading;
                weapon.Fired += OnFired;
                weapon.HitConfirmed += OnHitConfirmed;
            }
        }

        void OnDestroy()
        {
            if (melee != null) melee.MeleeKill -= OnMeleeKill;
            if (health != null) health.HealthLost -= feats.Hurt;
            ExplosiveBarrel.Chained -= OnBarrelChained;
            if (weapon != null)
            {
                weapon.ReloadingChanged -= OnReloading;
                weapon.Fired -= OnFired;
                weapon.HitConfirmed -= OnHitConfirmed;
            }
            if (waves == null) return;
            waves.EnemyKilled -= OnKill;
            waves.WaveCleared -= OnWaveCleared;
            waves.WaveStarted -= OnWaveStarted;
        }

        void OnKill(EnemyHealth enemy, int money)
        {
            run.runKills++;
            bool head = enemy != null && enemy.LastHitHead;
            if (head) run.runHeadshots++;
            AdvanceContract("kills", 1);
            if (!training && enemy != null && enemy.Data != null && enemy.Data.id == "boss" && paidBosses.Add(enemy)) BossBeaten();
            if (head) AdvanceContract("headshots", 1);
            run.combo = Mathf.Max(run.combo, waves.BestComboThisRun);
            feats.Killed(ref run, waves.AliveCount == 0, health != null && health.MaxHealth > 0f ? health.Health / health.MaxHealth : 1f);
            run.score = waves.Money; // simplification déjà en place (voir doc RunStats.score)
            CheckAchievements();
            CheckLevelUp();
        }

        /// Boss battu hors entraînement : son bonus, et un pack par jour.
        void BossBeaten()
        {
            Pay(db.economyConfig != null ? db.economyConfig.bossKillBonus : 0, "BOSS VAINCU");
            if (PackCatalog.Config == null || !PackRules.BossBeaten(meta.Data, PackCatalog.Config, PackCatalog.Today)) return;
            meta.Persist();
            Toast?.Invoke("PACK COMMANDO GAGNÉ ! OUVRE-LE DANS LA BOUTIQUE");
        }

        void Pay(int amount, string reason)
        {
            if (amount <= 0) return;
            meta.Data.money += amount;
            meta.Data.lifetime.moneyEarned += amount;
            waves.AddBonusMoney(amount); // compté dans les gains de la partie
            meta.Persist();
            Toast?.Invoke($"{reason} +{amount} CR");
        }

        /// Coup de mêlée fatal (web #45) : distinct de OnKill (déjà déclenché en cascade
        /// via WaveManager.EnemyKilled pour "kills"/"headshots") pour alimenter le contrat
        /// "melee" (melee15/melee5, unity-spec/contracts.json), sinon jamais complétable.
        void OnMeleeKill()
        {
            AdvanceContract("melee", 1);
            if (melee == null || !melee.LastKillStealth) return;
            run.stealthKills++; // web #168
            CheckAchievements();
        }

        void OnReloading(bool started) { if (started) feats.Reloaded(); }
        void OnBarrelChained() { run.barrelChains++; CheckAchievements(); }

        /// Distance parcourue au sol (web #163/#185), sauts de position (réapparition) exclus.
        void Update()
        {
            if (meta == null || meta.Data == null) return;
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            if (Vehicle.Occupied != null) return; // la distance compte les pas, pas les kilomètres au volant
            delta.y = 0f;
            float step = delta.magnitude;
            if (step <= 0f || step > 3f) return;
            distance += step;
            run.runDistance = Mathf.FloorToInt(distance);
            meta.Data.lifetime.distance += step;
        }

        // Écran de fin de partie riche (Phase 5.1) : précision (shotsFired/shotsHit) et meilleur
        // coup (distance du tir confirmé le plus loin) — aucune de ces 2 valeurs n'était trackée
        // avant cette session (RunTracker.Init prenait déjà `weapon` en paramètre mais ne l'utilisait
        // jamais, champ mort).
        void OnFired() { run.shotsFired++; feats.Shot(); }

        void OnHitConfirmed(HitZone zone, bool killed, EnemyHealth target)
        {
            if (Vehicle.Occupied != null) return; // tirs et chocs d'un véhicule : hors précision du joueur
            run.shotsHit++;
            if (weapon == null || target == null) return;
            float distance = Vector3.Distance(weapon.transform.position, target.transform.position);
            if (distance > run.bestHitDistance) run.bestHitDistance = distance;
        }

        void OnWaveStarted(int wave) { waveStartTime = Time.time; feats.WaveStarted(); }

        void OnWaveCleared(int wave)
        {
            run.wave = wave;
            if (!training && wave > paidWave && db.economyConfig != null)
            {
                paidWave = wave;
                Pay(EconomyRules.WaveBonus(db.economyConfig.perWaveMoney, wave, GameContext.Instance != null ? GameContext.Instance.Difficulty.moneyMult : 1f), $"VAGUE {wave} TERMINÉE");
            }
            float duration = Time.time - waveStartTime;
            if (duration > 0f && (run.fastestWaveSeconds <= 0f || duration < run.fastestWaveSeconds))
                run.fastestWaveSeconds = duration;
            if (feats.WaveCleared(ref run, duration, health != null ? health.Health : 0f)) meta.Data.lifetime.perfectWaves++;
            AdvanceContract("wave", 1); // +1 par vague nettoyée : jamais plus d'un seuil franchi par appel (voir doc de classe)
            CheckAchievements();
            CheckLevelUp();
        }

        void AdvanceContract(string type, int amount)
        {
            var done = DailyContractRules.Advance(meta.Data.daily, db.contracts, type, amount);
            if (done == null) return;
            meta.Data.money += done.reward;
            run.contractsDone++;
            meta.Persist();
            Toast?.Invoke($"CONTRAT TERMINÉ +{done.reward}$");
        }

        /// Équipement légendaire (web #195/#199) : arme choisie, et casque + costume portés ensemble.
        void RefreshLegendaryFlags()
        {
            run.legendaryWeapon = Array.Exists(db.weapons, w => w != null && w.id == meta.Data.selectedWeapon && w.rarity == Rarity.Legendary);
            run.legendaryCosmetics = Worn("helmet") && Worn("costume");
            bool Worn(string slot) => meta.Data.equipped.TryGetValue(slot, out string id)
                && Array.Exists(db.accessories, a => a != null && a.id == id && a.rarity == Rarity.Legendary);
        }

        void CheckAchievements()
        {
            RefreshLegendaryFlags();
            foreach (var a in db.achievements)
            {
                if (a == null || meta.Data.unlockedAchievements.Contains(a.id)) continue;
                if (!AchievementRules.IsUnlocked(a, run, meta.Data)) continue;
                meta.Data.unlockedAchievements.Add(a.id);
                meta.Persist();
                Toast?.Invoke($"SUCCÈS : {a.displayName}");
            }
        }

        void CheckLevelUp()
        {
            int lvl = meta.Level;
            if (lvl <= lastLevel) return;
            lastLevel = lvl;
            Toast?.Invoke($"NIVEAU {lvl} — {RankRules.TitleFor(lvl)}");
        }
    }
}
