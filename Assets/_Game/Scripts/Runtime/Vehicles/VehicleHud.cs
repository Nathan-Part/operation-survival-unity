using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Invite « Monter », vitesse, autonomie, canon, roquettes et réticule. Le bloc munitions et la croix à pied sont masqués à bord.
    public class VehicleHud : MonoBehaviour
    {
        static readonly Color Cool = new Color(0.35f, 0.8f, 1f), Hot = new Color(1f, 0.35f, 0.2f);

        GameObject prompt, panel, heliPart, sight, warning;
        Text promptText, nameText, speedText, warningText, helpText;
        RectTransform fuel, heat, hull;
        Image fuelImage, heatImage, hullImage;
        readonly Image[] rockets = new Image[HelicopterArms.MaxRockets];
        /// Ce qui ne sert qu'à pied : munitions, mode de tir, série de points (touches coupées à bord), sprint, compteur en double.
        static readonly string[] OnFootOnly = { "AmmoBlock", "FireMode", "EnemiesBanner", "Loadout" };
        readonly System.Collections.Generic.List<GameObject> onFoot = new System.Collections.Generic.List<GameObject>();
        GameObject crosshair, rocketCaption;
        bool shown;
        HudReticle reticle;

        public static VehicleHud Create(HudController hud)
        {
            var go = new GameObject("VehicleHud");
            var self = go.AddComponent<VehicleHud>();
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // sous le menu pause et l'écran de fin
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink; // comme le HUD principal
            self.Build((RectTransform)go.transform);
            if (hud != null)
            {
                self.reticle = hud.GetComponent<HudReticle>();
                foreach (var t in hud.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Crosshair") self.crosshair = t.gameObject;
            }
            if (UnityEngine.InputSystem.Touchscreen.current != null) TouchHudLayout.Apply(go.transform);
            self.Show(null, null, null);
            return self;
        }

        void Build(RectTransform root)
        {
            Vector2 bottom = new Vector2(0.5f, 0f), corner = new Vector2(0f, 1f);
            var box = HudBuild.MakeCartouche(root, "VehiclePrompt", bottom, bottom, new Vector2(0f, 210f), new Vector2(620f, 58f));
            promptText = Fill(box.rectTransform, 28);
            prompt = box.gameObject;

            var back = HudBuild.MakeCartouche(root, "VehiclePanel", corner, corner, new Vector2(132f, -62f), new Vector2(340f, 196f));
            panel = back.gameObject;
            var rect = back.rectTransform; // à droite de la colonne des gadgets : seul coin libre en 16:9 comme sur téléphone
            nameText = Line(rect, 22, TextAnchor.UpperLeft, -10f, HudBuild.Muted);
            speedText = Line(rect, 34, TextAnchor.UpperRight, -4f, Color.white);
            helpText = Line(rect, 17, TextAnchor.UpperLeft, -168f, HudBuild.Muted);

            heliPart = HudBuild.Fullscreen(rect, "Heli").gameObject;
            var heli = (RectTransform)heliPart.transform;
            hull = Gauge(rect, "COQUE", -52f, out hullImage);
            fuel = Gauge(heli, "AUTONOMIE", -81f, out fuelImage);
            heat = Gauge(heli, "CANON", -110f, out heatImage);
            rocketCaption = Caption(heli, "ROQUETTES", -139f);
            for (int i = 0; i < rockets.Length; i++)
            {
                rockets[i] = HudBuild.MakeImage(heli, Color.white, "Rocket");
                Place(rockets[i].rectTransform, new Vector2(130f + i * 32f, -143f), new Vector2(24f, 14f));
            }

            warningText = HudBuild.MakeText(root, "", 34, TextAnchor.MiddleCenter, "VehicleWarning");
            warningText.color = Hot;
            warningText.rectTransform.anchorMin = warningText.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            warningText.rectTransform.sizeDelta = new Vector2(900f, 50f);
            warning = warningText.gameObject;

            var center = HudBuild.MakeCentered(root, "HeliSight");
            sight = center.gameObject;
            for (int i = 0; i < 4; i++)
            {
                var stroke = HudBuild.MakeImage(center, new Color(1f, 1f, 1f, 0.9f), "Stroke");
                stroke.rectTransform.sizeDelta = i % 2 == 0 ? new Vector2(2f, 16f) : new Vector2(16f, 2f);
                stroke.rectTransform.anchoredPosition = new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left }[i] * 28f;
            }
            HudBuild.MakeImage(center, Color.white, "Dot").rectTransform.sizeDelta = new Vector2(4f, 4f);
        }

        static void Place(RectTransform r, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = position;
            r.sizeDelta = size;
        }

        static Text Fill(RectTransform parent, int size)
        {
            var text = HudBuild.MakeText(parent, "", size, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            return text;
        }

        static Text Line(RectTransform parent, int size, TextAnchor anchor, float y, Color color)
        {
            var text = HudBuild.MakeText(parent, "", size, anchor);
            text.color = color;
            Place(text.rectTransform, new Vector2(16f, y), new Vector2(308f, 24f));
            return text;
        }

        static GameObject Caption(RectTransform parent, string label, float y)
        {
            var text = HudBuild.MakeText(parent, label, 18, TextAnchor.UpperLeft);
            text.color = HudBuild.Muted;
            Place(text.rectTransform, new Vector2(16f, y), new Vector2(110f, 22f));
            return text.gameObject;
        }

        static RectTransform Gauge(RectTransform parent, string label, float y, out Image fill)
        {
            Caption(parent, label, y);
            var track = HudBuild.MakeImage(parent, HudBuild.Track, label + "Track");
            Place(track.rectTransform, new Vector2(130f, y - 6f), new Vector2(190f, 12f));
            fill = HudBuild.MakeImage(track.rectTransform, Cool, label + "Fill");
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;
            return fill.rectTransform;
        }

        static void Active(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        public void HidePrompt() => Active(prompt, false);

        public void Show(string promptLine, Vehicle driving, string warningLine)
        {
            bool heli = driving != null && driving.Heli != null;
            Common(promptLine, warningLine, driving != null, heli);
            if (driving == null) return;
            nameText.text = driving.displayName;
            speedText.text = $"{Mathf.RoundToInt(driving.SpeedKmh)} km/h";
            helpText.text = heli ? "TAB sortir   V vue   ESPACE / C altitude" : "TAB sortir   V vue   ESPACE frein";
            var wreck = driving.Wreck.Model;
            Hull(wreck.Health / wreck.Max, wreck.Burning, wreck.Smoking);
            if (!heli) return;
            var arms = driving.Weapons.Arms;
            Energy(driving.Heli.Fuel, arms.Heat, arms.Overheated);
            for (int i = 0; i < rockets.Length; i++) rockets[i].color = i < arms.Rockets ? Color.white : HudBuild.Track;
        }

        public void ShowSuit(string promptLine, Exosuit suit, string warningLine)
        {
            Common(promptLine, warningLine, suit != null, suit != null);
            if (suit == null) return;
            var m = suit.Model;
            nameText.text = "EXOSUIT MK-II";
            speedText.text = $"{Mathf.CeilToInt(m.TimeLeft)} s";
            helpText.text = m.PunchReady ? "TAB sortir   V vue   X poing prêt" : "TAB sortir   V vue   X poing…";
            Hull(suit.Armour, suit.Armour <= 0f, suit.Armour < 0.35f);
            Energy(m.TimeLeft / ExosuitModel.Seconds, m.Heat, m.Overheated);
            foreach (var r in rockets) Active(r.gameObject, false);
            Active(rocketCaption, false);
        }

        void Common(string promptLine, string warningLine, bool on, bool armed)
        {
            Active(prompt, promptLine != null);
            if (promptLine != null) promptText.text = promptLine;
            Active(warning, warningLine != null);
            if (warningLine != null) warningText.text = warningLine;
            Active(panel, on);
            Active(heliPart, armed);
            Active(sight, armed);
            bool touch = UnityEngine.InputSystem.Touchscreen.current != null; // les boutons remplacent l'aide clavier
            Active(helpText.gameObject, !touch);
            helpText.rectTransform.anchoredPosition = new Vector2(16f, armed ? -168f : -80f);
            ((RectTransform)panel.transform).sizeDelta = new Vector2(340f, (armed ? 196f : 108f) - (touch ? 28f : 0f));
            if (on == shown) return; // le HUD à pied n'est touché qu'aux changements : véhicules et robot ne se le disputent pas
            shown = on;
            if (on)
            {
                onFoot.Clear();
                if (reticle != null)
                    foreach (var t in reticle.GetComponentsInChildren<RectTransform>()) // seulement ce qui est affiché, pour ne rien rallumer d'autre
                        if (System.Array.Exists(OnFootOnly, n => t.name.StartsWith(n))) onFoot.Add(t.gameObject);
            }
            foreach (var go in onFoot) Active(go, !on);
            if (reticle != null) { reticle.enabled = !on; Active(crosshair, !on); }
        }

        void Hull(float value, bool critical, bool low)
        {
            Fraction(hull, value);
            hullImage.color = critical ? Hot : low ? new Color(1f, 0.7f, 0.25f) : Cool;
        }

        void Energy(float left, float hot, bool overheated)
        {
            Fraction(fuel, left);
            fuelImage.color = left < 0.25f ? Hot : Cool;
            Fraction(heat, hot);
            heatImage.color = overheated ? Hot : Color.Lerp(Cool, Hot, hot);
        }

        static void Fraction(RectTransform bar, float value) => bar.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
    }
}
