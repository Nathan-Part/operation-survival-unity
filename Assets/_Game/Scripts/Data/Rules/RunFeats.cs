namespace Game.Data.Rules
{
    /// Exploits d'une partie (web main.js checkWaveCleared / grantWaveBonus / kill) : compteurs qui
    /// alimentent les succès « vague parfaite », « vague éclair », « sans recharge », « clutch »...
    /// Logique pure : RunTracker lui transmet les événements du jeu.
    public class RunFeats
    {
        public const float SpeedClearSeconds = 15f;      // web: SPEED_CLEAR_THRESHOLD
        public const float ClutchHealthFraction = 0.2f;  // web: health < maxHealth * 0.2

        int waveKills, waveShots, waveReloads;
        float waveDamage;

        public void WaveStarted() { waveKills = waveShots = waveReloads = 0; waveDamage = 0f; }
        public void Shot() => waveShots++;
        public void Reloaded() => waveReloads++;
        public void Hurt(float amount) => waveDamage += amount;

        public void Killed(ref RunStats run, bool lastEnemy, float healthFraction)
        {
            waveKills++;
            if (lastEnemy && healthFraction < ClutchHealthFraction) run.clutches++;
        }

        /// Renvoie true si la vague est parfaite (aucun PV perdu) : l'appelant tient le total à vie.
        public bool WaveCleared(ref RunStats run, float seconds, float health)
        {
            bool perfect = waveDamage <= 0f;
            run.perfectWaveStreak = perfect ? run.perfectWaveStreak + 1 : 0;
            if (seconds < SpeedClearSeconds) run.speedClears++;
            if (waveReloads == 0) run.noReloadClears++;
            if (waveKills > 0 && waveShots == 0) run.silentClear = true;
            if (health > 0f && health <= 1f) run.miracle = true; // web: health === 1
            return perfect;
        }
    }
}
