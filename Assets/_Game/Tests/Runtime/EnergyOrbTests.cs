#if UNITY_EDITOR
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    /// Orbe de l'Aeterna C1 : objet séparé, centré, qui tourne sur l'axe du canon et s'emballe après un tir.
    public class EnergyOrbTests
    {
        static GameObject Aeterna => AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Game/Data/Weapons/aeterna.asset").modelPrefab;

        [Test]
        public void Orb_IsASeparateSphere_CenteredOnItsPivot()
        {
            var orbs = Aeterna.GetComponentsInChildren<EnergyOrb>(true);
            Assert.AreEqual(1, orbs.Length, "une orbe animée sur l'arme du jeu");
            var bounds = orbs[0].GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.Less(bounds.center.magnitude, 0.001f, "pivot au centre de la sphère");
            Assert.AreEqual(bounds.size.x, bounds.size.z, 0.002f, "vraie sphère");
            Assert.AreEqual("Game/EnergyOrb", orbs[0].GetComponent<Renderer>().sharedMaterial.shader.name);
            Assert.IsNotNull(orbs[0].GetComponent<Renderer>().sharedMaterial.GetTexture("_Veins"), "texture d'éclairs");
        }

        [Test]
        public void Orb_TurnsAroundTheBarrel_WithoutMoving_AndFasterAfterAShot()
        {
            var weapon = Object.Instantiate(Aeterna);
            try
            {
                var orb = weapon.GetComponentInChildren<EnergyOrb>();
                Vector3 position = orb.transform.position, axis = orb.transform.forward;
                float Turn(float seconds)
                {
                    var before = orb.transform.localRotation;
                    orb.Tick(seconds);
                    return Quaternion.Angle(before, orb.transform.localRotation);
                }
                float calm = Turn(0.1f);
                Assert.AreEqual(EnergyOrb.DegreesPerSecond * 0.1f, calm, 0.05f);
                orb.Boost();
                Assert.Greater(Turn(0.1f), calm * 3f, "accélère au tir");
                for (int i = 0; i < 20; i++) orb.Tick(0.05f);
                Assert.AreEqual(calm, Turn(0.1f), 0.05f, "revient au calme");
                Assert.Less(Vector3.Distance(position, orb.transform.position), 1e-5f, "l'orbe reste dans ses attaches");
                Assert.Less(Vector3.Angle(axis, orb.transform.forward), 0.1f, "pôles cachés par les attaches");
            }
            finally { Object.DestroyImmediate(weapon); }
        }
    }
}
#endif
