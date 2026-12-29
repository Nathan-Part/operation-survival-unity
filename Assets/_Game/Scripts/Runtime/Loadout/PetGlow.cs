using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Lueur d'un familier : ses parties lumineuses brillent plus fort et un halo doux l'entoure au sol. Aucune lampe : gratuit sur téléphone.
    public class PetGlow : MonoBehaviour
    {
        static readonly int Emissive = Shader.PropertyToID("emissiveFactor"), BaseColor = Shader.PropertyToID("baseColorFactor");
        static Sprite halo;

        readonly List<Material> copies = new List<Material>();
        readonly List<(Material material, Color emissive, Color basic)> look = new List<(Material, Color, Color)>();
        SpriteRenderer disc;
        Color color;
        float strength;

        /// radius : rayon du halo, en mètres dans le repère du familier.
        public static PetGlow Attach(GameObject root, Color color, float strength, float radius)
        {
            var glow = root.AddComponent<PetGlow>();
            glow.color = color; glow.strength = strength;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    var copy = materials[i] = new Material(materials[i]);
                    glow.copies.Add(copy);
                    glow.look.Add((copy, copy.HasProperty(Emissive) ? copy.GetColor(Emissive) : Color.black, copy.HasProperty(BaseColor) ? copy.GetColor(BaseColor) : Color.white));
                }
                r.sharedMaterials = materials;
            }
            var go = new GameObject("PetHalo");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.up * 0.03f;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * radius * 2f;
            glow.disc = go.AddComponent<SpriteRenderer>();
            glow.disc.sprite = Halo();
            glow.SetShade(0f);
            return glow;
        }

        /// Vitrine : caméra à hauteur du sol, le halo passe derrière le familier au lieu d'être posé par terre.
        public void Backdrop(Transform view, float height)
        {
            disc.transform.SetPositionAndRotation(transform.position + Vector3.up * height + view.forward * 0.9f, view.rotation);
        }

        /// 0 : aspect normal ; 1 : silhouette noire (forme pas encore gagnée).
        public void SetShade(float shade)
        {
            foreach (var (material, emissive, basic) in look)
            {
                if (material.HasProperty(Emissive)) material.SetColor(Emissive, emissive * (1f + strength * 2f) * (1f - shade));
                if (material.HasProperty(BaseColor)) material.SetColor(BaseColor, Color.Lerp(basic, new Color(0.01f, 0.01f, 0.02f, basic.a), shade));
            }
            disc.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(strength) * 0.75f * (1f - shade));
            disc.enabled = disc.color.a > 0.01f;
        }

        static Sprite Halo()
        {
            if (halo != null) return halo;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            tex.Apply();
            return halo = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        void OnDestroy() { foreach (var m in copies) Destroy(m); }
    }
}
