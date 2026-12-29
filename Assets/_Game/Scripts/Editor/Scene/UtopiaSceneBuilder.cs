using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Runtime.Editor
{
    /// Scène de la map utopia : GLB pleine qualité exporté du .blend de Nathan
    /// (Blender CLI), colliders posés sur chaque mesh, NavMesh bakée, gameplay
    /// câblé par GameSceneKit. Régénérable à volonté (Tools → Game → Build Utopia Scene).
    public static class UtopiaSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Utopia.unity";
        const string MapPath = "Assets/_Game/Art/Maps/utopia.glb";

        [MenuItem("Tools/Game/Build Utopia Scene")]
        public static void Build()
        {
            var mapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
            if (mapPrefab == null)
            {
                Debug.LogError($"UtopiaSceneBuilder: map introuvable a {MapPath} (exporter le .blend en GLB d'abord).");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            BuildAtmosphere(light);

            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapPrefab);
            map.name = "Map_Utopia";
            map.transform.position = Vector3.zero;
            int colliders = 0;
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>())
            {
                filter.gameObject.isStatic = !filter.GetComponentInParent<Animation>(true) || filter.name.StartsWith("SOLID_") || filter.name.StartsWith("VEG_");
                if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                if (filter.name.StartsWith("VEG_")) continue; // plantes traversables (tools/utopia_export.py)
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                colliders++;
            }

            var navGo = new GameObject("NavMesh");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders; // les plantes (sans collider) ne coupent plus les passages
            surface.BuildNavMesh();

            // --- Départ joueur + spawns sur la composante NavMesh principale (Phase 5 bis, point 2) ---
            // Le centre de la place est un îlot (disque entouré du bassin) et les coins ±15/±15
            // tombent dans les bâtiments : l'ancien repli ajoutait des spawns non validés
            // -> chemins partiels, ennemis figés ou collés aux murs, voire vagues vides.
            Vector3 centerGround = new Vector3(0f, 0f, 0f);
            if (Physics.Raycast(new Vector3(0f, 200f, 0f), Vector3.down, out RaycastHit ground, 500f))
                centerGround = ground.point;

            if (!GameSceneKit.FindSpawns(centerGround, out Vector3 playerPos, out var spawns, out Vector3 start)) return;

            GameSceneKit.BuildGameplay(playerPos, spawns.ToArray());
            Debug.Log($"UtopiaSceneBuilder: {Coverage(start)}");

            System.IO.Directory.CreateDirectory("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            GameSceneKit.RegisterInBuildSettings(ScenePath);
            Debug.Log($"UtopiaSceneBuilder: scene sauvegardee -> {ScenePath} ({colliders} colliders, {spawns.Count} spawns, joueur a {playerPos}, NavMesh bakee)");
        }

        const string SkyPath = "Assets/_Game/Art/Maps/utopia-sky.mat";
        const string LookPath = "Assets/_Game/Art/Maps/utopia-look.asset";

        /// Ciel, lumière ambiante, brume et étalonnage de la map.
        static void BuildAtmosphere(Light sun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Procedural")), SkyPath);
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.95f);
            sky.SetColor("_SkyTint", new Color(0.36f, 0.42f, 0.5f));
            sky.SetColor("_GroundColor", new Color(0.72f, 0.74f, 0.82f));
            sky.SetFloat("_Exposure", 1.9f);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.36f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.fogColor = new Color(0.72f, 0.8f, 0.92f);

            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LookPath);
            if (look == null) AssetDatabase.CreateAsset(look = ScriptableObject.CreateInstance<VolumeProfile>(), LookPath);
            if (!look.TryGet(out ColorAdjustments color))
            {
                color = look.Add<ColorAdjustments>();
                AssetDatabase.AddObjectToAsset(color, look);
            }
            color.postExposure.Override(-0.1f);
            color.contrast.Override(14f);
            color.saturation.Override(16f);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = look;
        }

        /// Part du sol joignable à pied depuis le départ (grille de 4 m autour de la ville).
        static string Coverage(Vector3 start)
        {
            int onMesh = 0, reachable = 0;
            var lost = new System.Text.StringBuilder();
            var path = new NavMeshPath();
            for (float x = -44f; x <= 44f; x += 4f)
                for (float z = -60f; z <= 60f; z += 4f)
                {
                    if (!Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 20f)) continue;
                    if (!NavMesh.SamplePosition(h.point, out var hit, 0.5f, NavMesh.AllAreas)) continue;
                    onMesh++;
                    if (NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) reachable++;
                    else if (lost.Length < 400) lost.Append($" ({x:0},{hit.position.y:0.0},{z:0})");
                }
            return $"sol joignable {reachable}/{onMesh} points ; hors d'atteinte :{lost}";
        }
    }
}
