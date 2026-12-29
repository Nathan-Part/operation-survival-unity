using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Aperçu 3D du rayon Familiers : un seul modèle à la fois, animé, qu'on tourne au doigt et qui attaque quand on le touche.
    public class PetStage
    {
        public const float Front = 325f;
        const float CameraDistance = 3f, ViewFraction = 0.44f, AttackSeconds = 22f / 24f;
        static readonly Vector2 Ground = new Vector2(0.465f, 0.265f); // pieds du familier, sur le socle du décor

        readonly Transform pivot = new GameObject("PetStage").transform;
        GameObject instance;
        AnimationDriver driver;
        string shownKey;
        float yaw = Front, attackEnd;

        public GameObject Shown => instance;
        public PetGlow Glow { get; private set; }
        public float Yaw => yaw;
        public bool Attacking => Time.time < attackEnd;

        /// locked : silhouette noire d'une forme pas encore gagnée.
        public void Show(string key, PetVariant variant, float scale, Color glowColor, float glow, bool locked)
        {
            key += locked ? ":silhouette" : "";
            if (key == shownKey) return;
            Clear();
            var cam = Camera.main;
            if (variant == null || variant.model == null || cam == null) return;
            shownKey = key;
            float viewHeight = 2f * CameraDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            pivot.position = cam.ViewportToWorldPoint(new Vector3(Ground.x, Ground.y, CameraDistance));
            pivot.rotation = Quaternion.identity;
            instance = new GameObject("PetPreview");
            instance.transform.SetParent(pivot, false);
            var model = Object.Instantiate(variant.model, instance.transform);
            PetController.FitToGround(model.transform, instance.transform, viewHeight * ViewFraction * 0.52f);
            instance.transform.localScale = Vector3.one * scale;
            if (variant.animations != null)
            {
                var animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                driver = model.AddComponent<AnimationDriver>();
                driver.Bind(animator, variant.animations);
            }
            Glow = PetGlow.Attach(instance, glowColor, glow, viewHeight * 0.32f);
            if (locked) Glow.SetShade(1f);
            attackEnd = 0f;
            Turn(0f);
            Tick();
        }

        /// Libère le modèle (autre familier, autre onglet, boutique fermée).
        public void Clear()
        {
            if (instance != null) { instance.SetActive(false); Object.Destroy(instance); }
            instance = null; driver = null; Glow = null; shownKey = null;
        }

        public void Face(float degrees) { yaw = degrees; Turn(0f); }

        public void Turn(float degrees)
        {
            yaw = Mathf.Repeat(yaw + degrees, 360f);
            if (instance != null) instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (Glow != null && Camera.main != null) Glow.Backdrop(Camera.main.transform, 0.42f);
        }

        public void Attack()
        {
            if (driver == null || !driver.HasClip(AnimRole.Attack) || Attacking) return;
            driver.Play(AnimRole.Attack, 0.12f, loop: false);
            attackEnd = Time.time + AttackSeconds;
        }

        public void Tick()
        {
            if (driver == null || Attacking) return;
            if (driver.HasClip(AnimRole.Idle)) driver.Play(AnimRole.Idle, 0.25f);
            else { driver.Play(AnimRole.Walk, 0.25f); driver.SetRate(0f); }
        }
    }
}
