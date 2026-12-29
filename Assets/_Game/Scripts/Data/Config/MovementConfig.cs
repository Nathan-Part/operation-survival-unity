using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class DashSettings { public float distance; public float speed; public float cooldown; }

    [Serializable]
    public class StaminaSettings { public float max; public float drainPerSec; public float regenPerSec; public float minToRun; }

    [Serializable]
    public class FallDamageSettings { public float safeHeight; public float damagePerMeter; public float maxDamage; }

    /// Glissade en course. height : hauteur du corps (debout 1,8 m) ; cameraDrop : baisse de la vue.
    [Serializable]
    public class SlideSettings { public float seconds = 0.75f; public float startSpeed = 7.5f; public float endSpeed = 4f; public float cooldown = 2.5f; public float height = 1f; public float cameraDrop = 0.75f; }

    [CreateAssetMenu(menuName = "Game/Config/Movement Config", fileName = "MovementConfig")]
    public class MovementConfig : ScriptableObject
    {
        public float walkSpeed;
        public float runSpeed;
        public float jumpSpeed;
        public float gravity;
        public float turnLerp;
        public float stepUpMax;
        public float stepDownSnap;
        public DashSettings dash;
        public SlideSettings slide = new SlideSettings();
        public StaminaSettings stamina;
        public FallDamageSettings fallDamage;
        public float secondWindInvulnSeconds;
        public int secondWindUsesPerRun;
    }
}
