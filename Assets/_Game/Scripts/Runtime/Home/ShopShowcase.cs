using UnityEngine;

namespace Game.Runtime
{
    /// Vitrine 3D de la boutique : un seul article à la fois (arme, boost, consommable), centré devant la
    /// caméra, ramené à une taille d'écran constante quel que soit son gabarit, et qui tourne lentement.
    public class ShopShowcase
    {
        const float CameraDistance = 3f;
        const float RadiansPerSecond = 0.8f; // web: main.js:5450
        // Au-dessus du socle peint sur le fond (même repère que le perso).
        static readonly Vector2 ScreenCenter = new Vector2(0.48f, 0.54f);

        readonly Transform pivot;
        GameObject instance;
        string shownKey;

        /// Article affiché (null : vitrine vide).
        public GameObject Shown => instance;

        public ShopShowcase()
        {
            pivot = new GameObject("ShopShowcase").transform;
            pivot.gameObject.SetActive(false);
        }

        public bool Visible
        {
            get => pivot != null && pivot.gameObject.activeSelf;
            set { if (pivot != null) pivot.gameObject.SetActive(value); }
        }

        /// `viewFraction` : plus grande dimension de l'article, en part de la hauteur de vue.
        /// Article sans modèle : vitrine vide, jamais de forme de secours.
        public void Show(string key, GameObject prefab, Quaternion rotation, float viewFraction)
        {
            if (pivot == null || key == shownKey) return;
            shownKey = key;
            if (instance != null) { instance.SetActive(false); Object.Destroy(instance); }
            instance = null;
            pivot.rotation = Quaternion.identity;
            pivot.localScale = Vector3.one;
            var cam = Camera.main;
            if (prefab == null || cam == null) return;

            pivot.position = cam.ViewportToWorldPoint(new Vector3(ScreenCenter.x, ScreenCenter.y, CameraDistance));
            instance = Object.Instantiate(prefab, pivot);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = rotation;

            var bounds = LocalBounds();
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 1e-4f);
            float viewHeight = 2f * CameraDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float scale = viewFraction * viewHeight / largest;
            instance.transform.localScale *= scale;
            instance.transform.localPosition = -bounds.center * scale;
        }

        /// Boîte englobante de l'article dans le repère de la vitrine (tous ses maillages réunis).
        Bounds LocalBounds()
        {
            var result = new Bounds();
            bool any = false;
            foreach (var f in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                var b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                    var p = pivot.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (any) result.Encapsulate(p); else { result = new Bounds(p, Vector3.zero); any = true; }
                }
            }
            return result;
        }

        public void Tick(float deltaTime)
        {
            if (Visible) pivot.Rotate(Vector3.up, RadiansPerSecond * Mathf.Rad2Deg * deltaTime, Space.World);
        }
    }
}
