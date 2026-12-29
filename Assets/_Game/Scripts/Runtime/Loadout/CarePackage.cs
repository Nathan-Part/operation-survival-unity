using UnityEngine;
namespace Game.Runtime
{
    /// Caisse de ravitaillement (web CARE_PACKAGE_*): ramassage 1.8 m, récompense aléatoire (montants : StreakPower).
    public class CarePackage : MonoBehaviour
    {
        const float PickupR = 1.8f;
        Transform player; MetaProgress meta; PlayerHealth health; int seed;
        public static CarePackage Spawn(Vector3 pos, Transform player, MetaProgress meta, PlayerHealth health, int seed, GameObject model = null)
        {
            var go = PropVisual.Create("CarePackage", pos, 0.25f, model, PrimitiveType.Cube, 0.5f);
            var p = go.AddComponent<CarePackage>(); p.player = player; p.meta = meta; p.health = health; p.seed = seed; return p;
        }
        void Update()
        {
            if (player == null) return;
            if (Vector3.Distance(transform.position, player.position) > PickupR) return;
            // récompense déterministe par seed (money par défaut ; les bundles grenades/medkit ajoutent au stock)
            var power = StreakRules.Power;
            int pick = Mathf.Abs(seed) % 3;
            if (pick == 0) { meta.Data.money += power.crateMoney; }
            else if (pick == 1) { foreach (var k in new[] { "frag", "flashbang", "smoke" }) meta.Data.consumables[k] = Bundle(k) + power.crateGrenades; }
            else { if (health != null && !health.hardcore) health.Heal(power.crateHeal); meta.Data.consumables["medkit"] = Bundle("medkit") + power.crateMedkits; } // hardcore: pas de soin de pickup
            meta.Persist(); CalloutEvents.Raise("RAVITAILLEMENT");
            Destroy(gameObject);
        }
        int Bundle(string key) => meta.Data.consumables.TryGetValue(key, out int n) ? n : 0;
    }
}
