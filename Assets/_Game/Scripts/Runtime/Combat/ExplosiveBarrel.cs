using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Barils explosifs (web #41/#144) : un tir les fait exploser (90 dégâts, 4 m, dégressif) et les
    /// barils voisins sautent en chaîne. Reposés à chaque vague par `Field`.
    public class ExplosiveBarrel : MonoBehaviour
    {
        public const float Radius = 4f, Damage = 90f; // web: BARREL_R, BARREL_DAMAGE

        static readonly List<ExplosiveBarrel> All = new List<ExplosiveBarrel>();
        WaveManager waves;
        bool exploded;

        /// Levé pour chaque baril qui saute à cause d'un autre (succès « Ingénieur »).
        public static event Action Chained;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); Chained = null; }

        void OnDestroy() => All.Remove(this);

        public static ExplosiveBarrel Spawn(Vector3 ground, WaveManager waves)
        {
            var root = new GameObject("ExplosiveBarrel");
            root.transform.position = ground;
            var hit = root.AddComponent<CapsuleCollider>();
            hit.radius = 0.36f; hit.height = 0.95f; hit.center = new Vector3(0f, 0.475f, 0f);
            Part(root.transform, new Vector3(0.64f, 0.45f, 0.64f), new Color(0.69f, 0.165f, 0.118f)); // web: 0xb02a1e
            Part(root.transform, new Vector3(0.66f, 0.06f, 0.66f), new Color(0.94f, 0.753f, 0.125f)); // web: 0xf0c020
            var barrel = root.AddComponent<ExplosiveBarrel>();
            barrel.waves = waves;
            All.Add(barrel);
            return barrel;
        }

        static void Part(Transform parent, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            go.transform.localScale = scale;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        public void Explode(bool chained = false)
        {
            if (exploded) return;
            exploded = true;
            Vector3 position = transform.position;
            if (waves != null) AreaDamage.Apply(waves.Alive, position, Radius, Damage);
            if (Application.isPlaying) EnemySpecials.ExplosionFlash(position, Radius);
            All.Remove(this);
            if (chained) Chained?.Invoke();
            foreach (var other in All.ToArray())
                if (other != null && Vector3.Distance(other.transform.position, position) < Radius) other.Explode(true);
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }

        /// Explosion voisine (roquette, véhicule) : les barils à portée sautent aussi.
        public static void ExplodeNear(Vector3 center, float radius)
        {
            foreach (var barrel in All.ToArray())
                if (barrel != null && Vector3.Distance(barrel.transform.position, center) < radius) barrel.Explode();
        }

        /// Pose les barils autour du départ du joueur à chaque vague.
        public class Field : MonoBehaviour
        {
            // web BARREL_SPOTS. Écart assumé : 2 barils par emplacement (1 sur le web, où ils sont trop
            // éloignés pour s'enchaîner : le succès « Ingénieur » y est impossible).
            static readonly Vector3[] Spots = { new Vector3(8, 0, 6), new Vector3(-8, 0, -4), new Vector3(6, 0, -12), new Vector3(-5, 0, 16) };
            static readonly Vector3 PairOffset = new Vector3(1.1f, 0f, 0.4f);

            WaveManager waves;
            Vector3 origin;

            public void Init(WaveManager waves, Vector3 origin)
            {
                this.waves = waves;
                this.origin = origin;
                waves.WaveStarted += OnWaveStarted;
            }

            void OnDestroy() { if (waves != null) waves.WaveStarted -= OnWaveStarted; }

            void OnWaveStarted(int wave)
            {
                foreach (var old in All.ToArray()) if (old != null) Destroy(old.gameObject);
                foreach (var spot in Spots)
                {
                    Vector3 at = OffRoad(origin + spot);
                    Place(at);
                    Place(at + PairOffset);
                }
            }

            /// Emplacement libre le plus proche si le baril tombe sur une rue roulable (aucune rue déclarée : rien ne change).
            static Vector3 OffRoad(Vector3 wanted)
            {
                for (float reach = 0f; reach <= 10f; reach += 1f)
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * Mathf.PI / 6f;
                        Vector3 at = wanted + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * reach;
                        if (BarrelFreeRoad.Contains(at) || BarrelFreeRoad.Contains(at + PairOffset)) { if (reach == 0f) break; continue; }
                        if (reach == 0f) return wanted;
                        if (NavMesh.SamplePosition(at, out var hit, 0.6f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - wanted.y) < 1f) return at;
                    }
                return wanted;
            }

            void Place(Vector3 wanted)
            {
                if (NavMesh.SamplePosition(wanted, out var hit, 2f, NavMesh.AllAreas)) Spawn(hit.position, waves);
            }
        }
    }
}
