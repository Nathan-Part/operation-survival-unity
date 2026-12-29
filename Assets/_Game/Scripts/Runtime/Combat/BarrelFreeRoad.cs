using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Rue roulable ou départ de véhicule : aucun baril explosif n'est posé à moins de `halfWidth` du tracé.
    public class BarrelFreeRoad : MonoBehaviour
    {
        [SerializeField] Vector3[] points = new Vector3[0];
        [SerializeField] float halfWidth = 3f;

        static readonly List<BarrelFreeRoad> All = new List<BarrelFreeRoad>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Set(Vector3[] path, float half) { points = path; halfWidth = half; }

        public static bool Contains(Vector3 position)
        {
            foreach (var road in All) if (road.Near(position)) return true;
            return false;
        }

        public bool Near(Vector3 position)
        {
            var p = new Vector2(position.x, position.z);
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = new Vector2(points[i].x, points[i].z), b = a;
                if (i + 1 < points.Length) b = new Vector2(points[i + 1].x, points[i + 1].z);
                float t = a == b ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                if (Vector2.Distance(p, a + (b - a) * t) < halfWidth) return true;
            }
            return false;
        }
    }
}
