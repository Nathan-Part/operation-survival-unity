using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Glissade : lancée en course, vitesse décroissante, délai compté depuis le début. Pur, sans collision.
    public class SlideModel
    {
        readonly SlideSettings settings;
        float start = float.NegativeInfinity, until = float.NegativeInfinity;

        public SlideModel(SlideSettings settings) { this.settings = settings; }

        public bool IsActive(float now) => now < until;

        public bool TryStart(float now, bool running, bool grounded)
        {
            if (settings == null || settings.seconds <= 0f || !running || !grounded || now < start + settings.cooldown) return false;
            start = now; until = now + settings.seconds;
            return true;
        }

        public void Stop() => until = float.NegativeInfinity;

        public float Speed(float now) => Mathf.Lerp(settings.startSpeed, settings.endSpeed, Mathf.Clamp01((now - start) / settings.seconds));
    }
}
