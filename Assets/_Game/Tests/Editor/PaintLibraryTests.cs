using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Data.Tests
{
    /// Chaque personnage et chaque arme a un masque de couleur à jour.
    public class PaintLibraryTests
    {
        const string Redo = " — relancer : tools/.venv/Scripts/python tools/paint_masks.py NOM, puis bash tools/unity.sh run Game.Runtime.Editor.PaintInstaller.Install";
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [Test]
        public void EveryCharacterAndWeapon_CanBePainted()
        {
            var library = Db.paintLibrary;
            Assert.IsNotNull(library, "GameDatabase.paintLibrary");
            Assert.IsNotNull(library.bakeShader);
            foreach (var id in Db.weapons.Select(w => w.id).Concat(Db.characters.Select(c => c.id)))
                Assert.IsTrue(library.Has(id), "aucune zone de couleur : " + id + Redo);
            foreach (var zone in library.zones)
            {
                Assert.IsNotNull(zone.baseMap, zone.mask + " : texture du modèle introuvable" + Redo);
                Assert.IsNotNull(Resources.Load<Texture2D>(PaintLibrary.MaskFolder + zone.mask), "masque absent : " + zone.mask + Redo);
            }
        }

        [Test]
        public void Masks_MatchTheCurrentModels()
        {
            var index = JsonUtility.FromJson<Index>(File.ReadAllText("Assets/_Game/Art/Paint/paint-index.json"));
            Assert.Greater(index.entries.Length, 20);
            foreach (var entry in index.entries)
                Assert.AreEqual(entry.textureSha1, BaseTextureSha1(entry.glb),
                    "le modèle a changé, son masque de couleur est à refaire : " + entry.name + Redo);
        }

        [Serializable] class Index { public Entry[] entries = null; }
        [Serializable] class Entry { public string name = null, glb = null, textureSha1 = null; }
        [Serializable] class Gltf { public Mat[] materials = null; public Tex[] textures = null; public Img[] images = null; public View[] bufferViews = null; }
        [Serializable] class Mat { public Pbr pbrMetallicRoughness = null; }
        [Serializable] class Pbr { public TexRef baseColorTexture = null; }
        [Serializable] class TexRef { public int index = 0; }
        [Serializable] class Tex { public int source = 0; }
        [Serializable] class Img { public int bufferView = 0; }
        [Serializable] class View { public int byteOffset = 0, byteLength = 0; }

        static string BaseTextureSha1(string glb)
        {
            var bytes = File.ReadAllBytes(glb);
            int length = BitConverter.ToInt32(bytes, 12);
            var gltf = JsonUtility.FromJson<Gltf>(System.Text.Encoding.UTF8.GetString(bytes, 20, length));
            var view = gltf.bufferViews[gltf.images[gltf.textures[gltf.materials[0].pbrMetallicRoughness.baseColorTexture.index].source].bufferView];
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes, 28 + length + view.byteOffset, view.byteLength)).Replace("-", "").ToLowerInvariant();
        }
    }
}
