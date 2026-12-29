using UnityEngine;

namespace Game.Runtime
{
    /// Point rouge d'une optique : toujours sur l'axe de la caméra, visible seulement à travers la fenêtre du viseur.
    public class SightReticle : MonoBehaviour
    {
        const float Size = 0.012f, WindowX = 0.016f, WindowY = 0.011f; // mètres
        static readonly Color Tint = new Color(1f, 0.16f, 0.1f, 1f);

        Vector3 lens;
        Renderer quad;

        public bool Shown => quad != null && quad.enabled;

        public static SightReticle Create(Transform viewmodel, Vector3 lens)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "SightReticle";
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            go.transform.SetParent(viewmodel, false);
            go.transform.localScale = Vector3.one * Size;
            var reticle = go.AddComponent<SightReticle>();
            reticle.lens = lens;
            reticle.quad = go.GetComponent<Renderer>();
            reticle.quad.sharedMaterial = SharedMaterial();
            reticle.quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            reticle.quad.enabled = false;
            return reticle;
        }

        /// À appeler après la pose de l'arme (parent = caméra).
        public void Place(float adsT)
        {
            var viewmodel = transform.parent;
            var camera = viewmodel.parent;
            if (camera == null) { quad.enabled = false; return; }
            float depth = camera.InverseTransformPoint(viewmodel.TransformPoint(lens)).z;
            transform.position = camera.TransformPoint(0f, 0f, depth);
            transform.rotation = camera.rotation;
            var offset = transform.localPosition - lens;
            quad.enabled = adsT > 0.5f && depth > 0f && Mathf.Abs(offset.x) < WindowX && Mathf.Abs(offset.y) < WindowY;
        }

        static Material shared;

        /// Point central et cercle fin, générés une fois.
        static Material SharedMaterial()
        {
            if (shared != null) return shared;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    float dot = Mathf.Clamp01((0.14f - r) / 0.03f);
                    float ring = Mathf.Clamp01((0.06f - Mathf.Abs(r - 0.85f)) / 0.03f) * 0.85f;
                    float halo = Mathf.Clamp01(1f - r / 0.3f) * 0.25f;
                    var c = Color.Lerp(Tint, Color.white, dot * 0.25f);
                    c.a = Mathf.Max(dot, Mathf.Max(ring, halo));
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return shared = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }
    }
}
