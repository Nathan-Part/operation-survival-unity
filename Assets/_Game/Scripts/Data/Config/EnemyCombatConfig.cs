using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class EnemyBaseStats
    {
        public float hp; public float walkSpeed; public float runSpeed; public float radius;
        public float turnSpeed; public float shootRange; public float fireCooldown; public float accuracy;
        public float damage; public float burstGap; public float detectRadius; public float loseRadius;
        public float loseTime; public float meleeRange; public float meleeDamage; public float meleeCooldown;
    }

    [Serializable]
    public class HitZoneSettings
    {
        public float headAboveY;
        public int headDamage;
        public int torsoDamage;
        public float legsBelowY;
        public int legsDamage;
    }

    /// Frappe au sol : déclenchée si le joueur est à moins de triggerRange, zone annoncée pendant windup, dégâts dans radius sauf au-dessus de jumpHeight.
    [Serializable]
    public class SlamSettings { public float cooldown; public float firstDelay; public float triggerRange; public float windup; public float recover; public float radius; public float damage; public float jumpHeight = 0.7f; }

    /// Roulade de côté quand une balle le touche : au plus un essai par cooldown, réussi avec la probabilité chance.
    [Serializable]
    public class RollSettings { public float chance = 0.25f; public float cooldown = 6f; public float minRange = 5f; public float distance = 2.6f; public float seconds = 0.9f; }

    /// Le Sniper se couche pour recharger après `volleys` tirs, si le joueur est à plus de minRange.
    [Serializable]
    public class ProneReloadSettings { public int volleys = 5; public float minRange = 14f; public float seconds = 3.5f; }

    /// Coups de poing du Tank : le poing part, touche après windup, et blesse si le joueur est encore à portée et devant.
    [Serializable]
    public class PunchSettings { public float cooldown = 1.65f; public float windup = 0.55f; public float reach = 2.95f; public float halfAngle = 70f; }

    /// Bloc lancé par le Tank quand il voit le joueur sans pouvoir l'atteindre (toit, véhicule volant) depuis `stuck` s. cooldown 0 = jamais.
    [Serializable]
    public class RockSettings { public float stuck = 2.5f; public float cooldown = 4f; public float maxRange = 14f; public float flight = 1f; public float radius = 1.6f; public float damage = 18f; }

    [CreateAssetMenu(menuName = "Game/Config/Enemy Combat Config", fileName = "EnemyCombatConfig")]
    public class EnemyCombatConfig : ScriptableObject
    {
        public EnemyBaseStats baseStats;
        public HitZoneSettings hitZones;
        public int vipMoneyMult;
        public int vipMinWave;
        public string[] vipExcludedTypes = Array.Empty<string>();
        public int bossKillBonus;
        public SlamSettings bossSlam = new SlamSettings { cooldown = 12f, firstDelay = 5f, triggerRange = 4.5f, windup = 1.5f, recover = 1.1f, radius = 4.2f, damage = 25f };
        public SlamSettings juggernautSlam = new SlamSettings { cooldown = 14f, firstDelay = 6f, triggerRange = 3f, windup = 1.6f, recover = 1.1f, radius = 3.2f, damage = 18f };
        public RollSettings dodgeRoll = new RollSettings();
        public ProneReloadSettings sniperReload = new ProneReloadSettings();
        public PunchSettings tankPunch = new PunchSettings();
        public RockSettings tankRock = new RockSettings();
    }
}
