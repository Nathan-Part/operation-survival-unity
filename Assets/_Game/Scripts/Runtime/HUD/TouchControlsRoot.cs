using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Joysticks virtuels (D3/D11) : stick gauche -> <Gamepad>/leftStick, drag droite -> PlayerLook,
    /// boutons saut/dash/recharge -> boutons gamepad. Créé seulement si un écran tactile est présent.
    public static class TouchControlsRoot
    {
        /// Grille des boutons du pouce droit, depuis le coin bas droit : colonne 0 contre l'encoche, rangée 0 en bas.
        /// Au plus près du pouce (colonnes 0 à 2, rangées 0 et 1) : sauter, dash, recharger, lancer, choisir le type, se soigner ou tirer à bord.
        public static Vector2 Cell(int column, int row) =>
            new Vector2(-TouchHudLayout.Side - ButtonSize.x * 0.5f - column * (ButtonSize.x + 12f), TouchHudLayout.Bottom + ButtonSize.y * 0.5f + row * (ButtonSize.y + 12f));
        public static readonly Vector2 ButtonSize = new Vector2(120f, 92f);

        public static GameObject CreateIfNeeded(PlayerLook look)
        {
            if (Touchscreen.current == null) return null;

            var root = new GameObject("TouchControls");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            root.AddComponent<GraphicRaycaster>();
            var rootRect = (RectTransform)root.transform;

            // Zone de visée : moitié droite de l'écran
            var lookArea = new GameObject("LookArea");
            lookArea.transform.SetParent(rootRect, false);
            var lookImage = lookArea.AddComponent<Image>();
            lookImage.color = new Color(0f, 0f, 0f, 0.001f); // invisible mais raycastable
            var lookRect = (RectTransform)lookArea.transform;
            lookRect.anchorMin = new Vector2(0.5f, 0f);
            lookRect.anchorMax = new Vector2(1f, 1f);
            lookRect.sizeDelta = Vector2.zero;
            var drag = lookArea.AddComponent<TouchLookArea>();
            drag.look = look;

            // Stick gauche
            var stickBack = new GameObject("MoveStick");
            stickBack.transform.SetParent(rootRect, false);
            var backImage = stickBack.AddComponent<Image>();
            backImage.sprite = HudBuild.CircleSprite();
            backImage.color = new Color(0.07f, 0.078f, 0.105f, 0.55f);
            var backRect = (RectTransform)stickBack.transform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 0f);
            backRect.pivot = new Vector2(0.5f, 0.5f);
            backRect.anchoredPosition = new Vector2(275f, 206f); // hors encoche, sous les informations
            backRect.sizeDelta = new Vector2(260f, 260f);

            var knob = new GameObject("Knob");
            knob.transform.SetParent(backRect, false);
            var knobImage = knob.AddComponent<Image>();
            knobImage.sprite = HudBuild.CircleSprite();
            knobImage.color = new Color(HudBuild.Violet.r, HudBuild.Violet.g, HudBuild.Violet.b, 0.8f);
            ((RectTransform)knob.transform).sizeDelta = new Vector2(110f, 110f);
            var stick = knob.AddComponent<OnScreenStick>();
            stick.movementRange = 90f;
            SetControlPath(stick, "<Gamepad>/leftStick");

            AddButton(rootRect, "Saut", Cell(0, 1), "<Gamepad>/buttonSouth");
            AddButton(rootRect, "Dash", Cell(0, 0), "<Gamepad>/buttonEast");
            AddButton(rootRect, "Glissade", Cell(0, 3), "<Gamepad>/rightStickPress");
            AddButton(rootRect, "Recharge", Cell(1, 0), "<Gamepad>/buttonWest");
            AddButton(rootRect, "Danse", Cell(0, 4), "<Gamepad>/dpad/up");

            return root;
        }

        internal static GameObject AddButton(RectTransform parent, string label, Vector2 position, string controlPath)
        {
            var go = new GameObject($"Button_{label}");
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            HudBuild.Bevel(image, new Color(0.07f, 0.078f, 0.105f, 0.72f), new Color(HudBuild.Violet.r, HudBuild.Violet.g, HudBuild.Violet.b, 0.85f)); // cartouche du HUD
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = ButtonSize;
            var button = go.AddComponent<OnScreenButton>();
            SetControlPath(button, controlPath);

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(rect, false);
            var text = textGo.AddComponent<Text>();
            text.font = HudBuild.UiFont;
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.color = HudBuild.Muted;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = label;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 20; text.resizeTextMaxSize = 28; // « Altitude + » tient dans le bouton
            ((RectTransform)textGo.transform).sizeDelta = ButtonSize - new Vector2(12f, 0f);
            return go;
        }

        static void SetControlPath(OnScreenControl control, string path)
        {
            control.controlPath = path; // propriété publique sur OnScreenControl (Input System 1.19)
        }
    }

    public class TouchLookArea : MonoBehaviour, IDragHandler
    {
        public PlayerLook look;
        public float touchSensitivity = 2.5f;

        public void OnDrag(PointerEventData eventData)
        {
            if (look != null) look.AddLook(eventData.delta * touchSensitivity * 0.1f);
        }
    }
}
