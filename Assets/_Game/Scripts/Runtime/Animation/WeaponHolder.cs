using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Arme tenue par un personnage animé (joueur vu de l'extérieur, ennemis). Les clips Meshy ne sont pas
    /// faits pour tenir une arme : on la place donc devant le buste, et les deux bras vont la chercher.
    /// Toutes les distances sont en longueurs de bras, donc valables pour tous les gabarits.
    /// Couteau, ou rig sans bras : arme simplement accrochée à la main droite.
    [DefaultExecutionOrder(50)]
    public class WeaponHolder : MonoBehaviour
    {
        /// Vrai = arme épaulée vers AimPoint ; faux = arme en travers du buste.
        [System.NonSerialized] public bool Aiming;
        /// Point visé (monde) quand Aiming ; droit devant si null.
        [System.NonSerialized] public System.Func<Vector3> AimPoint;
        /// Danse ou mort : les bras suivent l'animation et l'arme est rangée.
        [System.NonSerialized] public bool Stowed;
        /// Geste en cours : les bras suivent l'animation, l'arme reste dans une main.
        [System.NonSerialized] public bool FreeArms;
        /// Pendant un geste, l'arme passe dans la main gauche (la droite lance, soigne ou donne un ordre).
        [System.NonSerialized] public bool CarryLeft;
        /// Arme tenue de la seule main droite : le bras gauche suit l'animation.
        [System.NonSerialized] public bool OneHanded;

        public GameObject Weapon { get; private set; }
        /// Bout du canon : flash de bouche et départ des traçantes.
        public Transform Muzzle { get; private set; }

        Transform rightArm, rightForeArm, rightHand, leftArm, leftForeArm, leftHand;
        bool twoHanded, pistol;
        float armLength, foregrip, aim, chestDepth;
        float underside = -0.005f; // hauteur du dessous du garde-main, repère de l'arme
        Vector3 leftFingers; // direction des doigts dans le repère de la main (prolonge l'avant-bras en pose de repos)

        GripHold grips; // costume épais aux gants fermés : tenue à part
        float free;
        bool inLeft;
        Vector3 rightHold, leftHold;             // arme vue de chaque main pendant la tenue normale
        Quaternion rightTurn = Quaternion.identity, leftTurn = Quaternion.identity;

        const float BlendPerSecond = 7f, FreePerSecond = 9f;
        static readonly Vector3 HandGripOffset = new Vector3(0f, 0.02f, 0.05f);

        public static WeaponHolder Attach(GameObject visual, GameObject model, WeaponData weapon, float characterScale = 1f)
        {
            if (visual == null || model == null) return null;
            var hand = PlayerAvatar.FindHandBone(visual.transform);
            if (hand == null) { Debug.LogWarning($"WeaponHolder: main droite introuvable sur {visual.name} — arme non attachée."); return null; }
            var holder = visual.AddComponent<WeaponHolder>();
            holder.Build(hand, model, weapon, characterScale);
            return holder;
        }

        void Build(Transform hand, GameObject model, WeaponData weapon, float characterScale)
        {
            rightHand = hand;
            rightForeArm = hand.parent;
            rightArm = rightForeArm != null ? rightForeArm.parent : null;
            leftArm = FindBone("LeftArm"); leftForeArm = FindBone("LeftForeArm"); leftHand = FindBone("LeftHand");
            var fit = GetComponent<SuitFit>();
            chestDepth = fit != null ? fit.chestDepth : 0f; // costume épais : l'arme ne traverse plus le plastron
            bool melee = weapon != null && (weapon.melee || weapon.category == WeaponCategory.Melee);
            pistol = weapon != null && weapon.category == WeaponCategory.Pistol;
            twoHanded = !melee && rightArm != null && leftArm != null && leftForeArm != null && leftHand != null;

            // Support à l'échelle 1 dans le monde : le rig porte souvent une échelle x0,01 qui ne concerne pas l'arme.
            var mount = new GameObject("WeaponMount").transform;
            mount.SetParent(twoHanded ? transform : hand, false);
            Vector3 lossy = mount.lossyScale;
            mount.localScale = new Vector3(Inverse(lossy.x), Inverse(lossy.y), Inverse(lossy.z)) * characterScale;
            if (!twoHanded) mount.localPosition = HandGripOffset / Mathf.Max(1e-4f, hand.lossyScale.x) * characterScale;

            Weapon = Instantiate(model, mount);
            Weapon.name = "HeldWeapon";
            Weapon.transform.localPosition = Vector3.zero;
            Weapon.transform.localRotation = Quaternion.Euler(weapon != null ? weapon.modelEuler : Vector3.zero);
            Weapon.transform.localScale *= weapon != null ? weapon.modelScale : 1f;
            foreach (var c in Weapon.GetComponentsInChildren<Collider>()) c.enabled = false;

            float barrel = BarrelLength(mount);
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(mount, false);
            Muzzle.localPosition = new Vector3(0f, 0.04f, barrel);
            foregrip = pistol ? 0f : Mathf.Clamp(barrel * 0.55f, 0.12f, 0.34f);
            if (!pistol) FindHandguard(mount);
            if (twoHanded)
                leftFingers = leftHand.InverseTransformDirection(leftHand.position - leftForeArm.position).normalized;
            if (twoHanded)
                armLength = Vector3.Distance(rightArm.position, rightForeArm.position) + Vector3.Distance(rightForeArm.position, rightHand.position);
            grips = twoHanded ? GripHold.Find(transform, armLength) : null;
        }

        /// Rechargement avec une tenue à prises : la main gauche seule va au chargeur. Faux = jouer le geste commun.
        public bool PlayReload(float seconds)
        {
            if (grips == null) return false;
            grips.Reload(seconds);
            return true;
        }

        public void StopReload() => grips?.StopReload();

        static float Inverse(float v) => Mathf.Abs(v) > 1e-5f ? 1f / v : 1f;

        float BarrelLength(Transform mount)
        {
            float max = 0f;
            foreach (var f in Weapon.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                    max = Mathf.Max(max, mount.InverseTransformPoint(f.transform.TransformPoint(corner)).z);
                }
            }
            return max > 0.05f ? max : 0.45f;
        }

        /// Où poser la main gauche : la tranche la plus proche de `foregrip` dont le dessous est au-dessus de la poignée
        /// (ni chargeur ni tambour). Sans maillage lisible, on garde la position par défaut.
        void FindHandguard(Transform mount)
        {
            const int slices = 12;
            const float from = 0.12f, step = 0.025f;
            var low = new float[slices];
            for (int i = 0; i < slices; i++) low[i] = float.MaxValue;
            foreach (var f in Weapon.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
                var toMount = mount.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var vertices = f.sharedMesh.vertices;
                var triangles = f.sharedMesh.triangles;
                for (int t = 0; t < triangles.Length; t += 3) // par triangle : un canon lisse n'a de sommets qu'à ses bouts
                {
                    Vector3 a = toMount.MultiplyPoint3x4(vertices[triangles[t]]), b = toMount.MultiplyPoint3x4(vertices[triangles[t + 1]]), c = toMount.MultiplyPoint3x4(vertices[triangles[t + 2]]);
                    float bottom = Mathf.Min(a.y, b.y, c.y);
                    int first = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, b.z, c.z) - from) / step));
                    int last = Mathf.Min(slices - 1, Mathf.FloorToInt((Mathf.Max(a.z, b.z, c.z) - from) / step));
                    for (int i = first; i <= last; i++) low[i] = Mathf.Min(low[i], bottom);
                }
            }
            int best = -1;
            for (int i = 0; i < slices; i++)
            {
                if (low[i] == float.MaxValue || low[i] < 0.01f) continue;
                if (best < 0 || Mathf.Abs(from + i * step - foregrip) < Mathf.Abs(from + best * step - foregrip)) best = i;
            }
            if (best < 0) return;
            foregrip = from + (best + 0.5f) * step;
            underside = low[best];
        }

        Transform FindBone(string bone)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == bone || t.name == "mixamorig:" + bone) return t;
            return null;
        }

        void LateUpdate()
        {
            if (Weapon == null) return;
            if (Weapon.activeSelf == Stowed) Weapon.SetActive(!Stowed);
            if (Stowed || !twoHanded) return;

            if (grips != null)
            {
                aim = Mathf.MoveTowards(aim, Aiming && !grips.Reloading ? 1f : 0f, BlendPerSecond * Time.deltaTime);
                grips.Apply(Weapon.transform.parent, pistol, Mathf.SmoothStep(0f, 1f, aim), transform.forward, transform.up, AimPoint, underside, foregrip, Time.deltaTime);
                return;
            }

            if (free <= 0f) inLeft = CarryLeft;
            free = Mathf.MoveTowards(free, FreeArms ? 1f : 0f, FreePerSecond * Time.deltaTime);
            float held = 1f - Mathf.SmoothStep(0f, 1f, free);
            aim = Mathf.MoveTowards(aim, Aiming ? 1f : 0f, BlendPerSecond * Time.deltaTime);
            float t = Mathf.SmoothStep(0f, 1f, aim);

            Vector3 up = transform.up, right = transform.right, forward = transform.forward;
            Vector3 shoulders = (rightArm.position + leftArm.position) * 0.5f;
            Vector3 Offset(float r, float u, float f) => shoulders + (right * r + up * u + forward * f) * armLength;

            // Prise de l'arme : en travers du buste au repos, à l'épaule en visée (bras tendus pour un pistolet).
            Vector3 low = Offset(0.24f, -0.52f, 0.42f);
            Vector3 high = pistol ? Offset(0.10f, -0.02f, 0.86f) : Offset(0.20f, -0.18f, 0.52f);
            Vector3 grip = Vector3.Lerp(low, high, t) + forward * chestDepth;

            Quaternion lowRotation = Quaternion.LookRotation(forward, up) * Quaternion.Euler(pistol ? 38f : 16f, pistol ? -8f : -42f, 0f);
            Vector3 aimDirection = AimPoint != null ? AimPoint() - grip : forward;
            if (Vector3.Dot(aimDirection, forward) <= 0.05f * aimDirection.magnitude) aimDirection = forward; // jamais dans son propre dos
            Quaternion rotation = Quaternion.Slerp(lowRotation, Quaternion.LookRotation(aimDirection, up), t);

            var mount = Weapon.transform.parent;
            float unit = mount.lossyScale.x;
            // Geste : l'arme suit la main qui la garde, telle qu'elle y était tenue.
            var hand = inLeft ? leftHand : rightHand;
            Quaternion carried = hand.rotation * (inLeft ? leftTurn : rightTurn);
            Vector3 carriedAt = hand.position + hand.rotation * (inLeft ? leftHold : rightHold) * unit;
            mount.SetPositionAndRotation(Vector3.Lerp(carriedAt, grip, held), Quaternion.Slerp(carried, rotation, held));
            if (held <= 0f) return;
            TwoBoneIk.Solve(rightArm, rightForeArm, rightHand, grip - rotation * new Vector3(0f, 0.02f, 0.05f) * unit,
                rightArm.position + (right * 0.7f - up) * armLength, held);
            if (OneHanded) { RememberGrip(grip, rotation, unit); return; }
            TwoBoneIk.Solve(leftArm, leftForeArm, leftHand, grip + rotation * new Vector3(-0.02f, underside - 0.025f, foregrip - 0.07f) * unit,
                leftArm.position + (-right * 0.6f - up) * armLength, held);
            // Paume sous le garde-main, doigts vers le canon : sinon la main pend à côté de l'arme.
            leftHand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(leftHand.TransformDirection(leftFingers), rotation * new Vector3(0.35f, 0.3f, 0.9f)), held) * leftHand.rotation;
            RememberGrip(grip, rotation, unit);
        }

        void RememberGrip(Vector3 grip, Quaternion rotation, float unit)
        {
            if (free > 0f) return;
            rightTurn = Quaternion.Inverse(rightHand.rotation) * rotation;
            rightHold = Quaternion.Inverse(rightHand.rotation) * (grip - rightHand.position) / unit;
            leftTurn = Quaternion.Inverse(leftHand.rotation) * rotation;
            leftHold = Quaternion.Inverse(leftHand.rotation) * (grip - leftHand.position) / unit;
        }
    }
}
