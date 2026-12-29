using UnityEngine;

namespace Game.Runtime
{
    /// Conduite de la voiture, sans physique ni scène : gaz, frein, marche arrière, direction.
    /// Le Vehicle applique Speed et YawRate, et rend la vitesse réelle après un choc (HitObstacle).
    public class CarModel
    {
        public const float MaxSpeed = 18f;      // m/s, environ 65 km/h : les rues sont courtes
        public const float MaxReverse = 6f;
        public const float Acceleration = 8f;
        public const float Braking = 20f;
        public const float Coasting = 3f;       // frein moteur, gaz lâchés
        public const float MaxSteer = 32f;      // degrés aux roues, à l'arrêt
        public const float SteerAtMaxSpeed = 8f; // braquage réduit à pleine vitesse : pas de tête-à-queue
        public const float SteerRate = 110f;    // degrés par seconde

        readonly float wheelbase;

        public float Speed { get; private set; }
        public float Steer { get; private set; }

        public CarModel(float wheelbase) { this.wheelbase = Mathf.Max(1f, wheelbase); }

        /// Rotation du véhicule en degrés par seconde (positif = droite), inversée en marche arrière.
        public float YawRate => Speed / wheelbase * Mathf.Tan(Steer * Mathf.Deg2Rad) * Mathf.Rad2Deg;

        public void Step(float dt, float throttle, float steer, bool handbrake)
        {
            throttle = Mathf.Clamp(throttle, -1f, 1f);
            float limit = Mathf.Lerp(MaxSteer, SteerAtMaxSpeed, Mathf.Abs(Speed) / MaxSpeed);
            Steer = Mathf.MoveTowards(Steer, Mathf.Clamp(steer, -1f, 1f) * limit, SteerRate * dt);

            if (handbrake) Speed = Mathf.MoveTowards(Speed, 0f, Braking * dt);
            else if (Mathf.Abs(throttle) < 0.05f) Speed = Mathf.MoveTowards(Speed, 0f, Coasting * dt);
            else if (throttle * Speed < 0f) Speed = Mathf.MoveTowards(Speed, 0f, Braking * Mathf.Abs(throttle) * dt); // freine avant de repartir dans l'autre sens
            else Speed = Mathf.MoveTowards(Speed, throttle > 0f ? throttle * MaxSpeed : throttle * MaxReverse, Acceleration * dt);
        }

        /// Choc : la voiture ne garde que la vitesse qu'elle a vraiment.
        public void HitObstacle(float realSpeed)
        {
            if (Mathf.Abs(realSpeed) < Mathf.Abs(Speed)) Speed = Mathf.Sign(Speed) * Mathf.Max(0f, realSpeed * Mathf.Sign(Speed));
        }

        /// Percuter un ennemi freine un peu.
        public void LoseSpeed(float fraction) => Speed *= 1f - Mathf.Clamp01(fraction);

        /// Un lourd encore devant le capot : pas plus vite que lui.
        public void LimitSpeed(float max) => Speed = Mathf.Clamp(Speed, -max, max);

        public void Stop() { Speed = 0f; Steer = 0f; }
    }
}
