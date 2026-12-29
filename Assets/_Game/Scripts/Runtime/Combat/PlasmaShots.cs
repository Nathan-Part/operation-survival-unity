using UnityEngine;

namespace Game.Runtime
{
    /// Tirs de plasma : boule entourée d'éclairs, traînée, éclat à l'impact et lueur au canon. Seulement du dessin :
    /// la touche est déjà calculée par WeaponController quand la boule part, elle rejoint l'impact en un dixième de seconde.
    /// Tous les objets sont créés une fois et réutilisés.
    public class PlasmaShots : MonoBehaviour
    {
        public const int Capacity = 10;
        public const float MaxFlight = 0.14f;
        const float MinFlight = 0.05f, MetersPerSecond = 320f;
        const float BurstSeconds = 0.26f, FlashSeconds = 0.09f, FadeSeconds = 0.08f;
        const float BallSize = 0.34f, BurstSize = 1.1f, FlashSize = 0.3f, TrailWidth = 0.13f, TrailLength = 7f;
        static readonly int KindId = Shader.PropertyToID("_Kind"), AgeId = Shader.PropertyToID("_Age"), SeedId = Shader.PropertyToID("_Seed");

        class Shot
        {
            public Renderer ball, trail, burst;
            public Vector3 from, to;
            public float time, flight, seed;
            public bool active, hits;
        }

        readonly Shot[] shots = new Shot[Capacity];
        Renderer flash;
        float flashTime = FlashSeconds, flashSeed;
        int next;
        MaterialPropertyBlock block;

        public int ActiveCount { get { int n = 0; foreach (var s in shots) if (s.active) n++; return n; } }

        public static PlasmaShots Create(Material material)
        {
            var self = new GameObject("PlasmaShots").AddComponent<PlasmaShots>();
            self.block = new MaterialPropertyBlock();
            var mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            for (int i = 0; i < Capacity; i++)
                self.shots[i] = new Shot { ball = self.Quad("Ball", mesh, material), trail = self.Quad("Trail", mesh, material), burst = self.Quad("Burst", mesh, material) };
            self.flash = self.Quad("Flash", mesh, material);
            return self;
        }

        Renderer Quad(string label, Mesh mesh, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        /// `hits` : le tir touche quelque chose à `to` (éclat) ; sinon la boule s'éteint en fin de portée.
        public void Shoot(Vector3 from, Vector3 to, bool hits)
        {
            var s = shots[next];
            next = (next + 1) % Capacity;
            s.from = from; s.to = to; s.hits = hits; s.time = 0f; s.active = true;
            s.flight = Mathf.Clamp(Vector3.Distance(from, to) / MetersPerSecond, MinFlight, MaxFlight);
            s.seed = Random.value;
            s.ball.enabled = s.trail.enabled = s.burst.enabled = false;
        }

        public void Flash(Vector3 muzzle)
        {
            flash.transform.position = muzzle;
            flashTime = 0f;
            flashSeed = Random.value;
        }

        void LateUpdate()
        {
            var view = Camera.main;
            if (view != null) Tick(Time.deltaTime, view.transform);
        }

        public void Tick(float deltaTime, Transform view)
        {
            foreach (var s in shots) if (s.active) Advance(s, deltaTime, view);

            flash.enabled = flashTime < FlashSeconds;
            if (!flash.enabled) return;
            flash.transform.rotation = view.rotation;
            flash.transform.localScale = Vector3.one * (FlashSize * (0.7f + 0.5f * flashTime / FlashSeconds));
            Paint(flash, 3f, flashTime / FlashSeconds, flashSeed);
            flashTime += deltaTime;
        }

        void Advance(Shot s, float deltaTime, Transform view)
        {
            // Première image déjà en route : à la sortie du canon, la boule cacherait la visée.
            s.time += Mathf.Max(deltaTime, 0.001f);
            float path = Mathf.Min(1f, s.time / s.flight), after = s.time - s.flight;
            float total = Vector3.Distance(s.from, s.to);
            var direction = total > 0.001f ? (s.to - s.from) / total : view.forward;
            var head = s.from + direction * (total * path);

            s.ball.enabled = after < 0f;
            if (s.ball.enabled)
            {
                s.ball.transform.SetPositionAndRotation(head, view.rotation);
                s.ball.transform.localScale = Vector3.one * (Visible(BallSize, 0.022f, head, view) * Mathf.Lerp(0.35f, 1f, path * 2.5f));
                Paint(s.ball, 0f, 0f, s.seed);
            }

            s.trail.enabled = after < FadeSeconds && total * path > 0.2f;
            if (s.trail.enabled)
            {
                float length = Mathf.Min(TrailLength, total * path);
                var middle = head - direction * (length * 0.5f);
                var side = Vector3.Cross(direction, middle - view.position);
                var normal = side.sqrMagnitude > 1e-6f ? Vector3.Cross(side, direction) : view.forward;
                s.trail.transform.SetPositionAndRotation(middle, Quaternion.LookRotation(normal, direction));
                s.trail.transform.localScale = new Vector3(Visible(TrailWidth, 0.008f, middle, view), length, 1f);
                Paint(s.trail, 1f, Mathf.Clamp01(after / FadeSeconds), s.seed);
            }

            float age = after / BurstSeconds;
            s.burst.enabled = s.hits && age >= 0f && age < 1f;
            if (s.burst.enabled)
            {
                var toView = view.position - s.to;
                float pull = Mathf.Min(0.3f, toView.magnitude * 0.3f); // devant la cible, sinon à moitié dedans
                s.burst.transform.SetPositionAndRotation(s.to + toView.normalized * pull, view.rotation);
                s.burst.transform.localScale = Vector3.one * Mathf.Min(Visible(BurstSize, 0.06f, s.to, view), toView.magnitude * 0.45f);
                Paint(s.burst, 2f, age, s.seed);
            }
            if (after >= (s.hits ? BurstSeconds : FadeSeconds)) s.active = s.ball.enabled = s.trail.enabled = s.burst.enabled = false;
        }

        /// Taille réelle, mais jamais plus petite à l'écran qu'une part de la distance : un tir lointain reste visible.
        static float Visible(float size, float share, Vector3 at, Transform view) => Mathf.Max(size, Vector3.Distance(at, view.position) * share);

        void Paint(Renderer r, float kind, float age, float seed)
        {
            block.SetFloat(KindId, kind);
            block.SetFloat(AgeId, age);
            block.SetFloat(SeedId, seed);
            r.SetPropertyBlock(block);
        }
    }
}
