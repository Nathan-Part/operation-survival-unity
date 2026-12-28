using UnityEngine;

namespace Game.Runtime
{
    /// Un masque enveloppe la tête, donc la grossit. On réduit la tête et le masque ENSEMBLE (l'os entier) :
    /// proportions crédibles, sans que le visage ne traverse le masque.
    [DefaultExecutionOrder(40)]
    public class MaskedHead : MonoBehaviour
    {
        public const float Scale = 0.8f;

        void LateUpdate() => SetHead(Scale);
        void OnDisable() => SetHead(1f);

        void SetHead(float scale)
        {
            if (transform.parent != null) transform.parent.localScale = Vector3.one * scale;
        }
    }
}
