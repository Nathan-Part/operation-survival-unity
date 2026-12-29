using System;
using UnityEngine;

namespace Game.Runtime
{
    /// Un masque enveloppe la tête, donc la grossit. On réduit la tête et le masque ENSEMBLE (l'os entier) :
    /// proportions crédibles, sans que le visage ne traverse le masque. Sous un masque fermé, la tête du corps
    /// rétrécit encore et le masque garde sa taille ; sur un costume, la tête posée dessus est simplement cachée.
    [DefaultExecutionOrder(40)]
    public class MaskedHead : MonoBehaviour
    {
        public const float Scale = 0.8f;
        /// Sous un masque fermé : assez petit pour le museau de Croâ, assez grand pour que le cou reste plein.
        public const float CoveredScale = 0.45f;

        public float headScale = Scale;
        Renderer[] bare = Array.Empty<Renderer>();
        GameObject under;

        /// Cache `heroHead` tant que ce masque existe ; `replacement` (facultatif) se voit à sa place.
        public void Cover(GameObject heroHead, GameObject replacement)
        {
            bare = heroHead.GetComponentsInChildren<Renderer>(true);
            under = replacement;
            Show(false);
        }

        void LateUpdate()
        {
            SetHead(headScale);
            Show(false); // chaque image : un masque remplacé rend la tête en partant, après l'arrivée du suivant
        }

        void OnDisable() => SetHead(1f);

        void OnDestroy()
        {
            Show(true);
            if (under != null) { if (Application.isPlaying) Destroy(under); else DestroyImmediate(under); }
        }

        void Show(bool visible)
        {
            foreach (var r in bare) if (r != null) r.enabled = visible;
        }

        void SetHead(float scale)
        {
            if (transform.parent != null) transform.parent.localScale = Vector3.one * scale;
        }
    }
}
