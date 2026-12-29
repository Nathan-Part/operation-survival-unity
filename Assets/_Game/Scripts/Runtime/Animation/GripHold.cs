using UnityEngine;

namespace Game.Runtime
{
    /// Tenue d'arme d'un costume épais dont les gants, sculptés fermés, portent les repères RightGrip et LeftGrip
    /// (place de l'arme dans chaque main). L'arme est placée par rapport au plastron, coudes écartés, et chaque main
    /// est posée exactement sur sa prise. Distances en longueurs de bras : droite, haut, avant du plastron.
    public class GripHold
    {
        public const string RightName = "RightGrip", LeftName = "LeftGrip";

        // Valeurs trouvées par mesure : aucun bras ni arme dans le plastron (tools/work/tenues-75/cherche_tenue.py).
        static readonly Vector3 RifleLow = new Vector3(0.395f, -0.267f, 0.73f), RifleAim = new Vector3(0.605f, -0.242f, 0.521f);
        static readonly Vector3 PistolLow = new Vector3(0.10f, -0.12f, 1.02f), PistolAim = new Vector3(0.104f, 0.051f, 1.029f);
        static readonly Vector3 RifleLowAngles = new Vector3(0.5f, -70.3f, -16.3f), PistolLowAngles = new Vector3(18f, 0f, 0f);
        static readonly Vector3 RightElbowLow = new Vector3(1.538f, -0.259f, -0.441f), LeftElbowLow = new Vector3(-1.778f, 0.55f, 0.944f);
        static readonly Vector3 RightElbowAim = new Vector3(1.341f, -0.167f, 0.722f), LeftElbowAim = new Vector3(-1.059f, 0.424f, 1.107f);
        static readonly Vector3 RightElbowPistol = new Vector3(1.505f, -0.167f, 0.989f), LeftElbowPistol = new Vector3(-2.408f, 0.256f, 1.64f);
        static readonly Vector3 LeftOnPistol = new Vector3(-0.050f, -0.052f, 0.004f), Belt = new Vector3(-0.55f, -1.0f, 0.62f);
        const float AimTurn = 49f, HeadTurn = 35f, Closest = 0.13f, FarthestLow = 0.33f, FarthestAim = 0.208f;
        // Pistolet : la paume gauche se plaque contre la main droite.
        static readonly Quaternion PistolPalm = Quaternion.LookRotation(Vector3.up, Vector3.right);

        readonly SuitFit fit;
        readonly Transform rightArm, rightForeArm, rightHand, leftArm, leftForeArm, leftHand, rightGrip, leftGrip;
        readonly Transform[] spine = new Transform[3], girdle = new Transform[4];
        readonly Quaternion[] girdleRest = new Quaternion[4];
        readonly float armLength;
        float reload, reloadSeconds;

        public bool Reloading => reloadSeconds > 0f;
        public void Reload(float seconds) { reload = 0f; reloadSeconds = Mathf.Max(0.1f, seconds); }
        public void StopReload() => reloadSeconds = 0f;

        /// Null si le costume n'a pas de repères : la tenue commune s'applique.
        public static GripHold Find(Transform visual, float armLength)
        {
            var fit = visual.GetComponent<SuitFit>();
            if (fit == null) return null;
            var skin = System.Array.Find(visual.GetComponentsInChildren<SkinnedMeshRenderer>(true), s => System.Array.Exists(s.bones, b => b != null && b.Find(RightName) != null));
            if (skin == null) return null;
            var hold = new GripHold(visual, skin, fit, armLength);
            foreach (var t in new[] { hold.rightArm, hold.rightForeArm, hold.rightHand, hold.leftArm, hold.leftForeArm, hold.leftHand, hold.leftGrip }) if (t == null) return null;
            return hold;
        }

        GripHold(Transform visual, SkinnedMeshRenderer skin, SuitFit fit, float armLength)
        {
            this.fit = fit; this.armLength = armLength;
            Transform Bone(string name) => System.Array.Find(skin.bones, b => b != null && b.name == name);
            rightArm = Bone("RightArm"); rightForeArm = Bone("RightForeArm"); rightHand = Bone("RightHand");
            leftArm = Bone("LeftArm"); leftForeArm = Bone("LeftForeArm"); leftHand = Bone("LeftHand");
            rightGrip = rightHand != null ? rightHand.Find(RightName) : null; leftGrip = leftHand != null ? leftHand.Find(LeftName) : null;
            spine[0] = Bone("Spine02"); spine[1] = Bone("Spine01"); spine[2] = Bone("Spine");
            var names = new[] { "LeftShoulder", "RightShoulder", "LeftArm", "RightArm" };
            for (int i = 0; i < names.Length; i++)
            {
                int k = System.Array.FindIndex(skin.bones, b => b != null && b.name == names[i]);
                if (k < 0) continue;
                girdle[i] = skin.bones[k]; girdleRest[i] = skin.sharedMesh.bindposes[k].inverse.rotation;
            }
        }

        /// Pose le buste, l'arme (`mount`) et les deux bras. `t` : 0 = repos, 1 = visée.
        public void Apply(Transform mount, bool pistol, float t, Vector3 forward, Vector3 up, System.Func<Vector3> aimPoint, float underside, float foregrip, float deltaTime)
        {
            float unit = mount.lossyScale.x;
            Quaternion chest = fit.Body;
            Vector3 heading = forward;
            if (aimPoint != null)
            {
                var way = Vector3.ProjectOnPlane(aimPoint() - (rightArm.position + leftArm.position) * 0.5f, up);
                if (Vector3.Dot(way, forward) > 0.05f * way.magnitude) heading = way.normalized;
            }
            Quaternion facing = Quaternion.LookRotation(heading, up);
            if (t > 0f)
            {
                Quaternion wanted = Quaternion.Slerp(chest, facing * Quaternion.AngleAxis(pistol ? 0f : AimTurn, Vector3.up), t);
                for (int i = 0; i < 3; i++) // la rotation se répartit le long du dos
                    if (spine[i] != null) spine[i].rotation = Quaternion.Slerp(Quaternion.identity, wanted * Quaternion.Inverse(fit.Body), 1f / (3 - i)) * spine[i].rotation;
                chest = fit.Body;
            }
            fit.TurnHead(pistol ? 0f : -HeadTurn, t);
            // Plastron rigide : les épaules y gardent leur place d'origine, puis seuls les bras plient.
            for (int i = 0; i < girdle.Length; i++) if (girdle[i] != null) girdle[i].rotation = chest * girdleRest[i];

            Vector3 shoulders = (rightArm.position + leftArm.position) * 0.5f;
            Vector3 At(Quaternion frame, Vector3 offset) => frame * offset * armLength;
            Vector3 grip = shoulders + Vector3.Lerp(At(chest, pistol ? PistolLow : RifleLow), At(facing, pistol ? PistolAim : RifleAim), t);
            Vector3 direction = aimPoint != null ? aimPoint() - grip : heading;
            if (Vector3.Dot(direction, forward) <= 0.05f * direction.magnitude) direction = heading;
            Quaternion rotation = Quaternion.Slerp(chest * Quaternion.Euler(pistol ? PistolLowAngles : RifleLowAngles), Quaternion.LookRotation(direction, up), t);
            mount.SetPositionAndRotation(grip, rotation);

            Vector3 rightElbow = Vector3.Lerp(At(chest, pistol ? RightElbowPistol : RightElbowLow), At(facing, pistol ? RightElbowPistol : RightElbowAim), t);
            Vector3 leftElbow = Vector3.Lerp(At(chest, pistol ? LeftElbowPistol : LeftElbowLow), At(facing, pistol ? LeftElbowPistol : LeftElbowAim), t);
            Quaternion rightTurn = Quaternion.AngleAxis(pistol ? -25f : Mathf.Lerp(28f, 0f, t), Vector3.up);
            Place(rightArm, rightForeArm, rightHand, rightGrip, grip, rotation * rightTurn, rightElbow);

            Quaternion leftTurn = pistol ? PistolPalm * Quaternion.AngleAxis(5f, Vector3.forward) : Quaternion.AngleAxis(Mathf.Lerp(-20f, -25f, t), Vector3.forward);
            Vector3 support = pistol ? LeftOnPistol : new Vector3(0f, underside, Mathf.Max(Closest, Mathf.Min(foregrip, Mathf.Lerp(FarthestLow, FarthestAim, t))));
            Vector3 left = grip + rotation * support * unit;
            if (Reloading)
            {
                reload += deltaTime / reloadSeconds;
                if (reload >= 1f) StopReload();
                else
                {
                    Vector3 magazine = grip + rotation * (pistol ? new Vector3(-0.03f, -0.15f, -0.03f) : new Vector3(0f, -0.12f, 0.10f)) * unit;
                    left = ReloadPath(left, magazine, shoulders + At(chest, Belt), reload);
                }
            }
            Place(leftArm, leftForeArm, leftHand, leftGrip, left, rotation * leftTurn, leftElbow);
        }

        /// Logique pure : la main gauche quitte la prise, tire le chargeur, descend à la ceinture, remonte et reprend sa prise.
        public static Vector3 ReloadPath(Vector3 support, Vector3 magazine, Vector3 belt, float progress)
        {
            float Step(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, progress));
            Vector3 p = Vector3.Lerp(support, magazine, Step(0.02f, 0.16f));
            p = Vector3.Lerp(p, belt, Step(0.20f, 0.42f));
            p = Vector3.Lerp(p, magazine, Step(0.50f, 0.74f));
            return Vector3.Lerp(p, support, Step(0.82f, 0.98f));
        }

        void Place(Transform arm, Transform foreArm, Transform hand, Transform marker, Vector3 point, Quaternion frame, Vector3 elbow)
        {
            Quaternion turn = frame * Quaternion.Inverse(marker.localRotation);
            TwoBoneIk.Solve(arm, foreArm, hand, point - turn * Vector3.Scale(marker.localPosition, hand.lossyScale), arm.position + elbow, 1f);
            hand.rotation = turn;
        }
    }
}
