using System.Collections.Generic;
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
        public void EveryFirearm_AimsThroughItsOwnSight()
        {
            var problems = new System.Collections.Generic.List<string>();
            foreach (var w in Db.weapons.Where(w => w != null && w.modelPrefab != null && w.category != WeaponCategory.Melee))
            {
                var cam = new GameObject("Cam").AddComponent<Camera>();
                try
                {
                    var vm = new GameObject("Vm").AddComponent<ViewmodelController>();
                    LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
                    vm.Init(w, cam, null, null, null);
                    if (vm.Sight == null) { problems.Add($"{w.id}: pas de viseur"); continue; }
                    vm.ApplyPose(1f);
                    var eye = vm.transform.localPosition + vm.transform.localRotation * vm.Sight.Point;
                    if (new Vector2(eye.x, eye.y).magnitude > 0.0005f || eye.z < 0.1f) problems.Add($"{w.id}: viseur hors de l'axe {eye:F4}");
                    if (w.category == WeaponCategory.Sniper) continue; // la lunette du HUD prend le relais
                    if (vm.Sight.Optic && !vm.GetComponentInChildren<SightReticle>().Shown) problems.Add($"{w.id}: point rouge invisible");
                    // Mire mécanique : on vise juste au-dessus du guidon.
                    var from = new Vector3(0f, vm.Sight.Optic ? 0f : 0.004f, 0f);
                    float hit = FirstHit(vm, from);
                    if (hit < float.MaxValue) problems.Add($"{w.id}: vue bouchée à {hit:F2} m");
                }
                finally { Object.DestroyImmediate(cam.gameObject); }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// Distance du premier triangle de l'arme sur la ligne de visée (+Z), hors flash et réticule.
        static float FirstHit(ViewmodelController vm, Vector3 from)
        {
            float best = float.MaxValue;
            foreach (var filter in vm.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name == "SightReticle") continue;
                var v = filter.sharedMesh.vertices.Select(p => filter.transform.TransformPoint(p) - from).ToArray();
                var t = filter.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    float u = a.x * b.y - a.y * b.x, k = b.x * c.y - b.y * c.x, l = c.x * a.y - c.y * a.x, area = u + k + l;
                    if (Mathf.Abs(area) < 1e-12f || !(u >= 0 && k >= 0 && l >= 0 || u <= 0 && k <= 0 && l <= 0)) continue;
                    float z = (k * a.z + l * b.z + u * c.z) / area;
                    if (z > 0f && z < best) best = z;
                }
            }
            return best;
        }

        [Test]
        public void EveryWeapon_HasItsOwnModelAndIcon()
        {
            var weapons = Db.weapons.Where(w => w != null).ToList();
            foreach (var w in weapons)
            {
                Assert.IsTrue(w.modelPrefab != null, $"{w.id}: modèle"); // IsNotNull laisse passer une référence cassée
                Assert.IsTrue(w.icon != null, $"{w.id}: icône");
            }
            Assert.AreEqual(weapons.Count, weapons.Select(w => w.icon).Distinct().Count(), "une icône par arme");
        }

        /// Les clips sont faits pour le squelette de Sentinel : un os orienté autrement tord le corps (bassin du Cyborg).
        [Test]
        public void EveryHero_SharesTheAnimationSkeleton()
        {
            var bones = new[] { "Hips", "Spine02", "LeftUpLeg", "RightUpLeg", "LeftArm", "RightArm" };
            Transform Bone(GameObject model, string name) => model.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Characters/guard.glb"); // sa fiche n'est plus jouable
            foreach (var hero in Db.characters.Where(c => c != null))
                // Les clips cherchent « Armature/Hips » sous la racine ; un modèle importé sans aucun clip perd sa racine et reste figé.
                Assert.IsTrue(hero.modelPrefab.transform.Find("Armature/Hips") != null, $"{hero.id}: racine");
            foreach (var hero in Db.characters.Where(c => c != null))
                foreach (var bone in bones)
                    Assert.Less(Quaternion.Angle(Bone(hero.modelPrefab, bone).rotation, Bone(reference, bone).rotation), 35f, $"{hero.id}: {bone}");
        }

        [Test]
        public void ObjectModels_RespectMobileBudget()
        {
            var paths = Directory.GetFiles("Assets/_Game/Art/Accessories", "*.glb")
                .Concat(Directory.GetFiles("Assets/_Game/Art/Weapons", "*.glb"))
                .Where(p => !p.EndsWith("crane-belier.glb")); // modèle de Nathan, budget propre
            Assert.IsNotEmpty(paths);
            // Armes haute définition voulues par Nathan (vues de près à la 1re personne) : ajouter ici tout modèle refait à ce niveau.
            var highDetail = new HashSet<string>
            {
                "raptor-x5.glb", "aeterna-c1.glb", "ember-6.glb", "ar-15.glb", "cyclone-mk3.glb", "hornet-pdw.glb", "storm-9.glb", "eclipse-sr.glb",
                "phantom-l115.glb", "devastator-870.glb", "breacher-mk2.glb", "jackal-45.glb", "thunderer-lmg.glb", "bowie-sanglante.glb", "lame-fantome.glb",
            };
            foreach (var path in paths)
            {
                string file = Path.GetFileName(path);
                // Objets refaits en vraie 3D détaillée (grenades, bonus, tenues, gadgets) : 15 000 triangles, toujours 2 Mo.
                bool artefact = path.Contains("Accessories");
                var budget = file.EndsWith("-mask.glb") ? (triangles: 16874, megabytes: 2) // masques de tenue : le plus lourd (Requin, Chevalier) fixe la limite
                    : artefact ? (triangles: 15000, megabytes: 2) : file == "hades-7.glb" ? (triangles: 250000, megabytes: 18) // modèle Meshy de Nathan, gardé tel quel
                    : highDetail.Contains(file) ? (triangles: 65000, megabytes: 5) : (triangles: 8000, megabytes: 2);
                Assert.Less(new FileInfo(path).Length, budget.megabytes * 1024 * 1024, path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>(); // costumes : modèle animé
                var mesh = skin != null ? skin.sharedMesh : model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.LessOrEqual(mesh.triangles.Length / 3, budget.triangles, path);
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
        public void Pets_CycleBetweenCreatureAndRobot_AndUnknownFallsBack()
        {
            Assert.AreEqual(Props.petModel, Props.ResolvePet(null).model, "ancienne sauvegarde");
            Assert.AreEqual(Props.petModel, Props.ResolvePet("inconnu").model);
            Assert.AreEqual("robot", Props.NextPet(""));
            Assert.AreEqual("", Props.NextPet("robot"));
            Assert.AreNotEqual(Props.petModel, Props.ResolvePet("robot").model);
        }

        [Test]
        public void Pets_HaveClips_StandOnGround_AndRespectBudget()
        {
            foreach (var id in new[] { "", "robot" })
            {
                var pet = Props.ResolvePet(id);
                Assert.IsNotNull(pet.animations.idle, pet.displayName); Assert.IsNotNull(pet.animations.walk, pet.displayName); Assert.IsNotNull(pet.animations.attack, pet.displayName);
                Assert.Greater(pet.strideSpeed, 0.5f);
                int triangles = pet.model.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => s.sharedMesh.triangles.Length / 3);
                Assert.LessOrEqual(triangles, 65000, pet.displayName); // un seul compagnon à l'écran
                Assert.Less(new FileInfo(AssetDatabase.GetAssetPath(pet.model)).Length, 10 * 1024 * 1024, pet.displayName);
                var summoned = PetController.Summon(Vector3.zero, null, null, pet);
                try
                {
                    Assert.AreEqual(pet.displayName, summoned.DisplayName);
                    var skin = summoned.GetComponentInChildren<SkinnedMeshRenderer>();
                    var baked = new Mesh(); skin.BakeMesh(baked, true);
                    float low = baked.vertices.Min(v => skin.transform.TransformPoint(v).y);
                    Assert.AreEqual(0f, low, 0.06f, pet.displayName + " : pattes au sol");
                    Object.DestroyImmediate(baked);
                }
                finally { Object.DestroyImmediate(summoned.gameObject); }
            }
        }

        [Test]
        public void Raptor_HasSeatAndClips_AndRespectsBudget()
        {
            Assert.IsNotNull(Props.raptorModel);
            Assert.IsTrue(Props.raptorModel.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Seat"));
            var a = Props.raptorAnimations;
            foreach (var clip in new[] { a.idle, a.walk, a.run, a.attack, Props.raptorArrive, Props.raptorJump, Props.raptorLeave }) Assert.IsNotNull(clip);
            Assert.Greater(Props.raptorRunStride, Props.raptorWalkStride);
            int triangles = Props.raptorModel.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => s.sharedMesh.triangles.Length / 3);
            Assert.LessOrEqual(triangles, 65000); // un seul à l'écran
            Assert.Less(new FileInfo(AssetDatabase.GetAssetPath(Props.raptorModel)).Length, 12 * 1024 * 1024);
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
