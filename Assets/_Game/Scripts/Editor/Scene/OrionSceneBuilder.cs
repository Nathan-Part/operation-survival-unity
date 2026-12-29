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
    /// Scène de la map orion : centre de recherche futuriste sur une falaise, au crépuscule, modélisé par tools/orion_map.py.
    /// Tous les bâtiments sont ouverts ; la lumière des lampes est précalculée (lightmaps) pour rester jouable sur téléphone.
    /// Régénérable à volonté (Tools → Game → Build Orion Scene).
    public static class OrionSceneBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Orion.unity";
        const string Art = "Assets/_Game/Art/Maps/Orion/";
        const string MapPath = Art + "orion.glb";
        const string SkyTexture = Art + "orion-sky.hdr";
        const string ImportTag = "orion-3"; // à changer pour réimporter les textures
        const float SkySunU = 0.5f; // position du soleil dans l'image du ciel
        const float RoofLevel = 4.4f;

        /// Enceinte jouable (mètres, repère Blender, comme RIM dans orion_map.py) : murs invisibles de 49 m, plafond à 45 m (vol en hélicoptère).
        static readonly Vector2[] Rim =
        {
            new(12, -42), new(12, -34.5f), new(30, -34.5f), new(37, -27), new(46, -18), new(48.5f, -5), new(50, 0), new(59, -0.5f), new(65.5f, 5), new(65.5f, 14), new(60, 18.5f), new(50, 18.5f), new(46, 24), new(30, 34), new(8, 35.5f), new(-34, 35.5f), new(-40, 23), new(-54, 17.5f), new(-55, -4), new(-50.5f, -9), new(-50.5f, -26), new(-40, -31), new(-16, -34.5f), new(-12, -34.5f), new(-12, -42)
        };
        static readonly string[] NoCollider = { "VEG_", "CITY_omark", "CITY_oblue", "CITY_owarm", "CITY_owhite_", "CITY_ored", "CITY_oholo", "CITY_osign", "CITY_oscreen", "CITY_ocity", "CITY_osea", "CITY_opeint", "CITY_orayon", "CITY_oambre", "CITY_oviolet", "CITY_oglace", "CITY_oambre2", "CITY_ofroid", "CITY_otache" };

        /// Lueur des néons, écrans et panneaux (HDR : au-dessus de 1, le halo du post-traitement se déclenche).
        static readonly Dictionary<string, Color> Glow = new()
        {
            ["oblue"] = new(0.06f, 0.30f, 3.4f), ["owarm"] = new(1.9f, 0.42f, 0.09f), ["owhite"] = new(4.6f, 5.1f, 5.8f), ["ored"] = new(3f, 0.18f, 0.1f), ["oholo"] = new(0.12f, 0.42f, 2.6f),
            ["osign"] = new(1.25f, 1.25f, 1.3f), ["oscreen"] = new(1.7f, 1.7f, 1.8f), ["ocity"] = new(1.5f, 1.35f, 1.25f), ["ocrystal"] = new(0.05f, 0.28f, 1.1f), ["otache"] = new(0.11f, 0.06f, 0.022f), ["oglace"] = new(0.32f, 0.47f, 1.7f), ["ofroid"] = new(2.6f, 4.0f, 6.6f), ["oambre2"] = new(1.3f, 0.30f, 0.03f), ["oscreenmur"] = new(1.5f, 1.5f, 1.6f), ["oambre"] = new(1.1f, 0.42f, 0.05f), ["oviolet"] = new(0.5f, 0.12f, 1.1f),
        };

        /// Portes (repère Blender) : centre au seuil et direction vers l'intérieur. Au moins deux par bâtiment.
        public static readonly (string building, Vector2 at, Vector2 inward)[] Doors =
        {
            ("A-01", new(-29f, -13.4f), Vector2.left), ("A-01", new(-39.4f, -8f), Vector2.down), ("A-01", new(-46f, -15.8f), Vector2.right),
            ("A-02", new(-30f, 7.7f), Vector2.left), ("A-02", new(-39.4f, 1f), Vector2.up), ("A-02", new(-41.6f, 14.4f), Vector2.down),
            ("A-03", new(-18f, 17f), Vector2.up), ("A-03", new(-7f, 23.2f), Vector2.left), ("A-03", new(-14.2f, 30.5f), Vector2.down),
            ("Annexe", new(21f, 24.5f), Vector2.left), ("Annexe", new(12f, 24.6f), Vector2.right),
            ("B-01", new(30f, -7.4f), Vector2.right), ("B-01", new(38.7f, -1f), Vector2.down),
            ("B-02", new(24.5f, 13.2f), Vector2.right), ("B-02", new(32.3f, 7f), Vector2.up), ("B-02", new(29.4f, 20.6f), Vector2.down),
            ("C-01", new(0f, -30.4f), Vector2.up), ("C-01", new(0f, -18f), Vector2.down), ("C-01", new(8.5f, -24.2f), Vector2.left), ("C-01", new(-8.5f, -24.2f), Vector2.right),
            ("C-02", new(18.3f, -17f), Vector2.down), ("C-02", new(12.5f, -24.2f), Vector2.right), ("C-02", new(28.5f, -26.7f), Vector2.left),
        };

        /// Hauteurs à tenir (repère Blender) : si les ennemis n'y montent pas, ce sont des cachettes invincibles.
        public static readonly (string name, Vector3 at)[] HighGround =
        {
            ("toit A-01", new(-39.4f, -11f, RoofLevel)), ("toit A-02", new(-39.4f, 5f, RoofLevel)), ("toit A-03", new(-25.4f, 20f, RoofLevel)), ("toit annexe", new(16.5f, 22f, RoofLevel)),
            ("toit B-01", new(34.5f, -9f, RoofLevel)), ("toit B-02", new(33f, 13f, RoofLevel)), ("passerelle nord", new(5f, 24f, RoofLevel)), ("mezzanine C-02", new(15f, -26.8f, 3.2f)), ("héliport", new(57.4f, 9.2f, 1.2f)),
        };

        /// Boîtes de reflets : une par bâtiment (repère Blender : xMin, yMin, xMax, yMax, hauteur).
        static readonly (string name, float x0, float y0, float x1, float y1, float h)[] Rooms =
        {
            ("a01", -46f, -23.6f, -29f, -8f, 4.38f), ("a02", -50f, 1f, -30f, 14.4f, 4.38f), ("a03", -29f, 17f, -7f, 30.5f, 9.58f), ("annexe", 12f, 18.6f, 21f, 30.5f, 4.38f),
            ("b01", 30f, -13.6f, 43.5f, -1f, 4.38f), ("b02", 24.5f, 7f, 40f, 20.6f, 4.38f), ("c01", -8.5f, -30.4f, 8.5f, -18f, 5.38f), ("c02", 12.5f, -31.5f, 28.5f, -17f, 10.98f),
        };

        /// Blender (x, y, z) → Unity, via l'export glTF.
        public static Vector3 FromBlender(float x, float y, float z) => new Vector3(-x, z, -y);
        public static Vector3 FromBlender(Vector3 p) => FromBlender(p.x, p.y, p.z);

        [MenuItem("Tools/Game/Build Orion Scene")]
        public static void Build()
        {
            ImportTextures();
            ImportMap();
            var mapPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPath);
            if (mapPrefab == null) { Debug.LogError($"OrionSceneBuilder: map introuvable a {MapPath} (tools/orion_map.py)."); return; }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.intensity = 1.5f;
            sun.color = new Color(1f, 0.60f, 0.36f);
            sun.shadows = LightShadows.Soft;
            Vector3 toSun = FromBlender(0.643f, 0.766f, 0.3f).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-toSun);
            BuildAtmosphere(sun, toSun);

            var map = (GameObject)PrefabUtility.InstantiatePrefab(mapPrefab);
            map.name = "Map_Orion";
            var materials = BuildMaterials(map);
            int colliders = 0;
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>())
            {
                bool far = filter.name.EndsWith("_loin"), plant = filter.name.StartsWith("VEG_"), inside = filter.name.Contains("_in");
                filter.gameObject.isStatic = true;
                var renderer = filter.GetComponent<MeshRenderer>();
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = materials[shared[i].name];
                renderer.sharedMaterials = shared;
                if (far) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (far || plant) GameObjectUtility.SetStaticEditorFlags(filter.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic); // éclairés par les sondes, pas de lightmap
                else renderer.scaleInLightmap = inside ? 1f : 0.8f;
                if (System.Array.Exists(NoCollider, p => filter.name.StartsWith(p))) continue;
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                colliders++;
            }
            BuildLamps(map);
            BuildBounds();
            BuildBarrelFreeRoads();
            // Départs des véhicules pilotables (avant = +Z) : héliport, et place de parking devant B-02 qui débouche sur la rue est.
            new GameObject("VehicleSpawn_HX47").transform.SetPositionAndRotation(FromBlender(57.4f, 9.2f, 1.2f), Quaternion.Euler(0f, 90f, 0f));
            new GameObject("VehicleSpawn_R79").transform.SetPositionAndRotation(FromBlender(20.35f, 9.1f, 0.02f), Quaternion.identity);

            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = FromBlender(5f, -3.5f, 5f);
            surface.size = new Vector3(124f, 14f, 80f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(Art + "orion-navmesh.asset");
            AssetDatabase.CreateAsset(surface.navMeshData, Art + "orion-navmesh.asset");

            if (!GameSceneKit.FindSpawns(FromBlender(0f, -11.5f, 0f), out Vector3 playerPos, out var spawns, out Vector3 start)) return;
            GameSceneKit.BuildGameplay(playerPos, spawns.ToArray());
            Debug.Log($"OrionSceneBuilder: {Circulation(start)}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildProbes();
            var masks = MaskSun();
            BakeLight();
            UnityEngine.Object.DestroyImmediate(masks);
            BakeReflections();
            StaticOcclusionCulling.smallestOccluder = 2.5f;
            StaticOcclusionCulling.smallestHole = 0.4f;
            Debug.Log($"OrionSceneBuilder: masquage {(StaticOcclusionCulling.Compute() ? "calcule" : "ECHEC")}");
            EditorSceneManager.SaveScene(scene, ScenePath);
            GameSceneKit.RegisterInBuildSettings(ScenePath);
            Debug.Log($"OrionSceneBuilder: scene sauvegardee -> {ScenePath} ({colliders} colliders, {spawns.Count} spawns, joueur a {playerPos}, {LightmapSettings.lightmaps.Length} lightmaps)");
        }

        /// Second jeu d'UV pour les lightmaps.
        static void ImportMap()
        {
            var importer = AssetImporter.GetAtPath(MapPath);
            if (importer == null) return;
            var settings = new SerializedObject(importer);
            var uv2 = settings.FindProperty("editorImportSettings.generateSecondaryUVSet");
            if (uv2 == null) { Debug.LogError("OrionSceneBuilder: reglage UV2 introuvable"); return; }
            if (uv2.boolValue) return;
            uv2.boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
        }

        /// Relief, rugosité et couleur : chacun son format ; 512 px et ASTC sur téléphone.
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
                    bool normal = name.EndsWith("_n"), data = name.EndsWith("_r"), cutout = path.EndsWith(".png");
                    importer.textureType = TextureImporterType.Default; // relief compris : le shader glTFast lit du RVB brut, pas le format « Normal map »
                    importer.sRGBTexture = !normal && !data;
                    bool atlas = name.StartsWith("osign") || name.StartsWith("oscreen"); // panneaux et écrans : du texte à lire de près
                    importer.maxTextureSize = name.StartsWith("oscreenmur") ? 4096 : atlas ? 2048 : 1024;
                    importer.anisoLevel = normal || data ? 2 : 6;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    if (cutout) { importer.alphaIsTransparency = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = 0.45f; }
                    foreach (string platform in new[] { "Android", "iPhone" })
                        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = atlas ? 1024 : 512, format = TextureImporterFormat.ASTC_6x6 });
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
                    foreach (string slot in new[] { "baseColorTexture", "metallicRoughnessTexture", "normalTexture", "emissiveTexture" })
                    {
                        var thumb = source.GetTexture(slot);
                        if (thumb == null) continue;
                        Texture2D full = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{thumb.name}.jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{thumb.name}.png");
                        if (full != null) material.SetTexture(slot, full); else missing.Add(thumb.name);
                    }
                    if (source.name.EndsWith("osolpoli")) material.SetColor("baseColorFactor", new Color(0.5f, 0.52f, 0.56f));
                    if (source.name.EndsWith("oambre2")) material.SetColor("baseColorFactor", new Color(0.2f, 0.05f, 0.005f));
                    if (source.name.EndsWith("osolabo")) material.SetColor("baseColorFactor", new Color(0.34f, 0.35f, 0.38f));
                    if (source.name.EndsWith("osolabo")) material.SetFloat("roughnessFactor", 1.15f);
                    if (source.name.EndsWith("otache")) material.SetColor("baseColorFactor", new Color(0.62f, 0.40f, 0.18f, 0.07f));
                    if (Glow.TryGetValue(source.name, out Color glow)) material.SetColor("emissiveFactor", glow);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    EditorUtility.SetDirty(material);
                    result[source.name] = material;
                }
            AssetDatabase.SaveAssets();
            if (missing.Count > 0) Debug.LogError("OrionSceneBuilder: textures manquantes : " + string.Join(", ", missing));
            return result;
        }

        /// Lampadaires et cristal restent dynamiques (reflets sur le sol mouillé) ; tout le reste est précalculé.
        /// Le faux soleil de C-02 ne doit passer que par les verrières et la grande porte : devant chaque lampe, un cadre percé
        /// à la forme de l'ouverture, présent seulement pendant le calcul de la lumière. Sans lui, toute la façade était blanche.
        static GameObject MaskSun()
        {
            var root = new GameObject("Masques_soleil");
            var ray = new Vector3(-0.35f, -0.62f, -0.70f).normalized;
            foreach (var (x, z, w, h) in new[] { (16.3f, 8.25f, 1.9f, 1.25f), (20.3f, 8.25f, 1.9f, 1.25f), (24.3f, 8.25f, 1.9f, 1.25f), (19.1f, 2.4f, 3.7f, 2.4f) })
            {
                var center = new Vector3(x, -17f, z) - ray * 7f; // à 1 m de la lampe, qui est à 8 m de l'ouverture
                float hw = w / 8f, hh = h / 8f; const float rim = 1.2f;
                void Panel(float dx, float dz, float sx, float sz)
                {
                    var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
                    panel.transform.SetParent(root.transform);
                    panel.transform.position = FromBlender(center.x + dx, center.y, center.z + dz);
                    panel.transform.localScale = new Vector3(sx, sz, 0.01f);
                    panel.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
                    GameObjectUtility.SetStaticEditorFlags(panel, StaticEditorFlags.ContributeGI);
                }
                Panel(-hw - rim / 2f, 0f, rim, 2f * rim); Panel(hw + rim / 2f, 0f, rim, 2f * rim);
                Panel(0f, hh + rim / 2f, 2f * hw, rim); Panel(0f, -hh - rim / 2f, 2f * hw, rim);
            }
            return root;
        }

        static void BuildLamps(GameObject map)
        {
            foreach (var point in map.GetComponentsInChildren<Transform>())
            {
                if (!point.name.StartsWith("LIGHT_")) continue;
                string kind = point.name.Split('_')[1];
                bool street = kind == "rue";
                var lamp = new GameObject(point.name + "_lampe").AddComponent<Light>();
                lamp.transform.position = point.position;
                lamp.type = street ? LightType.Spot : LightType.Point;
                if (street) { lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f); lamp.spotAngle = 130f; lamp.innerSpotAngle = 50f; }
                (lamp.range, lamp.intensity, lamp.color) = kind switch
                {
                    "rue" => (12f, 14f, new Color(1f, 0.77f, 0.56f)),
                    "int" => (11f, 17f, new Color(0.86f, 0.93f, 1f)),
                    "haut" => (16f, 21f, new Color(0.88f, 0.94f, 1f)),
                    "labo" => (9f, 3.3f, new Color(1f, 0.975f, 0.88f)),
                    "hall" => (18f, 12f, new Color(0.90f, 0.95f, 1f)),
                    "soleil" => (30f, 1100f, new Color(1f, 0.78f, 0.56f)),
                    "ecran" => (6f, 3f, new Color(0.14f, 0.45f, 1f)),
                    "salle" => (8f, 1.6f, new Color(0.8f, 0.9f, 1f)),
                    "veille" => (4f, 1.6f, new Color(1f, 0.6f, 0.3f)),
                    "chaud" => (5f, 4f, new Color(1f, 0.62f, 0.32f)),
                    "galerie" => (9f, 4.2f, new Color(0.74f, 0.85f, 1f)),
                    "camion" => (12f, 55f, new Color(1f, 0.86f, 0.74f)),
                    "adn" => (7f, 6f, new Color(0.10f, 0.52f, 1f)),
                    "bleu" => (8f, 7f, new Color(0.2f, 0.5f, 1f)),
                    "rouge" => (4f, 1.5f, new Color(1f, 0.1f, 0.06f)),
                    _ => (7f, 5f, new Color(1f, 0.71f, 0.46f)),
                };
                if (kind == "soleil") { lamp.type = LightType.Spot; lamp.spotAngle = 40f; lamp.innerSpotAngle = 38f; lamp.transform.rotation = Quaternion.LookRotation(FromBlender(-0.35f, -0.62f, -0.70f)); }
                lamp.shadows = LightShadows.Soft;
                lamp.lightmapBakeType = LightmapBakeType.Baked; // en temps réel et sans ombre, les lampadaires éclairaient les sols à travers les murs
            }
        }

        static void BuildBounds()
        {
            var root = new GameObject("Limites").transform;
            for (int i = 0; i < Rim.Length; i++)
            {
                Vector3 a = FromBlender(Rim[i].x, Rim[i].y, 0f), b = FromBlender(Rim[(i + 1) % Rim.Length].x, Rim[(i + 1) % Rim.Length].y, 0f);
                var wall = new GameObject($"Limite{i}").AddComponent<BoxCollider>();
                wall.transform.SetParent(root);
                wall.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * 24f, Quaternion.LookRotation(b - a));
                wall.size = new Vector3(0.3f, 50f, (b - a).magnitude);
            }
            var lid = new GameObject("LimiteHaute").AddComponent<BoxCollider>();
            lid.transform.SetParent(root);
            lid.transform.position = FromBlender(5f, -3.5f, 45f);
            lid.size = new Vector3(140f, 0.5f, 100f);
        }

        /// Boucles roulables (repère Blender), au moins 5 m de large : tour de la place, puis tour du jardin est jusqu'au parking.
        static readonly Vector2[] EastLoop = { new(16.6f, -0.2f), new(26.8f, -0.2f), new(26.8f, -12.6f), new(16.4f, -12.6f) };
        static readonly Vector2[][] Links = { new Vector2[] { new(11.3f, 0f), new(16.6f, -0.2f), new(20.35f, -0.2f), new(20.35f, 6.4f) }, new Vector2[] { new(0f, -11.3f), new(0f, -30f), new(0f, -39f) }, new Vector2[] { new(0f, 11.3f), new(0f, 31f) } };

        /// Les barils explosifs de chaque vague évitent les rues roulables et les départs des véhicules.
        static void BuildBarrelFreeRoads()
        {
            var ring = new Vector2[25];
            for (int i = 0; i < 25; i++) ring[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 12f), Mathf.Sin(i * Mathf.PI / 12f)) * 11.2f;
            var east = new List<Vector2>(EastLoop) { EastLoop[0] };
            var roads = new List<Vector2[]> { ring, east.ToArray(), new Vector2[] { new(20.35f, 6.4f), new(20.35f, 12f) } };
            roads.AddRange(Links);
            var root = new GameObject("RuesSansBarils");
            foreach (var road in roads) root.AddComponent<BarrelFreeRoad>().Set(System.Array.ConvertAll(road, p => FromBlender(p.x, p.y, 0f)), 3.2f);
            root.AddComponent<BarrelFreeRoad>().Set(new[] { FromBlender(57.4f, 9.2f, 1.2f) }, 8f);
        }

        /// Balaye chaque rue avec le gabarit de la voiture (2,5 m de large, 2 m de haut, marge comprise) : renvoie ce qui gêne.
        static void CheckRoads(List<string> bad)
        {
            var ring = new Vector2[24];
            for (int i = 0; i < 24; i++) ring[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 12f), Mathf.Sin(i * Mathf.PI / 12f)) * 11.2f;
            Physics.SyncTransforms(); // les murs invisibles viennent d'être posés
            void Sweep(string name, Vector2[] road, bool closed, float half)
            {
                for (int i = 0; i < road.Length - (closed ? 0 : 1); i++)
                {
                    Vector3 a = FromBlender(road[i].x, road[i].y, 1.25f), b = FromBlender(road[(i + 1) % road.Length].x, road[(i + 1) % road.Length].y, 1.25f);
                    foreach (var hit in Physics.OverlapBox((a + b) / 2f, new Vector3(half, 0.95f, (b - a).magnitude / 2f), Quaternion.LookRotation(b - a)))
                        if (hit.name.StartsWith("CITY_") || hit.name.StartsWith("Limite")) bad.Add($"rue {name} : {hit.name} vers {road[i]}");
                }
            }
            Sweep("place", ring, true, 2.35f);
            Sweep("est", EastLoop, true, 2.4f);
            foreach (var link in Links) Sweep("liaison", link, false, 2.4f);
        }

        static void BuildAtmosphere(Light sun, Vector3 toSun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(Art + "orion-sky.mat");
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Panoramic")), Art + "orion-sky.mat");
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexture));
            sky.SetFloat("_Exposure", 0.7f);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
            float inImage = (0.5f - SkySunU) * 360f, inWorld = Mathf.Atan2(toSun.z, toSun.x) * Mathf.Rad2Deg;
            sky.SetFloat("_Rotation", Mathf.Repeat(inWorld - inImage, 360f));
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.33f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.32f, 0.37f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.12f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0019f;
            RenderSettings.fogColor = new Color(0.40f, 0.31f, 0.375f); // = bas de l'image du ciel

            string lookPath = Art + "orion-look.asset";
            AssetDatabase.DeleteAsset(lookPath);
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(look, lookPath);
            var color = look.Add<ColorAdjustments>(); AssetDatabase.AddObjectToAsset(color, look);
            color.postExposure.Override(0.42f); color.contrast.Override(22f); color.saturation.Override(8f);
            var white = look.Add<WhiteBalance>(); AssetDatabase.AddObjectToAsset(white, look);
            white.temperature.Override(-6f); white.tint.Override(-14f); // ôte la dominante violette du ciel
            var bloom = look.Add<Bloom>(); AssetDatabase.AddObjectToAsset(bloom, look);
            bloom.threshold.Override(1.1f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.6f);
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = look;
        }

        /// Sondes de lumière partout où l'on marche : personnages et armes prennent la teinte de la pièce.
        static void BuildProbes()
        {
            var points = new List<Vector3>();
            for (float x = -54f; x <= 64f; x += 4f)
                for (float y = -40f; y <= 34f; y += 4f)
                    foreach (float z in new[] { 0f, RoofLevel })
                        if (NavMesh.SamplePosition(FromBlender(x, y, z), out var hit, 1f, NavMesh.AllAreas))
                            foreach (float up in new[] { 0.5f, 2.2f }) points.Add(hit.position + Vector3.up * up);
            var probes = new GameObject("Sondes").AddComponent<LightProbeGroup>();
            probes.probePositions = points.ToArray();
        }

        static void BakeLight()
        {
            string path = Art + "orion-lumiere.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null) AssetDatabase.CreateAsset(settings = new LightingSettings(), path);
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution = 11f;
            settings.lightmapPadding = 2;
            settings.lightmapMaxSize = 2048;
            settings.directionalityMode = LightmapsMode.NonDirectional; // moitié moins de textures sur téléphone
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 256;
            settings.environmentSampleCount = 128;
            settings.maxBounces = 3;
            settings.ao = true;
            settings.aoMaxDistance = 1.2f;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Lightmapping.lightingSettings = settings;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool ok = Lightmapping.Bake();
            Debug.Log($"OrionSceneBuilder: lumiere {(ok ? "calculee" : "ECHEC")} en {clock.Elapsed.TotalSeconds:F0} s, {LightmapSettings.lightmaps.Length} lightmaps");
        }

        /// Reflets du sol mouillé et des sols polis, calculés une fois pour toutes : dehors, puis pièce par pièce.
        static void BakeReflections()
        {
            Directory.CreateDirectory(Art + "Reflets");
            var probes = new List<(ReflectionProbe probe, string path)>();
            void Add(string name, Vector3 at, Vector3 center, Vector3 size, int resolution, int importance, bool box)
            {
                var probe = new GameObject("Reflets_" + name).AddComponent<ReflectionProbe>();
                probe.transform.position = at;
                probe.center = center - at;
                probe.size = size;
                probe.resolution = resolution;
                probe.importance = importance;
                probe.boxProjection = box;
                probe.blendDistance = box ? 0.25f : 1f; // sinon le sol, au ras de la boîte, reflète le ciel rose jusque dans les pièces
                probe.intensity = box ? 1.15f : 1f;
                probe.nearClipPlane = 0.1f;
                probe.mode = ReflectionProbeMode.Baked;
                probes.Add((probe, $"{Art}Reflets/{name}.exr"));
            }
            Add("dehors", FromBlender(0f, -12f, 2.4f), FromBlender(5f, -4f, 8f), new Vector3(150f, 40f, 110f), 256, 1, false);
            foreach (var (name, x0, y0, x1, y1, z0, z1, at) in new[]
            {
                ("place", -14f, -14f, 14f, 14f, -0.5f, 9f, FromBlender(0f, -9.8f, 2.2f)), ("facade", -29f, 7f, -6f, 16.9f, -0.5f, 9f, FromBlender(-18f, 11f, 2f)),
                ("nord", -6.8f, 14f, 11.8f, 35f, -0.5f, 9f, FromBlender(0f, 20f, 2f)), ("est", 14f, -14f, 29.8f, 6.8f, -0.5f, 9f, FromBlender(22f, 1f, 2f)),
                ("ouest", -29.8f, -16f, -14f, 6.9f, -0.5f, 9f, FromBlender(-24f, -1f, 2f)), ("porte", -12f, -42f, 12f, -30.6f, -0.5f, 9f, FromBlender(0f, -35f, 2f)),
            })
                Add(name, at, FromBlender((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, z1 - z0, y1 - y0), 256, 2, true);
            foreach (var room in Rooms)
            {
                var center = FromBlender((room.x0 + room.x1) / 2f, (room.y0 + room.y1) / 2f, room.h / 2f - 0.2f);
                Add(room.name, center + Vector3.up * 0.4f + (room.name == "a02" || room.name == "a03" ? new Vector3(3.4f, 0f, 0f) : Vector3.zero), center, new Vector3(room.x1 - room.x0, room.h + 0.4f, room.y1 - room.y0), 256, 3, true);
            }
            foreach (var (probe, path) in probes)
                if (!Lightmapping.BakeReflectionProbe(probe, path)) Debug.LogError($"OrionSceneBuilder: reflets non calcules ({path})");
            AssetDatabase.Refresh();
            foreach (var (probe, path) in probes)
            {
                probe.mode = ReflectionProbeMode.Custom;
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
            }
        }

        /// Contrôle des circulations : chaque porte franchissable, chaque hauteur joignable à pied depuis le départ.
        static string Circulation(Vector3 start)
        {
            var bad = new List<string>();
            foreach (var (building, at, inward) in Doors)
                if (!DoorIsOpen(at, inward, start)) bad.Add($"porte {building} {at}");
            foreach (var (name, at) in HighGround)
                if (!Reachable(start, FromBlender(at))) bad.Add(name);
            for (float x = -55f; x <= 65f; x += 1f)      // aucun trou dans le sol à l'intérieur de l'enceinte
                for (float y = -41f; y <= 35f; y += 1f)
                    if (InsideRim(x, y) && !Physics.Raycast(FromBlender(x, y, 30f), Vector3.down, 30.1f)) bad.Add($"trou de sol ({x}, {y})");
            CheckRoads(bad);
            return bad.Count == 0 ? $"circulation OK ({Doors.Length} portes, {HighGround.Length} hauteurs)" : "INJOIGNABLE : " + string.Join(", ", bad);
        }

        static bool InsideRim(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = Rim.Length - 1; i < Rim.Length; j = i++)
                if (Rim[i].y > y != Rim[j].y > y && x < (Rim[j].x - Rim[i].x) * (y - Rim[i].y) / (Rim[j].y - Rim[i].y) + Rim[i].x) inside = !inside;
            return inside;
        }

        public static bool Reachable(Vector3 start, Vector3 target)
        {
            var path = new NavMeshPath();
            return NavMesh.SamplePosition(target, out var hit, 0.9f, NavMesh.AllAreas) && NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        public static bool DoorIsOpen(Vector2 at, Vector2 inward, Vector3 start)
        {
            Vector2 a = at - inward * 1.3f, b = at + inward * 1.3f;
            Vector3 outside = FromBlender(a.x, a.y, 0f), inside = FromBlender(b.x, b.y, 0f);
            return Reachable(start, inside) && NavMesh.SamplePosition(outside, out var from, 0.6f, NavMesh.AllAreas) && NavMesh.SamplePosition(inside, out var to, 0.6f, NavMesh.AllAreas)
                && !NavMesh.Raycast(from.position, to.position, out _, NavMesh.AllAreas);
        }

        /// Vues de contrôle, aux mêmes points que les rendus Blender : orion-*.jpg
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var cam = Camera.main;
            cam.transform.SetParent(null);
            cam.farClipPlane = 1500f;
            Directory.CreateDirectory("tools/work/cap");
            foreach (var (name, p, t, fov) in new[]
            {
                ("plan", new Vector3(2f, -3f, 118f), new Vector3(2f, -2.9f, 0f), 35.1f),
                ("ensemble", new Vector3(-4f, -78f, 46f), new Vector3(4f, 0f, 0f), 42.6f),
                ("place", new Vector3(-24f, -20f, 8.2f), new Vector3(6f, 6f, 2.2f), 45.8f),
                ("facade", new Vector3(-18f, 6.9f, 1.6f), new Vector3(-18f, 20f, 5.4f), 72f),
                ("rue", new Vector3(-12f, -16f, 1.7f), new Vector3(12f, 8f, 2.6f), 49.4f),
                ("a03", new Vector3(-18f, 23.1f, 1.6f), new Vector3(-18f, 27f, 1.75f), 62f),
                ("a02", new Vector3(-30.9f, 5.5f, 1.65f), new Vector3(-42.5f, 5f, 1.75f), 56f),
                ("a01", new Vector3(-30.4f, -21.8f, 1.8f), new Vector3(-42f, -11.4f, 1.4f), 58.7f),
                ("b02", new Vector3(38.6f, 9.2f, 1.6f), new Vector3(28.6f, 14.4f, 1.55f), 60f),
                ("b01", new Vector3(30.6f, -7.3f, 1.75f), new Vector3(42f, -7.3f, 1.95f), 52f),
                ("c01", new Vector3(0.3f, -31.1f, 1.6f), new Vector3(0f, -18f, 1.8f), 58f),
                ("c02", new Vector3(27.7f, -26.5f, 1.75f), new Vector3(17f, -24.2f, 3f), 61f),
                ("anx", new Vector3(18.3f, 19.6f, 1.75f), new Vector3(15.8f, 29f, 1.7f), 62f),
                ("porte", new Vector3(-8f, -39.8f, 1.8f), new Vector3(3f, -30f, 3f), 53.7f),
                ("heliport", new Vector3(46.4f, 1.8f, 2.6f), new Vector3(60f, 12f, 1.6f), 49.4f),
                ("toits", new Vector3(-31.4f, 4.7f, 6.1f), new Vector3(14f, 12f, 4.2f), 49.4f),
            })
            {
                cam.fieldOfView = fov;
                cam.transform.position = FromBlender(p); cam.transform.LookAt(FromBlender(t));
                var rt = new RenderTexture(1672, 941, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render();
                RenderTexture.active = rt;
                var image = new Texture2D(1672, 941, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1672, 941), 0, 0); image.Apply();
                File.WriteAllBytes($"tools/work/cap/orion-{name}.jpg", image.EncodeToJPG(90));
                RenderTexture.active = null; cam.targetTexture = null;
            }
        }

        public static void BuildAndCapture() { Build(); Capture(); }
    }
}
