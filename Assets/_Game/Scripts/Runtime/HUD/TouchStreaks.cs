using Game.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Runtime
{
    /// Boutons tactiles des séries de points choisies, toujours à la même place. En charge ou en attente de la vague suivante :
    /// petite jauge grise que le doigt traverse. Prête : bouton violet de taille normale.
    /// Un appui simule la touche clavier de la série. La frappe aérienne se vise : cercle au sol tant que le doigt reste posé,
    /// tir quand il se lève, annulation s'il sort du bouton.
    public class TouchStreaks : MonoBehaviour
    {
        static readonly (string key, string label, string path)[] Known =
        {
            ("turret", "Tourelle", "<Keyboard>/l"), ("mine", "Mine", "<Keyboard>/y"), (StrikeKey, "Frappe", null),
            ("carepackage", "Colis", "<Keyboard>/i"), ("dog", "Chien", "<Keyboard>/4"), ("raptor", "Raptor", "<Keyboard>/5"), (RobotKey, "Robot", "<Keyboard>/6")
        };
        const string StrikeKey = "airstrike", RobotKey = "exosuit";

        /// Places libres au plus près du pouce, dans l'ordre du choix : au-dessus de Lancer et Type, puis la suivante.
        static readonly Vector2Int[] Slots = { new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(2, 3) };

        LoadoutController loadout;
        PlayerHealth health;
        System.Func<bool> blocked;
        TouchGrenades grenades;
        ExosuitPilot pilot;
        TouchStrikeAim aim;
        string[] keys;
        TouchTile[] tiles;
        StreakGauge[] gauges;
        UnityEngine.UI.Image[] plates;
        const float Small = 50f, Large = 62f, Discreet = 0.8f;

        /// Appelée quand une série devient prête ; null si la vibration est coupée dans les réglages.
        public System.Action Vibrate;

        /// Sans écran tactile, touchRoot est null : rien n'est créé.
        public static TouchStreaks Install(GameObject touchRoot, GameDatabase db, LoadoutController loadout, PlayerHealth health, Camera camera, System.Func<bool> blocked, bool vibration = true)
        {
            if (touchRoot == null) return null;
            var touch = touchRoot.AddComponent<TouchStreaks>();
            touch.loadout = loadout; touch.health = health; touch.blocked = blocked;
            if (vibration) touch.Vibrate = Haptics.Short;
            touch.Build(db, camera);
            return touch;
        }

        void Build(GameDatabase db, Camera camera)
        {
            var selected = loadout.Model.Selected;
            keys = new string[Mathf.Min(selected.Count, Slots.Length)];
            tiles = new TouchTile[keys.Length]; gauges = new StreakGauge[keys.Length]; plates = new UnityEngine.UI.Image[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i] = selected[i];
                int known = System.Array.FindIndex(Known, k => k.key == key);
                if (known < 0) continue; // série retirée du jeu
                var tile = tiles[i] = TouchTile.Create((RectTransform)transform, db, "serie-" + key, null, TouchControlsRoot.Cell(Slots[i].x, Slots[i].y), Known[known].path);
                tile.Label.alignment = TextAnchor.LowerCenter;
                tile.Label.rectTransform.offsetMin = new Vector2(2f, 4f); tile.Label.rectTransform.offsetMax = new Vector2(-2f, 0f);
                gauges[i] = new StreakGauge(tile.Rect, key, Large, loadout.Model);
                gauges[i].Root.anchoredPosition = new Vector2(0f, 12f);
                plates[i] = tile.Rect.GetComponent<UnityEngine.UI.Image>();
                HudBuild.Bevel(plates[i], new Color(HudBuild.Violet.r * 0.75f, HudBuild.Violet.g * 0.75f, HudBuild.Violet.b * 0.75f, 0.92f), Color.white);
                if (key != StrikeKey) continue;
                aim = tile.Rect.gameObject.AddComponent<TouchStrikeAim>();
                aim.Init(camera, () => { if (Time.timeScale > 0f && Offers(StrikeKey)) loadout.TryTrigger(StrikeKey); });
            }
            Update();
        }

        public StreakGauge Gauge(string key) => gauges[System.Array.IndexOf(keys, key)];
        public string TextOf(string key) => tiles[System.Array.IndexOf(keys, key)].Label.text;

        /// Bouton prêt, qui répond au doigt.
        public bool IsVisible(string key)
        {
            int i = System.Array.IndexOf(keys, key);
            return i >= 0 && tiles[i] != null && tiles[i].Visible;
        }

        bool OnFoot => PlayerMount.Carrier == null && health.Health > 0f && (blocked == null || !blocked()); // ni à bord, ni mort, ni transformé

        bool Offers(string key)
        {
            if (!OnFoot) return false;
            if (key == RobotKey)
            {
                if (pilot == null) pilot = loadout.GetComponent<ExosuitPilot>();
                if (pilot != null && pilot.Suit != null) return false; // déjà là
            }
            return loadout.Model.IsReady(key);
        }

        void Update()
        {
            if (loadout == null) return;
            if (grenades == null) grenades = GetComponent<TouchGrenades>();
            bool shown = OnFoot && !(grenades != null && grenades.ChoiceOpen); // pendant le choix d'une grenade, la place est prise
            for (int i = 0; i < keys.Length; i++)
            {
                if (tiles[i] == null) continue;
                bool on = shown && Offers(keys[i]);
                if (!on && keys[i] == StrikeKey) aim.Cancel();
                if (!shown) { tiles[i].Show(false); continue; } // le moment « prêt » attend que la jauge soit visible
                Dress(i, on);
                if (gauges[i].Tick(loadout.Model)) { Vibrate?.Invoke(); Dress(i, on); }
            }
        }

        void Dress(int i, bool ready)
        {
            if (ready) tiles[i].Show(true); else tiles[i].ShowOnly(Discreet);
            plates[i].enabled = ready;
            gauges[i].Scale = ready ? 1f : Small / Large;
            var text = tiles[i].Label;
            string wanted = ready ? LabelOf(keys[i]) : gauges[i].State == StreakState.NextWave ? "VAGUE SUIVANTE" : gauges[i].State == StreakState.Ready ? "" : loadout.Model.Missing(keys[i]).ToString();
            if (text.text != wanted) { text.text = wanted; text.fontSize = ready ? 22 : 18; text.color = ready ? Color.white : HudBuild.Muted; }
        }

        static string LabelOf(string key) => System.Array.Find(Known, k => k.key == key).label;
    }

    /// Visée de la frappe au doigt : le cercle montre le rayon des dégâts au point visé.
    public class TouchStrikeAim : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        const int Points = 48;
        const float Slack = 30f; // le pouce peut glisser un peu sans annuler

        Camera view;
        System.Action strike;
        LineRenderer ring;
        bool inside;

        public bool Aiming { get; private set; }

        public void Init(Camera camera, System.Action onStrike) { view = camera; strike = onStrike; }

        public void OnPointerDown(PointerEventData data) { Aiming = inside = true; Draw(); }
        public void OnDrag(PointerEventData data) => inside = Contains(data);

        public void OnPointerUp(PointerEventData data)
        {
            bool fire = Aiming && Contains(data);
            Cancel();
            if (fire) strike();
        }

        public void Cancel()
        {
            Aiming = false;
            if (ring != null) ring.enabled = false;
        }

        void OnDisable() => Cancel();
        void OnDestroy() { if (ring != null) Destroy(ring.gameObject); }

        bool Contains(PointerEventData data) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, data.position, data.pressEventCamera, Vector4.one * -Slack);

        void LateUpdate() { if (Aiming) Draw(); }

        void Draw()
        {
            if (ring == null) ring = Create();
            ring.enabled = inside;
            if (!inside) return;
            var center = Airstrike.AimPoint(view);
            if (Physics.Raycast(center + Vector3.up * 0.2f, Vector3.down, out var ground, 6f)) center = ground.point; // visé un ennemi ou un mur : au sol dessous
            float radius = StreakRules.Power.strikeRadius;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, 0.12f, Mathf.Sin(a) * radius));
            }
        }

        static LineRenderer Create()
        {
            var line = new GameObject("StrikeRing").AddComponent<LineRenderer>();
            line.sharedMaterial = BlastEffect.SoftMaterial();
            line.startColor = line.endColor = new Color(1f, 0.25f, 0.15f, 0.95f);
            line.startWidth = line.endWidth = 0.35f;
            line.loop = true;
            line.positionCount = Points;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
