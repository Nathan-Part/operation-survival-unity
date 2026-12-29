using Game.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Bouton tactile d'un consommable : cartouche du HUD, icône et stock.
    /// Masqué par CanvasGroup et non SetActive : désactiver le dernier bouton retirerait le clavier virtuel en plein appui.
    public class TouchTile
    {
        CanvasGroup group;
        bool hasIcon;

        public RectTransform Rect { get; private set; }
        public Text Label { get; private set; }
        public bool Visible => group.blocksRaycasts;

        /// path : touche simulée ; null pour un bouton d'interface (voir OnTap). key : fiche du consommable, ou null.
        public static TouchTile Create(RectTransform root, GameDatabase db, string name, string key, Vector2 at, string path)
        {
            var tile = new TouchTile();
            var button = TouchControlsRoot.AddButton(root, name, at, path ?? "");
            if (path == null) Object.DestroyImmediate(button.GetComponent<OnScreenButton>());
            tile.Rect = (RectTransform)button.transform;
            var size = tile.Rect.sizeDelta;
            tile.group = button.AddComponent<CanvasGroup>();

            var data = key != null ? System.Array.Find(db.consumables, c => c != null && c.key == key) : null;
            tile.hasIcon = data != null && data.icon != null;
            tile.Label = button.GetComponentInChildren<Text>();
            var rect = tile.Label.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(tile.hasIcon ? size.x * 0.5f + 8f : 4f, 0f); rect.offsetMax = new Vector2(-6f, 0f);
            tile.Label.resizeTextForBestFit = false;
            tile.Label.fontSize = tile.hasIcon || key == null ? 26 : 18;
            if (!tile.hasIcon) { if (data != null) tile.Label.text = data.displayName; return tile; }

            var icon = HudBuild.MakeImage(tile.Rect, Color.white, "Icon");
            icon.sprite = data.icon; icon.preserveAspect = true; icon.raycastTarget = false;
            var r = icon.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2((size.x - 92f) * 0.5f, 0f); r.sizeDelta = new Vector2(54f, 54f);
            return tile;
        }

        public void OnTap(System.Action action)
        {
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entry.callback.AddListener(_ => action());
            Rect.gameObject.AddComponent<EventTrigger>().triggers.Add(entry);
        }

        public void Show(bool on, float alpha = 1f) { group.blocksRaycasts = on; group.alpha = on ? alpha : 0f; }
        /// Visible mais traversé par le doigt : la visée continue dessous.
        public void ShowOnly(float alpha) { group.blocksRaycasts = false; group.alpha = alpha; }
        public void SetStock(int n) => SetText($"×{n}");
        public void SetText(string text) { if (hasIcon) Label.text = text; } // sans icône, le nom reste affiché
    }
}
