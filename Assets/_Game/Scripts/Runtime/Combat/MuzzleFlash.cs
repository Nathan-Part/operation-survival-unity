using UnityEngine;

namespace Game.Runtime
{
    /// Flash de bouche : quad jaune bref (web: makeMuzzleFlash 0.3 m, visible 0.05 s).
    public class MuzzleFlash : MonoBehaviour
    {
        const float Duration = 0.05f; // web: muzzleFlashUntil = now + 0.05
        static readonly Color FlashColor = new Color(1f, 0.815f, 0.375f, 0.95f); // web: 0xffd060

        Renderer quad;
        float hideAt = -1f;

        public static MuzzleFlash Create(Transform parent, Vector3 localPosition, float size = 0.3f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "MuzzleFlash";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = SharedMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            var flash = go.AddComponent<MuzzleFlash>();
            flash.quad = renderer;
            return flash;
        }

        static Material shared;

        /// Étoile dégradée générée une fois : un carré plein se voyait comme un panneau jaune.
        static Material SharedMaterial()
        {
            if (shared != null) return shared;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v), spikes = Mathf.Abs(Mathf.Cos(2.5f * Mathf.Atan2(v, u)));
                    float a = Mathf.Clamp01(1f - r / Mathf.Lerp(0.35f, 1f, spikes * spikes * spikes));
                    tex.SetPixel(x, y, Color.Lerp(FlashColor, Color.white, Mathf.Clamp01(1f - r * 2.5f)) * new Color(1f, 1f, 1f, Mathf.Sqrt(a)));
                }
            tex.Apply();
            return shared = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }

        public void Flash()
        {
            gameObject.SetActive(true);
            if (Camera.main != null) transform.rotation = Quaternion.LookRotation(transform.position - Camera.main.transform.position) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            hideAt = Time.time + Duration;
            enabled = true;
        }

        void Update()
        {
            if (hideAt >= 0f && Time.time >= hideAt)
            {
                gameObject.SetActive(false);
                hideAt = -1f;
            }
        }
    }
}
