using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Traduit l'état FSM en clip joué (parité web setEnemyLoco : fondu 0.2 s,
    /// mort 0.18 s puis pose figée à la fin du clip — « frozen pose » du web).
    public class EnemyAnimator : MonoBehaviour
    {
        EnemyController controller;
        AnimationDriver driver;
        AnimRole current = AnimRole.Idle;
        bool started;
        bool frozen;
        float smoothedSpeed;
        WeaponHolder holder;

        const float LocoFade = 0.2f;  // web: setEnemyLoco crossFadeTo 0.2
        const float DeathFade = 0.18f; // web: killEnemy crossFadeTo 0.18

        public void Init(EnemyController controller, AnimationDriver driver, WeaponHolder holder = null)
        {
            this.holder = holder;
            this.controller = controller;
            this.driver = driver;
        }

        void Update()
        {
            if (controller == null || driver == null || frozen) return;

            float speed = controller.MoveSpeed;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime)); // pas de clignotement marche/arrêt
            var role = EnemyLocoMap.RoleFor(controller.State, smoothedSpeed, controller.RunSpeed, controller.IsMelee, controller.IsSuppressed);
            if (holder != null)
            {
                holder.Aiming = controller.State == EnemyState.Attack && !controller.IsMelee && !controller.IsSuppressed;
                holder.Stowed = controller.State == EnemyState.Dead && controller.Looted;
            }
            if (!started || role != current)
            {
                driver.Play(role, role == AnimRole.Dead ? DeathFade : LocoFade, loop: role != AnimRole.Dead);
                current = role;
                started = true;
            }

            // Cadence des pas calée sur la vitesse réelle ; ralentie avec le slow-mo pour les clips sur place.
            if (current == AnimRole.Walk) driver.SetRate(EnemyLocoMap.LegRate(smoothedSpeed, controller.WalkSpeed));
            else if (current == AnimRole.Run) driver.SetRate(EnemyLocoMap.LegRate(smoothedSpeed, controller.RunSpeed));
            else if (current != AnimRole.Dead) driver.SetRate(controller.TimeScale);

            if (current == AnimRole.Dead)
            {
                float length = driver.ClipLength(AnimRole.Dead);
                if (length <= 0f || driver.TimeIn(AnimRole.Dead) >= length)
                {
                    driver.FreezePose();
                    frozen = true;
                }
            }
        }
    }
}
