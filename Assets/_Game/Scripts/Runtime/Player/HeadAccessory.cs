using UnityEngine;

namespace Game.Runtime
{
    /// Accroche d'un accessoire 3D (masque) sur l'os de la tête, en jeu et dans le lobby.
    /// La taille et la position viennent des os du rig du porteur (base du crâne, sommet, visage) mesurés
    /// en pose de repos : aucune valeur propre à un héros. Convention des modèles : origine au centre
    /// de la tête, visage vers +Z, à l'échelle d'une tête de ReferenceHeadHeight.
    public static class HeadAccessory
    {
        public const string ObjectName = "HeadAccessory";
        public const float ReferenceHeadHeight = 0.25f;

        // Proportions communes aux rigs Meshy, mesurées sur les sommets pondérés « Head » des trois héros.
        const float CenterUp = 0.34f;      // centre de la tête entre l'os Head et le sommet du crâne
        const float CenterForward = 0.12f; // ... et entre l'os Head et la face
        const float HeightPerSkull = 1.27f;
        const float HeightPerFace = 1.9f;

        public readonly struct HeadFit
        {
            public readonly Vector3 Center;
            public readonly float Scale;
            public HeadFit(Vector3 center, float scale) { Center = center; Scale = scale; }
        }

        /// Logique pure : repères du crâne en pose de repos (espace du modèle) -> centre et échelle.
        public static HeadFit ComputeFit(Vector3 skullBase, Vector3 skullTop, Vector3 face)
        {
            float skull = Mathf.Max(0.01f, skullTop.y - skullBase.y);
            float depth = Mathf.Max(0.01f, face.z - skullBase.z);
            float height = 0.5f * (skull * HeightPerSkull + depth * HeightPerFace);
            var center = new Vector3(skullBase.x, skullBase.y + skull * CenterUp, skullBase.z + depth * CenterForward);
            return new HeadFit(center, height / ReferenceHeadHeight);
        }

        /// Instancie `prefab` sur la tête de `visual`. Renvoie null (sans planter) si le rig n'a pas de tête :
        /// l'appelant garde alors son repli par image. `headScale` : réduction de la tête sous le masque, dont la taille
        /// ne change pas ; 1 = simple tête posée sur un costume, rien n'est réduit.
        public static GameObject Attach(Transform visual, GameObject prefab, float fitScale = 1f, Vector3 fitOffset = default,
            float headScale = MaskedHead.Scale)
        {
            if (visual == null || prefab == null) return null;
            foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null) continue;
                int head = FindBone(skin.bones, "Head"), top = FindBone(skin.bones, "head_end"), front = FindBone(skin.bones, "headfront");
                if (head < 0 || top < 0 || front < 0) continue;

                var bind = skin.sharedMesh.bindposes;
                var fit = ComputeFit(BindPosition(bind[head]), BindPosition(bind[top]), BindPosition(bind[front]));
                float scale = fit.Scale * fitScale;

                // Pose de repos -> repère de l'os : reste juste même si le perso est déjà en pleine animation.
                Matrix4x4 local = bind[head] * Matrix4x4.TRS(fit.Center + fitOffset * scale, Quaternion.identity, Vector3.one * scale);
                var go = Object.Instantiate(prefab, skin.bones[head]);
                go.name = ObjectName;
                go.transform.localPosition = local.GetColumn(3);
                go.transform.localRotation = Quaternion.LookRotation(local.GetColumn(2), local.GetColumn(1));
                go.transform.localScale = Vector3.Scale(prefab.transform.localScale, Vector3.one * ((Vector3)local.GetColumn(0)).magnitude);
                foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                if (headScale < 1f)
                {
                    float keep = MaskedHead.Scale / headScale;
                    go.transform.localPosition *= keep;
                    go.transform.localScale *= keep;
                    go.AddComponent<MaskedHead>().headScale = headScale;
                }
                return go;
            }
            return null;
        }

        static Vector3 BindPosition(Matrix4x4 bindpose) => bindpose.inverse.GetColumn(3);

        static int FindBone(Transform[] bones, string name)
        {
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null && (bones[i].name == name || bones[i].name == "mixamorig:" + name)) return i;
            return -1;
        }
    }
}
