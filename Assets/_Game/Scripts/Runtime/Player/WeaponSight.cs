using UnityEngine;

namespace Game.Runtime
{
    /// Viseur réel d'une arme, lu sur les nœuds de son modèle : SightLens (optique) ou SightRear + SightFront (hausse et guidon).
    public class WeaponSight
    {
        public const string LensNode = "SightLens", RearNode = "SightRear", FrontNode = "SightFront";
        const float OpticEye = 0.22f, IronEye = 0.3f; // mètres entre l'œil et le viseur

        /// Point par lequel l'œil regarde, dans le repère du viewmodel.
        public Vector3 Point { get; private set; }
        public bool Optic { get; private set; }
        public float EyeDistance => Optic ? OpticEye : IronEye;
        /// Redresse l'arme pour que hausse et guidon soient dans l'axe.
        public Quaternion Level { get; private set; } = Quaternion.identity;

        /// null si le modèle n'a pas de viseur (couteaux, modèle de secours).
        public static WeaponSight Find(Transform model, Transform space)
        {
            Transform lens = null, rear = null, front = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == LensNode) lens = t;
                else if (t.name == RearNode) rear = t;
                else if (t.name == FrontNode) front = t;
            }
            if (lens != null) return new WeaponSight { Optic = true, Point = space.InverseTransformPoint(lens.position) };
            if (rear == null || front == null) return null;
            var from = space.InverseTransformPoint(rear.position);
            var line = space.InverseTransformPoint(front.position) - from;
            return new WeaponSight { Point = from, Level = Quaternion.Inverse(Quaternion.LookRotation(line, Vector3.up)) };
        }

        /// Pose de l'arme devant la caméra, viseur sur l'axe du regard ; le recul relève le canon autour du viseur.
        public void AimedPose(float recoil, out Vector3 position, out Quaternion rotation)
        {
            rotation = Quaternion.Euler(-recoil * 3f, 0f, 0f) * Level;
            position = Vector3.forward * (EyeDistance - recoil * 0.02f) - rotation * Point;
        }
    }
}
