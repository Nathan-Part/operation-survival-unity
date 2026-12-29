using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class HeadAccessoryTests
    {
        const string MaskPath = "Assets/_Game/Art/Accessories/crane-belier.glb";
        static readonly string[] Heroes = { "blue-soldier", "robot", "titane", "croa" };

        [Test]
        public void ComputeFit_ScalesWithHeadSize()
        {
            var small = HeadAccessory.ComputeFit(Vector3.zero, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 0.13f));
            var big = HeadAccessory.ComputeFit(Vector3.zero, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0f, 0.26f));
            Assert.AreEqual(2f, big.Scale / small.Scale, 1e-4f);
            Assert.AreEqual(2f, big.Center.y / small.Center.y, 1e-4f);
            Assert.Greater(small.Center.y, 0f);
        }

        [Test]
        public void Attach_NoHeadOrNoModel_ReturnsNullWithoutThrowing()
        {
            var go = new GameObject("NoRig");
            try
            {
                Assert.IsNull(HeadAccessory.Attach(go.transform, null));
                Assert.IsNull(HeadAccessory.Attach(go.transform, go));
                Assert.IsNull(HeadAccessory.Attach(null, go));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCaseSource(nameof(Heroes))]
        public void Mask_SitsUprightOnHeadAndCoversSkull(string hero)
        {
            var visual = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Characters/{hero}.glb"));
            try
            {
                var mask = HeadAccessory.Attach(visual.transform, AssetDatabase.LoadAssetAtPath<GameObject>(MaskPath));
                Assert.IsNotNull(mask, "masque non attaché");
                Assert.AreEqual("Head", mask.transform.parent.name);

                var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
                Transform Bone(string n) => System.Array.Find(skin.bones, b => b.name == n);
                float skull = Vector3.Distance(Bone("Head").position, Bone("head_end").position);
                Assert.That(mask.transform.lossyScale.x, Is.InRange(0.8f, 1.25f), "échelle monde du masque hors gabarit");
                Assert.Less(Vector3.Distance(mask.transform.position, Bone("Head").position), skull);

                // Le sommet du crâne et l'avant du visage doivent être dans le volume du masque.
                var bounds = new Bounds(); bool first = true;
                foreach (var f in mask.GetComponentsInChildren<MeshFilter>())
                    foreach (var corner in new[] { f.sharedMesh.bounds.min, f.sharedMesh.bounds.max })
                    {
                        var p = mask.transform.InverseTransformPoint(f.transform.TransformPoint(corner));
                        if (first) { bounds = new Bounds(p, Vector3.zero); first = false; } else bounds.Encapsulate(p);
                    }
                Assert.IsTrue(bounds.Contains(mask.transform.InverseTransformPoint(Bone("head_end").position)), "le crâne dépasse");
                Assert.IsTrue(bounds.Contains(mask.transform.InverseTransformPoint(Bone("headfront").position)), "le visage dépasse");
            }
            finally { Object.DestroyImmediate(visual); }
        }

        [Test]
        public void Mask_FollowsHeadBone()
        {
            var visual = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Characters/titane.glb"));
            try
            {
                var mask = HeadAccessory.Attach(visual.transform, AssetDatabase.LoadAssetAtPath<GameObject>(MaskPath)).transform;
                var head = mask.parent;
                Vector3 local = head.InverseTransformPoint(mask.position), before = mask.position;
                head.Rotate(0f, 40f, 25f);
                Assert.Greater(Vector3.Distance(before, mask.position), 1e-3f);
                Assert.Less(Vector3.Distance(local, head.InverseTransformPoint(mask.position)), 1e-2f);
            }
            finally { Object.DestroyImmediate(visual); }
        }

        [Test]
        public void PlayerAvatar_AttachesHelmetOnlyWhenItHasAModel()
        {
            var go = new GameObject("Avatar");
            var bare = ScriptableObject.CreateInstance<AccessoryData>();
            var ram = ScriptableObject.CreateInstance<AccessoryData>();
            ram.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MaskPath);
            try
            {
                var avatar = go.AddComponent<PlayerAvatar>();
                avatar.Init(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Characters/robot.glb"), null, null, null);
                Assert.IsNull(avatar.AttachHelmet(null));
                Assert.IsNull(avatar.AttachHelmet(bare));
                Assert.IsNotNull(avatar.AttachHelmet(ram));
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(bare); Object.DestroyImmediate(ram); }
        }
    }
}
