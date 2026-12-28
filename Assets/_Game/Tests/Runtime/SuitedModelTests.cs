using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class SuitedModelTests
    {
        static readonly string[] Heroes = { "blue-soldier", "guard", "robot" };
        static readonly string[] Suits = { "insect-viber-suit", "skeleton-ram-suit" };

        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/{path}.glb");

        static (CharacterData, AccessoryData) Pair(GameObject head, GameObject suit)
        {
            var c = ScriptableObject.CreateInstance<CharacterData>(); c.headModel = head;
            var a = ScriptableObject.CreateInstance<AccessoryData>(); a.modelPrefab = suit; a.accessoryType = AccessoryType.Costume;
            return (c, a);
        }

        [Test, Combinatorial]
        public void Spawn_ReplacesBodyAndKeepsHeroHead([ValueSource(nameof(Heroes))] string hero, [ValueSource(nameof(Suits))] string suit)
        {
            var (character, costume) = Pair(Load($"Characters/Heads/{hero}-head"), Load($"Suits/{suit}"));
            var go = SuitedModel.Spawn(Load($"Characters/{hero}"), character, costume, null);
            try
            {
                StringAssert.StartsWith(suit, go.name);
                var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var headBone = System.Array.Find(skin.bones, b => b.name == "Head");
                var head = headBone.Find(SuitedModel.HeadName);
                Assert.IsNotNull(head, "tête du héros absente");
                Assert.That(head.lossyScale.x, Is.InRange(0.8f, 1.25f), "tête hors gabarit");
                Assert.IsNotNull(PlayerAvatar.FindHandBone(go.transform), "main droite absente : arme non tenue");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Spawn_WithoutSuitOrHeadModel_KeepsHero()
        {
            var hero = Load("Characters/robot");
            foreach (var (c, a) in new[] { Pair(null, Load("Suits/insect-viber-suit")), Pair(Load("Characters/Heads/robot-head"), null) })
            {
                var go = SuitedModel.Spawn(hero, c, a, null);
                StringAssert.StartsWith("robot", go.name);
                Object.DestroyImmediate(go);
            }
            Assert.IsNull(SuitedModel.Spawn(null, null, null, null));
        }

        [Test]
        public void Viewmodel_LongWeaponMovesForward_ShortOneStays()
        {
            Assert.AreEqual(0f, ViewmodelController.ForwardShift(0.05f));
            Assert.Greater(ViewmodelController.ForwardShift(0.6f), 0.3f);
        }
    }
}
