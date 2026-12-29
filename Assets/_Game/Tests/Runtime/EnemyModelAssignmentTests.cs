using System.Linq;
using Game.Data;
using Game.Runtime.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class EnemyModelAssignmentTests
    {
        const string GenericPath = "Assets/_Game/Art/Enemies/enemie-generic.glb";
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        EnemyData enemy;
        GameObject model, other;

        [SetUp]
        public void SetUp()
        {
            enemy = ScriptableObject.CreateInstance<EnemyData>(); enemy.id = "grenadier";
            model = new GameObject("dedie"); other = new GameObject("manuel");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(enemy); Object.DestroyImmediate(model); Object.DestroyImmediate(other);
        }

        [Test]
        public void WithoutGlb_KeepsGenericModel()
        {
            Assert.AreEqual(0, AssignImportedArt.AssignEnemyModels(new[] { enemy, null }, _ => null));
            Assert.IsNull(enemy.modelPrefab);
            var library = ScriptableObject.CreateInstance<PlaceholderLibrary>(); library.enemyPlaceholder = other;
            Assert.AreSame(other, enemy.ResolveModel(library));
            Object.DestroyImmediate(library);
        }

        [Test]
        public void WithGlb_AssignsDedicatedModel_AndNeverOverwrites()
        {
            string asked = null;
            Assert.AreEqual(1, AssignImportedArt.AssignEnemyModels(new[] { enemy }, p => { asked = p; return model; }));
            Assert.AreEqual("Assets/_Game/Art/Enemies/enemie-grenadier.glb", asked);
            Assert.AreSame(model, enemy.modelPrefab);
            Assert.AreEqual(0, AssignImportedArt.AssignEnemyModels(new[] { enemy }, _ => other));
            Assert.AreSame(model, enemy.modelPrefab);
        }

        /// Tout modèle dédié livré doit garder le squelette du générique (sinon les clips ne le bougent pas),
        /// son gabarit (les zones de touche en dépendent) et le budget mobile.
        [Test]
        public void DeliveredModels_ShareGenericRigSizeAndBudget()
        {
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(GenericPath);
            var paths = reference.GetComponentsInChildren<Transform>().Select(t => PathOf(t, reference.transform)).OrderBy(p => p).ToArray();
            foreach (var e in Db.enemies.Where(e => e != null && e.modelPrefab != null))
            {
                var prefab = e.modelPrefab;
                CollectionAssert.AreEquivalent(paths, prefab.GetComponentsInChildren<Transform>().Select(t => PathOf(t, prefab.transform)), e.id);
                var skin = prefab.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.LessOrEqual(skin.sharedMesh.triangles.Length / 3, e.id == "boss" ? 120000 : 15000, $"{e.id}: trop de triangles");
                Assert.LessOrEqual(new System.IO.FileInfo(AssetDatabase.GetAssetPath(prefab)).Length, (e.id == "boss" ? 9 : 3) * 1024 * 1024, $"{e.id}: fichier trop lourd");
                Assert.That(skin.sharedMesh.bounds.size.y, Is.InRange(1.55f, 1.9f), $"{e.id}: hauteur hors gabarit");
            }
        }

        static string PathOf(Transform t, Transform root)
        {
            string p = "";
            for (; t != root; t = t.parent) p = "/" + t.name + p;
            return p;
        }
    }
}
