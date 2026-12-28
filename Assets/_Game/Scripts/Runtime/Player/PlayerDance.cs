using UnityEngine;

namespace Game.Runtime
{
    /// Danses en partie (web playDance, touches 1/2/3 = les 3 danses choisies en boutique).
    /// On passe en vue 3ᵉ personne le temps de la danse ; bouger, tirer ou mourir l'interrompt.
    public class PlayerDance : MonoBehaviour
    {
        PlayerViewController view;
        PlayerAvatar avatar;
        PlayerMotor motor;
        AnimationClip[] clips = new AnimationClip[0];
        ViewMode previousMode;

        public bool IsDancing { get; private set; }

        public void Init(PlayerViewController view, PlayerAvatar avatar, PlayerMotor motor, WeaponController weapon, PlayerHealth health, AnimationClip[] clips)
        {
            this.view = view; this.avatar = avatar; this.motor = motor;
            this.clips = clips ?? new AnimationClip[0];
            if (weapon != null) weapon.Fired += Stop;
            if (health != null) health.Died += Stop;
        }

        public bool Play(int slot)
        {
            if (slot < 0 || slot >= clips.Length || clips[slot] == null || avatar == null) return false;
            if (motor != null && motor.IsMoving || view != null && view.IsDead) return false;
            if (!IsDancing && view != null) previousMode = view.Mode;
            view?.SetMode(ViewMode.Third); // d'abord visible : l'animation d'un objet inactif ne démarre pas
            if (!avatar.PlayDance(clips[slot], Finished)) { view?.SetMode(previousMode); return false; }
            IsDancing = true;
            return true;
        }

        public void Stop()
        {
            if (!IsDancing) return;
            avatar.StopDance();
            Finished();
        }

        void Finished()
        {
            if (!IsDancing) return;
            IsDancing = false;
            if (view != null && !view.IsDead) view.SetMode(previousMode);
        }

        void Update()
        {
            if (IsDancing && motor != null && motor.IsMoving) Stop();
        }
    }
}
