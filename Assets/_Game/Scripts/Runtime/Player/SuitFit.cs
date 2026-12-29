using UnityEngine;

namespace Game.Runtime
{
    /// Ajustement d'un costume 3D. Les clips baissent et tournent la tête plus qu'un col ne le permet : le menton entrait
    /// dans le col. On garde le regard, mais on limite l'inclinaison et la rotation de la tête par rapport au buste.
    /// Costume et masque rigides (scaphandre) : le casque reste vissé sur sa collerette.
    [DefaultExecutionOrder(30)] // après l'animation et le regard du lobby, avant MaskedHead et WeaponHolder
    public class SuitFit : MonoBehaviour
    {
        public const float MaxTilt = 8f, MaxTurn = 25f;

        /// Épaisseur du buste en plus (mètres) : l'arme est tenue d'autant plus loin.
        public float chestDepth;
        public bool rigidNeck;
        /// Casque rigide porté : verrouille la tête tant qu'il existe.
        [System.NonSerialized] public GameObject rigidHelmet;

        /// Repère du costume (facultatif) : centre et axe de la collerette, autour desquels tourne un casque vissé.
        public const string SeatName = "HelmetSeat";

        Transform head, chest, seat, turned;
        Quaternion headRest, chestRest, helmetRotation;
        Vector3 helmetPosition;

        /// Orientation du buste dans le monde (identité = pose de repos du modèle, face à +Z).
        public Quaternion Body => chest.rotation * chestRest;

        public static SuitFit Add(GameObject suit, bool rigidNeck, float chestDepth)
        {
            foreach (var skin in suit.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int head = System.Array.FindIndex(skin.bones, b => b != null && (b.name == "Head" || b.name == "mixamorig:Head"));
                var chest = head >= 0 && skin.bones[head].parent != null ? skin.bones[head].parent.parent : null; // tête -> cou -> haut du dos
                int torso = System.Array.IndexOf(skin.bones, chest);
                if (chest == null || torso < 0 || skin.sharedMesh == null) continue;
                var fit = suit.AddComponent<SuitFit>();
                var bind = skin.sharedMesh.bindposes;
                fit.head = skin.bones[head]; fit.chest = chest; fit.seat = chest.Find(SeatName);
                fit.headRest = Quaternion.Inverse(bind[head].inverse.rotation);
                fit.chestRest = Quaternion.Inverse(bind[torso].inverse.rotation);
                fit.rigidNeck = rigidNeck; fit.chestDepth = chestDepth;
                return fit;
            }
            return null;
        }

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (head == null || chest == null) return;
            bool locked = rigidNeck && rigidHelmet != null;
            Quaternion body = chest.rotation * chestRest;
            head.rotation = body * Limit(Quaternion.Inverse(body) * head.rotation * headRest, locked ? 0f : MaxTilt, locked ? 0f : MaxTurn)
                * Quaternion.Inverse(headRest);
        }

        /// Tourne la tête de `degrees` par rapport au buste, avec le poids `weight` : buste de profil en visée, regard sur la cible.
        /// Casque vissé : il pivote dans sa collerette, sans que l'os bouge.
        public void TurnHead(float degrees, float weight)
        {
            if (rigidNeck && rigidHelmet != null)
            {
                var helmet = rigidHelmet.transform;
                if (turned != helmet) { turned = helmet; helmetPosition = helmet.localPosition; helmetRotation = helmet.localRotation; }
                helmet.localPosition = helmetPosition; helmet.localRotation = helmetRotation;
                if (seat != null) helmet.RotateAround(seat.position, seat.up, degrees * weight);
                return;
            }
            if (head != null && weight > 0f)
                head.rotation = Quaternion.Slerp(head.rotation, Body * Quaternion.AngleAxis(degrees, Vector3.up) * Quaternion.Inverse(headRest), weight);
        }

        /// Logique pure : rotation autour de la verticale et inclinaison, limitées séparément.
        public static Quaternion Limit(Quaternion pose, float maxTilt, float maxTurn)
        {
            if (pose.w < 0f) pose = new Quaternion(-pose.x, -pose.y, -pose.z, -pose.w);
            float turn = 2f * Mathf.Atan2(pose.y, pose.w) * Mathf.Rad2Deg;
            Quaternion tilt = pose * Quaternion.AngleAxis(-turn, Vector3.up);
            return Quaternion.RotateTowards(Quaternion.identity, tilt, maxTilt) * Quaternion.AngleAxis(Mathf.Clamp(turn, -maxTurn, maxTurn), Vector3.up);
        }
    }
}
