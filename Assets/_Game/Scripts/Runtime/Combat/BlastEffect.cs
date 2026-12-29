using UnityEngine;

namespace Game.Runtime
{
    /// Explosion commune (barils, grenades, frappes, roquettes, véhicules) : cœur blanc très bref, flammes déchiquetées,
    /// fumée sombre qui monte, étincelles et lueur. Une cinquantaine de particules et une lampe sans ombre, détruites toutes seules.
    public class BlastEffect : MonoBehaviour
    {
        public const int CoreParticles = 3, FireParticles = 18, SmokeParticles = 12, SparkParticles = 18;
        const float LightSeconds = 0.3f, Life = 2.6f;

        readonly ParticleSystem[] systems = new ParticleSystem[4];
        Light glow;
        float born, strength;

        public static void Spawn(Vector3 center, float radius)
        {
            if (!Application.isPlaying) return;
            var go = new GameObject("Explosion");
            go.transform.position = center;
            var self = go.AddComponent<BlastEffect>();
            self.born = Time.time;
            self.strength = radius * 2f;
            self.glow = go.AddComponent<Light>();
            self.glow.type = LightType.Point;
            self.glow.color = new Color(1f, 0.6f, 0.25f);
            self.glow.range = radius * 2f;
            self.glow.intensity = self.strength;
            self.glow.shadows = LightShadows.None;
            self.Smoke(radius);
            self.Fire(radius);
            self.Core(radius);
            self.Sparks(radius);
            Destroy(go, Life);
        }

        void Update() => glow.intensity = strength * Mathf.Clamp01(1f - (Time.time - born) / LightSeconds);

        static readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[32];

        /// Les particules s'effacent près de la caméra : prise dans le souffle, elle ne voit pas de gros pâtés flous.
        void LateUpdate()
        {
            var view = Camera.main;
            if (view == null) return;
            var eye = view.transform.position;
            foreach (var system in systems)
            {
                if (system == null) continue;
                int count = system.GetParticles(buffer);
                for (int i = 0; i < count; i++)
                {
                    float clear = Vector3.Distance(eye, buffer[i].position) - buffer[i].startSize * 0.5f;
                    buffer[i].startColor = new Color(1f, 1f, 1f, Mathf.Clamp01((clear - 1f) / 2f));
                }
                system.SetParticles(buffer, count);
            }
        }

        /// Éclair au centre : un dixième de seconde, presque blanc.
        void Core(float radius)
        {
            var system = systems[2] = Emitter("Core", radius * 0.06f, SoftMaterial());
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.1f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.5f, radius * 0.8f);
            main.startSpeed = 0f;
            Colors(system, Color.white, new Color(1f, 0.95f, 0.7f), new Color(1f, 0.75f, 0.3f), 1f);
            system.Emit(CoreParticles);
        }

        void Fire(float radius)
        {
            var system = systems[0] = Emitter("Fire", radius * 0.2f, FlameMaterial());
            Puffs(system);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.35f, radius * 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(radius * 0.4f, radius * 1.3f);
            main.gravityModifier = -0.12f;
            Slow(system);
            Grow(system, 0.55f, 1.25f);
            Colors(system, Color.white, new Color(1f, 0.8f, 0.7f), new Color(0.35f, 0.16f, 0.12f), 1f);
            system.Emit(FireParticles);
        }

        /// Naît cachée dans les flammes, puis monte et s'étale.
        void Smoke(float radius)
        {
            var system = systems[3] = Emitter("Smoke", radius * 0.25f, SmokeMaterial());
            Puffs(system);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.45f, radius * 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(radius * 0.3f, radius * 0.9f);
            main.gravityModifier = -0.16f;
            Slow(system);
            Grow(system, 0.5f, 1.5f);
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(0.3f, 0.2f, 0.15f), 0f), new GradientColorKey(new Color(0.16f, 0.15f, 0.15f), 0.3f), new GradientColorKey(new Color(0.24f, 0.23f, 0.23f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.18f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
            system.Emit(SmokeParticles);
        }

        /// Souffle vif au départ, puis freiné par l'air.
        static void Slow(ParticleSystem system)
        {
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.6f;
            limit.dampen = 0.12f;
        }

        static void Grow(ParticleSystem system, float from, float to)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
        }

        /// Une des quatre formes de la planche au hasard, tournée au hasard : aucune bouffée ne se répète à l'œil.
        public static void Puffs(ParticleSystem system)
        {
            var main = system.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.7f, 0.7f);
            var sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = sheet.numTilesY = 2;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            sheet.frameOverTime = 0f;
        }

        void Sparks(float radius)
        {
            var system = systems[1] = Emitter("Sparks", 0.2f, SoftMaterial());
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(radius * 1.5f, radius * 3f);
            main.gravityModifier = 1f;
            var streak = system.GetComponent<ParticleSystemRenderer>();
            streak.renderMode = ParticleSystemRenderMode.Stretch; // traits de feu
            streak.velocityScale = 0.05f;
            streak.lengthScale = 1.5f;
            Colors(system, Color.white, new Color(1f, 0.7f, 0.25f), new Color(1f, 0.3f, 0.05f), 1f);
            system.Emit(SparkParticles);
        }

        ParticleSystem Emitter(string label, float radius, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.loop = false;
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.maxParticleSize = 0.35f; // jamais plus d'un tiers de l'écran
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        static void Colors(ParticleSystem system, Color start, Color middle, Color end, float alpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, 0.25f), new GradientColorKey(end, 0.65f) },
                new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.8f, 0.45f), new GradientAlphaKey(0f, 1f) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
        }

        static Material soft, flame, smoke;

        public static Material FlameMaterial() { if (flame == null) BuildPuffs(); return flame; }
        public static Material SmokeMaterial() { if (smoke == null) BuildPuffs(); return smoke; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Warm() => FlameMaterial(); // calculées au lancement, pas à la première explosion

        /// Planches 2 × 2 de bouffées déchiquetées, calculées une fois : feu (du blanc-jaune au rouge sombre) et fumée.
        static void BuildPuffs()
        {
            const int tile = 96, n = tile * 2;
            var fire = new Color[n * n];
            var grey = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x % tile + 0.5f) / tile * 2f - 1f, v = (y % tile + 0.5f) / tile * 2f - 1f;
                    float ox = x / tile * 17.3f + 5f, oy = y / tile * 31.7f + 9f, noise = 0f, weight = 0.5f, scale = 1.7f;
                    for (int o = 0; o < 4; o++) { noise += weight * Mathf.PerlinNoise(ox + u * scale, oy + v * scale); weight *= 0.5f; scale *= 2.1f; ox += 3.1f; }
                    float r = Mathf.Sqrt(u * u + v * v);
                    float d = (1f - r) * 1.15f + (noise - 0.47f) * 1.9f; // le bruit ronge le bord
                    float rim = Mathf.Clamp01((1f - r) * 6f);            // rien ne touche le bord de la case
                    float hot = Mathf.Clamp01(d);
                    var c = hot < 0.45f ? Color.Lerp(new Color(0.45f, 0.05f, 0.01f), new Color(1f, 0.36f, 0.04f), hot / 0.45f)
                        : Color.Lerp(new Color(1f, 0.36f, 0.04f), new Color(1f, 0.93f, 0.6f), (hot - 0.45f) / 0.5f);
                    c.a = Mathf.SmoothStep(0f, 1f, (d - 0.08f) / 0.25f) * rim;
                    fire[y * n + x] = c;
                    float g = 0.55f + Mathf.Clamp01(noise) * 0.9f;
                    grey[y * n + x] = new Color(g, g, g, Mathf.SmoothStep(0f, 1f, (d - 0.05f) / 0.5f) * rim);
                }
            flame = Sheet(fire, n);
            smoke = Sheet(grey, n);
        }

        static Material Sheet(Color[] pixels, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(pixels);
            tex.Apply(true, true);
            return new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }

        /// Disque flou : éclair et étincelles.
        public static Material SoftMaterial()
        {
            if (soft != null) return soft;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, r * 1.3f - 0.3f)));
                }
            tex.Apply();
            return soft = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex };
        }
    }
}
