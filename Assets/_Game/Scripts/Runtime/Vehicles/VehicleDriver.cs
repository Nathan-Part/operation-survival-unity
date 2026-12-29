using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// Le joueur monte, conduit et descend. Ajouté par SliceBootstrap seulement si la carte a un véhicule.
    /// À bord : arme et déplacement à pied coupés, caméra du véhicule, le joueur suit le siège (les ennemis le visent toujours).
    public class VehicleDriver : MonoBehaviour
    {
        const float EnterDistance = 2.6f;

        PlayerHealth health;
        PlayerMount mount;
        VehicleHud hud;
        VehicleTouch touch;
        Vehicle[] vehicles;
        float volume;

        InputActionMap map;
        InputAction use, move, gas, brakeAxis, up, down, handbrake, toggleView, fire, rockets;

        bool firstPerson;
        string notice;
        float noticeUntil;

        public Vehicle Current { get; private set; }
        public bool IsDriving => Current != null;

        public static VehicleDriver InstallIfNeeded(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon,
            PlayerViewController view, PlayerDance dance, PlayerAvatar avatar, WaveManager waves, HudController hud, float volume)
        {
            var found = FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude);
            if (found.Length == 0) return null;
            var driver = motor.gameObject.AddComponent<VehicleDriver>();
            driver.health = health; driver.vehicles = found; driver.volume = volume;
            driver.mount = PlayerMount.For(motor, look, health, weapon, view, dance, avatar);
            driver.hud = VehicleHud.Create(hud);
            driver.touch = VehicleTouch.Find();
            foreach (var v in found)
            {
                if (v.Weapons != null) v.Weapons.Bind(weapon, waves);
                var mine = v;
                v.Wreck.Exploding += () => driver.OnExploding(mine);
                waves.WaveStarted += _ => { if (mine != null) mine.OnWaveStarted(); };
                v.Rammed += (enemy, killed) => weapon.ReportVehicleHit(HitZone.Torso, killed, enemy);
            }
            health.Attacked += driver.OnAttacked;
            health.Died += driver.OnDied; // avant PlayerViewController (abonné dans son Start) : il retrouve un joueur à pied
            if (view.inputBridge != null) view.inputBridge.driver = driver;
            return driver;
        }

        void Awake()
        {
            map = new InputActionMap("Vehicle");
            use = Button("Use", "<Keyboard>/tab", "<Gamepad>/buttonNorth");
            move = map.AddAction("Move");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            gas = map.AddAction("Gas", binding: "<Gamepad>/rightTrigger");
            brakeAxis = map.AddAction("Brake", binding: "<Gamepad>/leftTrigger");
            up = Button("Up", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            down = Button("Down", "<Keyboard>/c", "<Gamepad>/buttonEast");
            handbrake = Button("Handbrake", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            toggleView = Button("View", "<Keyboard>/v", "<Gamepad>/dpad/down");
            fire = Button("Gun", "<Keyboard>/e", "<Gamepad>/rightTrigger");
            fire.AddBinding("<Mouse>/leftButton");
            rockets = Button("Rockets", "<Keyboard>/q", "<Gamepad>/leftTrigger");
            rockets.AddBinding("<Mouse>/rightButton");
        }

        InputAction Button(string name, string key, string pad)
        {
            var action = map.AddAction(name, InputActionType.Button, key);
            action.AddBinding(pad);
            return action;
        }

        void OnEnable() => map.Enable();
        void OnDisable() => map.Disable();

        void Update()
        {
            if (Time.timeScale == 0f) // pause : rien ne doit rester enfoncé
            {
                if (IsDriving) { Current.Input = default; if (Current.Weapons != null) Current.Weapons.Cease(); }
                return;
            }
            if (mount.IsMounted && !IsDriving) { hud.HidePrompt(); return; } // robot ou monture : à lui la main
            if (health.Health <= 0f) { hud.Show(null, null, null); touch?.Set(null, false); return; }

            bool pressed = use.WasPressedThisFrame();
            var nearest = mount.IsMounted || mount.Locked ? null : Nearest(); // déjà sur une autre monture : rien à proposer
            if (pressed && IsDriving) TryLeave();
            else if (pressed && nearest != null) { Enter(nearest); nearest = null; }

            if (IsDriving) ReadControls();
            string prompt = Time.time < noticeUntil ? notice
                : nearest != null ? (touch != null ? $"{nearest.displayName} — bouton MONTER" : $"TAB — Monter dans {nearest.displayName}") : null;
            hud.Show(prompt, Current, Warning());
            touch?.Set(Current, nearest != null);
        }

        string Warning()
        {
            if (!IsDriving) return null;
            if (Current.Falling) return "L'APPAREIL TOMBE — TAB pour sauter près du sol";
            if (Current.Burning) return $"FEU À BORD — SORS ! {Mathf.CeilToInt(Current.Wreck.Model.SecondsLeft)} s";
            return Current.Flying && Current.Heli.OutOfFuel ? "PANNE SÈCHE — l'appareil redescend" : null;
        }

        /// La carrosserie encaisse deux fois ce que le tireur inflige au conducteur.
        void OnAttacked(float amount) { if (IsDriving) Current.Wreck.TakeDamage(amount * 2f); }

        /// Resté à bord : on sort le joueur puis il subit une mort normale (le dernier souffle peut encore le sauver, à pied).
        void OnExploding(Vehicle vehicle)
        {
            if (Current != vehicle) return;
            var at = vehicle.transform.position;
            ForceOut();
            health.TakeDamage(100000f, at);
        }

        Vehicle Nearest()
        {
            Vehicle best = null;
            float bestDistance = EnterDistance;
            var chest = transform.position + Vector3.up * 0.9f;
            foreach (var v in vehicles)
            {
                if (v == null || !v.Landed || v.Burning || v.Wreck.Exploded) continue;
                foreach (var c in v.Colliders)
                {
                    float d = Vector3.Distance(c.ClosestPoint(chest), chest);
                    if (d < bestDistance) { bestDistance = d; best = v; }
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ monter, descendre

        public void Enter(Vehicle vehicle)
        {
            if (IsDriving || vehicle == null || !mount.Board(vehicle.transform)) return;
            Current = vehicle;
            vehicle.Occupy(volume);
            FollowSeat();
        }

        public bool TryLeave()
        {
            if (!IsDriving) return false;
            if (Current.Burning) return EscapeFire();
            if (!Current.Landed) { Say("Pose l'hélicoptère pour descendre"); return false; }
            if (Current.Car != null && Mathf.Abs(Current.Car.Speed) > VehicleRules.MaxExitSpeed) { Say("Ralentis pour descendre"); return false; }
            if (!Current.OnReachableGround)
            {
                // Un toit hors d'atteinte serait une cachette : on n'y descend pas, et à sec l'appareil est rapatrié.
                if (!Current.Heli.OutOfFuel) { Say("Zone inaccessible : pose-toi ailleurs"); return false; }
                Current.Recall();
            }
            if (!mount.TryFindSpot(Doors(), false, out var at)) { Say("Pas de place pour descendre ici"); return false; }
            Leave(at);
            return true;
        }

        /// En feu, les règles s'assouplissent : sauter en roulant, ou près du sol.
        bool EscapeFire()
        {
            if (Current.Car != null && Mathf.Abs(Current.Car.Speed) > VehicleRules.BurningExitSpeed) { Say("Trop vite : freine !"); return false; }
            if (!Current.Landed && Current.HeightAboveGround > VehicleRules.JumpHeight) { Say("Trop haut : descends !"); return false; }
            if (Current.Landed && !Current.OnReachableGround && NavMesh.SamplePosition(Current.HomePosition, out var home, 12f, NavMesh.AllAreas))
            {
                Leave(home.position); // toit hors d'atteinte : évacué vers le point de départ
                return true;
            }
            ForceOut();
            return true;
        }

        void OnDied() { if (IsDriving) ForceOut(); }

        /// Sort toujours, même sans place idéale.
        void ForceOut()
        {
            var inside = Current.transform.position + Vector3.up;
            Leave(mount.TryFindSpot(Doors(), !Current.Landed, out var at) ? at
                : Current.Cast(inside, Vector3.down, 80f, out var hit) ? hit.point : Current.transform.position);
        }

        void Leave(Vector3 at)
        {
            var vehicle = Current;
            Current = null;
            vehicle.Vacate();
            mount.Alight(at);
            hud.Show(null, null, null);
            touch?.Set(null, false);
        }

        void Say(string text) { notice = text; noticeUntil = Time.time + 2f; }

        IEnumerable<Vector3> Doors()
        {
            if (Current.ExitLeft != null) yield return Current.ExitLeft.position;
            if (Current.ExitRight != null) yield return Current.ExitRight.position;
        }

        // ------------------------------------------------------------------ commandes

        void ReadControls()
        {
            var stick = move.ReadValue<Vector2>();
            var input = new VehicleInput { turn = stick.x };
            if (Current.kind == VehicleKind.Car)
            {
                input.forward = Mathf.Clamp(stick.y + gas.ReadValue<float>() - brakeAxis.ReadValue<float>(), -1f, 1f);
                input.handbrake = handbrake.IsPressed();
            }
            else
            {
                input.forward = stick.y;
                input.lift = (up.IsPressed() ? 1f : 0f) - (down.IsPressed() ? 1f : 0f);
                Current.Weapons.GunHeld = fire.IsPressed();
                if (rockets.WasPressedThisFrame()) Current.Weapons.RocketsPressed = true;
            }
            Current.Input = input;
            if (toggleView.WasPressedThisFrame() && Current.FirstPersonCamera != null) firstPerson = !firstPerson;
        }

        // ------------------------------------------------------------------ caméra

        void FollowSeat()
        {
            var seat = Current.Seat.position;
            mount.FollowSeat(new Vector3(seat.x, Current.transform.position.y, seat.z), Current.transform.eulerAngles.y);
        }

        void LateUpdate()
        {
            if (!IsDriving) return;
            bool car = Current.kind == VehicleKind.Car;
            mount.ReadLook();
            if (car && mount.IdleLook > 1.5f && Mathf.Abs(Current.Car.Speed) > 2f) mount.RecentreLook();
            FollowSeat();

            var camera = mount.Camera.transform;
            Current.ClearGlass(firstPerson && Current.FirstPersonCamera != null);
            if (firstPerson && Current.FirstPersonCamera != null)
                camera.SetPositionAndRotation(Current.FirstPersonCamera.position, Current.transform.rotation * Quaternion.Euler(mount.OrbitPitch, mount.OrbitYaw, 0f));
            else
                mount.ChaseCamera(Current.transform.position + Vector3.up * (car ? 1.7f : 5.2f), Current.transform.eulerAngles.y, car ? 11f : 10f, car ? 6.5f : 14f, car ? 4f : 11.5f);
            if (Current.Weapons != null) Current.Weapons.AimRay = new Ray(camera.position, camera.forward);
        }
    }

    /// Boutons tactiles à bord : « Monter/Sortir », et les boutons existants renommés selon l'engin.
    public class VehicleTouch
    {
        readonly GameObject use, view, gun, rockets;
        readonly UnityEngine.UI.Text useLabel;
        static VehicleTouch shared; // mêmes boutons pour les véhicules et le robot
        readonly Dictionary<string, GameObject> onFoot = new Dictionary<string, GameObject>();

        /// Bouton d'appel du robot, visible seulement quand la jauge est prête.
        public void OfferSuit(System.Func<bool> ready)
        {
            var button = TouchControlsRoot.AddButton((RectTransform)use.transform.parent, "Robot", new Vector2(-680f, 340f), "<Gamepad>/leftStickPress");
            button.transform.parent.gameObject.AddComponent<TouchOffer>().Init(button, ready);
        }

        /// Null sans écran tactile.
        public static VehicleTouch Find()
        {
            var root = GameObject.Find("TouchControls");
            if (root == null) return null;
            return shared != null && shared.use != null ? shared : shared = new VehicleTouch((RectTransform)root.transform);
        }

        public VehicleTouch(RectTransform root)
        {
            foreach (string name in new[] { "Saut", "Dash", "Recharge", "Danse" })
            {
                var t = root.Find("Button_" + name);
                if (t != null) onFoot[name] = t.gameObject;
            }
            use = TouchControlsRoot.AddButton(root, "Monter", new Vector2(-140f, 480f), "<Gamepad>/buttonNorth");
            view = TouchControlsRoot.AddButton(root, "Vue", new Vector2(-320f, 480f), "<Gamepad>/dpad/down");
            gun = TouchControlsRoot.AddButton(root, "Canon", new Vector2(-500f, 220f), "<Gamepad>/rightTrigger");
            rockets = TouchControlsRoot.AddButton(root, "Roquettes", new Vector2(-500f, 340f), "<Gamepad>/leftTrigger");
            useLabel = use.GetComponentInChildren<UnityEngine.UI.Text>();
            Set(null, false);
        }

        public void Set(Vehicle driving, bool near)
        {
            bool car = driving != null && driving.kind == VehicleKind.Car, heli = driving != null && !car;
            Active(use, driving != null || near);
            useLabel.text = driving != null ? "Sortir" : "Monter";
            Active(view, driving != null);
            Active(gun, heli);
            Active(rockets, heli);
            rockets.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Roquettes";
            Label("Saut", heli ? "Altitude +" : car ? "Frein" : "Saut", true);
            Label("Dash", heli ? "Altitude -" : "Dash", !car);
            Label("Recharge", "Recharge", driving == null);
            Label("Danse", "Danse", driving == null);
        }

        public void SetSuit(bool inside, bool near)
        {
            Set(null, near);
            if (!inside) return;
            Active(use, true);
            useLabel.text = "Sortir";
            foreach (var go in new[] { view, gun, rockets }) Active(go, true);
            rockets.GetComponentInChildren<UnityEngine.UI.Text>(true).text = "Poing";
            foreach (var go in onFoot.Values) Active(go, false);
        }

        void Label(string name, string text, bool visible)
        {
            if (!onFoot.TryGetValue(name, out var go)) return;
            Active(go, visible);
            go.GetComponentInChildren<UnityEngine.UI.Text>(true).text = text;
        }

        static void Active(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }
    }

    /// Montre un bouton tactile tant que sa condition est vraie.
    public class TouchOffer : MonoBehaviour
    {
        GameObject button;
        System.Func<bool> ready;

        public void Init(GameObject button, System.Func<bool> ready) { this.button = button; this.ready = ready; button.SetActive(false); }

        void Update()
        {
            bool on = ready != null && ready();
            if (button.activeSelf != on) button.SetActive(on);
        }
    }
}
