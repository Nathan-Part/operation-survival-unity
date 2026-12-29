using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Jauge de temps du raptor, sous la barre du compagnon, et ses boutons tactiles (appeler/descendre, mordre).
    public class HudRaptor : MonoBehaviour
    {
        RaptorRide ride;
        LoadoutController loadout;
        GameObject panel, callButton, biteButton;
        RectTransform fill;
        Text label, callLabel;

        public void Init(RectTransform root, RaptorRide ride, LoadoutController loadout)
        {
            this.ride = ride; this.loadout = loadout;
            var back = HudBuild.MakeImage(root, new Color(0f, 0f, 0f, 0.6f), "RaptorBar");
            var rect = back.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -168f); // sous la barre du compagnon
            rect.sizeDelta = new Vector2(460f, 18f);
            var fillImage = HudBuild.MakeImage(rect, new Color(0.78f, 0.12f, 0.10f), "Fill");
            fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.sizeDelta = Vector2.zero;
            label = HudBuild.MakeText(rect, "", 14, TextAnchor.MiddleCenter, "Label");
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one; label.rectTransform.sizeDelta = Vector2.zero;
            panel = back.gameObject;
            panel.SetActive(false);

            var touch = GameObject.Find("TouchControls");
            if (touch == null) return;
            callButton = TouchControlsRoot.AddButton((RectTransform)touch.transform, "Raptor", new Vector2(-500f, 340f), "<Gamepad>/leftShoulder");
            biteButton = TouchControlsRoot.AddButton((RectTransform)touch.transform, "Morsure", new Vector2(-500f, 220f), "<Gamepad>/rightShoulder");
            callLabel = callButton.GetComponentInChildren<Text>();
            callButton.SetActive(false); biteButton.SetActive(false);
        }

        void Update()
        {
            if (ride == null) return;
            bool riding = ride.IsRiding;
            if (panel.activeSelf != riding) panel.SetActive(riding);
            if (riding)
            {
                fill.anchorMax = new Vector2(ride.TimeLeft / RaptorRide.Duration, 1f);
                label.text = callButton != null ? $"RAPTOR — {Mathf.CeilToInt(ride.TimeLeft)} s" : $"RAPTOR — {Mathf.CeilToInt(ride.TimeLeft)} s   ·   X mordre   ·   5 descendre";
            }
            if (callButton == null) return;
            bool offer = !riding && PlayerMount.Carrier == null && loadout.Model.IsReady("raptor");
            if (callButton.activeSelf != (riding || offer)) callButton.SetActive(riding || offer);
            if (biteButton.activeSelf != riding) biteButton.SetActive(riding);
            callLabel.text = riding ? "Descendre" : "Raptor";
        }
    }
}
