using UnityEngine;

namespace Game.Runtime
{
    /// Ombre douce sous un véhicule : sans elle, de nuit ou à l'ombre d'un bâtiment, il semble flotter. S'efface quand il quitte le sol.
    public class ContactShadow : MonoBehaviour
    {
        const float Lift = 0.035f, Margin = 0.55f;

        MeshRenderer shade;
        Texture2D texture;
        Material material;
        Mesh mesh;
        float strength, fade, shown = -1f;

        /// `half` : demi-largeur et demi-longueur de la caisse ; `feet` : appuis au sol (x, z) ; `radius` : taille d'un appui ; `fade` : hauteur où l'ombre a disparu.
        public static ContactShadow Create(Transform owner, Vector2 half, Vector2[] feet, float radius, float strength, float fade)
        {
            var go = new GameObject("ContactShadow");
            go.transform.SetParent(owner, false);
            var shadow = go.AddComponent<ContactShadow>();
            shadow.strength = strength;
            shadow.fade = fade;
            shadow.Build(half, feet, radius);
            return shadow;
        }

        void Build(Vector2 half, Vector2[] feet, float radius)
        {
            const int w = 64, h = 128;
            var size = half + Vector2.one * Margin;
            var pixels = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = ((i + 0.5f) / w * 2f - 1f) * size.x, z = ((j + 0.5f) / h * 2f - 1f) * size.y;
                    float dx = Mathf.Max(0f, Mathf.Abs(x) - half.x + 0.45f), dz = Mathf.Max(0f, Mathf.Abs(z) - half.y + 0.45f);
                    float a = 0.72f * Mathf.SmoothStep(0f, 1f, 1f - Mathf.Sqrt(dx * dx + dz * dz) / (0.45f + Margin));
                    foreach (var f in feet)
                        a = 1f - (1f - a) * (1f - 0.85f * Mathf.SmoothStep(0f, 1f, 1f - new Vector2((x - f.x) * 1.25f, z - f.y).magnitude / radius));
                    pixels[j * w + i] = new Color32(0, 0, 0, (byte)(255f * Mathf.Clamp01(a)));
                }
            texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "ContactShadow" };
            texture.SetPixels32(pixels);
            texture.Apply();
            // après les marquages au sol (3000), sinon la peinture ressort par-dessus l'ombre
            material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture, renderQueue = 3050 };
            mesh = new Mesh
            {
                name = "ContactShadow",
                vertices = new[] { new Vector3(-size.x, 0f, -size.y), new Vector3(size.x, 0f, -size.y), new Vector3(size.x, 0f, size.y), new Vector3(-size.x, 0f, size.y) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                colors = new[] { Color.white, Color.white, Color.white, Color.white }, // le shader multiplie par cette couleur
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            shade = gameObject.AddComponent<MeshRenderer>();
            shade.sharedMaterial = material;
            shade.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shade.receiveShadows = false;
            Place();
        }

        void LateUpdate() => Place();

        static readonly RaycastHit[] hits = new RaycastHit[8];

        void Place()
        {
            var owner = transform.parent;
            float ground = float.NegativeInfinity;
            var normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(owner.position + Vector3.up * 0.6f, Vector3.down, hits, 0.6f + fade, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (hits[i].point.y > ground && !hits[i].collider.transform.IsChildOf(owner)) { ground = hits[i].point.y; normal = hits[i].normal; }
            float a = float.IsNegativeInfinity(ground) ? 0f : strength * Mathf.Clamp01(1f - (owner.position.y - ground - 0.1f) / fade);
            shade.enabled = a > 0.01f;
            if (!shade.enabled) return;
            var ahead = Vector3.ProjectOnPlane(owner.forward, normal);
            transform.SetPositionAndRotation(new Vector3(owner.position.x, ground, owner.position.z) + normal * Lift,
                Quaternion.LookRotation(ahead.sqrMagnitude > 0.001f ? ahead : Vector3.ProjectOnPlane(Vector3.forward, normal), normal));
            if (Mathf.Abs(a - shown) < 0.004f) return;
            shown = a;
            material.color = new Color(1f, 1f, 1f, a);
        }

        void OnDestroy() { Destroy(texture); Destroy(material); Destroy(mesh); }
    }
}
