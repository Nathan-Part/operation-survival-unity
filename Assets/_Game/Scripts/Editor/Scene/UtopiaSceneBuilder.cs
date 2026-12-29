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
    /// Scène de la map utopia : cité-jardin au soleil du matin, modélisée par tools/utopia_map.py sur le plan d'origine.
    /// Huit bâtiments ouverts sur trois étages et leurs toits reliés ; lumière et reflets précalculés pour rester jouable sur téléphone.
    /// Régénérable à volonté (Tools → Game → Build Utopia Scene).
    public static class UtopiaSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Utopia.unity";
        const string Art = "Assets/_Game/Art/Maps/Utopia/";
        const string MapPath = Art + "utopia-hd.glb";
        const string ImportTag = "utopia-1"; // à changer pour réimporter les textures
        static readonly Vector3 ToSun = FromBlender(0.66f, -0.48f, 0.57f).normalized;

        /// Décor sans collision : plantes, eau qui tombe, lumières, livres, écrans.
        static readonly string[] NoCollider = { "VEG_", "CITY_uchute", "CITY_uholo", "CITY_ucrete", "CITY_utour", "CITY_ucyan", "CITY_uviolet", "CITY_uled", "CITY_userre", "CITY_ulivres", "CITY_uecran", "CITY_uban" };

        /// Petits éléments sans ombre en direct.
        static readonly string[] NoShadow = { "parterre", "massif", "_q_pot", "bande", "guirlande", "lampadaire", "q_mat", "q_piste", "q_solaire", "fontaine", "pond", "_ban", "jardin" };

        static readonly Dictionary<string, Color> Glow = new()
        {
            ["ucyan"] = new(0.30f, 1.55f, 2.1f), ["uviolet"] = new(1.2f, 0.65f, 2.4f), ["uled"] = new(2.5f, 2.0f, 1.45f), ["userre"] = new(1.5f, 0.75f, 1.8f),
            ["uecran"] = new(1.3f, 1.3f, 1.3f), ["uban"] = new(0.35f, 0.35f, 0.35f), ["uholo"] = new(0.12f, 0.45f, 0.85f),
        };

        /// Bâtiments (repère Blender) : centre, et +1 à gauche ou -1 à droite (le plan de droite est tourné de 180 degrés).
        static readonly (float x, float y, int side)[] Buildings =
        {
            (-21f, -39f, 1), (-21f, -13f, 1), (-21f, 13f, 1), (-21f, 39f, 1), (21f, -39f, -1), (21f, -13f, -1), (21f, 13f, -1), (21f, 39f, -1)
        };

        const float IndoorEnd = 0.34f; // meubles invisibles au-delà de cette taille à l'écran

        /// Points à joindre dans chaque bâtiment (repère du bâtiment) et sur la map.
        static readonly (string name, Vector3 at)[] Inside =
        {
            ("entree 1", new(5.5f, -5.4f, 0.12f)), ("entree 2", new(5.5f, 5.6f, 0.12f)), ("porte arriere", new(0.1f, 7.5f, 0.12f)), ("etage 1", new(3.9f, -1.8f, 4.12f)), ("etage 2", new(4.2f, -1.8f, 8.12f)), ("toit", new(1.4f, 0f, 12.9f))
        };
        static readonly (string name, Vector3 at)[] Outside =
        {
            ("passerelle NO", new(-20.8f, 26f, 12.88f)), ("passerelle O", new(-20.8f, 0f, 12.88f)), ("passerelle SO", new(-20.8f, -26f, 12.88f)), ("passerelle NE", new(20.8f, 26f, 12.88f)), ("passerelle E", new(20.8f, 0f, 12.88f)), ("passerelle SE", new(20.8f, -26f, 12.88f)),
            ("traverse N", new(5f, 13f, 12.88f)), ("traverse S", new(5f, -13f, 12.88f)), ("pont", new(56.7f, 0f, 1f)), ("pont N", new(60.1f, 62f, 1f)), ("pont S", new(49f, -62f, 1f)), ("rive est", new(75f, 3f, 0f)), ("ouest", new(-60f, 5f, 0f)), ("nord", new(0f, 76f, 0f)), ("marche", new(0f, -64f, 0f)),
            ("quai", new(-42f, 3f, 5.2f)), ("dome est", new(45f, 0f, 0.03f)), ("dome sud-est", new(81f, -45f, 0.03f)), ("dome ouest", new(-65f, 62f, 0.03f)), ("etang ouest", new(-70f, -62f, 1f)), ("etang est", new(76f, 45f, 1f)),
        };

        /// Blender (x, y, z) → Unity, via l'export glTF.
        public static Vector3 FromBlender(float x, float y, float z) => new Vector3(-x, z, -y);
        static Vector3 FromBlender(Vector3 p) => FromBlender(p.x, p.y, p.z);

        [MenuItem("Tools/Game/Build Utopia Scene")]
        public static void Build()
        {
            ImportTextures();
            ImportMap();
            var mapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
            if (mapPrefab == null) { Debug.LogError($"UtopiaSceneBuilder: map introuvable a {MapPath} (tools/utopia_map.py)."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.87f, 0.68f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.LookRotation(-ToSun);
            BuildAtmosphere(sun);

            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapPrefab);
            map.name = "Map_Utopia";
            int colliders = Dress(map, BuildMaterials(map));
            LightShadowsUp(sun);
            BuildLamps(map);
            BuildBounds();

            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.navMeshData = BuildNavMesh();
            surface.AddData();
            AssetDatabase.DeleteAsset(Art + "utopia-navmesh.asset");
            AssetDatabase.CreateAsset(surface.navMeshData, Art + "utopia-navmesh.asset");

            if (!GameSceneKit.FindSpawns(FromBlender(0f, -6.5f, -2.4f), out Vector3 playerPos, out var spawns, out Vector3 start)) return;
            GameSceneKit.BuildGameplay(playerPos, spawns.ToArray());
            Debug.Log($"UtopiaSceneBuilder: {Circulation(start)}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildProbes();
            BakeLight();
            BakeReflections();
            StaticOcclusionCulling.smallestOccluder = 3f;
            StaticOcclusionCulling.smallestHole = 0.5f;
            Debug.Log($"UtopiaSceneBuilder: masquage {(StaticOcclusionCulling.Compute() ? "calcule" : "ECHEC")}");
            EditorSceneManager.SaveScene(scene, ScenePath);
            GameSceneKit.RegisterInBuildSettings(ScenePath);
            Debug.Log($"UtopiaSceneBuilder: scene sauvegardee -> {ScenePath} ({colliders} colliders, {spawns.Count} spawns, joueur a {playerPos}, {LightmapSettings.lightmaps.Length} lightmaps)");
        }

        /// Matières, collisions, lightmaps et distances d'affichage.
        static int Dress(GameObject map, Dictionary<string, Material> materials)
        {
            int colliders = 0;
            var groups = new Dictionary<string, List<Renderer>>();
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>())
            {
                bool far = filter.name.Contains("_loin"), plant = filter.name.StartsWith("VEG_"), inside = filter.name.Contains("_in"), garden = filter.name.Contains("parterre") || filter.name.Contains("massif") || filter.name.Contains("_q_"), moving = filter.name.Contains("_anim_");
                var renderer = filter.GetComponent<MeshRenderer>();
                var shared = renderer.sharedMaterials;
                string source = shared[0].name;
                for (int i = 0; i < shared.Length; i++) shared[i] = materials[shared[i].name];
                renderer.sharedMaterials = shared;
                if (moving)
                {
                    renderer.shadowCastingMode = filter.name.Contains("flag") ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    Animate(filter);
                    continue;
                }
                bool fluid = source == "uchute" || source == "uholo" || source == "ueau";
                // Ombres en direct pour ce qui se voit : bâtiments, arbres, abris. Le reste a déjà son ombre dans la lumière calculée.
                bool small = System.Array.Exists(NoShadow, n => filter.name.Contains(n)) || Glow.ContainsKey(source) || source == "uverre" || source == "umetal"
                    || (plant && !filter.name.Contains("arbre") && !filter.name.Contains("coeur") && !filter.name.Contains("heart"));
                if (far || fluid || inside || small) renderer.shadowCastingMode = ShadowCastingMode.Off;
                var flags = StaticEditorFlags.OccludeeStatic;
                if (!far && !plant && !fluid) flags |= StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic;
                if (!far && !plant && !fluid && source != "uverre" && !inside) flags |= StaticEditorFlags.OccluderStatic;
                if (far) flags |= StaticEditorFlags.ReflectionProbeStatic;
                GameObjectUtility.SetStaticEditorFlags(filter.gameObject, flags);
                renderer.scaleInLightmap = inside ? 0.6f : garden ? 0.35f : filter.name.Contains("_place") ? 0.7f : 1f;
                if (fluid && source != "uholo" && !far) filter.gameObject.AddComponent<WaterFlow>().speed = source == "uchute" ? new Vector2(0f, 0.9f) : new Vector2(0.012f, 0.02f);
                if (inside || garden || (plant && !far && !moving))
                {
                    string key = $"{(inside ? "int" : garden ? "jardin" : "plantes")}_{filter.transform.position.x:0}_{filter.transform.position.z:0}_{filter.transform.position.y:0}" + (inside || garden ? "" : "_" + filter.name);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Renderer>();
                    list.Add(renderer);
                }
                if (far || System.Array.Exists(NoCollider, p => filter.name.StartsWith(p))) continue;
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                colliders++;
            }
            // Meubles invisibles au-delà de 45 m environ, petits massifs au-delà de 110 m.
            var root = new GameObject("Distances").transform;
            var light = new Dictionary<Mesh, Mesh>();
            AssetDatabase.DeleteAsset(Art + "utopia-plantes-loin.asset");
            foreach (var (key, list) in groups)
            {
                var lod = new GameObject(key).AddComponent<LODGroup>();
                lod.transform.SetParent(root);
                lod.transform.position = list[0].transform.position;
                float end = key.StartsWith("int") ? IndoorEnd : key.StartsWith("jardin") ? 0.055f : 0.004f;
                lod.SetLODs(new[] { new LOD(end, list.ToArray()) });
                lod.RecalculateBounds();
                if (key.StartsWith("int")) continue;
                // Au-delà de 30 m environ : 4 touffes sur 10, un peu plus larges. Même silhouette, bien moins à dessiner.
                float swap = lod.size / (1.155f * 30f);
                if (swap <= end * 1.3f || !list.Exists(x => x.name.StartsWith("VEG_"))) continue;
                var distant = new List<Renderer>();
                foreach (var near in list)
                {
                    if (!near.name.StartsWith("VEG_")) { distant.Add(near); continue; }
                    var mesh = near.GetComponent<MeshFilter>().sharedMesh;
                    if (!light.TryGetValue(mesh, out var thin))
                    {
                        light[mesh] = thin = Thin(mesh);
                        if (light.Count == 1) AssetDatabase.CreateAsset(thin, Art + "utopia-plantes-loin.asset"); else AssetDatabase.AddObjectToAsset(thin, Art + "utopia-plantes-loin.asset");
                    }
                    var copy = new GameObject(near.name + "_leger");
                    copy.transform.SetParent(near.transform, false);
                    copy.AddComponent<MeshFilter>().sharedMesh = thin;
                    var r = copy.AddComponent<MeshRenderer>();
                    r.sharedMaterials = near.sharedMaterials;
                    r.shadowCastingMode = near.shadowCastingMode;
                    GameObjectUtility.SetStaticEditorFlags(copy, StaticEditorFlags.OccludeeStatic);
                    distant.Add(r);
                }
                lod.SetLODs(new[] { new LOD(Mathf.Min(swap, 0.9f), list.ToArray()), new LOD(end, distant.ToArray()) });
            }
            AssetDatabase.SaveAssets();
            return colliders;
        }

        /// Feuilles : même couleur, sans le calcul complet de métal, de relief et de reflets (le premier coût de la place).
        static void LightLeaves(Material material)
        {
            material.shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "UtopiaFoliage.shader");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.SetShaderPassEnabled("DepthNormals", false); // pas de premier passage pour l'occlusion ambiante, invisible sur des feuilles
            EditorUtility.SetDirty(material);
        }

        /// Ombres : bord adouci en 4 lectures au lieu de 49 ; les petits objets et les plantes au-delà de 30 m n'en projettent plus.
        static void LightShadowsUp(Light sun)
        {
            sun.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.Low;
            int cut = 0;
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (renderer.shadowCastingMode == ShadowCastingMode.Off || !(renderer.name.StartsWith("CITY_") || renderer.name.StartsWith("VEG_"))) continue;
                if (!renderer.name.EndsWith("_leger") && renderer.bounds.size.magnitude > (renderer.name.Contains("arbre") ? 1.6f : 3.2f)) continue;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                EditorUtility.SetDirty(renderer);
                cut++;
            }
            Debug.Log($"UtopiaSceneBuilder: {cut} ombres retirees");
        }

        /// Allège la scène installée sans recalculer la lumière.
        public static void Lighten()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            LightLeaves(AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/uplantes.mat"));
            LightShadowsUp(RenderSettings.sun);
            foreach (var group in UnityEngine.Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include))
            {
                if (!group.name.StartsWith("int")) continue;
                var lods = group.GetLODs();
                lods[lods.Length - 1].screenRelativeTransitionHeight = IndoorEnd;
                group.SetLODs(lods);
                EditorUtility.SetDirty(group);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("UtopiaSceneBuilder: scene allegee");
        }

        /// Garde 4 touffes sur 10 et les élargit de moitié. Une touffe = les cartes qui partagent le même centre.
        static Mesh Thin(Mesh source)
        {
            var vertices = source.vertices; var triangles = source.triangles;
            var parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < triangles.Length; i += 3) { parent[Root(triangles[i + 1])] = Root(triangles[i]); parent[Root(triangles[i + 2])] = Root(triangles[i]); }
            var sum = new Vector3[vertices.Length]; var count = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) { int k = Root(i); sum[k] += vertices[i]; count[k]++; }
            var keep = new bool[vertices.Length]; var moved = (Vector3[])vertices.Clone();
            for (int i = 0; i < vertices.Length; i++)
            {
                int k = Root(i); Vector3 c = sum[k] / count[k];
                int hash = Mathf.RoundToInt(c.x * 20f) * 73856093 ^ Mathf.RoundToInt(c.y * 20f) * 19349663 ^ Mathf.RoundToInt(c.z * 20f) * 83492791;
                keep[i] = ((hash ^ (hash >> 13)) & 1023) < 410;
                moved[i] = c + (vertices[i] - c) * 1.5f;
            }
            var kept = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3) if (keep[triangles[i]]) { kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]); }
            var mesh = UnityEngine.Object.Instantiate(source);
            mesh.name = source.name + "_leger";
            mesh.vertices = moved; mesh.triangles = kept.ToArray();
            mesh.RecalculateBounds(); mesh.Optimize();
            return mesh;
        }

        /// Vie de la map : anneaux, drones, oiseaux, vaisseaux, bannières et navette.
        static void Animate(MeshFilter filter)
        {
            var drift = filter.gameObject.AddComponent<Drift>();
            float side = filter.transform.position.x + filter.transform.position.z > 0f ? 1f : -1f;
            if (filter.name.Contains("ring1")) drift.spin = 14f;
            else if (filter.name.Contains("ring2")) drift.spin = -20f;
            else if (filter.name.Contains("birds")) { drift.spin = 13f * side; drift.bob = 1.5f; }
            else if (filter.name.Contains("patrol")) { drift.spin = -9f * side; drift.bob = 0.6f; }
            else if (filter.name.Contains("ships")) drift.spin = 1.6f;
            else if (filter.name.Contains("boat")) drift.bob = 0.12f;
            else if (filter.name.Contains("flag")) drift.sway = 13f;
            else if (filter.name.Contains("shuttle")) { drift.travel = 66f; drift.period = 44f; }
        }

        /// Maillage de déplacement au gabarit des escaliers (1 m de large), avec les colliders seuls : les plantes ne coupent pas les passages.
        static NavMeshData BuildNavMesh()
        {
            Physics.SyncTransforms();
            var bounds = new Bounds(new Vector3(0f, 6f, 0f), new Vector3(194f, 20f, 234f));
            var sources = new List<NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.32f;
            settings.agentHeight = 1.85f;
            settings.agentClimb = 0.5f; // dernier escalier plus raide
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.1f;
            return UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        }

        /// Second jeu d'UV pour les lightmaps.
        static void ImportMap()
        {
            var importer = AssetImporter.GetAtPath(MapPath);
            if (importer == null) return;
            var settings = new SerializedObject(importer);
            var uv2 = settings.FindProperty("editorImportSettings.generateSecondaryUVSet");
            if (uv2 == null) { Debug.LogError("UtopiaSceneBuilder: reglage UV2 introuvable"); return; }
            if (uv2.boolValue) return;
            uv2.boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
        }

        /// 1024 px sur PC, 512 px et ASTC sur téléphone ; plantes, écrans et bannières gardent le double.
        static void ImportTextures()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "Textures" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    if (importer.userData == ImportTag) continue;
                    bool sky = name == "usky", normal = name.EndsWith("_n"), data = name.EndsWith("_r"), cutout = path.EndsWith(".png"), atlas = name == "uplantes_c" || name.StartsWith("uecran") || name.StartsWith("uban");
                    importer.textureType = name == "ueau_n" ? TextureImporterType.NormalMap : TextureImporterType.Default; // le shader glTFast lit du RVB brut ; l'eau utilise URP Lit
                    importer.sRGBTexture = !normal && !data;
                    importer.maxTextureSize = sky ? 4096 : atlas ? 2048 : 1024;
                    importer.anisoLevel = normal || data ? 2 : 6;
                    importer.wrapMode = sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    importer.mipmapEnabled = !sky;
                    if (cutout) importer.alphaIsTransparency = true;
                    if (name == "uplantes_c") { importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.45f; }
                    foreach (string platform in new[] { "Android", "iPhone" })
                        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = sky ? 2048 : atlas ? 1024 : 512, format = TextureImporterFormat.ASTC_6x6 });
                    importer.userData = ImportTag;
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        /// Copie chaque matière du GLB en y branchant les textures compressées ; l'eau reçoit une matière animée.
        static Dictionary<string, Material> BuildMaterials(GameObject map)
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
                    if (source.name == "ueau" || source.name == "uchute") SetWater(material, source.name == "uchute");
                    else
                    {
                        foreach (string slot in new[] { "baseColorTexture", "metallicRoughnessTexture", "normalTexture", "emissiveTexture" })
                        {
                            var thumb = source.HasProperty(slot) ? source.GetTexture(slot) : null;
                            if (thumb == null) continue;
                            Texture2D full = Load(thumb.name);
                            if (full != null) material.SetTexture(slot, full); else missing.Add(thumb.name);
                        }
                        if (Glow.TryGetValue(source.name, out Color glow)) { material.SetColor("emissiveFactor", glow); material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
                    }
                    if (source.name == "uplantes")
                    {
                        // Chaque feuille a déjà ses deux faces : on n'affiche que l'endroit.
                        material.SetFloat("_Cull", 2f);
                        material.SetTexture("normalTexture", null); // le relief ne se voit pas sur des feuilles, et sa lecture coûte cher
                        material.SetTexture("metallicRoughnessTexture", null); // feuilles mates : plus de ciel gris qui s'y reflète à l'ombre
                        material.SetFloat("metallicFactor", 0f);
                        material.SetFloat("roughnessFactor", 1f);
                        material.doubleSidedGI = false;
                        material.DisableKeyword("_DOUBLESIDED_ON");
                        LightLeaves(material);
                    }
                    EditorUtility.SetDirty(material);
                    result[source.name] = material;
                }
            AssetDatabase.SaveAssets();
            if (missing.Count > 0) Debug.LogError("UtopiaSceneBuilder: textures manquantes : " + string.Join(", ", missing));
            return result;
        }

        static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{name}.jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{name}.png");

        static void SetWater(Material material, bool falling)
        {
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", falling ? new Color(0.93f, 0.98f, 1f, 0.85f) : new Color(0.05f, 0.27f, 0.34f, 0.86f));
            material.SetTexture("_BaseMap", falling ? Load("uchute_c") : null);
            material.SetTexture("_BumpMap", falling ? null : Load("ueau_n"));
            material.SetFloat("_BumpScale", 0.55f);
            material.SetFloat("_Smoothness", falling ? 0.5f : 0.93f);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_Cull", falling ? 0f : 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (falling) material.DisableKeyword("_NORMALMAP"); else material.EnableKeyword("_NORMALMAP");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        static void BuildLamps(GameObject map)
        {
            foreach (var point in map.GetComponentsInChildren<Transform>())
            {
                if (!point.name.StartsWith("LIGHT_")) continue;
                bool grow = point.name.Contains("serre");
                var lamp = new GameObject(point.name + "_lampe").AddComponent<Light>();
                lamp.transform.position = point.position;
                lamp.type = LightType.Point;
                (lamp.range, lamp.intensity, lamp.color) = grow ? (4f, 1.6f, new Color(0.86f, 0.5f, 1f)) : (9f, 7f, new Color(1f, 0.87f, 0.70f));
                lamp.shadows = LightShadows.Soft;
                lamp.lightmapBakeType = LightmapBakeType.Baked;
            }
        }

        /// Murs invisibles au bord du terrain.
        static void BuildBounds()
        {
            var root = new GameObject("Limites").transform;
            foreach (var (center, size) in new[]
            {
                (new Vector3(95.9f, 24f, 0f), new Vector3(0.3f, 54f, 232f)), (new Vector3(-95.9f, 24f, 0f), new Vector3(0.3f, 54f, 232f)),
                (new Vector3(0f, 24f, 115.9f), new Vector3(192f, 54f, 0.3f)), (new Vector3(0f, 24f, -115.9f), new Vector3(192f, 54f, 0.3f)),
            })
            {
                var wall = new GameObject("Limite").AddComponent<BoxCollider>();
                wall.transform.SetParent(root);
                wall.transform.position = center;
                wall.size = size;
            }
        }

        static void BuildAtmosphere(Light sun)
        {
            string skyPath = Art + "utopia-sky-hd.mat", lookPath = Art + "utopia-look-hd.asset";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Panoramic")), skyPath);
            sky.SetTexture("_MainTex", Load("usky"));
            sky.SetFloat("_Exposure", 1.05f);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            sky.SetFloat("_Rotation", Mathf.Repeat(Mathf.Atan2(ToSun.z, ToSun.x) * Mathf.Rad2Deg, 360f)); // soleil au milieu de l'image
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.56f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.48f, 0.49f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.27f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0021f;
            RenderSettings.fogColor = new Color(0.80f, 0.85f, 0.90f);

            AssetDatabase.DeleteAsset(lookPath);
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(look, lookPath);
            var color = look.Add<ColorAdjustments>(); AssetDatabase.AddObjectToAsset(color, look);
            color.postExposure.Override(0f); color.contrast.Override(16f); color.saturation.Override(12f);
            var bloom = look.Add<Bloom>(); AssetDatabase.AddObjectToAsset(bloom, look);
            bloom.threshold.Override(1.15f); bloom.intensity.Override(0.35f); bloom.scatter.Override(0.6f);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = look;
        }

        /// Sondes de lumière partout où l'on marche, serrées en ville et larges dans les jardins.
        static void BuildProbes()
        {
            var points = new List<Vector3>();
            void Grid(float w, float d, float step, params float[] levels)
            {
                for (float x = -w; x <= w; x += step)
                    for (float z = -d; z <= d; z += step)
                        foreach (float y in levels)
                            if (NavMesh.SamplePosition(new Vector3(x, y, z), out var hit, 1f, NavMesh.AllAreas))
                                foreach (float up in new[] { 0.5f, 2.2f }) points.Add(hit.position + Vector3.up * up);
            }
            Grid(30f, 50f, 4f, 0f, 4.1f, 8.1f, 12.9f);
            Grid(90f, 110f, 12f, 0f);
            new GameObject("Sondes").AddComponent<LightProbeGroup>().probePositions = points.ToArray();
        }

        static void BakeLight()
        {
            string path = Art + "utopia-lumiere.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null) AssetDatabase.CreateAsset(settings = new LightingSettings(), path);
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU; // la carte graphique reste libre pendant le calcul
            settings.lightmapResolution = 6f;
            settings.lightmapPadding = 2;
            settings.lightmapMaxSize = 2048;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 96;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 2;
            settings.ao = true;
            settings.aoMaxDistance = 1.2f;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = settings;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool ok = Lightmapping.Bake();
            Debug.Log($"UtopiaSceneBuilder: lumiere {(ok ? "calculee" : "ECHEC")} en {clock.Elapsed.TotalSeconds:F0} s, {LightmapSettings.lightmaps.Length} lightmaps");
        }

        /// Reflets calculés une fois : dehors, sur la place, puis étage par étage.
        static void BakeReflections()
        {
            Directory.CreateDirectory(Art + "Reflets");
            var probes = new List<(ReflectionProbe probe, string path)>();
            void Add(string name, Vector3 at, Vector3 center, Vector3 size, int importance, bool box)
            {
                var probe = new GameObject("Reflets_" + name).AddComponent<ReflectionProbe>();
                probe.transform.position = at;
                probe.center = center - at;
                probe.size = size;
                probe.resolution = importance == 3 ? 128 : 256;
                probe.importance = importance;
                probe.boxProjection = box;
                probe.blendDistance = box ? 0.25f : 1f;
                probe.nearClipPlane = 0.1f;
                probe.mode = ReflectionProbeMode.Baked;
                probes.Add((probe, $"{Art}Reflets/{name}.exr"));
            }
            Add("dehors", new Vector3(0f, 9f, 34f), new Vector3(0f, 12f, 0f), new Vector3(196f, 60f, 236f), 1, false);
            Add("place", new Vector3(0f, 2.6f, 3f), new Vector3(0f, 6f, 0f), new Vector3(28.4f, 17f, 60f), 2, true);
            for (int i = 0; i < Buildings.Length; i++)
                for (int floor = 0; floor < 3; floor++)
                {
                    var (x, y, side) = Buildings[i];
                    float level = 0.1f + 4f * floor;
                    Add($"bat{i}_{floor}", FromBlender(x + side * 3.4f, y - side * 1.7f, level + 2f), FromBlender(x, y, level + 1.7f), new Vector3(12.6f, 3.7f, 15.2f), 3, true);
                }
            foreach (var (probe, path) in probes)
                if (!Lightmapping.BakeReflectionProbe(probe, path)) Debug.LogError($"UtopiaSceneBuilder: reflets non calcules ({path})");
            AssetDatabase.Refresh();
            foreach (var (probe, path) in probes)
            {
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
            }
        }

        /// Lieux à joindre à pied depuis le départ : entrées, étages et toit de chaque bâtiment, passerelles, ponts, jardins.
        public static List<(string name, Vector3 at)> Places()
        {
            var places = new List<(string, Vector3)>();
            for (int i = 0; i < Buildings.Length; i++)
                foreach (var (name, at) in Inside)
                    places.Add(($"bat {i} {name}", FromBlender(Buildings[i].x + Buildings[i].side * at.x, Buildings[i].y + Buildings[i].side * at.y, at.z)));
            foreach (var (name, at) in Outside) places.Add((name, FromBlender(at)));
            return places;
        }

        public static bool Reachable(Vector3 start, Vector3 target)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(target, out var hit, 1.2f, NavMesh.AllAreas) && NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        static string Circulation(Vector3 start)
        {
            var bad = new List<string>();
            foreach (var (name, at) in Places()) if (!Reachable(start, at)) bad.Add(name);
            Physics.SyncTransforms();
            for (float x = -95f; x <= 95f; x += 2f)
                for (float z = -115f; z <= 115f; z += 2f)
                    if (!Physics.Raycast(new Vector3(x + 0.3f, 40f, z + 0.4f), Vector3.down, 45f)) bad.Add($"trou de sol ({x}, {z})");
            return bad.Count == 0 ? $"circulation OK ({Places().Count} lieux)" : "INJOIGNABLE : " + string.Join(", ", bad);
        }

        /// Huit petites vues de contrôle : utopia-*.jpg
        public static void Capture() => Capture(ScenePath, "utopia");

        internal static void Capture(string scenePath, string prefix)
        {
            EditorSceneManager.OpenScene(scenePath);
            var cam = Camera.main;
            cam.transform.SetParent(null);
            Directory.CreateDirectory("tools/work/cap");
            foreach (var (name, p, t, fov) in new[]
            {
                ("place", new Vector3(3f, -25f, 1.8f), new Vector3(-4f, 0f, 3.4f), 62f),
                ("facade", new Vector3(-3.2f, 6.4f, 0.4f), new Vector3(-17f, 14.6f, 4.6f), 66f),
                ("ensemble", new Vector3(6f, -74f, 36f), new Vector3(0f, 0f, 0f), 50f),
                ("marche", new Vector3(-20.5f, -66.6f, 1.75f), new Vector3(4f, -67f, 1.7f), 64f),
                ("quai", new Vector3(-31f, 20f, 1.75f), new Vector3(-43f, 0f, 5f), 66f),
                ("dome", new Vector3(31f, -11f, 1.75f), new Vector3(42f, 0f, 3f), 66f),
                ("toit", new Vector3(-17.5f, -46f, 14.6f), new Vector3(-23f, -34f, 13.4f), 66f),
                ("haut-sud", new Vector3(0f, -150f, 95f), new Vector3(0f, -8f, 0f), 62f),
                ("haut-nord", new Vector3(0f, 150f, 95f), new Vector3(0f, 8f, 0f), 62f),
                ("parc", new Vector3(-61.5f, 17f, 1.75f), new Vector3(-83f, 40f, 1.6f), 68f),
                ("village", new Vector3(66.5f, 58f, 1.75f), new Vector3(82f, 80f, 2f), 68f),
                ("mer", new Vector3(16f, 100.5f, 1.75f), new Vector3(-30f, 120f, 1.8f), 68f),
                ("port", new Vector3(-14f, -101f, 1.75f), new Vector3(16f, -124f, 1f), 68f),
                ("accueil", new Vector3(-16.6f, 6.7f, 1.75f), new Vector3(-22.6f, 14.5f, 1.35f), 68f),
            })
            {
                cam.fieldOfView = fov;
                cam.transform.position = FromBlender(p); cam.transform.LookAt(FromBlender(t));
                var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); image.Apply();
                File.WriteAllBytes($"tools/work/cap/{prefix}-{name}.jpg", image.EncodeToJPG(90));
                RenderTexture.active = null; cam.targetTexture = null;
            }
        }

        public static void BuildAndCapture() { Build(); Capture(); }
    }
}
