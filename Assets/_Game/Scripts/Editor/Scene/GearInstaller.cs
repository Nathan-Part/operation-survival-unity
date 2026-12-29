using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Crée et met à jour les fiches des personnages, masques et costumes depuis Resources/GearConfig.
    /// Nouvelle tenue : déposer ses modèles et ses vignettes, ajouter ses lignes dans GearConfig, relancer.
    public static class GearInstaller
    {
        public const string ConfigPath = "Assets/_Game/Resources/GearConfig.asset";
        const string DatabasePath = "Assets/_Game/Data/GameDatabase.asset", Art = "Assets/_Game/Art/";

        [MenuItem("Tools/Game/Installer personnages et tenues")]
        public static void Install()
        {
            var config = AssetDatabase.LoadAssetAtPath<GearConfig>(ConfigPath);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (config == null || db == null) { Debug.LogError("GearInstaller: GearConfig ou GameDatabase introuvable."); return; }

            var heroes = new List<CharacterData>();
            foreach (var hero in config.heroes)
            {
                var data = FindOrCreate(db.characters, c => c.id == hero.id, $"Assets/_Game/Data/Characters/{hero.id.Replace(':', '_')}.asset");
                data.id = hero.id;
                if (!string.IsNullOrEmpty(hero.file))
                {
                    data.modelPrefab = Load<GameObject>($"{Art}Characters/{hero.file}.glb");
                    data.headModel = Load<GameObject>($"{Art}Characters/Heads/{hero.file}-head.glb");
                    data.maskedHeadModel = AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Characters/Heads/{hero.file}-head-sans-queue.glb");
                }
                heroes.Add(data);
            }
            db.characters = heroes.ToArray(); // hors de la liste : plus jouable, la fiche reste sur le disque

            var accessories = new List<AccessoryData>();
            foreach (var (items, type) in new[] { (config.helmets, AccessoryType.Helmet), (config.costumes, AccessoryType.Costume) })
            {
                accessories.AddRange(db.accessories.Where(a => a != null && a.accessoryType == type && items.All(i => i.id != a.id))); // « Aucun »
                foreach (var item in items)
                {
                    var data = FindOrCreate(db.accessories, a => a.id == item.id, $"Assets/_Game/Data/Items/Accessories/{item.id.Replace(':', '_')}.asset");
                    data.id = item.id;
                    data.accessoryType = type;
                    if (!string.IsNullOrEmpty(item.file))
                    {
                        string name = item.file + (type == AccessoryType.Helmet ? "-mask" : "-suit"), image = $"{Art}UI/Accessories/{name}.png";
                        data.modelPrefab = Load<GameObject>($"{Art}{(type == AccessoryType.Helmet ? "Accessories" : "Suits")}/{name}.glb");
                        SetupSprite(image);
                        data.image = Load<Sprite>(image);
                    }
                    accessories.Add(data);
                }
            }
            db.accessories = accessories.ToArray();
            EditorUtility.SetDirty(db);
            Copy(config, db);
            AssetDatabase.SaveAssets();
            Debug.Log($"GearInstaller: {db.characters.Length} personnages, {db.accessories.Length} accessoires.");
        }

        /// Recopie noms, prix et caractéristiques sur les fiches existantes.
        public static void Copy(GearConfig config, GameDatabase db)
        {
            foreach (var hero in config.heroes)
            {
                var data = Array.Find(db.characters, c => c != null && c.id == hero.id);
                if (data == null) continue;
                data.displayName = hero.displayName; data.price = hero.price; data.rarity = hero.rarity;
                data.baseHealth = hero.health; data.baseRegen = hero.regen; data.baseSpeed = hero.speed;
                if (!string.IsNullOrEmpty(hero.desc)) data.desc = hero.desc;
                EditorUtility.SetDirty(data);
            }
            foreach (var item in config.helmets.Concat(config.costumes))
            {
                var data = Array.Find(db.accessories, a => a != null && a.id == item.id);
                if (data == null) continue;
                data.displayName = item.displayName; data.price = item.price; data.rarity = item.rarity; data.coversHead = item.coversHead;
                data.rigidNeck = item.rigidNeck; data.chestDepth = item.chestDepth;
                if (!string.IsNullOrEmpty(item.desc)) data.desc = item.desc;
                if (data.fitScale <= 0f) data.fitScale = 1f;
                EditorUtility.SetDirty(data);
            }
        }

        static T FindOrCreate<T>(T[] known, Predicate<T> match, string path) where T : ScriptableObject
        {
            var data = Array.Find(known, d => d != null && match(d));
            if (data == null) data = AssetDatabase.LoadAssetAtPath<T>(path);
            if (data != null) return data;
            data = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError("GearInstaller: absent " + path);
            return asset;
        }

        static void SetupSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        /// GearConfig enregistré dans l'éditeur : les fiches suivent toutes seules.
        class Watcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (Array.IndexOf(imported, ConfigPath) < 0) return;
                EditorApplication.delayCall += () =>
                {
                    var config = AssetDatabase.LoadAssetAtPath<GearConfig>(ConfigPath);
                    var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
                    if (config == null || db == null) return;
                    Copy(config, db);
                    AssetDatabase.SaveAssets();
                };
            }
        }
    }
}
