using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Posé par ModelPainter sur un modèle peint : retient ses matériaux d'origine et rend sa texture en partant.
    public class PaintedModel : MonoBehaviour
    {
        class Slot { public Renderer renderer; public int index; public Material original; public PaintZone zone; public ModelPainter.Coat coat; }

        readonly List<Slot> slots = new List<Slot>();

        internal void Collect(PaintLibrary library, string target)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var zone = library.Find(target, ModelPainter.BaseTexture(materials[i]));
                    if (zone != null) slots.Add(new Slot { renderer = r, index = i, original = materials[i], zone = zone });
                }
            }
        }

        internal void Wear(PaintLibrary library, string hex)
        {
            foreach (var slot in slots)
            {
                if (slot.renderer == null || slot.coat?.hex == hex) continue;
                var old = slot.coat;
                slot.coat = hex != null ? ModelPainter.Take(this, library, slot.original, slot.zone, hex) : null;
                var materials = slot.renderer.sharedMaterials;
                materials[slot.index] = slot.coat != null ? slot.coat.material : slot.original;
                slot.renderer.sharedMaterials = materials;
                if (old != null && !slots.Exists(s => s.coat == old)) ModelPainter.Release(this, old);
            }
        }

        void OnDestroy()
        {
            foreach (var slot in slots)
                if (slot.coat != null) { ModelPainter.Release(this, slot.coat); slot.coat = null; }
        }
    }
}
