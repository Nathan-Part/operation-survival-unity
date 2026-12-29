using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Monte un véhicule à partir de son modèle : boîtes de collision et composants.
    /// Sans modèle : cubes portant les mêmes noms, pour régler la conduite et les tests.
    public static class VehicleBuilder
    {
        const int Slices = 5;

        public static Vehicle Build(VehicleKind kind, GameObject visual, Vector3 position, Quaternion rotation, Bounds area)
        {
            var root = new GameObject(kind == VehicleKind.Car ? "Vehicle_R79" : "Vehicle_HX47");
            root.SetActive(false); // Awake du Vehicle après les collisions
            if (visual == null) visual = Placeholder(kind);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            AddBoxes(root.transform, visual.transform, kind == VehicleKind.Car ? 0.4f : 0.05f);
            root.transform.SetPositionAndRotation(position, rotation);
            var wreck = root.AddComponent<Wreckable>();
            wreck.maxHealth = kind == VehicleKind.Car ? 600f : 500f;
            wreck.burnSeconds = 6f;
            wreck.minFuse = 4f; // toujours au moins 4 s pour sortir
            wreck.fuseJitter = 0f;
            wreck.blastRadius = 6f;
            var vehicle = root.AddComponent<Vehicle>();
            vehicle.kind = kind;
            vehicle.displayName = kind == VehicleKind.Car ? "R-79" : "HX-47";
            vehicle.area = area;
            root.SetActive(true);
            return vehicle;
        }

        const float Ceiling = 20f; // m au-dessus du départ : les tireurs (30 m en vol) gardent une chance

        /// Zone praticable de la carte, plafond de vol compris.
        public static Bounds PlayArea(Vector3 at)
        {
            var area = new Bounds(at, Vector3.zero);
            foreach (var v in NavMesh.CalculateTriangulation().vertices) area.Encapsulate(v);
            area.SetMinMax(area.min, new Vector3(area.max.x, at.y + Ceiling, area.max.z));
            return area;
        }

        /// Une boîte par tranche de la carrosserie : suit la forme sans collision au triangle près.
        /// `clearance` : la voiture passe au-dessus des trottoirs.
        static void AddBoxes(Transform root, Transform visual, float clearance)
        {
            var points = new List<Vector3>();
            foreach (var filter in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !UnderBody(filter.transform, visual)) continue;
                foreach (var v in filter.sharedMesh.vertices) points.Add(root.InverseTransformPoint(filter.transform.TransformPoint(v)));
            }
            if (points.Count == 0) { Debug.LogError("VehicleBuilder: nœud « Body » sans maillage."); return; }
            float min = float.MaxValue, max = float.MinValue;
            foreach (var p in points) { min = Mathf.Min(min, p.z); max = Mathf.Max(max, p.z); }
            float step = (max - min) / Slices;
            for (int i = 0; i < Slices; i++)
            {
                float z0 = min + step * i, z1 = z0 + step;
                Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
                foreach (var p in points)
                {
                    if (p.z < z0 - step * 0.5f || p.z > z1 + step * 0.5f) continue; // déborde un peu : les grandes faces n'ont pas de sommet dans chaque tranche
                    low = Vector2.Min(low, p); high = Vector2.Max(high, p);
                }
                if (low.x > high.x) continue;
                low.y = Mathf.Max(low.y, clearance);
                if (high.y - low.y < 0.05f) continue;
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3((low.x + high.x) * 0.5f, (low.y + high.y) * 0.5f, (z0 + z1) * 0.5f);
                box.size = new Vector3(high.x - low.x, high.y - low.y, step);
            }
        }

        static bool UnderBody(Transform t, Transform top)
        {
            for (; t != null && t != top.parent; t = t.parent)
            {
                if (t.name.StartsWith("Wheel_") || t.name.StartsWith("Rotor_") || t.name == "SteeringWheel" || t.name == "Gun_Barrel") return false;
                if (t.name == "Body") return true;
            }
            return false;
        }

        static GameObject Placeholder(VehicleKind kind)
        {
            var root = new GameObject("Placeholder").transform;
            var paint = new Color(0.18f, 0.19f, 0.21f);
            if (kind == VehicleKind.Car)
            {
                var body = Empty(root, "Body", Vector3.zero);
                Cube(body, "Lower", new Vector3(0f, 0.72f, 0f), new Vector3(1.9f, 0.6f, 4.6f), paint);
                Cube(body, "Cabin", new Vector3(0f, 1.25f, -0.3f), new Vector3(1.6f, 0.5f, 2.2f), new Color(0.05f, 0.08f, 0.1f));
                foreach (var (name, x, z) in new[] { ("Wheel_FL", -0.85f, 1.45f), ("Wheel_FR", 0.85f, 1.45f), ("Wheel_RL", -0.85f, -1.4f), ("Wheel_RR", 0.85f, -1.4f) })
                    Cube(root, name, new Vector3(x, 0.38f, z), new Vector3(0.26f, 0.76f, 0.76f), Color.black);
                Cube(root, "SteeringWheel", new Vector3(-0.4f, 1.05f, 0.35f), new Vector3(0.36f, 0.05f, 0.36f), Color.black);
                Empty(root, "Seat_Driver", new Vector3(-0.4f, 0.6f, -0.2f));
                Empty(root, "Cam_FirstPerson", new Vector3(-0.4f, 1.75f, 0.1f));
                Empty(root, "Light_HeadL", new Vector3(-0.7f, 0.75f, 2.32f));
                Empty(root, "Light_HeadR", new Vector3(0.7f, 0.75f, 2.32f));
                Empty(root, "Exit_L", new Vector3(-1.7f, 0f, -0.2f));
                Empty(root, "Exit_R", new Vector3(1.7f, 0f, -0.2f));
            }
            else
            {
                var body = Empty(root, "Body", Vector3.zero);
                Cube(body, "Cabin", new Vector3(0f, 1.5f, 1.2f), new Vector3(2f, 2f, 5f), paint);
                Cube(body, "Tail", new Vector3(0f, 2f, -4f), new Vector3(0.5f, 0.6f, 5.6f), paint);
                Cube(body, "Skids", new Vector3(0f, 0.15f, 1.2f), new Vector3(2.2f, 0.2f, 3.2f), Color.black);
                Cube(root, "Rotor_Main", new Vector3(0f, 2.9f, 0.6f), new Vector3(10.5f, 0.06f, 0.35f), Color.black);
                Cube(root, "Rotor_Tail", new Vector3(0.35f, 2.4f, -6.5f), new Vector3(0.05f, 1.6f, 0.18f), Color.black);
                Empty(root, "Seat_Pilot", new Vector3(0f, 1f, 2.4f));
                Empty(root, "Cam_FirstPerson", new Vector3(0f, 1.9f, 3.9f));
                Empty(root, "Muzzle_Gun", new Vector3(0f, 0.6f, 3.9f));
                Empty(root, "Muzzle_RocketL", new Vector3(-1.5f, 1.1f, 1.9f));
                Empty(root, "Muzzle_RocketR", new Vector3(1.5f, 1.1f, 1.9f));
                Empty(root, "Exit_L", new Vector3(-2.2f, 0f, 1.8f));
                Empty(root, "Exit_R", new Vector3(2.2f, 0f, 1.8f));
            }
            return root.gameObject;
        }

        static Transform Empty(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        static void Cube(Transform parent, string name, Vector3 at, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        }
    }
}
