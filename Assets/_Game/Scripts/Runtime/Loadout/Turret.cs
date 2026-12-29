using UnityEngine;
namespace Game.Runtime
{
    /// Tourelle auto (web TURRET_*): tire sur l'ennemi le plus proche dans 15 m toutes les 0.5 s. Dégâts et durée : StreakPower.
    public class Turret : MonoBehaviour
    {
        const float Range = 15f, FireCd = 0.5f; // web: TURRET_RANGE/FIRE_CD
        WaveManager waves; float diesAt, nextFire;
        public static Turret Deploy(Vector3 pos, WaveManager waves, GameObject model = null)
        {
            var go = PropVisual.Create("Turret", pos, 0.5f, model, PrimitiveType.Cylinder, 0.5f);
            var t = go.AddComponent<Turret>(); t.waves = waves; t.diesAt = Time.time + StreakRules.Power.turretSeconds; return t;
        }
        void Update()
        {
            if (Time.time >= diesAt) { Destroy(gameObject); return; }
            if (Time.time < nextFire) return;
            EnemyHealth best = null; float bestD = Range;
            foreach (var e in waves.Alive)
            { if (e == null || e.IsDead) continue; float d = Vector3.Distance(transform.position, e.transform.position); if (d <= bestD) { bestD = d; best = e; } }
            if (best != null) FaceTarget(best.transform.position);
            if (best != null) { best.ApplyDamage(StreakRules.Damage(best, StreakRules.Power.turretShare, StreakRules.Power.turretMin)); nextFire = Time.time + FireCd; }
        }
        void FaceTarget(Vector3 target)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
