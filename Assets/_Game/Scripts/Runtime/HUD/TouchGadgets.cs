using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Boutons tactiles des gadgets : icône et stock, visibles seulement s'il en reste (ou si la balise posée attend le retour).
    /// Chaque bouton simule la touche clavier du gadget : mêmes règles que sur PC, tout passe par PlayerInputBridge.
    public class TouchGadgets : MonoBehaviour
    {
        const int Column = 3; // la plus à gauche ; empilés depuis le bas, sans trou

        ConsumableThrower thrower;
        System.Func<bool> blocked;
        TouchGrenades grenades;
        readonly TouchTile[] tiles = new TouchTile[GadgetController.Keys.Length];

        /// Sans écran tactile, touchRoot est null : rien n'est créé.
        public static TouchGadgets Install(GameObject touchRoot, GameDatabase db, ConsumableThrower thrower, System.Func<bool> blocked)
        {
            if (touchRoot == null) return null;
            var touch = touchRoot.AddComponent<TouchGadgets>();
            touch.thrower = thrower; touch.blocked = blocked;
            for (int i = 0; i < touch.tiles.Length; i++)
            {
                string key = GadgetController.Keys[i];
                touch.tiles[i] = TouchTile.Create((RectTransform)touch.transform, db, key, key, TouchControlsRoot.Cell(Column, i), $"<Keyboard>/{GadgetController.KeyLabel(key)}");
            }
            touch.Update();
            return touch;
        }

        public bool IsVisible(string key) => tiles[System.Array.IndexOf(GadgetController.Keys, key)].Visible;

        bool Offers(string key)
        {
            if (PlayerMount.Carrier != null || (blocked != null && blocked())) return false; // à bord ou transformé : pas de gadget
            if (thrower.Hardcore && (key == GadgetController.EnergyCellKey || key == GadgetController.RepairDroneKey)) return false;
            return thrower.HasStock(key) || !thrower.Gadgets.NeedsStock(key);
        }

        void Update()
        {
            if (thrower == null) return;
            if (grenades == null) grenades = GetComponent<TouchGrenades>();
            int shown = 0;
            for (int i = tiles.Length - 1; i >= 0; i--)
            {
                string key = GadgetController.Keys[i];
                bool on = Offers(key);
                int row = on ? shown++ : 0;
                if (row >= TouchGrenades.ChoiceRow && grenades != null && grenades.ChoiceOpen) on = false; // place au choix du type, le temps de choisir
                tiles[i].Show(on);
                if (!on) continue;
                tiles[i].Rect.anchoredPosition = TouchControlsRoot.Cell(Column, row);
                tiles[i].SetText(thrower.Gadgets.NeedsStock(key) ? $"×{thrower.Stock(key)}" : "↩");
            }
        }
    }
}
