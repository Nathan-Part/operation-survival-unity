using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Engin destructible : véhicule conduit ou voiture garée (il suffit d'un collider et de ce composant).
    /// Abîmé par les tirs et par toute explosion du jeu (AreaDamage) ; saute comme un baril, puis reste en carcasse noircie.
    public class Wreckable : MonoBehaviour
    {
        // Valeurs par défaut = voiture garée. VehicleBuilder pose celles de la R-79 et du HX-47.
        public float maxHealth = 150f;
        public float burnSeconds = 2.5f;
        public float minFuse = 0.4f;
        public float fuseJitter = 0.7f;   // des voitures voisines ne sautent pas toutes à la même image
        public float blastRadius = 5f;
        public float blastDamage = 120f;
        public float playerDamage = 70f;

        public const float ShotDamage = 25f;     // une balle, avant le multiplicateur de l'arme (comme au torse)
        const float BlastSpacing = 0.12f;        // une explosion à la fois, tous engins confondus

        static readonly List<Wreckable> All = new List<Wreckable>();
        static float nextBlast;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); nextBlast = 0f; }

        public WreckModel Model { get; private set; }
        public bool Exploded { get; private set; }

        /// Tant que vrai, l'explosion attend (hélicoptère touché en vol : il tombe d'abord).
        [NonSerialized] public Func<bool> HoldBlast;
        /// Juste avant le souffle : le conducteur est encore à bord.
        public event Action Exploding;

        Collider[] colliders;
        WreckSmoke smoke;
        WaveManager waves;
        PlayerHealth player;

        void Awake()
        {
            Renew();
            colliders = GetComponentsInChildren<Collider>();
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Renew() => Model = new WreckModel(maxHealth, burnSeconds, minFuse + UnityEngine.Random.value * fuseJitter);

        public void TakeDamage(float amount) { if (!Exploded) Model.TakeDamage(amount); }

        /// Appelé par AreaDamage : une seule porte d'entrée pour grenades, mines, frappes, roquettes et barils.
        public static void ApplyBlast(Vector3 center, float radius, float damage)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var w = All[i];
                if (w.Exploded) continue;
                float nearest = float.PositiveInfinity;
                foreach (var c in w.colliders)
                    if (c != null && c.enabled) nearest = Mathf.Min(nearest, Vector3.Distance(center, c.bounds.ClosestPoint(center)));
                int dealt = SpecialRules.ExplosionDamage(nearest, radius, damage);
                if (dealt > 0) w.TakeDamage(dealt);
            }
        }

        void Update()
        {
            if (Exploded) return;
            Model.Tick(Time.deltaTime);
            if (Model.Smoking && Application.isPlaying)
            {
                if (smoke == null) smoke = WreckSmoke.Create(transform, colliders);
                smoke.Show(Model.Burning);
            }
            if (!Model.ReadyToExplode || Time.time < nextBlast || HoldBlast != null && HoldBlast()) return;
            nextBlast = Time.time + BlastSpacing;
            Explode();
        }

        public void Explode()
        {
            if (Exploded) return;
            Exploded = true;
            Exploding?.Invoke();
            var center = transform.position + Vector3.up * 0.6f;
            if (waves == null) waves = FindAnyObjectByType<WaveManager>();
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            if (waves != null) AreaDamage.Apply(waves.Alive, center, blastRadius, blastDamage);
            else ApplyBlast(center, blastRadius, blastDamage);
            ApplyBlast(center, blastRadius, blastDamage); // un réservoir compte double pour les engins : la place d'à côté doit sauter aussi
            ExplosiveBarrel.ExplodeNear(center, blastRadius);
            if (player != null)
            {
                int hurt = SpecialRules.ExplosionDamage(Vector3.Distance(center, player.transform.position + Vector3.up * 0.6f), blastRadius, playerDamage);
                if (hurt > 0) player.TakeDamage(hurt, center);
            }
            EnemySpecials.ExplosionFlash(center, blastRadius);
            AudioKit.Instance?.Play("enemyDie");
            Char(true);
            if (smoke != null) smoke.Show(false);
        }

        /// Remis à neuf (nouveau véhicule à la vague suivante).
        public void Restore()
        {
            Exploded = false;
            Renew();
            Char(false);
            if (smoke != null) { Destroy(smoke.gameObject); smoke = null; }
        }

        public void HideSmoke() { if (smoke != null) smoke.Stop(); }

        static readonly int[] Paint = { Shader.PropertyToID("_BaseColor"), Shader.PropertyToID("baseColorFactor") };
        static readonly int[] Glow = { Shader.PropertyToID("_EmissionColor"), Shader.PropertyToID("emissiveFactor") };

        /// Peinture noircie et lumières mortes, sans créer de matière.
        void Char(bool burnt)
        {
            MaterialPropertyBlock block = null;
            if (burnt)
            {
                block = new MaterialPropertyBlock();
                foreach (int id in Paint) block.SetColor(id, new Color(0.055f, 0.05f, 0.047f, 1f));
                foreach (int id in Glow) block.SetColor(id, Color.black);
            }
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) r.SetPropertyBlock(block);
        }
    }

    /// Fumée puis flammes : un seul système d'une trentaine de particules par engin.
    public class WreckSmoke : MonoBehaviour
    {
        ParticleSystem system;
        bool? fire;

        public static WreckSmoke Create(Transform owner, Collider[] colliders)
        {
            var go = new GameObject("WreckSmoke");
            go.transform.SetParent(owner, false);
            float top = 1f;
            foreach (var c in colliders) if (c != null) top = Mathf.Max(top, c.bounds.max.y - owner.position.y);
            go.transform.localPosition = new Vector3(0f, Mathf.Min(top, 1.6f), 0f);
            foreach (var t in owner.GetComponentsInChildren<Transform>()) // point prévu par le modèle, hors de la carrosserie
                if (t.name == "FX_Smoke") go.transform.SetParent(t, false);
            if (go.transform.parent != owner) go.transform.localPosition = Vector3.up * 0.3f;
            var self = go.AddComponent<WreckSmoke>();
            self.Build();
            return self;
        }

        void Build()
        {
            system = gameObject.AddComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.6f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1f));
            var renderer = GetComponent<ParticleSystemRenderer>();
            BlastEffect.Puffs(system);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Show(bool burning)
        {
            if (fire == burning) return;
            fire = burning;
            GetComponent<ParticleSystemRenderer>().sharedMaterial = burning ? BlastEffect.FlameMaterial() : BlastEffect.SmokeMaterial();
            var main = system.main;
            main.startLifetime = burning ? 0.7f : 1.8f;
            main.startSize = burning ? 1.7f : 2.4f;
            main.startSpeed = 0.3f;
            var emission = system.emission;
            emission.rateOverTime = burning ? 34f : 9f;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = burning ? 3f : 1.8f;
            var gradient = new Gradient();
            gradient.SetKeys(burning
                ? new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.75f, 0.65f), 0.5f), new GradientColorKey(new Color(0.2f, 0.12f, 0.1f), 1f) }
                : new[] { new GradientColorKey(new Color(0.13f, 0.13f, 0.14f), 0f), new GradientColorKey(new Color(0.3f, 0.3f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(burning ? 0.85f : 0.45f, 0.15f), new GradientAlphaKey(0f, 1f) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
            system.Play();
        }

        public void Stop() { fire = null; system.Stop(); }
    }
}
