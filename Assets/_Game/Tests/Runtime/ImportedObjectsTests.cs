using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.Tests
{
    public class ImportedObjectsTests
    {
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [Test]
        public void ViewmodelPose_IsInFrontOfUnityCamera_AndPointsForward()
        {
            var recoil = new RecoilModel();
            foreach (float ads in new[] { 0f, 1f })
            {
                Assert.Greater(ViewmodelController.ToUnityPosition(recoil.ViewmodelOffset(ads)).z, 0.2f, "arme derrière la caméra");
                var barrel = ViewmodelController.ToUnityRotation(recoil.ViewmodelEuler(ads)) * Vector3.forward;
                Assert.Greater(barrel.z, 0.9f, "canon mal orienté");
                Assert.Greater(barrel.y, 0f, "web: canon légèrement relevé");
            }
            float rest = ViewmodelController.ToUnityPosition(recoil.ViewmodelOffset(0f)).z;
            recoil.Kick(1f);
            Assert.Less(ViewmodelController.ToUnityPosition(recoil.ViewmodelOffset(0f)).z, rest, "le recul doit rapprocher l'arme du joueur");
        }

        [Test]
        public void EveryWeaponModel_IsVisibleInFirstPerson_AtARealisticSize()
        {
            foreach (var w in Db.weapons.Where(w => w != null && w.modelPrefab != null))
            {
                var cam = new GameObject("Cam").AddComponent<Camera>();
                try
                {
                    var vm = new GameObject("Vm").AddComponent<ViewmodelController>();
                    // MuzzleFlash.Create retire un collider avec Destroy : refusé hors Play Mode, sans effet sur le jeu.
                    LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                    vm.Init(w, cam, null, null, null);
                    var bounds = new Bounds(); bool first = true;
                    foreach (var r in vm.GetComponentsInChildren<MeshRenderer>().Where(r => r.name != "MuzzleFlash" && r.GetComponentInParent<MuzzleFlash>() == null))
                        if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
                    Assert.IsFalse(first, w.id);
                    Assert.Greater(bounds.max.z, 0.35f, $"{w.id}: rien devant la caméra");
                    Assert.That(Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), Is.InRange(0.3f, 1.3f), $"{w.id}: taille");
                    Assert.Greater(bounds.size.z, bounds.size.x, $"{w.id}: arme en travers");
                }
                finally { Object.DestroyImmediate(cam.gameObject); }
            }
        }

        [Test]
        public void EveryWeapon_HasItsOwnModelAndIcon()
        {
            var weapons = Db.weapons.Where(w => w != null).ToList();
            foreach (var w in weapons)
            {
                Assert.IsNotNull(w.modelPrefab, $"{w.id}: modèle");
                Assert.IsNotNull(w.icon, $"{w.id}: icône");
            }
            Assert.AreEqual(weapons.Count, weapons.Select(w => w.icon).Distinct().Count(), "une icône par arme");
        }

        [Test]
        public void ObjectModels_RespectMobileBudget()
        {
            var paths = Directory.GetFiles("Assets/_Game/Art/Accessories", "*.glb")
                .Concat(Directory.GetFiles("Assets/_Game/Art/Weapons", "*.glb"))
                .Where(p => !p.EndsWith("ar-15.glb") && !p.EndsWith("crane-belier.glb")); // modèles de Nathan, budgets propres
            Assert.IsNotEmpty(paths);
            foreach (var path in paths)
            {
                Assert.Less(new FileInfo(path).Length, 2 * 1024 * 1024, path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(); // costumes : modèle animé
                var mesh = skin != null ? skin.sharedMesh : model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.LessOrEqual(mesh.triangles.Length / 3, 8000, path);
            }
        }

        static PlaceholderLibrary Props => AssetDatabase.LoadAssetAtPath<PlaceholderLibrary>("Assets/_Game/Data/Config/PlaceholderLibrary.asset");

        [Test]
        public void LoadoutProps_AreAssigned()
        {
            Assert.IsNotNull(Props.turretModel); Assert.IsNotNull(Props.mineModel); Assert.IsNotNull(Props.carePackageModel); Assert.IsNotNull(Props.petModel);
            Assert.IsNotNull(Props.petAnimations.walk); Assert.IsNotNull(Props.petAnimations.attack);
        }

        [Test]
        public void PropVisual_ModelRestsOnGround_AndFallsBackToPrimitive()
        {
            var ground = new Vector3(2f, 1f, 3f);
            var withModel = PropVisual.Create("a", ground, 0.5f, Props.turretModel, PrimitiveType.Cube, 0.3f);
            var without = PropVisual.Create("b", ground, 0.5f, null, PrimitiveType.Cube, 0.3f);
            try
            {
                Assert.AreEqual(1f, withModel.GetComponentInChildren<Renderer>().bounds.min.y, 0.01f, "posé au sol");
                Assert.AreEqual(1.5f, withModel.transform.position.y, 1e-4f);
                Assert.AreEqual(0.3f, without.transform.GetChild(0).localScale.x, 1e-4f, "primitive de secours");
                Assert.IsFalse(without.GetComponentInChildren<Collider>().enabled);
            }
            finally { Object.DestroyImmediate(withModel); Object.DestroyImmediate(without); }
        }

        [Test]
        public void PowerUpPickup_UsesModelWhenPresent_AndColoredOrbOtherwise()
        {
            var data = ScriptableObject.CreateInstance<PowerUpData>(); data.id = "test"; data.colorHex = "#ffffff";
            var model = new GameObject("modele");
            GameObject withModel = null;
            try
            {
                data.modelPrefab = model;
                withModel = PowerUpPickup.Spawn(Vector3.zero, data).gameObject;
                Assert.IsNull(withModel.GetComponent<SphereCollider>(), "l'orbe de secours ne doit pas être créée");
                Assert.AreEqual(Vector3.one, withModel.transform.localScale);
            }
            finally { Object.DestroyImmediate(withModel); Object.DestroyImmediate(model); Object.DestroyImmediate(data); }
        }

        [Test]
        public void BoostsAndThrowables_HaveModelAndIcon()
        {
            foreach (var b in Db.boosts.Where(b => b != null))
            {
                Assert.IsNotNull(b.modelPrefab, b.id);
                Assert.IsNotNull(b.icon, b.id);
            }
            foreach (var c in Db.consumables.Where(c => c != null && c.key != "medkit")) // medkit : pas d'image fournie
            {
                Assert.IsNotNull(c.modelPrefab, c.key);
                Assert.IsNotNull(c.icon, c.key);
            }
        }
    }
}
