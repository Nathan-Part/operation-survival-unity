using System.Collections.Generic;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Couleur principale d'un personnage ou d'une arme. La texture du modèle est recolorée UNE fois sur la carte
    /// graphique, puis lue comme n'importe quelle texture : aucun coût par image, shader glTF inchangé.
    /// Le modèle importé n'est jamais modifié : les ennemis qui portent la même arme gardent la couleur d'origine.
    public static class ModelPainter
    {
        const int MaxSize = 2048; // ~22 Mo par texture peinte, libérés avec le dernier modèle qui la porte

        static readonly int BaseColorTexture = Shader.PropertyToID("baseColorTexture"), BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly int Mask = Shader.PropertyToID("_Mask"), Paint_ = Shader.PropertyToID("_Paint");
        static readonly int Reference = Shader.PropertyToID("_Reference"), Contrast = Shader.PropertyToID("_Contrast");

        internal class Coat
        {
            public Material source, material;
            public PaintZone zone;
            public string hex;
            public RenderTexture texture;
            public readonly HashSet<PaintedModel> users = new HashSet<PaintedModel>();
        }

        static readonly List<Coat> coats = new List<Coat>();
        static Material baker;

        /// Textures peintes en mémoire (contrôle des fuites).
        public static int CoatCount { get { Sweep(); return coats.Count; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            foreach (var coat in coats) Free(coat);
            coats.Clear();
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        static void OnSceneUnloaded(UnityEngine.SceneManagement.Scene _) => Sweep();

        /// Téléphone : une texture calculée peut être perdue quand le jeu passe en arrière-plan.
        static void OnFocus(bool focused)
        {
            if (!focused) return;
            foreach (var coat in coats)
                if (coat.texture != null && !coat.texture.IsCreated()) Bake(coat);
        }

        /// Peint `root` avec la couleur choisie dans la sauvegarde pour ce personnage ou cette arme.
        public static void Apply(GameObject root, GameDatabase db, SaveData save, string target)
        {
            if (db == null || save == null || string.IsNullOrEmpty(target)) return;
            Paint(root, db.paintLibrary, target, db.economyConfig != null ? db.economyConfig.PaintHex(ShopRules.PaintOf(save, target)) : null);
        }

        /// `hex` null : couleur d'origine. Peut être rappelé à volonté sur le même modèle.
        public static void Paint(GameObject root, PaintLibrary library, string target, string hex)
        {
            if (root == null) return;
            var painted = root.GetComponent<PaintedModel>();
            if (painted == null)
            {
                if (hex == null || library == null || library.bakeShader == null) return;
                painted = root.AddComponent<PaintedModel>();
                painted.Collect(library, target);
            }
            painted.Wear(library, hex);
        }

        public static Texture BaseTexture(Material material) =>
            material == null ? null
            : material.HasProperty(BaseColorTexture) ? material.GetTexture(BaseColorTexture)
            : material.HasProperty(BaseMap) ? material.GetTexture(BaseMap) : null;

        internal static Coat Take(PaintedModel user, PaintLibrary library, Material source, PaintZone zone, string hex)
        {
            Sweep();
            var coat = coats.Find(c => c.source == source && c.hex == hex);
            if (coat == null)
            {
                if (baker == null) baker = new Material(library.bakeShader) { hideFlags = HideFlags.DontSave };
                coat = new Coat { source = source, zone = zone, hex = hex };
                if (!Bake(coat)) return null;
                coat.material = new Material(source) { name = source.name + " " + hex };
                coat.material.SetTexture(source.HasProperty(BaseColorTexture) ? BaseColorTexture : BaseMap, coat.texture);
                coats.Add(coat);
            }
            coat.users.Add(user);
            return coat;
        }

        internal static void Release(PaintedModel user, Coat coat)
        {
            coat.users.Remove(user);
            if (coat.users.Count == 0 && coats.Remove(coat)) Free(coat);
        }

        static bool Bake(Coat coat)
        {
            var mask = Resources.Load<Texture2D>(PaintLibrary.MaskFolder + coat.zone.mask);
            var map = coat.zone.baseMap;
            if (mask == null || map == null || !ColorUtility.TryParseHtmlString(coat.hex, out var paint))
            {
                Debug.LogWarning($"ModelPainter: masque '{coat.zone.mask}' ou couleur '{coat.hex}' illisible — couleur d'origine gardée.");
                return false;
            }
            if (coat.texture == null)
            {
                float scale = Mathf.Min(1f, MaxSize / (float)Mathf.Max(map.width, map.height));
                coat.texture = new RenderTexture(Mathf.RoundToInt(map.width * scale), Mathf.RoundToInt(map.height * scale), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = $"Paint {coat.zone.mask} {coat.hex}", useMipMap = true, autoGenerateMips = false,
                    wrapMode = map.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = Mathf.Max(2, map.anisoLevel),
                };
            }
            baker.SetTexture(Mask, mask);
            baker.SetVector(Paint_, new Vector4(paint.r, paint.g, paint.b, 1f)); // SetVector : pas de conversion linéaire
            baker.SetFloat(Reference, Mathf.Max(0.02f, coat.zone.reference));
            baker.SetFloat(Contrast, coat.zone.contrast);
            var active = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = true;
            Graphics.Blit(map, coat.texture, baker);
            GL.sRGBWrite = srgb;
            RenderTexture.active = active;
            coat.texture.GenerateMips();
            baker.SetTexture(Mask, null);
            Resources.UnloadAsset(mask);
            return true;
        }

        /// Un modèle jamais activé ne prévient pas quand il est détruit : on retire ici ceux qui ont disparu.
        static void Sweep()
        {
            for (int i = coats.Count - 1; i >= 0; i--)
            {
                coats[i].users.RemoveWhere(u => u == null);
                if (coats[i].users.Count > 0) continue;
                Free(coats[i]);
                coats.RemoveAt(i);
            }
        }

        static void Free(Coat coat)
        {
            if (coat.texture != null) { coat.texture.Release(); Drop(coat.texture); }
            if (coat.material != null) Drop(coat.material);
        }

        static void Drop(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }
}
