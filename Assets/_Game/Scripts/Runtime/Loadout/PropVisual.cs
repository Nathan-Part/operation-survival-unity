using UnityEngine;

namespace Game.Runtime
{
    /// Objet posé au sol (tourelle, mine, colis) : racine logique vide + visuel enfant. Le visuel est
    /// le modèle fourni, posé sur le sol, ou une primitive de secours si aucun modèle n'est assigné.
    public static class PropVisual
    {
        public static GameObject Create(string name, Vector3 ground, float rootHeight, GameObject model, PrimitiveType fallback, float fallbackScale)
        {
            var root = new GameObject(name);
            root.transform.position = ground + Vector3.up * rootHeight;
            var visual = model != null ? Object.Instantiate(model) : GameObject.CreatePrimitive(fallback);
            visual.transform.SetParent(root.transform, false);
            if (model == null) visual.transform.localScale = Vector3.one * fallbackScale;
            else visual.transform.position += Vector3.up * (ground.y - LowestPoint(visual, ground.y));
            foreach (var c in visual.GetComponentsInChildren<Collider>()) c.enabled = false;
            return root;
        }

        static float LowestPoint(GameObject go, float fallback)
        {
            float low = float.MaxValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) low = Mathf.Min(low, r.bounds.min.y);
            return low < float.MaxValue ? low : fallback;
        }
    }
}
