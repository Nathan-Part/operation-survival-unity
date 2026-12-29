using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Runtime.Editor
{
    /// Scène de la map urban : cour fortifiée au coucher du soleil, modélisée par tools/city_map.py.
    /// Le GLB porte la géométrie ; les textures sont à part (Art/Maps/Urban) pour être compressées et réduites sur téléphone.
    /// Régénérable à volonté (Tools → Game → Build Urban Scene).
    public static class UrbanSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Urban.unity";
        const string Art = "Assets/_Game/Art/Maps/Urban/";
        const string MapPath = Art + "urban.glb";
        const string SkyTexture = Art + "urban-sky.hdr";
        const string ImportTag = "urban-2"; // à changer pour réimporter les textures
        const float SkySunU = 0.60986f; // position du soleil dans l'image du ciel

        /// Enceinte jouable (mètres, repère Blender) : murs invisibles au-dessus des remparts.
        static readonly Vector2[] Rampart = { new(-33, 23), new(-29.5f, 27), new(29.5f, 27), new(33, 23), new(33, -7), new(23, -18.5f), new(-22, -18.5f), new(-33, -7) };
        static readonly string[] NoCollider = { "VEG_", "PROP_plante", "PROP_arbuste", "PROP_egout", "CITY_bulb", "CITY_water", "CITY_paint", "CITY_glass-lit_loin", "CITY_glass_loin" };

        // Voitures garées, d'après « Dirty car » de 3D Error 404 (CC BY 4.0) : tools/urban_car.py et tools/urban_car_textures.py.
        const string Cars = Art + "Cars/";
        /// Place (x, y) et cap de l'avant en degrés, repère Blender ; teinte de la carrosserie.
        static readonly (float x, float y, float heading, string paint)[] ParkedCars =
        {
            (22.55f, 9.75f, 92f, "bleu"), (28.25f, 9.6f, -87f, "blanc"), (24.8f, 21.3f, 88.5f, "rouge"),   // parking et auvent
            (-24.3f, 17.4f, -91f, "gris"), (-31.3f, 8.2f, 88f, "blanc"),                                    // cour ouest
            (16.4f, -17.1f, 1.5f, "rouge"), (5.6f, 7.5f, 135f, "gris"), (11.7f, -2.5f, 47f, "bleu"),        // rue sud et place
        };

        /// Blender (x, y, z) → Unity, via l'export glTF.
        public static Vector3 FromBlender(float x, float y, float z) => new Vector3(-x, z, -y);

        [MenuItem("Tools/Game/Build Urban Scene")]
        public static void Build()
        {
            ImportTextures();
            var mapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
            if (mapPrefab == null) { Debug.LogError($"UrbanSceneBuilder: map introuvable a {MapPath} (tools/city_map.py)."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 3f;
            sun.color = new Color(1f, 0.66f, 0.4f);
            sun.shadows = LightShadows.Soft;
            Vector3 toSun = FromBlender(0.85f, 0.42f, 0.3f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-toSun);
            BuildAtmosphere(sun, toSun);

            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapPrefab);
            map.name = "Map_Urban";
            var materials = BuildMaterials(map);
            int colliders = 0;
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>())
            {
                filter.gameObject.isStatic = true;
                var renderer = filter.GetComponent<MeshRenderer>();
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = materials[shared[i].name];
                renderer.sharedMaterials = shared;
                if (filter.name.EndsWith("_loin")) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (System.Array.Exists(NoCollider, p => filter.name.StartsWith(p))) continue;
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                colliders++;
            }
            BuildLamps(map);
            BuildBounds();
            BuildCars();

            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = FromBlender(0f, 4f, 5f);
            surface.size = new Vector3(66f, 14f, 46f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(Art + "urban-navmesh.asset");
            AssetDatabase.CreateAsset(surface.navMeshData, Art + "urban-navmesh.asset");

            if (!GameSceneKit.FindSpawns(FromBlender(0f, -7f, 0f), out Vector3 playerPos, out var spawns, out Vector3 start)) return;
            GameSceneKit.BuildGameplay(playerPos, spawns.ToArray());
            Debug.Log($"UrbanSceneBuilder: {Roofs(start)}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            BakeReflections();
            EditorSceneManager.SaveScene(scene, ScenePath);
            GameSceneKit.RegisterInBuildSettings(ScenePath);
            Debug.Log($"UrbanSceneBuilder: scene sauvegardee -> {ScenePath} ({colliders} colliders, {spawns.Count} spawns, joueur a {playerPos})");
        }

        /// Relief, rugosité et couleur : chacun son format ; 512 px et ASTC sur téléphone.
        static void ImportTextures()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "Textures", Cars + "Textures" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    if (importer.userData == ImportTag) continue;
                    bool normal = name.EndsWith("_n") || name.Contains("_nor_gl"), data = name.EndsWith("_r") || name.Contains("_arm"), cutout = path.EndsWith(".png"), body = name.StartsWith("car-body-") || name == "car-body_n";
                    importer.textureType = TextureImporterType.Default; // relief compris : le shader glTFast lit du RVB brut, pas le format « Normal map »
                    importer.sRGBTexture = !normal && !data;
                    importer.maxTextureSize = body ? 2048 : 1024;
                    importer.anisoLevel = normal || data ? 2 : 6;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    if (cutout) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.45f; }
                    foreach (string platform in new[] { "Android", "iPhone" })
                        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = body ? 1024 : 512, format = TextureImporterFormat.ASTC_6x6 });
                    importer.userData = ImportTag;
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            if (AssetImporter.GetAtPath(SkyTexture) is TextureImporter sky && sky.userData != ImportTag)
            {
                sky.maxTextureSize = 4096; sky.wrapMode = TextureWrapMode.Clamp; sky.mipmapEnabled = false; sky.userData = ImportTag;
                foreach (string platform in new[] { "Android", "iPhone" })
                    sky.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_HDR_6x6 });
                sky.SaveAndReimport();
            }
        }

        /// Copie chaque matière du GLB en y branchant les textures compressées (mêmes noms que les vignettes embarquées).
        static Dictionary<string, Material> BuildMaterials(GameObject map, string textures = Art + "Textures/")
        {
            Directory.CreateDirectory(Art + "Materials");
            var result = new Dictionary<string, Material>();
            var missing = new List<string>();
            foreach (var renderer in map.GetComponentsInChildren<MeshRenderer>())
                foreach (var source in renderer.sharedMaterials)
                {
                    if (result.ContainsKey(source.name)) continue;
                    string path = $"{Art}Materials/{source.name}.mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null) AssetDatabase.CreateAsset(material = new Material(source), path);
                    else { material.shader = source.shader; material.CopyPropertiesFromMaterial(source); }
                    material.name = source.name;
                    foreach (string slot in new[] { "baseColorTexture", "metallicRoughnessTexture", "normalTexture" })
                    {
                        var thumb = source.GetTexture(slot);
                        if (thumb == null) continue;
                        Texture2D full = AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}{thumb.name}.jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{textures}{thumb.name}.png");
                        if (full != null) material.SetTexture(slot, full); else missing.Add(thumb.name);
                    }
                    EditorUtility.SetDirty(material);
                    result[source.name] = material;
                }
            AssetDatabase.SaveAssets();
            if (missing.Count > 0) Debug.LogError("UrbanSceneBuilder: textures manquantes : " + string.Join(", ", missing));
            return result;
        }

        static void BuildLamps(GameObject map)
        {
            foreach (var point in map.GetComponentsInChildren<Transform>())
            {
                if (!point.name.StartsWith("LIGHT_")) continue;
                bool street = point.name.StartsWith("LIGHT_rue");
                var lamp = new GameObject(point.name + "_lampe").AddComponent<Light>();
                lamp.transform.position = point.position;
                lamp.type = street ? LightType.Spot : LightType.Point;
                if (street) { lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f); lamp.spotAngle = 130f; lamp.innerSpotAngle = 50f; }
                lamp.range = street ? 13f : 6.5f;
                lamp.intensity = street ? 20f : 3.6f;
                lamp.color = new Color(1f, 0.56f, 0.3f);
                lamp.shadows = LightShadows.None;
            }
        }

        /// Un seul modèle partagé, une matière par teinte. Pas de regroupement statique : chaque voiture noircit seule en explosant.
        static void BuildCars()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Cars + "car.glb");
            if (prefab == null) { Debug.LogError($"UrbanSceneBuilder: voiture introuvable ({Cars}car.glb, tools/urban_car.py)."); return; }
            var root = new GameObject("Voitures").transform;
            Dictionary<string, Material> materials = null;
            var placed = new List<GameObject>();
            foreach (var spot in ParkedCars)
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                car.name = $"Voiture{placed.Count + 1}_{spot.paint}";
                car.transform.SetPositionAndRotation(FromBlender(spot.x, spot.y, 0f), Quaternion.Euler(0f, -spot.heading, 0f));
                foreach (var filter in car.GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.name.StartsWith("COL_")) continue;
                    Object.DestroyImmediate(filter.GetComponent<MeshRenderer>());
                    var hull = filter.gameObject.AddComponent<MeshCollider>();
                    hull.sharedMesh = filter.sharedMesh; hull.convex = true;
                }
                materials ??= BuildMaterials(car, Cars + "Textures/");
                var near = new List<Renderer>(); var far = new List<Renderer>();
                foreach (var renderer in car.GetComponentsInChildren<MeshRenderer>())
                {
                    string source = renderer.sharedMaterial.name;
                    renderer.sharedMaterial = source == "car-body" ? PaintMaterial(materials[source], spot.paint) : materials[source];
                    if (source == "car-glass") renderer.shadowCastingMode = ShadowCastingMode.Off;
                    (renderer.name.StartsWith("LOD0") ? near : far).Add(renderer);
                }
                var lods = car.AddComponent<LODGroup>();
                lods.SetLODs(new[] { new LOD(0.22f, near.ToArray()), new LOD(0.008f, far.ToArray()) });
                lods.RecalculateBounds();
                var nav = car.AddComponent<NavMeshModifier>(); // on ne marche pas sur les toits : pas d'îlot où apparaître
                nav.overrideArea = true; nav.area = NavMesh.GetAreaFromName("Not Walkable");
                car.AddComponent<Wreckable>();
                ContactShadow(car.transform);
                placed.Add(car);
            }
            Physics.SyncTransforms();
            foreach (var car in placed)
                foreach (var hit in Physics.OverlapBox(car.transform.position + Vector3.up * 0.75f, new Vector3(2.2f, 0.5f, 0.95f), car.transform.rotation))
                    if (!hit.transform.IsChildOf(car.transform)) Debug.LogError($"UrbanSceneBuilder: {car.name} touche {hit.name}");
        }

        /// Ombre douce sous la caisse : celle du soleil ne suffit pas à poser la voiture au sol.
        static void ContactShadow(Transform car)
        {
            const string path = Art + "Materials/car-shadow.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Sprites/Default")), path);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Cars + "car-shadow.png");
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Ombre";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(car, false);
            quad.transform.localPosition = Vector3.up * 0.02f;
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(5.1f, 2.6f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material PaintMaterial(Material source, string paint)
        {
            string path = $"{Art}Materials/car-body-{paint}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(source), path);
            else { material.shader = source.shader; material.CopyPropertiesFromMaterial(source); }
            material.SetTexture("baseColorTexture", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Cars}Textures/car-body-{paint}.jpg"));
            EditorUtility.SetDirty(material);
            return material;
        }

        static void BuildBounds()
        {
            var root = new GameObject("Limites").transform;
            for (int i = 0; i < Rampart.Length; i++)
            {
                Vector3 a = FromBlender(Rampart[i].x, Rampart[i].y, 0f), b = FromBlender(Rampart[(i + 1) % Rampart.Length].x, Rampart[(i + 1) % Rampart.Length].y, 0f);
                var wall = new GameObject($"Limite{i}").AddComponent<BoxCollider>();
                wall.transform.SetParent(root);
                wall.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * 9f, Quaternion.LookRotation(b - a));
                wall.size = new Vector3(0.3f, 18f, (b - a).magnitude);
            }
        }

        static void BuildAtmosphere(Light sun, Vector3 toSun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Art + "urban-sky.mat");
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Panoramic")), Art + "urban-sky.mat");
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexture));
            sky.SetFloat("_Exposure", 0.5f);
            sky.SetColor("_Tint", new Color(0.62f, 0.47f, 0.4f));
            float inImage = (0.5f - SkySunU) * 360f, inWorld = Mathf.Atan2(toSun.z, toSun.x) * Mathf.Rad2Deg;
            sky.SetFloat("_Rotation", Mathf.Repeat(inWorld - inImage, 360f));
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.6f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.55f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.36f, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.78f, 0.55f, 0.48f);

            string lookPath = Art + "urban-look.asset";
            AssetDatabase.DeleteAsset(lookPath);
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(look, lookPath);
            var color = look.Add<ColorAdjustments>(); AssetDatabase.AddObjectToAsset(color, look);
            color.postExposure.Override(0.1f); color.contrast.Override(10f); color.saturation.Override(6f);
            var bloom = look.Add<Bloom>(); AssetDatabase.AddObjectToAsset(bloom, look);
            bloom.threshold.Override(1.1f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = look;
        }

        /// Reflets des flaques et du bitume mouillé, calculés une fois pour toutes.
        static void BakeReflections()
        {
            var probe = new GameObject("Reflets").AddComponent<ReflectionProbe>();
            probe.transform.position = FromBlender(0f, -6f, 2.2f);
            probe.size = new Vector3(140f, 40f, 110f);
            probe.resolution = 256;
            probe.intensity = 0.6f; // le ciel HDR est très lumineux : sans cela feuillages et métaux blanchissent
            probe.mode = ReflectionProbeMode.Baked;
            if (!Lightmapping.BakeReflectionProbe(probe, Art + "urban-reflets.exr")) { Debug.LogError("UrbanSceneBuilder: reflets non calcules"); return; }
            AssetDatabase.Refresh();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(Art + "urban-reflets.exr");
        }

        /// Les deux toits à escalier doivent être joignables à pied depuis le départ.
        static string Roofs(Vector3 start)
        {
            var text = new System.Text.StringBuilder("toits");
            foreach (var (name, p) in new[] { ("escalier", FromBlender(12f, 18f, 6.6f)), ("terrasse", FromBlender(-21f, -9f, 3.9f)) })
            {
                var path = new NavMeshPath();
                bool ok = NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas) && NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                text.Append($" {name}={(ok ? "joignable" : "INJOIGNABLE")}");
            }
            return text.ToString();
        }

        /// Vues de contrôle, aux mêmes points que les rendus Blender : urban-*.jpg
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            cam.transform.SetParent(null);
            cam.fieldOfView = 45.8f; cam.farClipPlane = 400f;
            Directory.CreateDirectory("tools/work/cap");
            foreach (var (name, p, t) in new[]
            {
                ("rue", FromBlender(-1.2f, -15.4f, 1.75f), FromBlender(-0.6f, 2f, 3.4f)), ("haut", FromBlender(0f, -37f, 25f), FromBlender(0f, 1f, 0f)),
                ("parking", FromBlender(13.5f, 1.8f, 1.7f), FromBlender(27f, 12f, 1.6f)), ("terrasse", FromBlender(-24.4f, -4.4f, 5.6f), FromBlender(-8f, -7.5f, 4.2f)),
                ("soleil", FromBlender(-20f, 1f, 1.7f), FromBlender(10f, 6f, 3f)),
            })
            {
                cam.transform.position = p; cam.transform.LookAt(t);
                var rt = new RenderTexture(1672, 941, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1672, 941, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1672, 941), 0, 0); image.Apply();
                File.WriteAllBytes($"tools/work/cap/urban-{name}.jpg", image.EncodeToJPG(90));
                RenderTexture.active = null; cam.targetTexture = null;
            }
        }

        public static void BuildAndCapture() { Build(); Capture(); }
    }
}
