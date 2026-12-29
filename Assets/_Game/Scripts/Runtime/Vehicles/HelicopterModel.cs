using UnityEngine;

namespace Game.Runtime
{
    /// Pilotage de l'hélicoptère, sans physique ni scène. Manettes lâchées, il se stabilise tout seul.
    /// Autonomie limitée : hors de portée des ennemis, le joueur serait sinon intouchable.
    public class HelicopterModel
    {
        public const float MaxForward = 14f;
        public const float MaxBackward = 6f;
        public const float MaxClimb = 5f;
        public const float MaxDescent = 4f;
        public const float MaxTurn = 80f;         // degrés par seconde
        public const float Response = 2.2f;       // nervosité : plus haut = plus vif
        public const float SpoolSeconds = 2.5f;   // lancement du rotor
        public const float LiftOffRotor = 0.9f;
        public const float FlightSeconds = 45f;   // autonomie
        public const float RefuelSeconds = 20f;   // plein complet, posé
        public const float MinFuelToLiftOff = 0.25f; // après une panne sèche, il faut refaire un quart du plein

        bool drained;

        public float Rotor { get; private set; }  // 0 arrêté, 1 plein régime
        public float Fuel { get; private set; } = 1f;
        public float Forward { get; private set; }
        public float Climb { get; private set; }
        public float Turn { get; private set; }

        /// Panne sèche : l'appareil redescend tout seul, encore dirigeable.
        public bool OutOfFuel => drained;
        public bool CanLiftOff => Rotor >= LiftOffRotor && !drained;

        /// Inclinaisons visuelles, en degrés.
        public float Pitch => Forward / MaxForward * 12f;
        public float Roll => -Turn / MaxTurn * Mathf.Clamp01(Mathf.Abs(Forward) / MaxForward + 0.3f) * 14f;

        /// `refuels` : posé à un endroit accessible aux ennemis. Posé ailleurs (toit), le plein ne se refait pas.
        public void Step(float dt, float forward, float turn, float lift, bool landed, bool refuels, bool piloted)
        {
            Rotor = Mathf.MoveTowards(Rotor, piloted || !landed ? 1f : 0f, dt / SpoolSeconds);

            if (landed && refuels) Fuel = Mathf.Min(1f, Fuel + dt / RefuelSeconds);
            else if (piloted) Fuel = Mathf.Max(0f, Fuel - dt / FlightSeconds);
            if (Fuel <= 0f) drained = true;
            else if (Fuel >= MinFuelToLiftOff) drained = false;

            if (!piloted || drained) lift = -0.7f;
            if (!piloted) { forward = 0f; turn = 0f; }
            if (landed)
            {
                if (!CanLiftOff) lift = Mathf.Min(lift, 0f);
                forward = 0f; turn = 0f; // au sol, pas de glissade
            }

            float k = 1f - Mathf.Exp(-Response * dt);
            Forward = Mathf.Lerp(Forward, forward > 0f ? forward * MaxForward : forward * MaxBackward, landed ? 1f : k);
            Turn = Mathf.Lerp(Turn, turn * MaxTurn, landed ? 1f : 1f - Mathf.Exp(-4f * dt));
            Climb = Mathf.Lerp(Climb, lift > 0f ? lift * MaxClimb : lift * MaxDescent, 1f - Mathf.Exp(-3f * dt));
            if (landed && lift <= 0f) Climb = 0f;
        }

        /// Choc latéral : ne garde que la vitesse réelle.
        public void HitObstacle(float realForward)
        {
            if (Mathf.Abs(realForward) < Mathf.Abs(Forward)) Forward = realForward;
        }

        public void Refuel() { Fuel = 1f; drained = false; }
    }
}
