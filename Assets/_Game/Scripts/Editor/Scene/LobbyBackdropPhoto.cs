using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Game.Runtime.Editor
{
    /// Photographie les fonds de l'accueil dans les vraies cartes : un socle est posé le temps de la photo, la scène n'est jamais sauvegardée.
    /// bash tools/unity.sh run Game.Runtime.Editor.LobbyBackdropPhoto.Shoot -photoWidth 960 [-photoOnly orion-0,urban-2] [-photoOut dossier]
    public static class LobbyBackdropPhoto
    {
        const float Fov = 54f, PlateHeight = 0.30f, HeroHeight = 1.8f, HeroFraction = 0.47f;
        const float Rise = 0.75f; // hauteur du socle ramenée à celle d'Utopia
        static readonly Vector2 Pedestal = new Vector2(0.48f, 0.272f); // même place à l'écran que le socle d'Utopia
        const int StandLayer = 31, MirrorLayer = 30;

        /// Position au sol et cap de la caméra (degrés), repère Blender.
        static readonly (string name, float x, float y, float heading, float pitch)[] Shots =
        {
            ("orion-0", -0.5f, -15.2f, 73f, 2f), ("orion-1", -12.6f, -6.8f, 44f, 2f), ("orion-2", 2f, -15.5f, 80f, 2f), ("orion-3", -14f, -3f, 35f, 2f),
            ("urban-0", -4f, -13.2f, 54f, 1f), ("urban-1", 6f, -12f, 100f, 1f), ("urban-2", -14f, 1f, 14f, 1f), ("urban-3", -12.5f, -1f, 22f, 1f),
        };

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }

        static Vector3 FromBlender(float x, float y, float z) => new Vector3(-x, z, -y);

        public static void Shoot()
        {
            int width = int.Parse(Arg("-photoWidth", "960"));
            string only = Arg("-photoOnly", ""), dir = Arg("-photoOut", "tools/work/futur/hub/fonds/essais");
            Directory.CreateDirectory(dir);
            foreach (string map in new[] { "orion", "urban" })
            {
                var shots = Array.FindAll(Shots, s => s.name.StartsWith(map) && (only == "" || Array.IndexOf(only.Split(','), s.name) >= 0));
                foreach (var shot in shots)
                {
                    EditorSceneManager.OpenScene($"Assets/_Game/Scenes/{(map == "orion" ? "Orion" : "Urban")}.unity");
                    Take(map == "orion", shot.x, shot.y, shot.heading, shot.pitch, width, $"{dir}/{shot.name}.png");
                }
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // abandonne les scènes ouvertes sans rien écrire
        }

        static void Take(bool orion, float x, float y, float heading, float pitch, int width, string path)
        {
            var cam = Camera.main;
            cam.transform.SetParent(null);
            cam.fieldOfView = Fov; cam.aspect = 16f / 9f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f; cam.useOcclusionCulling = false;
            cam.cullingMask = ~(1 << MirrorLayer);

            float half = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), depth = HeroHeight / (HeroFraction * 2f * half);
            Vector3 flat = FromBlender(Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad), 0f);
            cam.transform.rotation = Quaternion.LookRotation(flat) * Quaternion.Euler(-pitch, 0f, 0f);
            // Centre du plateau vu à la place voulue ; la hauteur d'œil s'en déduit.
            Vector3 toPlate = cam.transform.rotation * new Vector3((Pedestal.x - 0.5f) * 2f * half * cam.aspect, (Pedestal.y - 0.5f) * 2f * half, 1f) * depth;
            Vector3 spot = FromBlender(x, y, 0f) + new Vector3(toPlate.x, 0f, toPlate.z);
            Physics.SyncTransforms();
            float ground = Physics.Raycast(spot + Vector3.up * 2.5f, Vector3.down, out var hit, 5f) ? hit.point.y : 0f;
            spot.y = ground;
            cam.transform.position = spot + Vector3.up * PlateHeight * Rise - toPlate;
            foreach (var near in Physics.OverlapCapsule(spot + Vector3.up * 1.9f, spot + Vector3.up * 2.1f, 1.7f)) Debug.Log($"LobbyBackdropPhoto: {path} touche {near}");

            var stand = new GameObject("Socle");
            var kit = new Kit(stand.transform);
            if (orion) BuildOrion(kit); else BuildUrban(kit);
            stand.transform.localScale = new Vector3(1f, Rise, 1f);
            stand.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(-new Vector3(flat.x, 0f, flat.z)));
            SetLayer(stand, StandLayer);

            RenderTexture mirror = null;
            if (orion)
            {
                var copy = Object.Instantiate(stand);
                foreach (var light in copy.GetComponentsInChildren<Light>()) Object.DestroyImmediate(light.gameObject);
                foreach (var glow in copy.GetComponentsInChildren<Transform>()) if (glow != null && glow.name == "Lueur") Object.DestroyImmediate(glow.gameObject);
                copy.transform.localScale = new Vector3(1f, -Rise, 1f);
                SetLayer(copy, MirrorLayer);
                mirror = new RenderTexture(width, width * 9 / 16, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4 };
                var eye = Object.Instantiate(cam.gameObject).GetComponent<Camera>();
                eye.cullingMask = 1 << MirrorLayer; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.black;
                eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                bool fog = RenderSettings.fog; RenderSettings.fog = false;
                eye.targetTexture = mirror; eye.Render(); eye.targetTexture = null;
                RenderSettings.fog = fog;
                Object.DestroyImmediate(eye.gameObject);
                var wet = new Material(Shader.Find("Hidden/Game/PhotoMirror"));
                wet.SetTexture("_Mirror", mirror); wet.SetTexture("_Noise", Noise(256, 7f)); wet.SetFloat("_Strength", 0.75f);
                kit.Disc("Lueur", wet, 3.4f, 0.006f);
            }

            // Arrière-plan légèrement flou, par-dessus le réglage de la carte.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var blur = profile.Add<DepthOfField>();
            blur.mode.Override(DepthOfFieldMode.Bokeh);
            blur.focusDistance.Override(depth); blur.focalLength.Override(50f); blur.aperture.Override(5.6f); blur.bladeCount.Override(7);
            var volume = new GameObject("Flou").AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 50f; volume.sharedProfile = profile;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            int height = width * 9 / 16;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(image); rt.Release(); if (mirror != null) mirror.Release();
            Debug.Log($"LobbyBackdropPhoto: {path}, œil à {cam.transform.position.y - ground:0.00} m");
        }

        static void SetLayer(GameObject go, int layer) { foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.layer = layer; }

        // ---------- socles ----------

        /// Plateforme de laboratoire : trois niveaux de métal sombre, panneaux, néons bleus, brume au ras du plateau.
        static void BuildOrion(Kit k)
        {
            const string T = "Assets/_Game/Art/Maps/Orion/Textures/";
            var dark = k.Lit(T + "odark", new Color(0.30f, 0.33f, 0.40f), 0.75f, 0.62f, 1.2f);
            var panel = k.Lit(T + "opanel", new Color(0.42f, 0.46f, 0.56f), 0.7f, 0.68f, 1.6f);
            var plate = k.Lit(T + "odark", new Color(0.20f, 0.22f, 0.28f), 0.8f, 0.8f, 1.1f);
            var black = k.Lit(null, new Color(0.02f, 0.022f, 0.03f), 0.3f, 0.5f, 1f);
            var chrome = k.Lit(null, new Color(0.55f, 0.6f, 0.7f), 1f, 0.78f, 1f);
            var neon = k.Glow(new Color(0.06f, 0.36f, 1f), 3f);
            var core = k.Glow(new Color(0.25f, 0.65f, 1f), 2.6f);
            var amber = k.Glow(new Color(1f, 0.55f, 0.12f), 3f);

            // Marche large au sol.
            k.Ring(black, 0f, 1.50f, 0f, 0.03f, 0f);
            k.Ring(neon, 1.40f, 1.512f, 0.03f, 0.042f, 0f);
            k.Segments(dark, 24, 0.6f, 1.02f, 1.52f, 0.042f, 0.085f, 0.012f);
            for (int i = 0; i < 24; i++) k.Bolt(chrome, 1.46f, i * 15f + 7.5f, 0.085f, 0.011f, 0.006f);
            k.Ring(neon, 1.275f, 1.295f, 0.08f, 0.0875f, 0f);
            // Deuxième niveau.
            k.Ring(black, 0f, 1.20f, 0.08f, 0.19f, 0f);
            k.Segments(panel, 16, 1.1f, 1.0f, 1.235f, 0.105f, 0.182f, 0.014f);
            k.Ring(neon, 1.18f, 1.225f, 0.088f, 0.1f, 0f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f + 11.25f;
                if (i % 2 == 0) for (int s = -2; s <= 2; s++) k.Block(black, 1.232f, 1.2375f, 0.125f, 0.165f, a + s * 1.5f - 0.4f, a + s * 1.5f + 0.4f, 0f);
                else { k.Block(neon, 1.232f, 1.238f, 0.14f, 0.148f, a - 4f, a + 4f, 0f); k.Block(amber, 1.232f, 1.238f, 0.14f, 0.148f, a + 5.5f, a + 6.1f, 0f); }
            }
            // Plateau.
            k.Segments(dark, 32, 0.5f, 0.9f, 1.09f, 0.19f, 0.268f, 0.01f);
            k.Ring(neon, 1.0f, 1.088f, 0.27f, 0.282f, 0f);
            k.Ring(plate, 0f, 1.10f, 0.282f, PlateHeight, 0.008f);
            k.Ring(neon, 0.945f, 0.968f, PlateHeight - 0.002f, PlateHeight + 0.003f, 0f);
            k.Segments(panel, 12, 0.9f, 0.70f, 0.92f, PlateHeight - 0.004f, PlateHeight + 0.004f, 0.003f);
            k.Ring(core, 0.60f, 0.645f, PlateHeight - 0.002f, PlateHeight + 0.004f, 0f);
            for (int i = 0; i < 72; i++) k.Block(i % 6 == 0 ? core : chrome, i % 6 == 0 ? 0.52f : 0.55f, 0.58f, PlateHeight - 0.002f, PlateHeight + 0.0025f, i * 5f - 0.35f, i * 5f + 0.35f, 0f);
            k.Ring(black, 0.40f, 0.408f, PlateHeight - 0.002f, PlateHeight + 0.001f, 0f);
            for (int i = 0; i < 12; i++) { k.Bolt(chrome, 0.90f, i * 30f + 3f, PlateHeight + 0.004f, 0.009f, 0.005f); k.Bolt(chrome, 0.90f, i * 30f - 3f, PlateHeight + 0.004f, 0.009f, 0.005f); }

            var haze = Noise(256, 5f);
            for (int i = 0; i < 5; i++) k.Haze(haze, new Color(0.3f, 0.55f, 1f, 0.06f), 1.05f, 1.95f + i * 0.1f, 0.012f + i * 0.02f, i * 67f);
            for (int i = 0; i < 4; i++) k.Haze(haze, new Color(0.45f, 0.72f, 1f, 0.09f), 0.62f, 1.16f, PlateHeight + 0.012f + i * 0.014f, i * 83f);
            k.Shade(1.3f, 1.8f, 0.7f);
            for (int i = 0; i < 6; i++) k.Lamp(new Color(0.2f, 0.5f, 1f), 0.4f, 1.6f, Quaternion.Euler(0f, i * 60f + 30f, 0f) * new Vector3(0f, 0.16f, 1.75f));
            k.Lamp(new Color(0.78f, 0.74f, 1f), 3.2f, 6f, new Vector3(-1.3f, 2.3f, 2.2f));
        }

        /// Estrade de béton usé et de pierre claire, bordure rouge et blanche, cerclage de métal, lumière chaude encastrée.
        static void BuildUrban(Kit k)
        {
            const string T = "Assets/_Game/Art/Maps/Urban/Textures/";
            var concrete = k.Lit(T + "concrete", new Color(0.80f, 0.76f, 0.70f), 0f, 0.25f, 1.3f);
            var stone = k.Lit(T + "plaster2", new Color(0.95f, 0.88f, 0.77f), 0f, 0.3f, 1.2f);
            var slab = k.Lit(T + "sidewalk", new Color(0.92f, 0.86f, 0.77f), 0f, 0.35f, 1.4f);
            var red = k.Lit(T + "concrete", new Color(0.62f, 0.11f, 0.08f), 0f, 0.4f, 1.3f);
            var white = k.Lit(T + "concrete", new Color(1f, 0.96f, 0.90f), 0f, 0.4f, 1.3f);
            var joint = k.Lit(null, new Color(0.10f, 0.085f, 0.07f), 0f, 0.1f, 1f);
            var metal = k.Lit(T + "corrugated", new Color(0.40f, 0.36f, 0.33f), 0.85f, 0.6f, 6f);
            var warm = k.Glow(new Color(1f, 0.55f, 0.2f), 2.2f);
            var ring = k.Glow(new Color(1f, 0.66f, 0.32f), 2f);

            // Marche large : bordure de rue rouge et blanche.
            k.Ring(joint, 0f, 1.49f, 0f, 0.09f, 0f);
            for (int i = 0; i < 24; i++) k.Block(i % 2 == 0 ? red : white, 1.36f, 1.52f, 0f, 0.105f, i * 15f + 0.35f, i * 15f + 14.65f, 0.02f);
            k.Segments(concrete, 12, 0.5f, 1.0f, 1.35f, 0f, 0.1f, 0.008f);
            // Corps en pierre, cerclé.
            k.Ring(joint, 0f, 1.05f, 0.09f, 0.28f, 0f);
            k.Segments(stone, 16, 0.6f, 0.9f, 1.075f, 0.1f, 0.262f, 0.01f);
            k.Ring(metal, 0.9f, 1.088f, 0.172f, 0.196f, 0.004f);
            for (int i = 0; i < 32; i++) k.Bolt(metal, 1.088f, i * 11.25f, 0.184f, 0.007f, 0.006f, true);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f + 11.25f;
                k.Block(metal, 1.06f, 1.082f, 0.115f, 0.158f, a - 4.2f, a + 4.2f, 0.003f);
                k.Block(warm, 1.07f, 1.0845f, 0.123f, 0.150f, a - 3.4f, a + 3.4f, 0f);
            }
            // Plateau.
            k.Ring(warm, 1.0f, 1.066f, 0.262f, 0.27f, 0f);
            k.Ring(joint, 0f, 1.08f, 0.27f, 0.292f, 0f);
            k.Segments(slab, 12, 0.45f, 0.70f, 1.10f, 0.27f, PlateHeight, 0.01f);
            k.Ring(metal, 0.655f, 0.695f, 0.28f, PlateHeight + 0.002f, 0.002f);
            k.Ring(ring, 0.632f, 0.65f, 0.28f, PlateHeight + 0.002f, 0f);
            k.Segments(stone, 6, 0.5f, 0.24f, 0.625f, 0.27f, PlateHeight, 0.006f);
            k.Ring(metal, 0.205f, 0.23f, 0.28f, PlateHeight + 0.002f, 0.002f);
            k.Ring(slab, 0f, 0.2f, 0.27f, PlateHeight, 0.004f);

            var haze = Noise(256, 5f);
            k.Haze(haze, new Color(1f, 0.62f, 0.3f, 0.09f), 1.35f, 2.1f, 0.012f, 20f);
            k.Haze(haze, new Color(1f, 0.66f, 0.36f, 0.12f), 1.02f, 1.3f, 0.112f, 70f);
            k.Shade(1.3f, 1.75f, 0.6f);
            for (int i = 0; i < 6; i++) k.Lamp(new Color(1f, 0.6f, 0.3f), 0.22f, 1.3f, Quaternion.Euler(0f, i * 60f + 30f, 0f) * new Vector3(0f, 0.2f, 1.4f));
            k.Lamp(new Color(1f, 0.82f, 0.62f), 3f, 6f, new Vector3(-1.3f, 2.3f, 2.2f));
        }

        static Texture2D Noise(int size, float frequency)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Mirror };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * frequency, v = (float)y / size * frequency;
                    float n = Mathf.PerlinNoise(u, v) * 0.6f + Mathf.PerlinNoise(u * 2.7f + 9f, v * 2.7f) * 0.28f + Mathf.PerlinNoise(u * 7f, v * 7f + 5f) * 0.12f;
                    texture.SetPixel(x, y, new Color(n, n, n, n));
                }
            texture.Apply();
            return texture;
        }

        /// Pièces tournées autour de l'axe du socle.
        class Kit
        {
            readonly Transform root;
            public Kit(Transform parent) => root = parent;

            /// Marches resserrées sous le plateau : même largeur à l'écran que le socle d'Utopia.
            static float Tight(float r) => r > 1.1f ? 1.1f + (r - 1.1f) * 0.6f : r;

            public Material Lit(string texture, Color tint, float metallic, float smoothness, float tiling)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", tint); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smoothness);
                if (texture == null) return m;
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture + "_c.jpg"));
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(texture + "_n.jpg");
                if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                m.SetTextureScale("_BaseMap", Vector2.one * tiling);
                return m;
            }

            public Material Glow(Color color, float strength)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", color * 0.4f); m.SetColor("_EmissionColor", color * strength);
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                return m;
            }

            public void Ring(Material m, float r0, float r1, float y0, float y1, float bevel) => Block(m, r0, r1, y0, y1, 0f, 360f, bevel);

            public void Segments(Material m, int count, float gapDegrees, float r0, float r1, float y0, float y1, float bevel)
            {
                float step = 360f / count;
                for (int i = 0; i < count; i++) Block(m, r0, r1, y0, y1, i * step + gapDegrees / 2f, (i + 1) * step - gapDegrees / 2f, bevel);
            }

            public void Block(Material m, float r0, float r1, float y0, float y1, float a0, float a1, float b)
            {
                r0 = Tight(r0); r1 = Tight(r1);
                var profile = b > 0f
                    ? new[] { new Vector2(r0, y0), new Vector2(r1, y0), new Vector2(r1, y1 - b), new Vector2(r1 - b * 0.3f, y1 - b * 0.3f), new Vector2(r1 - b, y1), new Vector2(r0, y1) }
                    : new[] { new Vector2(r0, y0), new Vector2(r1, y0), new Vector2(r1, y1), new Vector2(r0, y1) };
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                int steps = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 1.5f));
                Vector3 At(Vector2 p, float a) => new Vector3(Mathf.Sin(a) * p.x, p.y, Mathf.Cos(a) * p.x);
                float along = 0f;
                for (int e = 0; e < profile.Length; e++)
                {
                    Vector2 p = profile[e], q = profile[(e + 1) % profile.Length], d = q - p;
                    if (d.magnitude < 1e-5f) continue;
                    Vector2 outward = new Vector2(d.y, -d.x).normalized;
                    for (int i = 0; i <= steps; i++)
                    {
                        float a = Mathf.Lerp(a0, a1, (float)i / steps) * Mathf.Deg2Rad;
                        foreach (var (w, s) in new[] { (p, along), (q, along + d.magnitude) })
                        {
                            v.Add(At(w, a)); n.Add(At(outward, a));
                            uv.Add(Mathf.Abs(outward.y) > 0.7f ? new Vector2(v[v.Count - 1].x, v[v.Count - 1].z) : new Vector2(a * r1, s));
                        }
                        if (i == 0) continue;
                        int k = v.Count - 4;
                        Quad(v, n, t, k, k + 1, k + 3, k + 2);
                    }
                    along += d.magnitude;
                }
                if (a1 - a0 < 359f)
                    foreach (float side in new[] { a0, a1 })
                    {
                        float a = side * Mathf.Deg2Rad;
                        Vector3 normal = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * (side == a0 ? -1f : 1f);
                        int first = v.Count;
                        foreach (var p in profile) { v.Add(At(p, a)); n.Add(normal); uv.Add(p); }
                        for (int i = 1; i + 1 < profile.Length; i++) Tri(v, n, t, first, first + i, first + i + 1);
                    }
                Add("Bloc", m, v, n, uv, t, true);
            }

            public void Bolt(Material m, float r, float angle, float y, float size, float height, bool side = false)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
                go.transform.SetParent(root, false);
                var turn = Quaternion.Euler(0f, angle, 0f);
                go.transform.localPosition = turn * new Vector3(0f, y, Tight(r));
                go.transform.localRotation = side ? turn * Quaternion.Euler(90f, 0f, 0f) : turn;
                go.transform.localScale = new Vector3(size * 2f, height, size * 2f);
            }

            public void Disc(string name, Material m, float radius, float y)
            {
                var v = new List<Vector3> { new(-radius, y, -radius), new(radius, y, -radius), new(radius, y, radius), new(-radius, y, radius) };
                var n = new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                Add(name, m, v, n, new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, new List<int> { 0, 2, 1, 0, 3, 2 }, false);
            }

            /// Voile lumineux : fort au milieu de l'anneau, nul aux deux bords.
            public void Haze(Texture2D noise, Color color, float r0, float r1, float y, float turn) => Veil(noise, color, r0, r1, y, turn, k => Mathf.Sin(k * Mathf.PI));
            public void Shade(float r0, float r1, float strength) => Veil(null, new Color(0f, 0f, 0f, strength), r0, r1, 0.004f, 0f, k => (1f - k) * (1f - k));

            void Veil(Texture2D noise, Color color, float r0, float r1, float y, float turn, Func<float, float> fade)
            {
                const int size = 512;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
                for (int py = 0; py < size; py++)
                    for (int px = 0; px < size; px++)
                    {
                        float dx = (px + 0.5f) / size * 2f - 1f, dy = (py + 0.5f) / size * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy) * r1;
                        float k = (r - r0) / (r1 - r0), a = k <= 0f || k >= 1f ? 0f : fade(k);
                        if (noise != null) a *= Mathf.Clamp01(noise.GetPixelBilinear(dx * 0.7f + turn, dy * 0.7f).r * 2.4f - 0.5f);
                        texture.SetPixel(px, py, new Color(1f, 1f, 1f, a));
                    }
                texture.Apply();
                var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture, color = color };
                m.renderQueue = noise == null ? 2990 : 3010;
                Disc("Lueur", m, r1, y);
            }

            public void Lamp(Color color, float intensity, float range, Vector3 at)
            {
                var light = new GameObject("Lampe").AddComponent<Light>();
                light.type = LightType.Point; light.color = color; light.intensity = intensity; light.range = range;
                light.transform.SetParent(root, false); light.transform.localPosition = at;
            }

            static void Quad(List<Vector3> v, List<Vector3> n, List<int> t, int a, int b, int c, int d) { Tri(v, n, t, a, b, c); Tri(v, n, t, a, c, d); }

            static void Tri(List<Vector3> v, List<Vector3> n, List<int> t, int a, int b, int c)
            {
                bool front = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) >= 0f;
                t.Add(a); t.Add(front ? b : c); t.Add(front ? c : b);
            }

            void Add(string name, Material m, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, bool shadow)
            {
                var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = m;
                renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
    }
}
