using System;
using System.Collections.Generic;
using System.IO;
using Game.Data;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Branche les masques produits par tools/paint_masks.py sur les armes et les personnages. À relancer après chaque nouveau masque.
    public static class PaintInstaller
    {
        const string Folder = "Assets/_Game/Art/Paint/", LibraryPath = "Assets/_Game/Data/Config/PaintLibrary.asset";

        [Serializable] class Entry { public string name = "", glb = "", original = ""; public float reference = 0f, contrast = 1f; }
        [Serializable] class Index { public Entry[] entries = Array.Empty<Entry>(); }

        [MenuItem("Tools/Game/Installer les couleurs")]
        public static void Install()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var index = JsonUtility.FromJson<Index>(File.ReadAllText(Folder + "paint-index.json"));
            foreach (var entry in index.entries) SetupMask($"{Folder}Resources/{PaintLibrary.MaskFolder}{entry.name}.png");

            var library = AssetDatabase.LoadAssetAtPath<PaintLibrary>(LibraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<PaintLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
            library.bakeShader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "PaintBake.shader");
            var zones = new List<PaintZone>();
            foreach (var w in db.weapons) { Add(zones, index, w.id, w.modelPrefab); Add(zones, index, w.id, w.worldModelPrefab); }
            foreach (var c in db.characters) { Add(zones, index, c.id, c.modelPrefab); Add(zones, index, c.id, c.headModel); Add(zones, index, c.id, c.maskedHeadModel); }
            foreach (var a in db.accessories) if (a != null && Array.Exists(index.entries, e => e.glb == AssetDatabase.GetAssetPath(a.modelPrefab))) Add(zones, index, a.id, a.modelPrefab); // tenue qui a gardé une couleur (Sentinel)
            library.zones = zones.ToArray();
            EditorUtility.SetDirty(library);
            db.paintLibrary = library;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"PaintInstaller: {zones.Count} zones de couleur, shader {(library.bakeShader != null ? "ok" : "ABSENT")}.");
        }

        /// Retrouve les textures du modèle, même s'il est emballé dans un prefab.
        static void Add(List<PaintZone> zones, Index index, string target, GameObject model)
        {
            if (model == null) return;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    var map = ModelPainter.BaseTexture(material);
                    if (map == null || zones.Exists(z => z.target == target && z.baseMap == map)) continue;
                    var entry = Array.Find(index.entries, e => e.glb == AssetDatabase.GetAssetPath(map));
                    if (entry == null) { Debug.LogWarning($"PaintInstaller: pas de masque pour {target} ({AssetDatabase.GetAssetPath(map)})."); continue; }
                    zones.Add(new PaintZone { target = target, baseMap = map, mask = entry.name, reference = entry.reference, contrast = entry.contrast, originalHex = entry.original });
                }
        }

        static void SetupMask(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogWarning("PaintInstaller: masque absent " + path); return; }
            if (importer.textureType == TextureImporterType.SingleChannel && !importer.mipmapEnabled) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.SingleChannel;
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            settings.sRGBTexture = false;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Repeat;
            settings.npotScale = TextureImporterNPOTScale.None;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}
