using System.Collections;
using UnityEngine;
namespace Game.Runtime
{
    /// Frappe aérienne (web AIRSTRIKE_*) sur le point visé (réticule). Dégâts et rayon : StreakPower.
    /// Simplification mobile assumée : le web ouvre une carte cliquable pour choisir la cible ;
    /// ici on cible au réticule (raycast écran centre). TODO Nathan : carte cliquable en phase 5.
    public static class Airstrike
    {
        const float VehicleRadius = 5f, VehicleDamage = 150f; // les véhicules gardent les valeurs du web

        /// Point visé au centre de l'écran.
        public static Vector3 AimPoint(Camera cam)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return Physics.Raycast(ray, out var hit, 200f) ? hit.point : cam.transform.position + cam.transform.forward * 20f;
        }

        public static void CallOnAim(MonoBehaviour host, Camera cam, WaveManager waves)
        {
            host.StartCoroutine(Strike(AimPoint(cam), waves));
        }
        static IEnumerator Strike(Vector3 target, WaveManager waves)
        {
            CalloutEvents.Raise("FRAPPE AÉRIENNE");
            yield return new WaitForSeconds(1f);            // délai d'arrivée
            var power = StreakRules.Power;
            Wreckable.ApplyBlast(target, VehicleRadius, VehicleDamage);
            AreaDamage.Apply(waves.Alive, target, power.strikeRadius, e => StreakRules.Damage(e, power.strikeShare, power.strikeMin));
            BlastEffect.Spawn(target + Vector3.up * 0.6f, power.strikeRadius);
        }
    }
}
