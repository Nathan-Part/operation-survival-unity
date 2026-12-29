using System.Collections.Generic;
using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Gadgets utilisables (cellule d'énergie, drone de réparation, scanner, balise de téléportation).
    /// Même stock et même boutique que les grenades ; le stock n'est dépensé que si l'effet a lieu.
    public class GadgetController : MonoBehaviour
    {
        public const string EnergyCellKey = "energy-cell", RepairDroneKey = "repair-drone", ScannerKey = "scanner", BeaconKey = "teleport-beacon";
        public static readonly string[] Keys = { EnergyCellKey, RepairDroneKey, ScannerKey, BeaconKey };

        /// Touche du clavier : 7, 8, 9, 0 dans l'ordre de Keys (5 et 6 : raptor et robot) ; null si ce n'est pas un gadget.
        public static string KeyLabel(string key)
        {
            int i = System.Array.IndexOf(Keys, key);
            return i < 0 ? null : ((i + 7) % 10).ToString();
        }

        public const float EnergyCellCooldown = 10f, ScannerCooldown = 12f, BeaconReturnDelay = 2f;
        const float PlaceDistance = 1.2f, MaxSlopeNormalY = 0.7f;

        PlayerHealth health;
        WaveManager waves;
        Camera cam;
        readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
        RepairDrone drone;
        TeleportBeacon beacon;

        public bool HasBeacon => beacon != null;
        public bool HasDrone => drone != null;

        public void Init(PlayerHealth health, WaveManager waves, Camera cam) { this.health = health; this.waves = waves; this.cam = cam; }

        /// La balise déjà posée se réutilise sans stock : le retour fait partie du même achat.
        public bool NeedsStock(string key) => key != BeaconKey || beacon == null;

        /// Vrai si l'effet a eu lieu (l'appelant dépense alors une unité).
        public bool TryUse(ConsumableData data, bool hardcore)
        {
            if (health == null || health.Health <= 0f) return false;
            if (readyAt.TryGetValue(data.key, out float at) && Time.time < at) { Say($"RECHARGE {Mathf.CeilToInt(at - Time.time)} S"); return false; }
            switch (data.key)
            {
                case EnergyCellKey: return UseEnergyCell(hardcore);
                case RepairDroneKey: return UseRepairDrone(data, hardcore);
                case ScannerKey: return UseScanner(data);
                case BeaconKey: return UseBeacon(data);
                default: return false;
            }
        }

        static void Say(string text) => CalloutEvents.Raise(text);
        void Cool(string key, float seconds) => readyAt[key] = Time.time + seconds;

        bool UseEnergyCell(bool hardcore)
        {
            if (hardcore || health.shield == null) { Say("INDISPONIBLE EN HARDCORE"); return false; }
            if (health.shield.Current >= ShieldModel.Max) { Say("BOUCLIER DÉJÀ PLEIN"); return false; }
            health.shield.Refill();
            Cool(EnergyCellKey, EnergyCellCooldown);
            Say("BOUCLIER RECHARGÉ");
            return true;
        }

        bool UseRepairDrone(ConsumableData data, bool hardcore)
        {
            if (hardcore) { Say("INDISPONIBLE EN HARDCORE"); return false; }
            if (drone != null) { Say("DRONE DÉJÀ ACTIF"); return false; }
            drone = RepairDrone.Deploy(health, data.modelPrefab, data.damage, data.effectSeconds);
            Say("DRONE DE RÉPARATION");
            return true;
        }

        bool UseScanner(ConsumableData data)
        {
            if (waves == null) return false;
            int seen = ScannerPulse.Emit(transform.position, waves, cam, data.radius, data.effectSeconds, data.modelPrefab);
            Cool(ScannerKey, ScannerCooldown);
            Say(seen > 0 ? $"SCANNER : {seen} EN VUE" : "SCANNER : RIEN À PROXIMITÉ");
            return true;
        }

        bool UseBeacon(ConsumableData data)
        {
            if (beacon == null)
            {
                Vector3 ahead = transform.position + transform.forward * PlaceDistance;
                bool open = !Physics.Linecast(transform.position + Vector3.up, ahead + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if ((!open || !TryStandAt(ahead, out var spot)) && !TryStandAt(transform.position, out spot)) { Say("PAS DE PLACE ICI"); return false; }
                beacon = TeleportBeacon.Place(spot, data.modelPrefab);
                Cool(BeaconKey, BeaconReturnDelay);
                Say("BALISE POSÉE");
                return true;
            }
            if (!TryStandAt(beacon.Ground, out var back)) { Say("BALISE BLOQUÉE"); return false; }
            MoveTo(back);
            Destroy(beacon.gameObject);
            beacon = null;
            Cool(BeaconKey, BeaconReturnDelay);
            Say("RETOUR À LA BALISE");
            return true;
        }

        /// Sol franchissable sous le point et assez de place pour le corps entier : jamais dans un mur ni dans le vide.
        public bool TryStandAt(Vector3 near, out Vector3 spot)
        {
            spot = near;
            var body = GetComponent<CharacterController>();
            if (body == null) return false;
            if (!GroundUnder(near, out var hit) || hit.normal.y < MaxSlopeNormalY) return false;
            float radius = body.radius * 0.95f, lift = radius + 0.12f;
            Vector3 low = hit.point + Vector3.up * lift, high = hit.point + Vector3.up * Mathf.Max(lift, body.height - radius);
            foreach (var other in Physics.OverlapCapsule(low, high, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!other.transform.IsChildOf(transform)) return false;
            spot = hit.point;
            return true;
        }

        bool GroundUnder(Vector3 near, out RaycastHit best)
        {
            best = default;
            float closest = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(near + Vector3.up * 1f, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.distance < closest && !hit.transform.IsChildOf(transform)) { closest = hit.distance; best = hit; }
            return closest < float.MaxValue;
        }

        void MoveTo(Vector3 ground)
        {
            var body = GetComponent<CharacterController>();
            float feet = body.center.y - body.height * 0.5f;
            body.enabled = false;
            transform.position = ground + Vector3.up * (body.skinWidth + 0.02f - feet);
            body.enabled = true;
            Physics.SyncTransforms();
            var motor = GetComponent<PlayerMotor>();
            if (motor != null) motor.ResetFall();
        }
    }

    /// Drone qui suit le joueur et le soigne doucement (soinParSeconde × durée), puis s'éteint.
    public class RepairDrone : MonoBehaviour
    {
        const float FollowSpeed = 6f, SpinDegrees = 60f;
        PlayerHealth target;
        float healPerSecond, diesAt;

        public static RepairDrone Deploy(PlayerHealth target, GameObject model, float healPerSecond, float seconds)
        {
            var go = GadgetVisual.Create("RepairDrone", Anchor(target.transform), model, 0.6f, new Color(0.35f, 1f, 0.55f));
            var d = go.AddComponent<RepairDrone>();
            d.target = target; d.healPerSecond = healPerSecond; d.diesAt = Time.time + seconds;
            return d;
        }

        static Vector3 Anchor(Transform t) => t.position + t.right * 1.15f + t.forward * 2.2f + Vector3.up * 2.1f;

        void Update()
        {
            if (target == null || target.Health <= 0f || Time.time >= diesAt) { Destroy(gameObject); return; }
            Vector3 goal = Anchor(target.transform) + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.06f);
            bool far = (goal - transform.position).sqrMagnitude > 100f; // téléportation : le drone rejoint aussitôt
            transform.position = far ? goal : Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime));
            transform.Rotate(0f, SpinDegrees * Time.deltaTime, 0f);
            target.Heal(healPerSecond * Time.deltaTime);
        }
    }

    /// Balise posée au sol : point de retour du joueur, une seule à la fois.
    public class TeleportBeacon : MonoBehaviour
    {
        public Vector3 Ground { get; private set; }

        public static TeleportBeacon Place(Vector3 ground, GameObject model)
        {
            var go = PropVisual.Create("TeleportBeacon", ground, 0f, model, PrimitiveType.Cylinder, 0.4f);
            GadgetVisual.AddLight(go, new Color(0.35f, 0.75f, 1f), 0.9f);
            var b = go.AddComponent<TeleportBeacon>();
            b.Ground = ground;
            return b;
        }
    }

    /// Impulsion du scanner : un repère rouge suit chaque ennemi détecté, même derrière un mur.
    public class ScannerPulse : MonoBehaviour
    {
        const float RingSeconds = 0.8f, MarkerSize = 34f;
        static readonly Color MarkerColor = new Color(1f, 0.27f, 0.2f, 0.95f);
        readonly List<EnemyHealth> targets = new List<EnemyHealth>();
        readonly List<RectTransform> markers = new List<RectTransform>();
        Camera cam;
        Canvas canvas;
        RectTransform canvasRect;
        Transform ring;
        float startedAt, seconds, radius;

        public int Visible { get; private set; }

        public static int Emit(Vector3 origin, WaveManager waves, Camera cam, float radius, float seconds, GameObject model)
        {
            var go = PropVisual.Create("ScannerPulse", origin, 0f, model, PrimitiveType.Cylinder, 0.3f);
            GadgetVisual.AddLight(go, new Color(0.3f, 0.9f, 1f), 0.4f);
            var p = go.AddComponent<ScannerPulse>();
            p.cam = cam; p.radius = radius; p.seconds = seconds; p.startedAt = Time.time;
            foreach (var e in waves.Alive)
                if (e != null && !e.IsDead && Vector3.Distance(origin, e.transform.position) <= radius) p.targets.Add(e);
            p.Build();
            return p.targets.Count;
        }

        void Build()
        {
            var zone = GroundZoneEffect.Create(transform.position, new Color(0.3f, 0.9f, 1f, 0.16f), 0.5f, RingSeconds, null);
            ring = zone.transform;
            var canvasGo = new GameObject("ScannerMarkers");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // sous le HUD
            canvasRect = (RectTransform)canvasGo.transform;
            foreach (var _ in targets)
            {
                var go = new GameObject("Marker");
                go.transform.SetParent(canvasRect, false);
                var image = go.AddComponent<Image>();
                image.color = MarkerColor; image.raycastTarget = false;
                var hole = new GameObject("Hole").AddComponent<Image>(); // losange évidé : la cible reste visible
                hole.transform.SetParent(go.transform, false);
                hole.color = new Color(0.1f, 0f, 0f, 0.55f); hole.raycastTarget = false;
                hole.rectTransform.sizeDelta = Vector2.one * MarkerSize * 0.7f;
                image.rectTransform.sizeDelta = Vector2.one * MarkerSize;
                image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                markers.Add(image.rectTransform);
            }
        }

        void LateUpdate()
        {
            float age = Time.time - startedAt;
            if (age >= seconds) { Destroy(gameObject); return; }
            if (ring != null) { float d = Mathf.Lerp(1f, radius * 2f, age / RingSeconds); ring.localScale = new Vector3(d, 0.02f, d); }
            Visible = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var e = targets[i];
                bool on = e != null && !e.IsDead && cam != null;
                Vector3 screen = on ? cam.WorldToScreenPoint(e.transform.position + Vector3.up) : default;
                on = on && screen.z > 0f;
                markers[i].gameObject.SetActive(on);
                if (!on) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam, out var local);
                markers[i].localPosition = local;
                markers[i].localScale = Vector3.one * (Screen.height / 1080f) * Mathf.Clamp(12f / screen.z, 0.55f, 1.4f);
                Visible++;
            }
        }
    }

    static class GadgetVisual
    {
        /// Objet flottant centré sur son pivot (le modèle est centré à l'export).
        public static GameObject Create(string name, Vector3 position, GameObject model, float scale, Color light)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            var visual = model != null ? Object.Instantiate(model) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale *= model != null ? scale : 0.25f;
            foreach (var c in visual.GetComponentsInChildren<Collider>()) c.enabled = false;
            AddLight(root, light, 0f);
            return root;
        }

        public static void AddLight(GameObject root, Color color, float height)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.up * height;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = 2.5f; l.intensity = 1.2f; l.shadows = LightShadows.None;
        }
    }
}
