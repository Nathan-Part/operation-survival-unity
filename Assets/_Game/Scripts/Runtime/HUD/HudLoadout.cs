using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Jauges de la série de points loadout (web #156) : une par bonus sélectionné,
    /// icône dans son anneau, nom, état et touche.
    public class HudLoadout : MonoBehaviour
    {
        static readonly (string key, string label, string keyLabel)[] AllSlots =
        {
            ("turret", "Tourelle", "L"), ("mine", "Mine", "Y"), ("airstrike", "Frappe aérienne", "U"),
            ("carepackage", "Colis", "I"), ("dog", "Chien", "4"), ("raptor", "Raptor", "5"),
            ("exosuit", "Exosuit", "6"),
        };

        /// Nom affiché d'un bonus (sa clé s'il est inconnu).
        public static string LabelOf(string key)
        {
            foreach (var s in AllSlots) if (s.key == key) return s.label;
            return key;
        }

        LoadoutController loadout;
        GameObject container;
        string[] keys;
        StreakGauge[] gauges;
        Text[] status;
        int[] shownMissing;
        StreakState[] shownState;

        public StreakGauge Gauge(string key) => gauges[System.Array.IndexOf(keys, key)];
        public string StatusOf(string key) => status[System.Array.IndexOf(keys, key)].text;

        /// Une ligne par bonus, bas droite au-dessus du bandeau des ennemis : nom et état, anneau, touche.
        /// Sur téléphone, TouchHudLayout masque le bloc : les jauges sont les boutons (TouchStreaks).
        public void Init(RectTransform root, LoadoutController loadout)
        {
            this.loadout = loadout;
            var model = loadout.Model;
            int count = model.Selected.Count;
            keys = new string[count]; gauges = new StreakGauge[count]; status = new Text[count]; shownMissing = new int[count]; shownState = new StreakState[count];
            const float ringSize = 46f, rowGap = 54f, startY = 172f, width = 278f;
            var box = HudBuild.MakeCentered(root, "LoadoutGauges");
            container = box.gameObject;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 0f);
            box.anchoredPosition = new Vector2(-10f, startY);
            box.sizeDelta = new Vector2(width, rowGap * count);
            for (int i = 0; i < count; i++)
            {
                string key = keys[i] = model.Selected[i];
                string keyLabel = "";
                foreach (var s in AllSlots) if (s.key == key) keyLabel = s.keyLabel;
                float middle = i * rowGap + rowGap * 0.5f;

                var badge = HudBuild.MakeCartouche(box, "Key_" + key, new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, middle), new Vector2(28f, 30f));
                HudBuild.MakeText(badge.rectTransform, keyLabel, 19, TextAnchor.MiddleCenter).rectTransform.sizeDelta = badge.rectTransform.sizeDelta;

                gauges[i] = new StreakGauge(box, key, ringSize, model);
                gauges[i].Root.anchorMin = gauges[i].Root.anchorMax = new Vector2(1f, 0f);
                gauges[i].Root.anchoredPosition = new Vector2(-36f - ringSize * 0.5f, middle);

                Row(HudBuild.MakeText(box, LabelOf(key).ToUpperInvariant(), 18, TextAnchor.MiddleRight, "Name_" + key), middle + 10f, width - ringSize - 46f);
                status[i] = HudBuild.MakeText(box, "", 16, TextAnchor.MiddleRight, "Status_" + key);
                Row(status[i], middle - 11f, width - ringSize - 46f);
                Write(i, model);
            }
        }

        static void Row(Text text, float y, float width)
        {
            var r = text.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(0f, y); r.sizeDelta = new Vector2(width, 22f);
        }

        /// Texte d'état d'une série : points qui manquent, « PRÊT » ou « VAGUE SUIVANTE ».
        public static string StatusText(LoadoutModel model, string key)
        {
            var state = StreakGauge.StateOf(model, key);
            return state == StreakState.Ready ? "PRÊT" : state == StreakState.NextWave ? "VAGUE SUIVANTE" : $"ENCORE {model.Missing(key)}";
        }

        void Write(int i, LoadoutModel model)
        {
            shownState[i] = gauges[i].State; shownMissing[i] = model.Missing(keys[i]);
            status[i].text = StatusText(model, keys[i]);
            status[i].color = shownState[i] == StreakState.Ready ? new Color(0.78f, 0.67f, 1f) : HudBuild.Muted;
        }

        void Update()
        {
            if (loadout?.Model == null || !container.activeInHierarchy) return; // à bord ou sur téléphone
            for (int i = 0; i < keys.Length; i++)
            {
                gauges[i].Tick(loadout.Model);
                if (shownState[i] != gauges[i].State || shownMissing[i] != loadout.Model.Missing(keys[i])) Write(i, loadout.Model);
            }
        }
    }
}
