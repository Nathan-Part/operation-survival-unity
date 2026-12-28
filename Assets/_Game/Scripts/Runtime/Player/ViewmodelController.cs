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
        Transform muzzleTip;
        PlayerViewController view;
        WeaponController weapon;
        PlayerLook look;
        TracerPool tracers;

        const float KickPitchDeg = 0.026f * Mathf.Rad2Deg; // web: KICK_PITCH (~1.5°)
        const float KickDuration = 0.08f;                  // web: KICK_DUR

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
                held.transform.localScale = Vector3.Scale(held.transform.localScale, Vector3.one * data.modelScale);
                foreach (var r in held.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Arme longue : avancée pour que sa crosse ne colle pas à la caméra.
                held.transform.localPosition = new Vector3(0f, 0f, ForwardShift(Extent(held.transform, -1f)));

                // bout du canon = z max des bounds locaux (web: weaponBarrelZ, fallback 0.45)
                float barrelZ = 0.45f;
                if (held.GetComponentInChildren<MeshFilter>() != null) barrelZ = Mathf.Max(0.1f, Extent(held.transform, 1f));
                muzzleTip = new GameObject("MuzzleTip").transform;
                muzzleTip.SetParent(transform, false);
                muzzleTip.localPosition = new Vector3(0f, 0f, barrelZ);
                muzzleFlash = MuzzleFlash.Create(muzzleTip, Vector3.zero);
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
            if (muzzleFlash != null && gameObject.activeInHierarchy) muzzleFlash.Flash();
            float adsT = view != null ? view.Ads.AdsT : 0f;
            look?.Kick(KickPitchDeg * (adsT > 0.5f ? 0.5f : 1f), KickDuration); // web: cameraKick ×0.5 en visée
        }

        void OnTracer(Vector3 to)
        {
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

        /// Place l'arme devant la caméra (0 = hanche, 1 = visée).
        public void ApplyPose(float adsT)
        {
            transform.localPosition = ToUnityPosition(Recoil.ViewmodelOffset(adsT));
            transform.localRotation = ToUnityRotation(Recoil.ViewmodelEuler(adsT));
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

        /// Distance de l'origine du viewmodel au bout du canon (`sign` = 1) ou à la crosse (-1), dans son propre repère.
        float Extent(Transform model, float sign)
        {
            float max = 0f;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    max = Mathf.Max(max, sign * transform.InverseTransformPoint(filter.transform.TransformPoint(corner)).z);
                }
            }
            return max;
        }

        void OnDestroy()
        {
            if (weapon != null)
            {
                weapon.Fired -= OnFired;
                weapon.TracerRequested -= OnTracer;
            }
        }
    }
}
