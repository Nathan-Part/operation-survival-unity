using System.Collections;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    public enum ViewMode { First, Third }

    /// Vue commutable 1ʳᵉ/3ᵉ personne (V) + visée (Q) : FOV, caméra orbitale 3ᵉ,
    /// visibilité avatar/viewmodel, séquence de mort. Formules et valeurs du web.
    public class PlayerViewController : MonoBehaviour
    {
        public Camera playerCamera;
        public Transform cameraPivot;
        public PlayerLook look;
        public PlayerAvatar avatar;
        public ViewmodelController viewmodel;
        public WeaponController weapon;
        public PlayerHealth health;
        public PlayerMotor motor;
        public PlayerInputBridge inputBridge;
        public HudController hud;
        public TracerPool tracers;

        /// Posé chaque frame par PlayerInputBridge (Q maintenu).
        [System.NonSerialized] public bool AimHeld;

        /// Transformation : ni corps ni arme visibles, un autre modèle prend leur place.
        [System.NonSerialized] public bool HideBody;

        /// Couleurs du joueur (modèle, identifiant) : à poser avant HoldWeapon.
        [System.NonSerialized] public System.Action<GameObject, string> Painter;

        public readonly AdsModel Ads = new AdsModel();
        public ViewMode Mode { get; private set; } = ViewMode.First;
        public bool IsDead { get; private set; }
        public bool IsSniper => weapon != null && weapon.Weapon != null && weapon.Weapon.category == WeaponCategory.Sniper;
        public bool ScopeOn => Ads.ScopeOn(IsSniper);

        /// Le viseur de l'arme sert de réticule : 1ʳᵉ personne avec un modèle qui en porte un.
        public bool AimsThroughSight => Mode == ViewMode.First && !ScopeOn && viewmodel != null && viewmodel.Sight != null;

        float camDist = ThirdPersonCameraModel.CamDist;
        const float DeathPanelDelay = 1.6f; // le web coupe direct au game over ; on laisse l'anim de mort se voir

        float lastShotTime = float.NegativeInfinity;
        const float ShoulderedSeconds = 1.2f; // l'arme reste épaulée un instant après un tir

        void Start()
        {
            if (health != null) health.Died += OnDied;
            if (weapon != null) weapon.Fired += () => lastShotTime = Time.time;
            ApplyVisibility();
        }

        /// Met cette arme en vue 1ʳᵉ personne, à la place de la précédente (départ, ramassage, mode développeur).
        public void HoldWeapon(WeaponData data)
        {
            if (playerCamera == null) return;
            if (viewmodel != null) viewmodel.Discard();
            viewmodel = new GameObject("Viewmodel").AddComponent<ViewmodelController>();
            viewmodel.Init(data, playerCamera, weapon, look, tracers);
            viewmodel.BindView(this);
            if (data != null) Painter?.Invoke(viewmodel.gameObject, data.id);
            ApplyVisibility();
        }

        public void ToggleView() => SetMode(Mode == ViewMode.First ? ViewMode.Third : ViewMode.First);

        public void SetMode(ViewMode mode)
        {
            Mode = mode;
            ApplyVisibility();
            if (Mode == ViewMode.First && playerCamera != null)
            {
                // recale la caméra sur le pivot (elle a été déplacée en monde par la 3ᵉ personne)
                playerCamera.transform.localPosition = Vector3.zero;
                playerCamera.transform.localRotation = Quaternion.identity;
            }
        }

        void ApplyVisibility()
        {
            if (avatar != null) avatar.SetVisible(!HideBody && (Mode == ViewMode.Third || IsDead));
            if (viewmodel != null) viewmodel.SetVisible(!HideBody && Mode == ViewMode.First && !ScopeOn && !IsDead);
        }

        void LateUpdate()
        {
            if (playerCamera == null) return;
            bool aiming = AimHeld && !IsDead;
            Ads.Tick(Time.deltaTime, aiming);
            LowerView();
            playerCamera.fieldOfView = Ads.Fov(IsSniper);

            if (Mode == ViewMode.Third)
            {
                camDist = ThirdPersonCameraModel.NextDist(camDist, aiming, Time.deltaTime);
                float yawRad = transform.eulerAngles.y * Mathf.Deg2Rad;
                float pitchRad = look != null ? -look.Pitch * Mathf.Deg2Rad : 0f; // web: pitch positif = regarder en haut
                var (desired, lookAt) = ThirdPersonCameraModel.Desired(transform.position, yawRad, pitchRad, camDist, aiming);
                var cam = playerCamera.transform;
                cam.position = Vector3.Lerp(cam.position, desired, Mathf.Min(1f, Time.deltaTime * ThirdPersonCameraModel.PosLerpRate));
                cam.position = PullOutOfWalls(lookAt, cam.position);
                cam.LookAt(lookAt);
            }
            var holder = avatar != null ? avatar.Holder : null;
            if (holder != null)
            {
                holder.Aiming = aiming || Time.time - lastShotTime < ShoulderedSeconds;
                if (holder.AimPoint == null) holder.AimPoint = () => playerCamera.transform.position + playerCamera.transform.forward * 40f;
            }
            ApplyVisibility(); // le scope peut basculer d'une frame à l'autre
        }

        float viewHeight = -1f;

        /// Glissade : la vue descend avec le corps.
        void LowerView()
        {
            if (cameraPivot == null || motor == null) return;
            if (viewHeight < 0f) viewHeight = cameraPivot.localPosition.y;
            var at = cameraPivot.localPosition; at.y = viewHeight - motor.CameraDrop;
            cameraPivot.localPosition = at;
        }

        const float CameraRadius = 0.25f;
        static readonly RaycastHit[] wallHits = new RaycastHit[16];

        /// Rapproche la caméra du joueur si un mur les sépare (le web n'en avait pas besoin : cartes ouvertes).
        Vector3 PullOutOfWalls(Vector3 from, Vector3 to)
        {
            var dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return to;
            int count = Physics.SphereCastNonAlloc(from, CameraRadius, dir / dist, wallHits, dist, ~0, QueryTriggerInteraction.Ignore);
            float nearest = dist;
            for (int i = 0; i < count; i++)
            {
                var hit = wallHits[i];
                if (hit.distance <= 0f || hit.distance >= nearest) continue; // 0 = déjà au contact au départ
                if (hit.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<EnemyHealth>() != null) continue;
                nearest = hit.distance;
            }
            return from + dir / dist * nearest;
        }

        void OnDied()
        {
            if (IsDead) return;
            IsDead = true;
            SetMode(ViewMode.Third);      // la mort se regarde en 3ᵉ personne (l'avatar joue le clip)
            if (avatar != null) avatar.PlayDeath();
            if (inputBridge != null) inputBridge.enabled = false;
            if (motor != null) motor.enabled = false;
            if (weapon != null) weapon.enabled = false;
            StartCoroutine(ShowDeathScreenAfterDelay());
        }

        IEnumerator ShowDeathScreenAfterDelay()
        {
            yield return new WaitForSecondsRealtime(DeathPanelDelay);
            if (hud != null) hud.ShowDeathScreen();
        }
    }
}
