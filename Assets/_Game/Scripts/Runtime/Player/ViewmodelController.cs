using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Arme en vue 1ʳᵉ personne : poses hanche/visée, recul, flash de bouche
    /// et kick caméra à chaque tir (valeurs web, cf. RecoilModel).
    public class ViewmodelController : MonoBehaviour
    {
        public readonly RecoilModel Recoil = new RecoilModel();

        GameObject held;
        MuzzleFlash muzzleFlash;
        EnergyOrb orb;
        PlasmaShots plasma; // tirs des armes à orbe
        Vector3 hipOffset;
        Quaternion hipTurn = Quaternion.identity;
        SightReticle reticle;
        Transform muzzleTip;
        PlayerViewController view;
        WeaponController weapon;
        PlayerLook look;
        TracerPool tracers;

        const float KickPitchDeg = 0.026f * Mathf.Rad2Deg; // web: KICK_PITCH (~1.5°)
        const float KickDuration = 0.08f;                  // web: KICK_DUR

        /// Viseur réel du modèle ; null pour les couteaux et les modèles de secours.
        public WeaponSight Sight { get; private set; }

        /// La référence croisée viewmodel↔view est posée après coup via BindView.
        public void BindView(PlayerViewController view) => this.view = view;

        public void Init(WeaponData data, Camera camera, WeaponController weapon, PlayerLook look, TracerPool tracers)
        {
            this.weapon = weapon;
            this.look = look;
            this.tracers = tracers;

            transform.SetParent(camera.transform, false);
            // Plan proche par défaut (0,3 m) : il coupait l'arrière de l'arme, on voyait à travers.
            camera.nearClipPlane = Mathf.Min(camera.nearClipPlane, NearClip);

            // Mesure du canon faite avant la pose, viewmodel aligné sur la caméra.
            if (data != null && data.modelPrefab != null)
            {
                held = Instantiate(data.modelPrefab, transform);
                held.transform.localPosition = Vector3.zero;
                held.transform.localRotation = Quaternion.Euler(data.modelEuler);
                held.transform.localScale = Vector3.Scale(held.transform.localScale, Vector3.one * (data.modelScale * data.viewScale));
                hipOffset = data.hipOffset;
                hipTurn = Quaternion.Euler(0f, data.hipYaw, 0f);
                orb = held.GetComponentInChildren<EnergyOrb>();
                if (orb != null && orb.plasma != null) plasma = PlasmaShots.Create(orb.plasma);
                foreach (var r in held.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Arme longue : avancée pour que sa crosse ne colle pas à la caméra.
                held.transform.localPosition = new Vector3(0f, 0f, ForwardShift(Extent(held.transform, Vector3.back)));

                sightHeight = Mathf.Clamp(Extent(held.transform, Vector3.up), 0f, 0.25f);
                Sight = WeaponSight.Find(held.transform, transform);
                if (Sight != null && Sight.Optic && data.category != WeaponCategory.Sniper) reticle = SightReticle.Create(transform, Sight.Point); // sniper : réticule dans la lunette du HUD

                // bout du canon = z max des bounds locaux (web: weaponBarrelZ, fallback 0.45)
                float barrelZ = 0.45f;
                if (held.GetComponentInChildren<MeshFilter>() != null) barrelZ = Mathf.Max(0.1f, Extent(held.transform, Vector3.forward));
                muzzleTip = new GameObject("MuzzleTip").transform;
                muzzleTip.SetParent(transform, false);
                muzzleTip.localPosition = new Vector3(0f, BarrelHeight(held.transform, barrelZ), barrelZ);
                muzzleFlash = MuzzleFlash.Create(muzzleTip, Vector3.zero, 0.17f);
            }

            ApplyPose(0f);

            if (weapon != null)
            {
                weapon.Fired += OnFired;
                weapon.TracerRequested += OnTracer;
            }
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        void OnFired()
        {
            Recoil.Kick(weapon.Weapon != null ? weapon.EffectiveRecoil : 1f);
            var firing = FiringOrb;
            if (firing != null) firing.Boost();
            if (plasma != null) { if (firing != null) plasma.Flash(firing.Muzzle); }
            else if (muzzleFlash != null && gameObject.activeInHierarchy) muzzleFlash.Flash();
            float adsT = view != null ? view.Ads.AdsT : 0f;
            look?.Kick(KickPitchDeg * (adsT > 0.5f ? 0.5f : 1f), KickDuration); // web: cameraKick ×0.5 en visée
        }

        /// Orbe de l'arme que l'on voit tirer : celle en main, ou celle du corps en vue 3e personne.
        EnergyOrb FiringOrb
        {
            get
            {
                if (orb == null || gameObject.activeInHierarchy) return orb;
                var holder = view != null && view.avatar != null ? view.avatar.Holder : null;
                return holder != null && holder.Weapon != null ? holder.Weapon.GetComponentInChildren<EnergyOrb>() : null;
            }
        }

        void OnTracer(Vector3 to)
        {
            if (plasma != null)
            {
                var firing = FiringOrb;
                var eye = transform.parent != null ? transform.parent.position : transform.position;
                bool hits = weapon.Weapon != null && Vector3.Distance(eye, to) < weapon.Weapon.range - 0.05f;
                plasma.Shoot(firing != null ? firing.Muzzle : eye, to, hits);
                return;
            }
            if (tracers == null) return;
            Vector3 from = muzzleTip != null && gameObject.activeInHierarchy
                ? muzzleTip.position
                : transform.parent != null ? transform.parent.position : transform.position;
            tracers.Show(from, to);
        }

        void LateUpdate()
        {
            Recoil.Tick(Time.deltaTime);
            ApplyPose(view != null ? view.Ads.AdsT : 0f);
        }

        // La pose du web était réglée pour des armes bien plus petites : les nôtres masquaient le centre de l'écran.
        static readonly Vector3 HipShift = new Vector3(0.08f, -0.1f, 0.04f);
        const float SightGap = 0.012f;
        const float AdsPitchDeg = 0.28f * Mathf.Rad2Deg; // annule l'inclinaison web en visée
        float sightHeight;

        /// Place l'arme devant la caméra (0 = hanche, 1 = visée).
        public void ApplyPose(float adsT)
        {
            if (Sight != null)
            {
                Sight.AimedPose(Recoil.Current, out var aimedPosition, out var aimedRotation);
                transform.localPosition = Vector3.Lerp(ToUnityPosition(Recoil.ViewmodelOffset(0f)) + HipShift + hipOffset, aimedPosition, adsT);
                transform.localRotation = Quaternion.Slerp(ToUnityRotation(Recoil.ViewmodelEuler(0f)) * hipTurn, aimedRotation, adsT);
                if (reticle != null) reticle.Place(adsT);
                return;
            }
            // Sans viseur : arme centrée, à plat, le haut du viseur juste sous le réticule.
            var aimed = new Vector3(-RecoilModel.VmAds.x, -sightHeight - SightGap - RecoilModel.VmAds.y, 0f);
            transform.localPosition = ToUnityPosition(Recoil.ViewmodelOffset(adsT)) + Vector3.Lerp(HipShift, aimed, adsT);
            transform.localRotation = Quaternion.Euler(AdsPitchDeg * adsT, 0f, 0f) * ToUnityRotation(Recoil.ViewmodelEuler(adsT));
        }

        // Les poses de RecoilModel sont celles du web (Three.js : la caméra regarde vers -Z). Dans Unity
        // elle regarde vers +Z : sans conversion, l'arme se retrouve derrière la caméra, donc invisible.
        public static Vector3 ToUnityPosition(Vector3 web) => new Vector3(web.x, web.y, -web.z);

        /// Le demi-tour du web (PI) amenait le canon +Z vers -Z : inutile ici, seul l'écart compte.
        public static Quaternion ToUnityRotation(Vector3 webRadians) =>
            Quaternion.Euler(-webRadians.x * Mathf.Rad2Deg, -(webRadians.y - Mathf.PI) * Mathf.Rad2Deg, 0f);

        const float NearClip = 0.05f;
        const float MinRearDistance = 0.16f; // mètres entre la caméra et l'arrière de l'arme, à la hanche

        /// Avance nécessaire pour qu'une arme dépassant de `rear` mètres derrière la poignée reste devant la caméra.
        public static float ForwardShift(float rear) => Mathf.Max(0f, MinRearDistance + rear + RecoilModel.VmHip.z);

        /// Hauteur du canon : moyenne des sommets proches du bout (le flash sortait sous l'arme).
        float BarrelHeight(Transform model, float barrelZ)
        {
            float sum = 0f; int count = 0;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh.isReadable) continue;
                foreach (var v in filter.sharedMesh.vertices)
                {
                    var p = transform.InverseTransformPoint(filter.transform.TransformPoint(v));
                    if (p.z > barrelZ - 0.03f) { sum += p.y; count++; }
                }
            }
            return count > 0 ? sum / count : 0.04f;
        }

        /// Étendue du modèle depuis l'origine du viewmodel dans une direction (canon, crosse, viseur), dans son propre repère.
        float Extent(Transform model, Vector3 axis)
        {
            float max = 0f;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    max = Mathf.Max(max, Vector3.Dot(axis, transform.InverseTransformPoint(filter.transform.TransformPoint(corner))));
                }
            }
            return max;
        }

        /// Retire l'arme tout de suite : Destroy attend la fin de la frame, un tir d'ici là compterait double.
        public void Discard()
        {
            Unsubscribe();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (plasma != null) Destroy(plasma.gameObject);
        }

        void Unsubscribe()
        {
            if (weapon == null) return;
            weapon.Fired -= OnFired;
            weapon.TracerRequested -= OnTracer;
        }
    }
}
