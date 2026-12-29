using System.Collections;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Décor de l'accueil selon la carte choisie : image, place du socle et lumière du personnage.
    /// Une seule image en mémoire, deux le temps du fondu ; les changements passent un par un.
    [RequireComponent(typeof(MeshRenderer), typeof(LobbyBackgroundFitter))]
    public class LobbyBackdrop : MonoBehaviour
    {
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), FromMap = Shader.PropertyToID("_FromMap");
        static readonly int FromScale = Shader.PropertyToID("_FromScale"), Blend = Shader.PropertyToID("_Blend");

        [SerializeField] LobbyBackdropLibrary library;
        [SerializeField] Light keyLight, rimLight, standLight;

        Material material;
        LobbyBackgroundFitter fitter;
        LobbyBackdropEntry shown, wanted;
        Texture2D image;

        /// Carte dont le décor est entièrement affiché.
        public string ShownMap => shown?.mapId;
        public Texture2D Image => image;
        public bool Switching { get; private set; }
        /// Décor demandé sombre : les textes changent dès le choix, avec le fondu.
        public bool Dark => (wanted ?? shown)?.dark ?? false;
        /// Centre du socle dans le repère du fond (glisse pendant le fondu).
        public Vector2 Pedestal { get; private set; } = new Vector2(0.48f, 0.272f);

        public void Init(LobbyBackdropLibrary backdrops, Light key, Light rim, Light stand)
        {
            library = backdrops; keyLight = key; rimLight = rim; standLight = stand;
        }

        /// Affiche le décor d'une carte : aussitôt la première fois, en fondu ensuite.
        public void Show(string mapId)
        {
            var entry = library != null ? library.Find(mapId) : null;
            if (entry == null || entry == wanted) return;
            wanted = entry;
            if (material == null)
            {
                material = GetComponent<MeshRenderer>().material;
                fitter = GetComponent<LobbyBackgroundFitter>();
                image = Resources.Load<Texture2D>(LobbyBackdropLibrary.Folder + entry.image);
                shown = entry;
                material.SetTexture(BaseMap, image);
                material.SetFloat(Blend, 1f);
                Pedestal = entry.pedestal;
                Light(entry, entry, 1f);
                fitter.Fit();
            }
            else if (!Switching) StartCoroutine(Switch());
        }

        IEnumerator Switch()
        {
            Switching = true;
            while (wanted != shown)
            {
                var target = wanted;
                var request = Resources.LoadAsync<Texture2D>(LobbyBackdropLibrary.Folder + target.image);
                yield return request;
                if (wanted != target) { Release(request.asset as Texture2D); continue; }

                var next = request.asset as Texture2D;
                var from = shown; var old = image;
                Vector2 scale = CropScale(Aspect(old), Aspect(next), Camera.main != null ? Camera.main.aspect : 16f / 9f);
                Vector2 start = new Vector2((from.pedestal.x - 0.5f) / scale.x + 0.5f, (from.pedestal.y - 0.5f) / scale.y + 0.5f);
                material.SetTexture(FromMap, old);
                material.SetVector(FromScale, scale);
                material.SetFloat(Blend, 0f);
                material.SetTexture(BaseMap, next);
                image = next; Pedestal = start;
                fitter.Fit();

                for (float t = 0f; t < library.fadeSeconds; t += Time.unscaledDeltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / library.fadeSeconds);
                    material.SetFloat(Blend, k);
                    Pedestal = Vector2.Lerp(start, target.pedestal, k);
                    Light(from, target, k);
                    yield return null;
                }
                material.SetFloat(Blend, 1f);
                material.SetTexture(FromMap, null);
                Pedestal = target.pedestal;
                Light(from, target, 1f);
                shown = target;
                if (old != next) Release(old);
            }
            Switching = false;
        }

        void Light(LobbyBackdropEntry a, LobbyBackdropEntry b, float k)
        {
            if (keyLight != null) { keyLight.color = Color.Lerp(a.keyColor, b.keyColor, k); keyLight.intensity = Mathf.Lerp(a.keyIntensity, b.keyIntensity, k); }
            if (rimLight != null) { rimLight.color = Color.Lerp(a.rimColor, b.rimColor, k); rimLight.intensity = Mathf.Lerp(a.rimIntensity, b.rimIntensity, k); }
            if (standLight != null) { standLight.color = Color.Lerp(a.standColor, b.standColor, k); standLight.intensity = Mathf.Lerp(a.standIntensity, b.standIntensity, k); }
            RenderSettings.ambientSkyColor = Color.Lerp(a.ambientSky, b.ambientSky, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(a.ambientEquator, b.ambientEquator, k);
            RenderSettings.ambientGroundColor = Color.Lerp(a.ambientGround, b.ambientGround, k);
        }

        /// Le fond prend la taille de la nouvelle image : garde l'ancienne à sa place exacte pendant le fondu.
        public static Vector2 CropScale(float oldAspect, float newAspect, float viewAspect)
        {
            Vector2 before = LobbyBackgroundFitter.CoverSize(1f, viewAspect, oldAspect), after = LobbyBackgroundFitter.CoverSize(1f, viewAspect, newAspect);
            return new Vector2(after.x / before.x, after.y / before.y);
        }

        static float Aspect(Texture2D texture) => texture != null ? (float)texture.width / texture.height : 16f / 9f;

        static void Release(Texture2D texture) { if (texture != null) Resources.UnloadAsset(texture); }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            Release(image);
        }
    }
}
