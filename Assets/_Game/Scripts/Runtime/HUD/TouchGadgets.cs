using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Boutons tactiles des gadgets : icône et stock, visibles seulement s'il en reste (ou si la balise posée attend le retour).
    /// Chaque bouton simule la touche clavier du gadget : mêmes règles que sur PC, tout passe par PlayerInputBridge.
    public class TouchGadgets : MonoBehaviour
    {
        const float Right = -330f, Y = 80f, Step = 118f;
        static readonly Vector2 Size = new Vector2(108f, 84f);

        ConsumableThrower thrower;
        System.Func<bool> blocked;
        readonly CanvasGroup[] groups = new CanvasGroup[GadgetController.Keys.Length];
        readonly Text[] labels = new Text[GadgetController.Keys.Length];
        readonly bool[] hasIcon = new bool[GadgetController.Keys.Length];

        /// Sans écran tactile, touchRoot est null : rien n'est créé.
        public static TouchGadgets Install(GameObject touchRoot, GameDatabase db, ConsumableThrower thrower, System.Func<bool> blocked)
        {
            if (touchRoot == null) return null;
            var touch = touchRoot.AddComponent<TouchGadgets>();
            touch.thrower = thrower; touch.blocked = blocked;
            for (int i = 0; i < GadgetController.Keys.Length; i++) touch.Build(i, db);
            touch.Update();
            return touch;
        }

        void Build(int i, GameDatabase db)
        {
            string key = GadgetController.Keys[i];
            var button = TouchControlsRoot.AddButton((RectTransform)transform, key, new Vector2(Right, Y), $"<Keyboard>/{GadgetController.KeyLabel(key)}");
            ((RectTransform)button.transform).sizeDelta = Size;
            groups[i] = button.AddComponent<CanvasGroup>();

            var data = System.Array.Find(db.consumables, c => c != null && c.key == key);
            hasIcon[i] = data != null && data.icon != null;
            var label = labels[i] = button.GetComponentInChildren<Text>();
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(hasIcon[i] ? 62f : 4f, 0f); rect.offsetMax = new Vector2(-6f, 0f);
            label.fontSize = hasIcon[i] ? 26 : 18;
            if (!hasIcon[i]) { label.text = data != null ? data.displayName : key; return; }

            var icon = HudBuild.MakeImage((RectTransform)button.transform, Color.white, "Icon");
            icon.sprite = data.icon; icon.preserveAspect = true; icon.raycastTarget = false;
            var r = icon.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(8f, 0f); r.sizeDelta = new Vector2(54f, 54f);
        }

        public bool IsVisible(string key) => groups[System.Array.IndexOf(GadgetController.Keys, key)].blocksRaycasts;

        bool Offers(string key)
        {
            if (PlayerMount.Carrier != null || (blocked != null && blocked())) return false; // à bord ou transformé : pas de gadget
            if (thrower.Hardcore && (key == GadgetController.EnergyCellKey || key == GadgetController.RepairDroneKey)) return false;
            return thrower.HasStock(key) || !thrower.Gadgets.NeedsStock(key);
        }

        // Masqué par CanvasGroup et non SetActive : désactiver le dernier bouton retirerait le clavier virtuel en plein appui.
        void Update()
        {
            if (thrower == null) return;
            int shown = 0;
            for (int i = GadgetController.Keys.Length - 1; i >= 0; i--)
            {
                string key = GadgetController.Keys[i];
                bool on = Offers(key);
                groups[i].alpha = on ? 1f : 0f;
                groups[i].blocksRaycasts = on;
                if (!on) continue;
                ((RectTransform)groups[i].transform).anchoredPosition = new Vector2(Right - Step * shown++, Y); // rangés contre le pouce droit, sans trou
                if (hasIcon[i]) labels[i].text = thrower.Gadgets.NeedsStock(key) ? $"×{thrower.Stock(key)}" : "↩";
            }
        }
    }
}
