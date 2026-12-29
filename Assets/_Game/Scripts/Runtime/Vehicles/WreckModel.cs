using UnityEngine;

namespace Game.Runtime
{
    /// Points de vie d'un engin, sans scène : fumée à la moitié, feu au quart, puis explosion.
    /// Le feu ne s'éteint pas et ronge ce qui reste ; un délai minimal laisse toujours le temps de sortir.
    public class WreckModel
    {
        public const float SmokeAt = 0.5f, FireAt = 0.25f;

        readonly float burnSeconds, minFuse;
        float burnt;

        public float Max { get; }
        public float Health { get; private set; }
        public bool Smoking => Health <= Max * SmokeAt;
        public bool Burning { get; private set; }

        public WreckModel(float max, float burnSeconds, float minFuse)
        {
            Max = Health = Mathf.Max(1f, max);
            this.burnSeconds = Mathf.Max(0.1f, burnSeconds);
            this.minFuse = minFuse;
        }

        float BurnRate => Max * FireAt / burnSeconds;

        public bool ReadyToExplode => Burning && Health <= 0f && burnt >= minFuse;
        public float SecondsLeft => Burning ? Mathf.Max(0f, Mathf.Max(minFuse - burnt, Health / BurnRate)) : float.PositiveInfinity;

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || Health <= 0f) return;
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= Max * FireAt) Burning = true;
        }

        public void Tick(float dt)
        {
            if (!Burning) return;
            burnt += dt;
            Health = Mathf.Max(0f, Health - BurnRate * dt);
        }
    }
}
