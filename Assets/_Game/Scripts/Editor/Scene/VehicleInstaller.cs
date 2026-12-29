using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime.Editor
{
    /// Pose la R-79 et le HX-47 sur les repères « VehicleSpawn_R79 » et « VehicleSpawn_HX47 » d'une carte.
    /// Relançable : remplace les véhicules déjà posés. À refaire après chaque reconstruction de la carte :
    /// bash tools/unity.sh run Game.Runtime.Editor.VehicleInstaller.InstallOrion
    public static class VehicleInstaller
    {
        const string Art = "Assets/_Game/Art/Vehicles/";
        const float Ceiling = 20f; // m au-dessus du repère : les tireurs (30 m en vol) gardent une chance

        [MenuItem("Tools/Game/Install Vehicles (Orion)")]
        public static void InstallOrion() => Install("Assets/_Game/Scenes/Orion.unity");

        const string Trial = "Assets/_Game/Scenes/Orion_EssaiVehicules.unity";

        /// Essai sur une copie d'Orion, l'originale n'est pas touchée : pose, contrôle des rues. Copie à supprimer ensuite.
        public static void InstallTrial()
        {
            AssetDatabase.DeleteAsset(Trial);
            AssetDatabase.CopyAsset("Assets/_Game/Scenes/Orion.unity", Trial);
            Install(Trial);
            CheckRoutes(Trial);
        }

        public static void DeleteTrial() => AssetDatabase.DeleteAsset(Trial);

        public static void Install(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var old in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Include)) Object.DestroyImmediate(old.gameObject);
            int placed = Place(VehicleKind.Car, "VehicleSpawn_R79", "r-79.glb") + Place(VehicleKind.Helicopter, "VehicleSpawn_HX47", "hx-47.glb");
            if (placed == 0) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"VehicleInstaller: {placed} vehicule(s) dans {scenePath}");
        }

        static int Place(VehicleKind kind, string markerName, string model)
        {
            var marker = GameObject.Find(markerName);
            if (marker == null) { Debug.LogError($"VehicleInstaller: repere {markerName} absent de la carte."); return 0; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + model);
            if (prefab == null) Debug.LogWarning($"VehicleInstaller: {Art + model} absent, cubes de secours.");

            var at = marker.transform.position;
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var ground, 4f)) at = ground.point;
            var area = PlayArea(at);
            var visual = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : null;
            var vehicle = VehicleBuilder.Build(kind, visual, at, Quaternion.Euler(0f, marker.transform.eulerAngles.y, 0f), area);
            for (int i = 0; i < 15 && Touches(vehicle, "Limite"); i++) vehicle.transform.position += vehicle.transform.forward * 0.1f; // la queue dépassait du bord
            Report(vehicle);
            return 1;
        }

        /// Zone praticable de la carte, plafond de vol compris.
        static Bounds PlayArea(Vector3 at)
        {
            var mesh = NavMesh.CalculateTriangulation();
            var area = new Bounds(at, Vector3.zero);
            foreach (var v in mesh.vertices) area.Encapsulate(v);
            area.SetMinMax(area.min, new Vector3(area.max.x, at.y + Ceiling, area.max.z));
            return area;
        }

        static bool Touches(Vehicle vehicle, string name)
        {
            Physics.SyncTransforms();
            foreach (var box in vehicle.GetComponents<BoxCollider>())
                foreach (var hit in Physics.OverlapBox(vehicle.transform.TransformPoint(box.center), box.size * 0.5f, vehicle.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.name.StartsWith(name)) return true;
            return false;
        }

        /// La carrosserie touche-t-elle déjà le décor ? Mieux vaut le savoir ici qu'en jeu.
        static void Report(Vehicle vehicle)
        {
            Physics.SyncTransforms();
            foreach (var box in vehicle.GetComponents<BoxCollider>())
                foreach (var hit in Physics.OverlapBox(vehicle.transform.TransformPoint(box.center), box.size * 0.49f, vehicle.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(vehicle.transform)) Debug.LogWarning($"VehicleInstaller: {vehicle.name} touche {hit.name}");
        }

        /// Où la voiture peut-elle rouler depuis son départ ? Plan écrit dans tools/work/vehicules/rues-<carte>.txt
        /// (# = accessible, . = praticable à pied seulement).
        [MenuItem("Tools/Game/Check Vehicle Routes (Orion)")]
        public static void CheckOrionRoutes() => CheckRoutes("Assets/_Game/Scenes/Orion.unity");

        static void CheckRoutes(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Vehicle car = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v;
            if (car == null) { Debug.LogError("VehicleInstaller: pas de voiture dans la carte."); return; }
            var area = car.area;
            var start = car.transform.position;
            float radius = 0.5f;
            foreach (var box in car.GetComponents<BoxCollider>()) radius = Mathf.Max(radius, box.size.x * 0.5f);
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) foreach (var c in v.GetComponents<Collider>()) c.enabled = false;
            Physics.SyncTransforms();

            var height = new Dictionary<Vector2Int, float> { [Vector2Int.zero] = start.y };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(Vector2Int.zero);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var next = cell + d;
                    if (height.ContainsKey(next)) continue;
                    var at = new Vector3(start.x + next.x, height[cell], start.z + next.y);
                    if (at.x < area.min.x || at.x > area.max.x || at.z < area.min.z || at.z > area.max.z) continue;
                    if (!Physics.Raycast(at + Vector3.up * 0.8f, Vector3.down, out var ground, 1.6f)) continue;
                    if (Mathf.Abs(ground.point.y - height[cell]) > 0.35f) continue;
                    var low = ground.point + Vector3.up * (radius + 0.4f);
                    if (Physics.CheckSphere(low, radius, ~0, QueryTriggerInteraction.Ignore)) continue;
                    height[next] = ground.point.y;
                    queue.Enqueue(next);
                }
            }
            var plan = new StringBuilder($"{height.Count} m2 accessibles en voiture, gabarit {radius * 2f:F2} m\n");
            for (int z = Mathf.CeilToInt(area.max.z - start.z); z >= area.min.z - start.z; z--)
            {
                for (int x = Mathf.FloorToInt(area.min.x - start.x); x <= area.max.x - start.x; x++)
                {
                    var cell = new Vector2Int(x, z);
                    bool walk = NavMesh.SamplePosition(new Vector3(start.x + x, start.y, start.z + z), out _, 0.6f, NavMesh.AllAreas);
                    plan.Append(cell == Vector2Int.zero ? 'V' : height.ContainsKey(cell) ? '#' : walk ? '.' : ' ');
                }
                plan.Append('\n');
            }
            System.IO.File.WriteAllText("tools/work/vehicules/rues-orion.txt", plan.ToString());
            Debug.Log($"VehicleInstaller: {height.Count} m2 accessibles en voiture");
        }
    }
}
