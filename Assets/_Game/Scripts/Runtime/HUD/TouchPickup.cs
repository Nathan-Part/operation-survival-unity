using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Bouton tactile « Prendre » : visible seulement près d'une arme au sol. Il simule la touche G, donc mêmes règles que sur PC.
    public class TouchPickup : MonoBehaviour
    {
        const float Interval = 0.2f; // la recherche parcourt tous les ennemis : pas à chaque frame

        WeaponPickup pickup;
        System.Func<bool> blocked;
        TouchGrenades grenades;
        TouchTile tile;
        bool near;
        float next;

        /// Sans écran tactile, touchRoot est null : rien n'est créé.
        public static TouchPickup Install(GameObject touchRoot, GameDatabase db, WeaponPickup pickup, System.Func<bool> blocked)
        {
            if (touchRoot == null) return null;
            var touch = touchRoot.AddComponent<TouchPickup>();
            touch.pickup = pickup; touch.blocked = blocked;
            touch.tile = TouchTile.Create((RectTransform)touch.transform, db, "Prendre", null, TouchControlsRoot.Cell(1, 3), "<Keyboard>/g");
            touch.tile.Show(false);
            return touch;
        }

        void Update()
        {
            if (tile == null) return;
            if (grenades == null) grenades = GetComponent<TouchGrenades>();
            if (Time.time >= next) { next = Time.time + Interval; near = pickup.Available; }
            // À bord ou transformé : pas de ramassage ; pendant le choix d'une grenade, la place est prise.
            tile.Show(near && PlayerMount.Carrier == null && !blocked() && !(grenades != null && grenades.ChoiceOpen));
        }
    }
}
