using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Le joueur installé sur autre chose que ses jambes : véhicule, monture, transformation…
    /// Partie commune seulement : couper et rendre les commandes à pied, suivre un siège, caméra qui tourne autour,
    /// place libre pour descendre. Ce que fait la monture (vitesse, armes, boutons) reste chez celui qui l'utilise.
    public class PlayerMount : MonoBehaviour
    {
        PlayerMotor motor;
        PlayerLook look;
        PlayerHealth health;
        WeaponController weapon;
        PlayerViewController view;
        PlayerDance dance;
        PlayerAvatar avatar;
        CharacterController body;

        float lastYaw, lastPitch;

        /// Ce qui porte le joueur (null à pied). Une seule monture à la fois, quel que soit son propriétaire.
        public Transform Mount { get; private set; }
        /// La même chose, lisible par les ennemis (la monture ne protège pas de leur vue) et par PlayerInputBridge (touches à pied coupées).
        public static Transform Carrier { get; private set; }
        /// Vrai pendant un état qui interdit toute monture (transformation) : Board refuse, rien n'est proposé.
        public bool Locked { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Carrier = null;

        void OnDestroy() { if (!ReferenceEquals(Mount, null)) Carrier = null; } // la monture a pu être détruite avant nous

        public bool IsMounted => Mount != null;
        /// Regard relatif à l'avant de la monture, en degrés ; l'appelant peut le recentrer.
        public float OrbitYaw { get; set; }
        public float OrbitPitch { get; set; }
        /// Secondes depuis le dernier mouvement du regard.
        public float IdleLook { get; private set; }
        public Camera Camera => view.playerCamera;

        /// Un seul par joueur : crée le composant ou rend celui qui existe.
        public static PlayerMount For(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon,
            PlayerViewController view, PlayerDance dance, PlayerAvatar avatar)
        {
            var mount = motor.GetComponent<PlayerMount>();
            if (mount != null) return mount;
            mount = motor.gameObject.AddComponent<PlayerMount>();
            mount.motor = motor; mount.look = look; mount.health = health; mount.weapon = weapon;
            mount.view = view; mount.dance = dance; mount.avatar = avatar;
            mount.body = motor.GetComponent<CharacterController>();
            return mount;
        }

        /// Coupe arme, déplacement et caméra à pied. Faux si le joueur est mort ou déjà installé ailleurs.
        /// showBody : garder le personnage visible (à cheval sur une monture).
        public bool Board(Transform mount, bool showBody = false)
        {
            if (IsMounted || Locked || mount == null || health.Health <= 0f) return false;
            dance?.Stop();
            Mount = Carrier = mount;
            motor.SetMoveInput(Vector2.zero, false);
            motor.enabled = false;
            body.enabled = false;
            weapon.FireHeld = weapon.AimHeld = false;
            weapon.enabled = false;
            view.AimHeld = false;
            view.enabled = false;
            avatar.SetVisible(showBody);
            if (view.viewmodel != null) view.viewmodel.SetVisible(false);
            view.playerCamera.fieldOfView = 65f;
            OrbitYaw = OrbitPitch = 0f;
            lift = -1f;
            IdleLook = 10f;
            return true;
        }

        /// Rend tout au joueur, debout au point donné (voir TryFindSpot).
        public void Alight(Vector3 at)
        {
            if (!IsMounted) return;
            Mount = Carrier = null;
            transform.position = at + Vector3.up * 0.05f;
            Physics.SyncTransforms();
            body.enabled = true;
            motor.ResetFall();
            motor.enabled = true;
            weapon.enabled = true;
            view.enabled = true;
            view.SetMode(view.Mode); // remet la caméra et les modèles comme avant
        }

        // ------------------------------------------------------------------ siège et caméra (à appeler dans LateUpdate)

        /// Place le joueur et le tourne vers l'avant de la monture.
        public void FollowSeat(Vector3 position, float yaw)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            lastYaw = transform.eulerAngles.y;
            lastPitch = look.Pitch;
        }

        /// Souris, stick et doigt passent tous par PlayerLook : relève ce qu'il a tourné depuis FollowSeat. À appeler juste avant lui.
        public void ReadLook()
        {
            float dYaw = Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y), dPitch = look.Pitch - lastPitch;
            IdleLook = Mathf.Abs(dYaw) + Mathf.Abs(dPitch) > 0.01f ? 0f : IdleLook + Time.deltaTime;
            OrbitYaw = Mathf.DeltaAngle(0f, OrbitYaw + dYaw);
            OrbitPitch = Mathf.Clamp(OrbitPitch + dPitch, -35f, 50f);
        }

        /// Ramène doucement le regard vers l'avant.
        public void RecentreLook()
        {
            float k = 1f - Mathf.Exp(-3f * Time.deltaTime);
            OrbitYaw = Mathf.Lerp(OrbitYaw, 0f, k);
            OrbitPitch = Mathf.Lerp(OrbitPitch, 0f, k);
        }

        static readonly RaycastHit[] hits = new RaycastHit[32];

        float lift; // relevé de la caméra quand il n'y a pas la place derrière ; négatif = à recalculer d'un coup

        /// Caméra derrière la monture, qui s'avance s'il y a un mur. nearest : en dessous, elle passe plutôt par-dessus
        /// (sinon elle finit dans la carrosserie).
        public void ChaseCamera(Vector3 pivot, float yaw, float tilt, float distance, float nearest = 0f)
        {
            float wanted = 0f;
            while (wanted < 50f && Clear(pivot, Quaternion.Euler(tilt + wanted + OrbitPitch, yaw + OrbitYaw, 0f) * Vector3.back, distance) < nearest) wanted += 10f;
            lift = lift < 0f ? wanted : Mathf.MoveTowards(lift, wanted, 60f * Time.deltaTime);
            var rotation = Quaternion.Euler(Mathf.Min(tilt + lift + OrbitPitch, 85f), yaw + OrbitYaw, 0f);
            var back = rotation * Vector3.back;
            Camera.transform.SetPositionAndRotation(pivot + back * Clear(pivot, back, distance), rotation);
        }

        /// Recul possible avant le premier obstacle.
        float Clear(Vector3 pivot, Vector3 back, float distance)
        {
            int count = Physics.SphereCastNonAlloc(pivot, 0.3f, back, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0f && hits[i].distance < distance && !hits[i].collider.transform.IsChildOf(Mount)
                    && hits[i].collider.GetComponentInParent<EnemyHealth>() == null) distance = hits[i].distance;
            return distance;
        }

        // ------------------------------------------------------------------ descendre

        /// Premier endroit libre : les points préférés d'abord, puis des cercles autour. Jamais dans un mur ni hors d'atteinte des ennemis.
        /// airborne : le sol est cherché loin dessous et la vue directe n'est pas exigée.
        public bool TryFindSpot(IEnumerable<Vector3> preferred, bool airborne, out Vector3 at)
        {
            var spot = VehicleRules.PickExit(Candidates(preferred), p => IsFree(p, airborne));
            at = Mount.position;
            if (spot == null) return false;
            if (GroundAt(spot.Value, airborne, out var hit)) at = hit.point;
            return true;
        }

        IEnumerable<Vector3> Candidates(IEnumerable<Vector3> preferred)
        {
            if (preferred != null) foreach (var p in preferred) yield return p;
            foreach (float radius in new[] { 2.2f, 3.2f, 4.5f, 6f })
                for (int i = 0; i < 8; i++)
                    yield return Mount.position + Quaternion.Euler(0f, Mount.eulerAngles.y - 90f + i * 45f, 0f) * Vector3.forward * radius;
        }

        bool GroundAt(Vector3 spot, bool airborne, out RaycastHit hit)
        {
            spot.y = Mount.position.y + 1.2f;
            return Cast(Mount, spot, Vector3.down, airborne ? 80f : 3f, out hit);
        }

        static readonly Collider[] overlaps = new Collider[16];

        bool IsFree(Vector3 spot, bool airborne)
        {
            if (!GroundAt(spot, airborne, out var ground) || ground.normal.y < 0.75f) return false;
            float r = body.radius + 0.03f;
            var low = ground.point + Vector3.up * (r + 0.1f);
            var high = ground.point + Vector3.up * Mathf.Max(r + 0.1f, body.height - r);
            if (Physics.OverlapCapsuleNonAlloc(low, high, r, overlaps, ~0, QueryTriggerInteraction.Ignore) > 0) return false;
            var from = Mount.position + Vector3.up * 1.2f;
            var to = ground.point + Vector3.up - from;
            if (!airborne && Cast(Mount, from, to.normalized, to.magnitude, out _)) return false;
            return NavMesh.SamplePosition(ground.point, out _, 1.2f, NavMesh.AllAreas);
        }

        /// Premier obstacle du décor sur un rayon : ignore la monture, les ennemis et le joueur.
        public static bool Cast(Transform mount, Vector3 from, Vector3 direction, float distance, out RaycastHit nearest, bool hitEnemies = false)
        {
            int count = Physics.RaycastNonAlloc(from, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= best || hit.collider.transform.IsChildOf(mount) || hit.collider is CharacterController) continue;
                if (!hitEnemies && hit.collider.GetComponentInParent<EnemyHealth>() != null) continue;
                best = hit.distance;
                nearest = hit;
            }
            return best < float.PositiveInfinity;
        }
    }
}
