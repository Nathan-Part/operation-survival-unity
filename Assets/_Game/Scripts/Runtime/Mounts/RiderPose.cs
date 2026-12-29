using System;
using UnityEngine;

namespace Game.Runtime
{
    /// Personnage assis sur une monture : bassin sur la selle, jambes de part et d'autre, buste tourné vers le regard.
    /// Passe après l'animation et avant WeaponHolder (50), qui place l'arme et les bras.
    [DefaultExecutionOrder(40)]
    public class RiderPose : MonoBehaviour
    {
        const float MaxTwist = 80f, HipsShare = 0.35f;

        Transform seat, mount, hips, spine;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        Func<float> lookYaw;
        Vector3 restPosition;
        Quaternion restRotation;
        float twist;

        public static RiderPose Attach(PlayerAvatar avatar, Transform seat, Transform mount, Func<float> lookYaw)
        {
            var visual = avatar != null ? avatar.VisualRoot : null;
            if (visual == null) return null;
            var pose = visual.gameObject.AddComponent<RiderPose>();
            pose.seat = seat; pose.mount = mount; pose.lookYaw = lookYaw;
            pose.restPosition = visual.localPosition; pose.restRotation = visual.localRotation;
            pose.hips = pose.Bone("Hips"); pose.spine = pose.Bone("Spine");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                pose.thigh[i] = pose.Bone(side + "UpLeg"); pose.shin[i] = pose.Bone(side + "Leg"); pose.foot[i] = pose.Bone(side + "Foot");
            }
            return pose;
        }

        Transform Bone(string bone)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == bone || t.name == "mixamorig:" + bone) return t;
            return null;
        }

        void LateUpdate()
        {
            if (mount == null) return;
            twist = Mathf.Lerp(twist, Mathf.Clamp(lookYaw(), -MaxTwist, MaxTwist), 1f - Mathf.Exp(-12f * Time.deltaTime));
            transform.rotation = mount.rotation * Quaternion.Euler(0f, twist, 0f);
            var up = mount.up;
            if (hips != null) // le bassin tourne peu, le buste rattrape
            {
                hips.rotation = Quaternion.AngleAxis(-twist * (1f - HipsShare), up) * hips.rotation;
                if (spine != null) spine.rotation = Quaternion.AngleAxis(twist * (1f - HipsShare), up) * spine.rotation;
            }
            for (int i = 0; i < 2; i++)
            {
                if (thigh[i] == null || shin[i] == null || foot[i] == null) continue;
                float side = i == 0 ? -1f : 1f;
                Aim(thigh[i], shin[i], mount.TransformDirection(new Vector3(side * 0.62f, -0.50f, 0.60f)));
                Aim(shin[i], foot[i], mount.TransformDirection(new Vector3(side * 0.10f, -1f, -0.22f)));
            }
            var target = seat != null ? seat.position : mount.position + up * 1.45f;
            if (hips != null) transform.position += target + up * 0.09f - hips.position;
        }

        static void Aim(Transform bone, Transform child, Vector3 direction) =>
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;

        /// Rend le personnage à sa place, debout.
        public void Release()
        {
            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            enabled = false;
            Destroy(this);
        }
    }
}
