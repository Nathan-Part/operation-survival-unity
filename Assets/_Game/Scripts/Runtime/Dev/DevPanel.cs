#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Panneau du mode développeur (F1, ou l'étiquette sur écran tactile). Le jeu est en pause tant qu'il est ouvert.
    /// Chaque bouton appelle la fonction du vrai jeu ; les listes viennent des données, un nouvel objet y apparaît seul.
    public class DevPanel : MonoBehaviour
    {
        public static readonly string[] Tabs = { "SÉRIE DE POINTS", "BONUS", "OBJETS", "ARMES", "VÉHICULES", "ENNEMIS", "JOUEUR" };

        static readonly Color Back = new Color(0.05f, 0.055f, 0.08f, 0.97f), Tile = new Color(0.16f, 0.17f, 0.23f, 1f);

        PlayerMotor motor; PlayerLook look; PlayerHealth health; WeaponController weapon; PlayerViewController view;
        WaveManager waves; MetaProgress meta; GameDatabase db; LoadoutController loadout; PowerUpRuntime powerups;
        ConsumableThrower thrower; WeaponPickup pickup; HudController hud; Func<VehicleDriver> installVehicles;

        GameObject window;
        RectTransform content;
        ScrollRect scroll;
        Text status;
        readonly List<Image> tabImages = new List<Image>();
        int tab, targetWave = 5;
        InputAction toggle, cancel;

        public bool IsOpen => window != null && window.activeSelf;
        /// Vitesse du temps hors pause.
        public float Speed { get; private set; } = 1f;

        public static DevPanel Install(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon, PlayerViewController view,
            WaveManager waves, MetaProgress meta, GameDatabase db, LoadoutController loadout, PowerUpRuntime powerups, ConsumableThrower thrower,
            WeaponPickup pickup, HudController hud, Func<VehicleDriver> installVehicles)
        {
            var p = new GameObject("DevPanel").AddComponent<DevPanel>();
            p.motor = motor; p.look = look; p.health = health; p.weapon = weapon; p.view = view; p.waves = waves; p.meta = meta; p.db = db;
            p.loadout = loadout; p.powerups = powerups; p.thrower = thrower; p.pickup = pickup; p.hud = hud; p.installVehicles = installVehicles;
            p.Build();
            return p;
        }

        // ------------------------------------------------------------------ ouverture

        void Awake()
        {
            toggle = new InputAction("DevPanel", InputActionType.Button, "<Keyboard>/f1");
            cancel = new InputAction("DevPanelClose", InputActionType.Button, "<Keyboard>/escape");
            toggle.Enable(); cancel.Enable();
            CalloutEvents.Show += Say;
        }

        void OnDestroy()
        {
            CalloutEvents.Show -= Say;
            toggle.Dispose(); cancel.Dispose();
            DevMode.SetPanel(false);
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (toggle.WasPressedThisFrame()) Toggle();
            else if (IsOpen && cancel.WasPressedThisFrame()) Close();
            // Le menu pause rend toujours une vitesse de 1 : la vitesse choisie revient ensuite.
            if (!IsOpen && Speed != 1f && Time.timeScale == 1f) Time.timeScale = Speed;
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        /// Sans effet pendant la pause, le chargement ou l'écran de fin.
        public void Open()
        {
            if (IsOpen || Time.timeScale == 0f || health.Health <= 0f || hud.PauseMenu.IsOpen) return;
            weapon.FireHeld = weapon.AimHeld = false;
            view.AimHeld = false;
            motor.SetMoveInput(Vector2.zero, false);
            window.SetActive(true);
            DevMode.SetPanel(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            status.text = "";
            Show(tab);
        }

        public void Close()
        {
            if (!IsOpen) return;
            window.SetActive(false);
            DevMode.SetPanel(false);
            Time.timeScale = Speed;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Say(string text) { if (IsOpen) status.text = text; }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
            gameObject.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)transform;

            var tag = Click(root, "DevTag", Touchscreen.current != null ? "MODE DEV" : "MODE DEV — F1", 22, HudBuild.Violet, Toggle);
            Place(tag, new Vector2(0f, 1f), new Vector2(600f, -8f), new Vector2(190f, 46f));

            var shade = HudBuild.MakeImage(root, new Color(0f, 0f, 0f, 0.6f), "DevWindow");
            shade.raycastTarget = true; // rien ne passe au jeu ni aux boutons tactiles
            Stretch(shade.rectTransform);
            window = shade.gameObject;
            var box = HudBuild.MakeImage(shade.rectTransform, Back, "Box");
            var frame = box.rectTransform; // toute la hauteur moins une marge : un téléphone est bien moins haut qu'un écran de PC
            frame.anchorMin = new Vector2(0.5f, 0f); frame.anchorMax = new Vector2(0.5f, 1f);
            frame.offsetMin = new Vector2(-780f, 56f); frame.offsetMax = new Vector2(780f, -20f);

            var title = HudBuild.MakeText(frame, "MODE DÉVELOPPEUR", 38, TextAnchor.MiddleLeft, "Title");
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(520f, 64f));
            Place(Click(frame, "Dev:tout", "TOUT DONNER", 32, HudBuild.Violet, GiveAll), new Vector2(1f, 1f), new Vector2(-240f, -20f), new Vector2(420f, 64f));
            Place(Click(frame, "Dev:fermer", "FERMER", 26, Tile, Close), new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(190f, 64f));

            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                var button = Click(frame, "Tab:" + i, Tabs[i], 23, Tile, () => Show(index));
                Place(button, new Vector2(0f, 1f), new Vector2(30f + i * 215f, -104f), new Vector2(207f, 60f));
                tabImages.Add(button.GetComponent<Image>());
            }

            var port = HudBuild.MakeImage(frame, new Color(0f, 0f, 0f, 0.001f), "Viewport");
            port.raycastTarget = true; // le doigt fait défiler aussi entre les boutons
            var portRect = port.rectTransform;
            portRect.anchorMin = Vector2.zero; portRect.anchorMax = Vector2.one;
            portRect.offsetMin = new Vector2(30f, 76f); portRect.offsetMax = new Vector2(-30f, -184f);
            port.gameObject.AddComponent<RectMask2D>();
            content = new GameObject("Content").AddComponent<RectTransform>();
            content.SetParent(portRect, false);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = Vector2.one; content.pivot = new Vector2(0.5f, 1f);
            scroll = port.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = portRect; scroll.horizontal = false; scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            status = HudBuild.MakeText(frame, "", 26, TextAnchor.MiddleLeft, "Status");
            status.color = new Color(1f, 0.85f, 0.3f);
            Place(status.rectTransform, Vector2.zero, new Vector2(30f, 16f), new Vector2(1500f, 48f));
            window.SetActive(false);
        }

        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero; }

        static void Place(RectTransform r, Vector2 anchor, Vector2 at, Vector2 size)
        { r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = at; r.sizeDelta = size; }

        static RectTransform Click(RectTransform parent, string name, string label, int size, Color color, Action act)
        {
            var image = HudBuild.MakeImage(parent, color, name);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // Entrée ou Espace ne rejoue pas le dernier bouton
            button.onClick.AddListener(() => act());
            var text = HudBuild.MakeText(image.rectTransform, label, size, TextAnchor.MiddleCenter, "Label");
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = size;
            Stretch(text.rectTransform);
            text.rectTransform.sizeDelta = new Vector2(-14f, -6f);
            return image.rectTransform;
        }

        // ------------------------------------------------------------------ grille

        const int Columns = 4;
        const float CellW = 366f, CellH = 66f, Gap = 12f;
        int column; float y;

        public void Show(int index)
        {
            if (index != tab) content.anchoredPosition = Vector2.zero;
            tab = index;
            for (int i = 0; i < tabImages.Count; i++) tabImages[i].color = i == tab ? HudBuild.Violet : Tile;
            for (int i = content.childCount - 1; i >= 0; i--) { var old = content.GetChild(i); old.SetParent(null); Destroy(old.gameObject); }
            column = 0; y = 0f;
            switch (tab)
            {
                case 0: ShowStreak(); break;
                case 1: ShowBonus(); break;
                case 2: ShowItems(); break;
                case 3: ShowWeapons(); break;
                case 4: ShowVehicles(); break;
                case 5: ShowEnemies(); break;
                default: ShowPlayer(); break;
            }
            NewRow();
            content.sizeDelta = new Vector2(0f, y);
        }

        void NewRow() { if (column > 0) { column = 0; y += CellH + Gap; } }

        void Heading(string text)
        {
            NewRow();
            var label = HudBuild.MakeText(content, text, 24, TextAnchor.MiddleLeft, "Heading");
            label.color = HudBuild.Muted;
            Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(4f, -y), new Vector2(1480f, 40f));
            y += 46f;
        }

        /// Une case ; l'onglet est redessiné après l'action (stocks, états).
        void Cell(string id, string label, Action act, bool on = false)
        {
            var rect = Click(content, "Dev:" + id, label, 25, on ? HudBuild.Violet : Tile, () => { act(); if (IsOpen) Show(tab); });
            Place(rect, new Vector2(0f, 1f), new Vector2(column * (CellW + Gap), -y), new Vector2(CellW, CellH));
            if (++column == Columns) NewRow();
        }

        /// À bord ou transformé, le vrai jeu coupe ces commandes : même règle ici, dite clairement.
        bool OnFoot()
        {
            if (PlayerMount.Carrier == null && !powerups.Transformed) return true;
            Say(PlayerMount.Carrier != null ? "Descends d'abord de ta monture ou de ton véhicule" : "Attends la fin de la forme bestiale");
            return false;
        }

        // ------------------------------------------------------------------ 1. série de points

        void ShowStreak()
        {
            Heading("Lancés tout de suite, sans points ni limite. Le panneau se ferme pour que tu voies.");
            foreach (string key in loadout.Keys.ToList()) Cell("serie:" + key, HudLoadout.LabelOf(key).ToUpperInvariant(), () => Launch(key));
        }

        void Launch(string key)
        {
            if (!OnFoot()) return;
            var pilot = motor.GetComponent<ExosuitPilot>();
            if (key == "exosuit" && pilot != null) pilot.Rearm();
            status.text = "";
            if (loadout.ForceTrigger(key)) { Close(); return; }
            string why = key == "exosuit" && pilot != null ? pilot.Notice : null;
            if (!string.IsNullOrEmpty(why)) Say(why);
            else if (status.text == "") Say("Refusé par le jeu : déjà en cours ou pas de place ici");
        }

        // ------------------------------------------------------------------ 2. bonus

        void ShowBonus()
        {
            Heading("Un clic active le bonus pour sa durée normale (en violet : en cours).");
            foreach (var data in db.powerUps)
                if (data != null) Cell("bonus:" + data.id, data.displayName.ToUpperInvariant(), () => GiveBonus(data), powerups.IsActive(data.id));
        }

        void GiveBonus(PowerUpData data)
        {
            if (!PowerUpPickup.Give(powerups, data)) Say("Refusé par le jeu : tu es à bord ou déjà transformé");
        }

        // ------------------------------------------------------------------ 3. objets

        void ShowItems()
        {
            Heading("Illimité ou rempli d'un coup");
            Cell("objets:illimites", "OBJETS ILLIMITÉS", () => SetUnlimited(!thrower.Unlimited), thrower.Unlimited);
            Cell("objets:munitions", "MUNITIONS ILLIMITÉES", () => weapon.infiniteAmmo = !weapon.infiniteAmmo, weapon.infiniteAmmo);
            Cell("objets:remplir", "TOUT REMPLIR", () => DevMode.FillStock(meta.Data, db));
            Heading("Stock — un clic remplit");
            foreach (var item in db.consumables)
                if (item != null && !string.IsNullOrEmpty(item.key))
                    Cell("objet:" + item.key, $"{item.displayName.ToUpperInvariant()}  ×{thrower.Stock(item.key)}", () => meta.Data.consumables[item.key] = Mathf.Max(DevMode.Stock, item.maxStock));
        }

        void SetUnlimited(bool on) { thrower.Unlimited = on; if (on) DevMode.FillStock(meta.Data, db); }

        // ------------------------------------------------------------------ 4. armes

        void ShowWeapons()
        {
            Heading("Arme prise en main immédiatement, avec ses améliorations");
            foreach (var data in db.weapons)
                if (data != null) Cell("arme:" + data.id, data.displayName.ToUpperInvariant(), () => TakeWeapon(data), weapon.Weapon == data);
        }

        void TakeWeapon(WeaponData data)
        {
            if (!OnFoot()) return;
            pickup.Equip(data, ShopRules.WeaponUpgradeLevelsOf(meta.Data, data.id));
        }

        // ------------------------------------------------------------------ 5. véhicules

        void ShowVehicles()
        {
            var all = FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).OrderBy(v => v.kind).ToArray();
            if (all.Length == 0)
            {
                Heading("Cette carte n'a pas de véhicule.");
                Cell("vehicules:creer", "FAIRE VENIR R-79 ET HX-47", CreateVehicles);
                return;
            }
            foreach (var v in all)
            {
                float away = Vector3.Distance(v.transform.position, motor.transform.position);
                Heading($"{v.displayName} — à {away:0} m{(v.Wreck.Exploded ? ", détruit" : v.Burning ? ", en feu" : "")}");
                Cell($"amener:{v.kind}", "AMENER PRÈS DE MOI", () => StartCoroutine(Bring(v)));
                Cell($"reparer:{v.kind}", v.Wreck.Exploded ? "REMETTRE À NEUF" : "RÉPARER + PLEIN", () => Repair(v));
                Cell($"exploser:{v.kind}", "FAIRE EXPLOSER", () => { v.Wreck.TakeDamage(1e6f); Say($"{v.displayName} brûle, il explose dans quelques secondes : éloigne-toi"); });
                NewRow();
            }
        }

        void Repair(Vehicle v)
        {
            if (v.Wreck.Exploded) { v.OnWaveStarted(); Say($"{v.displayName} : neuf à son point de départ, dès que la place est libre"); return; }
            if (v.Falling) { Say("Trop tard : il tombe"); return; }
            v.Wreck.Restore();
            v.Heli?.Refuel();
            Say($"{v.displayName} réparé");
        }

        IEnumerator Bring(Vehicle v)
        {
            if (v.Wreck.Exploded) // un neuf d'abord, par la même voie qu'à la vague suivante
            {
                v.OnWaveStarted();
                float limit = Time.unscaledTime + 1.5f;
                while (v != null && v.Wreck.Exploded && Time.unscaledTime < limit) yield return null;
            }
            if (v == null) yield break;
            if (v.Wreck.Exploded) { Say("Son point de départ est occupé : écarte-toi puis réessaie"); yield break; }
            if (Vehicle.Occupied == v) { Say("Tu es déjà dedans"); yield break; }
            if (v.Burning || v.Falling || !v.Landed) { Say("Impossible : il brûle ou il est en vol"); yield break; }
            var boxes = v.GetComponents<BoxCollider>().Select(b => (b.center, b.size)).ToArray();
            if (!FindSpot(boxes, new[] { v.transform.eulerAngles.y }, v.kind == VehicleKind.Helicopter, v.transform, out var at, out _))
            { Say($"Pas de place pour {v.displayName} près d'ici"); yield break; }
            var smoothing = v.Body.interpolation;
            v.Body.interpolation = RigidbodyInterpolation.None; // sinon l'ancienne position peut être réaffichée pendant la pause
            v.transform.position = at;
            v.Body.position = at;
            Physics.SyncTransforms();
            v.Body.interpolation = smoothing;
            Say($"{v.displayName} est à {Vector3.Distance(at, motor.transform.position):0} m");
            if (IsOpen && tab == 4) Show(tab);
        }

        // Gabarits de la R-79 et du HX-47, queue comprise : les boîtes exactes n'existent qu'une fois l'engin monté.
        static readonly (Vector3, Vector3)[] CarSize = { (new Vector3(0f, 0.95f, 0f), new Vector3(2.1f, 1.1f, 4.9f)) };
        static readonly (Vector3, Vector3)[] HeliSize = { (new Vector3(0f, 1.7f, -1.3f), new Vector3(3.2f, 3.2f, 11.4f)) };

        const float DoorRoom = 1.3f; // m libres de chaque côté : on peut toujours monter et descendre

        void CreateVehicles()
        {
            var props = db.placeholders;
            var made = new List<string>();
            foreach (var kind in new[] { VehicleKind.Helicopter, VehicleKind.Car }) // le plus grand d'abord
            {
                bool heli = kind == VehicleKind.Helicopter;
                var yaws = Enumerable.Range(0, 8).Select(i => motor.transform.eulerAngles.y + 90f + i * 45f).ToArray();
                if (!FindSpot(heli ? HeliSize : CarSize, yaws, heli, null, out var at, out float yaw)) continue;
                var model = props == null ? null : heli ? props.helicopterModel : props.carModel;
                var v = VehicleBuilder.Build(kind, model != null ? Instantiate(model) : null, at, Quaternion.Euler(0f, yaw, 0f), VehicleBuilder.PlayArea(at));
                Physics.SyncTransforms();
                made.Add($"{v.displayName} à {Vector3.Distance(at, motor.transform.position):0} m");
            }
            if (made.Count > 0) installVehicles(); // une seule fois : le pilote relève tous les engins présents
            Say(made.Count == 0 ? "Aucune place libre sur cette carte" : string.Join(", ", made) + (made.Count == 1 ? " (pas de place pour l'autre)" : ""));
        }

        /// Endroit plat et dégagé : autour du joueur (devant d'abord), sinon le plus proche ailleurs sur la carte.
        bool FindSpot((Vector3 center, Vector3 size)[] boxes, float[] yaws, bool openSky, Transform self, out Vector3 at, out float yaw)
        {
            Physics.SyncTransforms();
            // Seulement à hauteur des portes : la queue et le nez n'ont besoin que de leur propre place.
            boxes = boxes.Select(b => (b.center, Mathf.Abs(b.center.z) - b.size.z * 0.5f < 1.5f ? b.size + Vector3.right * DoorRoom * 2f : b.size)).ToArray();
            foreach (var candidate in Around().Concat(Elsewhere()))
            {
                if (!NavMesh.SamplePosition(candidate, out var nav, 1.5f, NavMesh.AllAreas) || !Ground(nav.position, self, out at)) continue;
                if (openSky && Physics.Raycast(at + Vector3.up * 3.6f, Vector3.up, 20f, ~0, QueryTriggerInteraction.Ignore)) continue;
                foreach (float y in yaws)
                    if (Fits(boxes, at, Quaternion.Euler(0f, y, 0f), self)) { yaw = y; return true; }
            }
            at = default; yaw = 0f;
            return false;
        }

        IEnumerable<Vector3> Around()
        {
            foreach (float radius in new[] { 5f, 7f, 9f, 12f, 15f, 18f, 22f, 26f, 30f, 35f })
                foreach (float angle in Enumerable.Range(0, 24).Select(i => (i + 1) / 2 * (i % 2 == 0 ? -15f : 15f))) // devant d'abord
                    yield return motor.transform.position + Quaternion.Euler(0f, motor.transform.eulerAngles.y + angle, 0f) * Vector3.forward * radius;
        }

        IEnumerable<Vector3> Elsewhere()
        {
            var from = motor.transform.position;
            var mesh = NavMesh.CalculateTriangulation();
            var tried = new HashSet<Vector3Int>(); // un essai par mètre : une carte détaillée a des milliers de petits triangles au même endroit
            return Enumerable.Range(0, mesh.indices.Length / 3)
                .Select(i => (mesh.vertices[mesh.indices[i * 3]] + mesh.vertices[mesh.indices[i * 3 + 1]] + mesh.vertices[mesh.indices[i * 3 + 2]]) / 3f)
                .OrderBy(p => (p - from).sqrMagnitude).Where(p => tried.Add(Vector3Int.RoundToInt(p)));
        }

        static readonly Collider[] touched = new Collider[32];

        static bool Ground(Vector3 near, Transform self, out Vector3 at)
        {
            at = near;
            if (!Physics.Raycast(near + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (self != null && hit.transform.IsChildOf(self) || hit.normal.y < 0.97f) return false;
            at = hit.point;
            return true;
        }

        static bool Fits((Vector3 center, Vector3 size)[] boxes, Vector3 at, Quaternion turn, Transform self)
        {
            foreach (var (center, size) in boxes)
            {
                int count = Physics.OverlapBoxNonAlloc(at + turn * (center + Vector3.up * 0.06f), size * 0.5f, touched, turn, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++) if (self == null || !touched[i].transform.IsChildOf(self)) return false;
                foreach (float side in new[] { -0.5f, 0.5f })
                    foreach (float end in new[] { -0.5f, 0.5f }) // sol plat sous toute la longueur
                    {
                        var foot = at + turn * new Vector3(center.x + size.x * side, 0f, center.z + size.z * end);
                        if (!Ground(foot, self, out var floor) || Mathf.Abs(floor.y - at.y) > 0.15f) return false;
                    }
            }
            return true;
        }

        // ------------------------------------------------------------------ 6. ennemis

        void ShowEnemies()
        {
            Heading($"Vague {waves.CurrentWave} — {waves.AliveCount} ennemis — vagues {(waves.Running ? "en marche" : "arrêtées")}");
            Cell("ennemis:tuer", "TOUT ÉLIMINER", KillAll);
            Cell("vague:suivante", "VAGUE SUIVANTE", () => Jump(waves.CurrentWave + 1));
            if (waves.Running) Cell("vague:arreter", "ARRÊTER LES VAGUES", waves.StopWaves);
            else Cell("vague:reprendre", "REPRENDRE LES VAGUES", () => Jump(waves.CurrentWave));
            NewRow();
            Cell("vague:moins", "− 1", () => targetWave = Mathf.Max(1, targetWave - 1));
            Cell("vague:plus", "+ 1", () => targetWave++);
            Cell("vague:plus5", "+ 5", () => targetWave += 5);
            Cell("vague:aller", $"ALLER À LA VAGUE {targetWave}", () => Jump(targetWave));
            Heading("Faire apparaître près de toi");
            foreach (var data in db.enemies)
            {
                if (data == null) continue;
                string name = (string.IsNullOrEmpty(data.displayName) ? data.id : data.displayName).ToUpperInvariant();
                Cell($"ennemi:{data.id}:1", name, () => Spawn(data, 1));
                Cell($"ennemi:{data.id}:5", name + "  ×5", () => Spawn(data, 5));
            }
        }

        void Jump(int wave) { waves.JumpTo(wave); Say($"Vague {waves.CurrentWave} dans quelques secondes"); }

        void KillAll()
        {
            var all = waves.Alive.ToArray();
            foreach (var enemy in all) if (enemy != null && !enemy.IsDead) enemy.Kill();
            Say($"{all.Length} ennemis éliminés");
        }

        void Spawn(EnemyData data, int count)
        {
            int made = 0;
            var path = new NavMeshPath();
            for (int i = 0; i < 48 && made < count; i++)
            {
                float angle = (i % 12 + 1) / 2 * (i % 2 == 0 ? 25f : -25f), radius = 10f + i / 12 * 4f; // devant, puis de plus en plus sur les côtés
                var at = motor.transform.position + Quaternion.Euler(0f, motor.transform.eulerAngles.y + angle, 0f) * Vector3.forward * radius;
                if (!NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(hit.position, motor.transform.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                if (waves.SpawnExtra(data, hit.position) != null) made++;
            }
            for (int i = 0; made < count && i < waves.spawnPoints.Length; i++) // coin fermé : par où arrivent les vagues
                if (waves.SpawnExtra(data, waves.spawnPoints[i].position) != null) made++;
            Say(made == 0 ? "Aucun endroit praticable" : $"{made} × {(string.IsNullOrEmpty(data.displayName) ? data.id : data.displayName)}");
        }

        // ------------------------------------------------------------------ 7. joueur

        void ShowPlayer()
        {
            Heading("Résistance et ressources");
            Cell("joueur:invincible", "INVINCIBLE", () => health.invincible = !health.invincible, health.invincible);
            Cell("joueur:soin", "SOIN COMPLET", Heal);
            Cell("joueur:credits", "+ 100 000 CRÉDITS", () => meta.Data.money += 100000);
            Cell("joueur:points", "REMPLIR LES JAUGES", loadout.Model.FillAll);
            Heading("Vitesse du temps");
            foreach (float speed in new[] { 0.25f, 1f, 2f }) Cell("vitesse:" + speed.ToString(System.Globalization.CultureInfo.InvariantCulture), $"× {speed}", () => Speed = speed, Speed == speed);
        }

        void Heal()
        {
            if (health.Armor != null) { Say("Pas de soin à bord du robot"); return; }
            health.Heal(health.MaxHealth);
            health.shield?.Refill();
            Say("Vie et bouclier pleins");
        }

        // ------------------------------------------------------------------ tout

        /// Objets et munitions illimités, invincible, vie, jauges, crédits et tous les bonus à durée, sauf la transformation (elle retire les armes).
        void GiveAll()
        {
            SetUnlimited(true);
            weapon.infiniteAmmo = true;
            health.invincible = true;
            if (health.Armor == null) Heal();
            loadout.Model.FillAll();
            meta.Data.money = Mathf.Max(meta.Data.money, DevMode.Credits);
            foreach (var data in db.powerUps)
                if (data != null && !data.isInstant && data.id != BeastForm.Id) PowerUpPickup.Give(powerups, data);
            Show(tab);
            Say("Tout est donné : invincible, objets et munitions illimités, jauges pleines, bonus actifs");
        }
    }
}
#endif
