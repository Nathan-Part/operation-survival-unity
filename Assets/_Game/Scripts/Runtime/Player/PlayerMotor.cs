using System;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        CharacterController controller;
        MovementConfig config;
        StaminaModel stamina;
        DashModel dash;
        SlideModel slide;
        Vector3 slideDirection, center;
        float height;
        float speedMult = 1f;
        [NonSerialized] public float jumpMult = 1f; // personnage : vitesse initiale du saut

        Vector2 moveInput;
        bool wantsRun;
        bool jumpRequested;
        float verticalVelocity;
        Vector3 dashDirection;
        bool isAirborne;
        float highestY;

        public event Action<float> FellFrom;

        public bool IsRunning { get; private set; }
        public bool IsMoving => moveInput.sqrMagnitude > 0.01f;
        /// Pour l'animation : direction demandée (x côté, y avant), et temps passé en l'air.
        public Vector2 MoveInput => moveInput;
        public float AirTime { get; private set; }

        /// Multiplicateur de vitesse externe (stun/gel — web #121/#146), posé par PlayerStatusEffects.
        [NonSerialized] public float ExternalSpeedMult = 1f;

        /// Power-ups (web #34+, Lot 5) : speed_boost ×2 (MoveMult), branché par SliceBootstrap.
        public PowerUpRuntime powerups;
        public float StaminaCurrent => stamina != null ? stamina.Current : 0f;
        public float StaminaMax => config != null ? config.stamina.max : 0f;

        public void Init(MovementConfig config, float speedMult)
        {
            this.config = config;
            this.speedMult = speedMult;
            stamina = new StaminaModel(config.stamina);
            dash = new DashModel(config.dash);
            controller = GetComponent<CharacterController>();
            controller.stepOffset = config.stepUpMax;
            slide = new SlideModel(config.slide);
            if (height <= 0f) { height = controller.height; center = controller.center; }
        }

        public void SetMoveInput(Vector2 input, bool run)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
            wantsRun = run;
        }

        /// Replacé ailleurs (sortie de véhicule) : la hauteur d'avant ne compte pas comme une chute.
        public void ResetFall() { isAirborne = false; verticalVelocity = -2f; jumpRequested = false; }

        public void RequestJump() { jumpRequested = true; }

        public void RequestDash()
        {
            if (config == null || IsLow || !dash.TryStart(Time.time)) return;
            Vector3 dir = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y));
            dashDirection = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
        }

        /// En glissade, puis accroupi tant qu'un obstacle empêche de se relever.
        public bool IsLow { get; private set; }
        public bool IsSliding => slide != null && slide.IsActive(Time.time);
        /// Vitesse au sol demandée (m/s), pour caler les pas.
        public float GroundSpeed { get; private set; }
        public float SlideSeconds => config != null ? config.slide.seconds : 0f;
        /// Baisse de la vue, 0 debout.
        public float CameraDrop { get; private set; }

        public bool RequestSlide()
        {
            if (config == null || dash.IsActive(Time.time) || IsLow || !slide.TryStart(Time.time, IsRunning, controller.isGrounded)) return false;
            slideDirection = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y)).normalized;
            SetLow(true);
            return true;
        }

        void SetLow(bool low)
        {
            if (IsLow == low || controller == null) return;
            IsLow = low;
            float size = low ? Mathf.Clamp(config.slide.height, controller.radius * 2f + 0.05f, height) : height;
            controller.height = size;
            controller.center = center - Vector3.up * ((height - size) * 0.5f); // les pieds ne bougent pas
        }

        /// Place libre au-dessus de la tête pour se redresser.
        bool HasHeadroom()
        {
            float radius = controller.radius * 0.95f;
            var feet = transform.position + center - Vector3.up * (height * 0.5f);
            foreach (var other in Physics.OverlapCapsule(feet + Vector3.up * (controller.height - radius), feet + Vector3.up * (height - radius), radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!other.transform.IsChildOf(transform) && other.GetComponentInParent<EnemyHealth>() == null) return false;
            return true;
        }

        /// Monté à bord, mort... : debout tout de suite.
        void OnDisable() { if (slide != null) slide.Stop(); SetLow(false); CameraDrop = 0f; }

        void Update()
        {
            if (config == null) return;
            float dt = Time.deltaTime;
            if (IsLow && !IsSliding && HasHeadroom()) SetLow(false);
            CameraDrop = Mathf.MoveTowards(CameraDrop, IsLow ? config.slide.cameraDrop : 0f, dt * config.slide.cameraDrop / 0.15f);

            bool moving = moveInput.sqrMagnitude > 0.01f;
            IsRunning = stamina.Tick(dt, wantsRun && moving);
            float speed = (IsRunning ? config.runSpeed : config.walkSpeed) * speedMult * ExternalSpeedMult
                * (powerups != null ? powerups.MoveMult : 1f); // web: speed_boost ×2
            Vector3 horizontal = transform.TransformDirection(new Vector3(moveInput.x, 0f, moveInput.y)) * speed;
            if (IsSliding) horizontal = slideDirection * slide.Speed(Time.time);
            else if (IsLow) horizontal = Vector3.ClampMagnitude(horizontal, config.walkSpeed * 0.6f); // coincé dessous : il en sort accroupi
            else if (dash.IsActive(Time.time)) horizontal = dashDirection * dash.Speed;
            GroundSpeed = horizontal.magnitude;

            if (controller.isGrounded)
            {
                if (isAirborne)
                {
                    float fallHeight = highestY - transform.position.y;
                    if (fallHeight > 0f) FellFrom?.Invoke(fallHeight);
                    isAirborne = false;
                }
                verticalVelocity = -2f; // colle au sol (stepDownSnap approximé par le CharacterController)
                if (jumpRequested && !IsLow) verticalVelocity = config.jumpSpeed * jumpMult;
            }
            else
            {
                if (!isAirborne) { isAirborne = true; highestY = transform.position.y; }
                highestY = Mathf.Max(highestY, transform.position.y);
                verticalVelocity -= config.gravity * dt;
            }
            jumpRequested = false;
            AirTime = isAirborne ? AirTime + dt : 0f;

            Vector3 velocity = horizontal;
            velocity.y = verticalVelocity;
            controller.Move(velocity * dt);
        }
    }
}
