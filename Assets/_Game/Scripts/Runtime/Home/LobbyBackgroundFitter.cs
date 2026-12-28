using UnityEngine;

namespace Game.Runtime
{
    /// Le quad de fond du lobby couvre toujours tout l'écran, sans déformer l'image (équivalent du
    /// `background-size: cover` du web) : placé face à la caméra, donc sans effet de trapèze même
    /// quand elle est inclinée, et recalculé dès que la caméra ou le format d'écran change (fenêtre
    /// redimensionnée, rotation du téléphone). Actif aussi hors Play pour que l'aperçu soit fidèle.
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    public class LobbyBackgroundFitter : MonoBehaviour
    {
        public Camera targetCamera;

        const float FallbackImageAspect = 16f / 9f;

        void OnEnable() => Fit();
        void LateUpdate() => Fit();

        public void Fit()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;

            Transform view = cam.transform;
            float depth = Vector3.Dot(transform.position - view.position, view.forward);
            if (depth <= 0.01f) return; // quad derriere ou sur la camera : rien a ajuster

            Vector3 position = view.position + view.forward * depth;
            Vector2 size = CoverSize(2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), cam.aspect, ImageAspect());
            var scale = new Vector3(size.x, size.y, 1f);

            // N'écrit que si quelque chose a changé : hors Play, la scène n'est pas marquée modifiée en boucle.
            if ((transform.position - position).sqrMagnitude < 1e-6f && (transform.localScale - scale).sqrMagnitude < 1e-6f
                && Quaternion.Angle(transform.rotation, view.rotation) < 0.01f) return;
            transform.SetPositionAndRotation(position, view.rotation); // la face visible du Quad regarde vers -Z local
            transform.localScale = scale;
        }

        /// Plus petite taille au format de l'image qui recouvre une vue de hauteur `viewHeight`.
        public static Vector2 CoverSize(float viewHeight, float viewAspect, float imageAspect)
        {
            float height = Mathf.Max(viewHeight, viewHeight * viewAspect / imageAspect);
            return new Vector2(height * imageAspect, height);
        }

        float ImageAspect()
        {
            var material = GetComponent<MeshRenderer>().sharedMaterial;
            var texture = material != null ? material.mainTexture : null;
            return texture != null && texture.height > 0 ? (float)texture.width / texture.height : FallbackImageAspect;
        }
    }
}
