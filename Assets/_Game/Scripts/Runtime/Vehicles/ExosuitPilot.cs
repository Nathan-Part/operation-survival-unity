using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// Appel du robot (Série de points), montée, commandes et sortie. Le robot encaisse tout à la place du joueur.
    public class ExosuitPilot : MonoBehaviour
    {
        const float EnterDistance = 2.6f;

        PlayerHealth health;
        PlayerMount mount;
        WeaponController weapon;
        WaveManager waves;
        VehicleHud hud;
        VehicleTouch touch;
        GameObject model;

        InputActionMap map;
        InputAction use, move, fire, punch, toggleView;
        bool firstPerson;
        int lastWave = -1;
        string notice;
        float noticeUntil;

        public Exosuit Suit { get; private set; }
        public bool IsPiloting { get; private set; }
        /// Dernier refus, tant qu'il est affiché.
        public string Notice => Time.time < noticeUntil ? notice : null;
        /// Mode développeur : lève la limite d'un robot par vague.
        public void Rearm() => lastWave = -1;
        /// Fin du robot, quelle qu'en soit la cause : la jauge de points repart alors de zéro.
        public event Action Finished;

        public static ExosuitPilot Install(PlayerMotor motor, PlayerHealth health, WeaponController weapon, PlayerMount mount,
            WaveManager waves, HudController hud, GameObject model)
        {
            var pilot = motor.gameObject.AddComponent<ExosuitPilot>();
            pilot.health = health; pilot.weapon = weapon; pilot.mount = mount; pilot.waves = waves; pilot.model = model;
            pilot.hud = VehicleHud.Create(hud);
            pilot.hud.name = "ExosuitHud";
            pilot.touch = VehicleTouch.Find();
            health.Died += pilot.OnDied; // avant PlayerViewController, comme VehicleDriver
            return pilot;
        }

        /// Branche le robot sur la Série de points : une fois par vague, et ce qu'il tue ne prépare pas le suivant.
        public void Offer(LoadoutController loadout)
        {
            loadout.SetTriggerIf("exosuit", () =>
            {
                if (!TryCall()) return false;
                loadout.Model.Lock("exosuit");
                return true;
            });
            waves.WaveStarted += _ => loadout.Model.Unlock("exosuit");
            Finished += () => loadout.Model.Reset("exosuit");
        }

        void Awake()
        {
            map = new InputActionMap("Exosuit");
            use = Button("Use", "<Keyboard>/tab", "<Gamepad>/buttonNorth");
            move = map.AddAction("Move");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            fire = Button("Cannon", "<Keyboard>/e", "<Gamepad>/rightTrigger");
            fire.AddBinding("<Mouse>/leftButton");
            punch = Button("Punch", "<Keyboard>/x", "<Gamepad>/leftTrigger");
            punch.AddBinding("<Mouse>/rightButton");
            toggleView = Button("View", "<Keyboard>/v", "<Gamepad>/dpad/down");
        }

        InputAction Button(string name, string key, string pad)
        {
            var action = map.AddAction(name, InputActionType.Button, key);
            action.AddBinding(pad);
            return action;
        }

        void OnEnable() => map.Enable();
        void OnDisable() => map.Disable();

        // ------------------------------------------------------------------ appel

        /// Vrai si le robot arrive. Faux : rien n'est dépensé et le joueur sait pourquoi.
        public bool TryCall()
        {
            string no = ExosuitModel.Refusal(health.Health > 0f, mount.IsMounted || mount.Locked, Suit != null, waves.CurrentWave, lastWave);
            Vector3 at = default;
            if (no == null && !Exosuit.TryFindLanding(transform, out at)) no = "Pas de place ici : va dehors, à découvert";
            if (no != null) { Say(no); return false; }
            lastWave = waves.CurrentWave;
            Suit = Exosuit.Create(model, at, transform.eulerAngles.y, weapon, waves);
            CalloutEvents.Raise("EXOSUIT MK-II");
            return true;
        }

        // ------------------------------------------------------------------ à bord

        void Update()
        {
            if (Time.timeScale == 0f) { if (Suit != null) { Suit.FireHeld = false; Suit.Move = Vector2.zero; } return; }
            if (IsPiloting)
            {
                if (Suit.Wreck.Model.Burning) { Leave(); Say("BLINDAGE DÉTRUIT — ÉLOIGNE-TOI !"); }
                else if (Suit.Model.Expired) { Leave(); Say("Batterie vide"); }
                else if (use.WasPressedThisFrame()) Leave();
                else ReadControls();
            }
            else if (Suit != null && Suit.State == Exosuit.Phase.Ready && Near() && use.WasPressedThisFrame()) Board();

            if (Suit != null && !IsPiloting && Suit.State == Exosuit.Phase.Off) { Suit = null; touch?.Set(null, false); Finished?.Invoke(); }
            Show();
        }

        bool Near() => !mount.IsMounted && !mount.Locked && health.Health > 0f
            && Vector3.Distance(transform.position, Suit.transform.position) < EnterDistance;

        public void Board()
        {
            if (Suit == null || Suit.State != Exosuit.Phase.Ready || !mount.Board(Suit.transform)) return;
            IsPiloting = true;
            Suit.Occupy();
            Suit.AimYaw = Suit.transform.eulerAngles.y;
            health.Armor = Suit.Wreck.TakeDamage;
            Follow();
        }

        /// Sort toujours : au pire à la place du robot, qui n'a alors plus de collision.
        public void Leave()
        {
            if (!IsPiloting) return;
            IsPiloting = false;
            health.Armor = null;
            var doors = Suit.ExitPoint != null ? new[] { Suit.ExitPoint.position } : null;
            var at = mount.TryFindSpot(doors, false, out var spot) ? spot : Suit.transform.position;
            Suit.Release();
            mount.Alight(at);
        }

        void OnDied() => Leave();
        void OnDestroy() { if (health != null) health.Armor = null; }

        void ReadControls()
        {
            Suit.Move = move.ReadValue<Vector2>();
            bool onTarget = Suit.Aim(out var hit, out _) && hit.collider.GetComponentInParent<EnemyHealth>() is EnemyHealth e && !e.IsDead;
            Suit.FireHeld = fire.IsPressed() || onTarget; // tir automatique sur cible, comme à pied
            if (punch.WasPressedThisFrame()) Suit.Punch();
            if (toggleView.WasPressedThisFrame() && Suit.FirstPersonCamera != null) firstPerson = !firstPerson;
        }

        void Follow() => mount.FollowSeat(Suit.transform.position, Suit.AimYaw);

        void LateUpdate()
        {
            if (!IsPiloting) return;
            mount.ReadLook();
            Suit.AimYaw += mount.OrbitYaw; // le regard tourne le torse, les jambes suivent
            mount.OrbitYaw = 0f;
            Suit.AimPitch = mount.OrbitPitch;
            Follow();
            var camera = mount.Camera.transform;
            if (firstPerson && Suit.FirstPersonCamera != null)
                camera.SetPositionAndRotation(Suit.FirstPersonCamera.position, Quaternion.Euler(mount.OrbitPitch, Suit.AimYaw, 0f));
            else
                mount.ChaseCamera(Suit.transform.position + Vector3.up * 2.9f, Suit.AimYaw, 6f, 5.5f);
            Suit.AimRay = new Ray(camera.position, camera.forward);
        }

        // ------------------------------------------------------------------ affichage

        void Say(string text) { notice = text; noticeUntil = Time.time + 2.5f; }

        void Show()
        {
            bool near = Suit != null && Suit.State == Exosuit.Phase.Ready && Near();
            string prompt = Time.time < noticeUntil && !string.IsNullOrEmpty(notice) ? notice
                : near ? (touch != null ? "EXOSUIT MK-II — bouton MONTER" : "TAB — Monter dans l'EXOSUIT MK-II") : null;
            string warning = IsPiloting && Suit.Model.TimeLeft < 5f ? $"BATTERIE FAIBLE — {Mathf.CeilToInt(Suit.Model.TimeLeft)} s" : null;
            hud.ShowSuit(prompt, IsPiloting ? Suit : null, warning);
            if (touch != null && (IsPiloting || near)) touch.SetSuit(IsPiloting, near);
        }
    }
}
