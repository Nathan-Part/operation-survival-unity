using System;
using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Costume présenté seul, comme sur un mannequin : ni tête, ni animation, bras le long du corps.
    /// L'intérieur est dessiné en sombre : aucun trou par le col ou sous la jupe.
    public static class SuitDisplay
    {
        const string InsideName = "Inside";

        public static GameObject Spawn(AccessoryData suit, Transform parent)
        {
            if (suit == null || suit.modelPrefab == null) return null;
            var go = UnityEngine.Object.Instantiate(suit.modelPrefab, parent);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            foreach (var a in go.GetComponentsInChildren<Animation>(true)) a.enabled = false;
            var inside = Resources.Load<Material>("Packs/SuitInside");
            foreach (var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Pose(skin, parent);
                skin.updateWhenOffscreen = true; // la pose sort de la boîte prévue pour l'animation
                if (inside != null) Line(skin, inside);
            }
            return go;
        }

        /// Pose de repos du modèle (face à +Z), puis bras baissés, un peu écartés du corps.
        static void Pose(SkinnedMeshRenderer skin, Transform parent)
        {
            var bones = skin.bones;
            if (skin.sharedMesh == null) return;
            var bind = skin.sharedMesh.bindposes;
            var order = new List<int>();
            for (int i = 0; i < bones.Length && i < bind.Length; i++) if (bones[i] != null) order.Add(i);
            order.Sort((a, b) => Depth(bones[a]).CompareTo(Depth(bones[b]))); // les parents d'abord
            if (order.Count == 0) return;
            var frame = Frame(skin);
            foreach (int i in order)
            {
                var m = frame * bind[i].inverse;
                bones[i].SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
            foreach (string side in new[] { "Left", "Right" })
            {
                Transform arm = Bone(bones, side + "Arm"), fore = Bone(bones, side + "ForeArm"), hand = Bone(bones, side + "Hand");
                if (arm == null || fore == null || hand == null) continue;
                float outward = Mathf.Sign(parent.InverseTransformPoint(fore.position).x - parent.InverseTransformPoint(arm.position).x);
                Aim(arm, fore, parent.TransformDirection(new Vector3(outward * 0.30f, -0.95f, 0.02f)));
                Aim(fore, hand, parent.TransformDirection(new Vector3(outward * 0.16f, -0.95f, 0.26f)));
            }
        }

        /// Repère du maillage dans le monde. Son objet est rangé sous une armature réduite au centième :
        /// l'échelle vraie se lit sur le bassin, comparé à sa pose de repos.
        static Matrix4x4 Frame(SkinnedMeshRenderer skin)
        {
            var bind = skin.sharedMesh.bindposes; var bones = skin.bones;
            int hips = Mathf.Max(0, Array.FindIndex(bones, b => b != null && b.name.EndsWith("Hips")));
            float scale = bones[hips].lossyScale.y / Mathf.Max(1e-6f, ((Vector3)bind[hips].inverse.GetColumn(1)).magnitude);
            return Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one * scale);
        }

        /// Hauteur du costume debout, pieds au sol, sans tête.
        public static float Height(GameObject suit)
        {
            float top = 0f;
            foreach (var skin in suit.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (skin.sharedMesh != null && skin.bones.Length > 0) top = Mathf.Max(top, ((Vector3)Frame(skin).GetColumn(1)).magnitude * skin.sharedMesh.bounds.max.y);
            return top;
        }

        static void Aim(Transform bone, Transform child, Vector3 direction) =>
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, direction) * bone.rotation;

        static Transform Bone(Transform[] bones, string name) => Array.Find(bones, b => b != null && (b.name == name || b.name == "mixamorig:" + name));
        static int Depth(Transform t) { int n = 0; while (t.parent != null) { t = t.parent; n++; } return n; }

        /// Les faces tournées vers l'intérieur, en sombre.
        static void Line(SkinnedMeshRenderer skin, Material material)
        {
            var go = new GameObject(InsideName);
            go.transform.SetParent(skin.transform, false);
            var lining = go.AddComponent<SkinnedMeshRenderer>();
            lining.sharedMesh = skin.sharedMesh; lining.bones = skin.bones; lining.rootBone = skin.rootBone;
            var materials = new Material[skin.sharedMesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            lining.sharedMaterials = materials;
            lining.updateWhenOffscreen = true;
            lining.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
