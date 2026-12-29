using UnityEngine;

namespace Game.Runtime
{
    /// Départ de coup du canon de l'EXOSUIT : un jet de feu dans l'axe du fût, une bouffée au frein de bouche et un éclair sur le décor.
    public class CannonFlash : MonoBehaviour
    {
        const float Duration = 0.07f;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static Material jetMaterial;
        static Mesh jetMesh;

        MeshRenderer jet, puff;
        Light glow;
        MaterialPropertyBlock block;
        float left;

        public static CannonFlash Create(Transform muzzle)
        {
            var go = new GameObject("CannonFlash");
            go.transform.SetParent(muzzle, false);
            var flash = go.AddComponent<CannonFlash>();
            flash.block = new MaterialPropertyBlock();
            flash.jet = Part(go.transform, "Jet", JetMesh(), JetMaterial());
            flash.puff = Part(go.transform, "Puff", QuadMesh(), BlastEffect.SoftMaterial());
            flash.glow = go.AddComponent<Light>();
            flash.glow.type = LightType.Point;
            flash.glow.color = new Color(1f, 0.55f, 0.2f);
            flash.glow.range = 7f;
            flash.glow.shadows = LightShadows.None;
            go.SetActive(false);
            return flash;
        }

        static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        public void Flash()
        {
            left = Duration;
            gameObject.SetActive(true);
            jet.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            jet.transform.localScale = new Vector3(0.34f, 0.34f, Random.Range(0.7f, 1f));
            Show();
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0f) { gameObject.SetActive(false); return; }
            Show();
        }

        void Show()
        {
            float k = Mathf.Clamp01(left / Duration);
            Tint(jet, new Color(2.6f, 2.2f, 1.8f, k));
            Tint(puff, new Color(2.4f, 0.95f, 0.25f, 0.55f * k));
            puff.transform.localScale = Vector3.one * Mathf.Lerp(0.62f, 0.4f, k);
            if (Camera.main != null) puff.transform.rotation = Camera.main.transform.rotation;
            glow.intensity = 9f * k;
        }

        void Tint(Renderer r, Color c) { block.SetColor(ColorId, c); r.SetPropertyBlock(block); }

        /// Trois lames croisées le long du fût : le jet garde du volume sous tous les angles.
        static Mesh JetMesh()
        {
            if (jetMesh != null) return jetMesh;
            var points = new Vector3[12]; var uv = new Vector2[12]; var colors = new Color[12]; var faces = new int[18];
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f; var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f; int o = i * 4;
                points[o] = -side; points[o + 1] = side; points[o + 2] = side + Vector3.forward; points[o + 3] = -side + Vector3.forward;
                uv[o] = new Vector2(0f, 0f); uv[o + 1] = new Vector2(1f, 0f); uv[o + 2] = new Vector2(1f, 1f); uv[o + 3] = new Vector2(0f, 1f);
                for (int c = 0; c < 4; c++) colors[o + c] = Color.white;
                int[] f = { 0, 2, 1, 0, 3, 2 };
                for (int t = 0; t < 6; t++) faces[i * 6 + t] = o + f[t];
            }
            return jetMesh = Build("CannonJet", points, uv, colors, faces);
        }

        static Mesh quad;
        static Mesh QuadMesh()
        {
            if (quad != null) return quad;
            return quad = Build("CannonPuff",
                new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                new[] { Color.white, Color.white, Color.white, Color.white }, new[] { 0, 2, 1, 0, 3, 2 });
        }

        static Mesh Build(string name, Vector3[] points, Vector2[] uv, Color[] colors, int[] faces)
        {
            var mesh = new Mesh { name = name, vertices = points, uv = uv, colors = colors, triangles = faces };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// Flamme effilée calculée une fois : cœur presque blanc à la bouche, orange puis rouge sombre à la pointe, bord rongé par le bruit.
        static Material JetMaterial()
        {
            if (jetMaterial != null) return jetMaterial;
            const int w = 48, h = 128;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f), v = (y + 0.5f) / h;
                    float noise = Mathf.PerlinNoise(x * 0.16f + 3f, y * 0.07f) * 0.65f + Mathf.PerlinNoise(x * 0.34f, y * 0.17f + 7f) * 0.35f;
                    float width = Mathf.Lerp(0.42f, 0.72f, Mathf.Clamp01(v * 5f)) * Mathf.Pow(1f - v, 0.7f); // étroit au fût, gonflé, puis en pointe
                    float d = Mathf.Clamp01(1f - u / Mathf.Max(0.02f, width * (0.55f + noise * 0.9f)));
                    float hot = Mathf.Clamp01(d * 1.5f * (1.15f - v));
                    var c = hot < 0.5f ? Color.Lerp(new Color(0.5f, 0.07f, 0.01f), new Color(1f, 0.4f, 0.06f), hot * 2f) : Color.Lerp(new Color(1f, 0.4f, 0.06f), new Color(1f, 0.9f, 0.62f), hot * 2f - 1f);
                    c.a = Mathf.SmoothStep(0f, 1f, d * 2.2f) * Mathf.Clamp01((1f - v) * 3f);
                    pixels[y * w + x] = c;
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(pixels);
            tex.Apply();
            return jetMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }
    }
}
