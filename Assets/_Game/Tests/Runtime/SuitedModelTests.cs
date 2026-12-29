using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class SuitedModelTests
    {
        static readonly string[] Heroes = { "blue-soldier", "robot", "titane", "croa" };
        static readonly string[] Suits = { "insect-viber-suit", "skeleton-ram-suit", "akemi-suit", "lion-suit", "requin-suit", "tele-suit", "chevalier-suit", "camo-suit", "abysse-suit", "garde-suit", "sentinel-suit",
            "dino-suit", "insecte-suit", "squelette-suit", "orbita-suit" };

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

        static bool Hidden(Transform t) => System.Array.TrueForAll(t.GetComponentsInChildren<Renderer>(true), r => !r.enabled);
        static Transform Named(GameObject go, string name) => System.Array.Find(go.GetComponentsInChildren<Transform>(true), t => t.name == name);

        /// Masque fermé : plus de tête dessous. Masque ouvert : la tête reste, sans queue de cheval pour Titane.
        [Test]
        public void Mask_HidesTheHeroHead_OnlyWhenItIsClosed()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var suit = System.Array.Find(db.accessories, a => a.id == "cost:lion");
            foreach (var hero in db.characters)
                foreach (var mask in System.Array.FindAll(db.accessories, a => a.accessoryType == AccessoryType.Helmet && a.modelPrefab != null))
                {
                    var worn = SuitedModel.Spawn(hero.modelPrefab, hero, suit, null);
                    var bare = SuitedModel.Spawn(hero.modelPrefab, hero, null, null);
                    try
                    {
                        string label = hero.id + " / " + mask.id;
                        SuitedModel.AttachMask(worn.transform, mask, hero);
                        var onBody = SuitedModel.AttachMask(bare.transform, mask, hero);
                        bool other = !mask.coversHead && hero.maskedHeadModel != null;
                        Assert.AreEqual(mask.coversHead || other, Hidden(Named(worn, SuitedModel.HeadName)), label);
                        Assert.AreEqual(other, Named(worn, SuitedModel.MaskedHeadName) != null, label);
                        Assert.AreEqual(mask.coversHead ? MaskedHead.CoveredScale : MaskedHead.Scale, onBody.GetComponent<MaskedHead>().headScale, label);
                        // Le masque garde la même taille une fois la tête réduite.
                        float expected = HeadAccessory.Attach(bare.transform, mask.modelPrefab, mask.fitScale, mask.fitOffset).transform.localScale.x * MaskedHead.Scale;
                        Assert.AreEqual(expected, onBody.transform.localScale.x * onBody.GetComponent<MaskedHead>().headScale, 1e-3f, label);
                    }
                    finally { Object.DestroyImmediate(worn); Object.DestroyImmediate(bare); }
                }
            Assert.IsTrue(System.Array.Exists(db.characters, c => c.id == "perso:titane" && c.maskedHeadModel != null));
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

        /// Tête trop baissée ou trop tournée par l'animation : ramenée dans ce que permet un col. Scaphandre complet : tête fixe.
        [Test]
        public void Suit_LimitsTheHead_AndTheDivingHelmetStaysLocked()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            AccessoryData Item(string id) => System.Array.Find(db.accessories, a => a.id == id);
            var hero = System.Array.Find(db.characters, c => c.id == "perso:croa");
            foreach (var (suit, mask, tilt, turn) in new[] { ("cost:camo", "helm:none", SuitFit.MaxTilt, SuitFit.MaxTurn), ("cost:abysse", "helm:lion", SuitFit.MaxTilt, SuitFit.MaxTurn), ("cost:abysse", "helm:abysse", 0f, 0f) })
            {
                var go = SuitedModel.Spawn(hero.modelPrefab, hero, Item(suit), null);
                try
                {
                    SuitedModel.AttachMask(go.transform, Item(mask), hero);
                    var fit = go.GetComponent<SuitFit>();
                    var head = Named(go, "Head");
                    fit.Apply(); // pose de repos : tête droite
                    var rest = head.rotation;
                    head.rotation = Quaternion.Euler(0f, 50f, 0f) * Quaternion.Euler(30f, 0f, 0f) * rest;
                    fit.Apply();
                    var moved = head.rotation * Quaternion.Inverse(rest);
                    Assert.AreEqual(tilt, Vector3.Angle(Vector3.up, moved * Vector3.up), 0.5f, suit + mask);
                    Assert.AreEqual(turn, Mathf.Abs(Mathf.DeltaAngle(0f, (Quaternion.FromToRotation(moved * Vector3.up, Vector3.up) * moved).eulerAngles.y)), 0.5f, suit + mask);
                }
                finally { Object.DestroyImmediate(go); }
            }
            var bare = SuitedModel.Spawn(hero.modelPrefab, hero, null, null);
            Assert.IsNull(bare.GetComponent<SuitFit>(), "héros nu : animation intacte");
            Object.DestroyImmediate(bare);
        }

        /// Scaphandre : gants fermés posés exactement sur l'arme, au repos comme en visée. Les autres tenues gardent la prise commune.
        [Test, Combinatorial]
        public void DivingSuit_HoldsTheWeaponWithBothHands([ValueSource(nameof(Heroes))] string hero, [Values("pistol", "rifle")] string kind, [Values(0f, 1f)] float aim)
        {
            var (character, costume) = Pair(Load($"Characters/Heads/{hero}-head"), Load("Suits/abysse-suit"));
            costume.rigidNeck = true;
            var go = SuitedModel.Spawn(Load($"Characters/{hero}"), character, costume, null);
            var mount = new GameObject("mount").transform;
            try
            {
                float Bone(string a, string b) => Vector3.Distance(Named(go, a).position, Named(go, b).position);
                var hold = GripHold.Find(go.transform, Bone("RightArm", "RightForeArm") + Bone("RightForeArm", "RightHand"));
                Assert.IsNotNull(hold, "repères de prise absents");
                hold.Apply(mount, kind == "pistol", aim, Vector3.forward, Vector3.up, () => new Vector3(0f, 1.4f, 30f), 0.01f, 0.2f, 0f);
                Assert.Less(Vector3.Distance(Named(go, GripHold.RightName).position, mount.position), 0.005f, "main droite hors de la poignée");
                var left = mount.InverseTransformPoint(Named(go, GripHold.LeftName).position);
                var expected = kind == "pistol" ? new Vector3(-0.05f, -0.052f, 0.004f) : new Vector3(0f, 0.01f, 0.2f);
                Assert.Less(Vector3.Distance(left, expected), 0.01f, "main gauche hors de l'arme");
                if (aim > 0f) Assert.Less(Vector3.Angle(mount.forward, Vector3.forward), 3f, "canon hors de la cible");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(mount.gameObject); }
        }

        [Test]
        public void OnlyTheDivingSuit_UsesTheGripHold([ValueSource(nameof(Suits))] string suit)
        {
            var (character, costume) = Pair(Load("Characters/Heads/croa-head"), Load($"Suits/{suit}"));
            var go = SuitedModel.Spawn(Load("Characters/croa"), character, costume, null);
            Assert.AreEqual(suit == "abysse-suit", GripHold.Find(go.transform, 0.45f) != null, suit);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ReloadPath_LeavesTheWeaponAndComesBack()
        {
            Vector3 support = Vector3.forward, magazine = Vector3.zero, belt = Vector3.down;
            Assert.AreEqual(support, GripHold.ReloadPath(support, magazine, belt, 0f));
            Assert.Less(Vector3.Distance(magazine, GripHold.ReloadPath(support, magazine, belt, 0.18f)), 0.01f);
            Assert.Less(Vector3.Distance(belt, GripHold.ReloadPath(support, magazine, belt, 0.45f)), 0.01f);
            Assert.Less(Vector3.Distance(support, GripHold.ReloadPath(support, magazine, belt, 1f)), 0.001f);
        }

        [Test]
        public void Viewmodel_LongWeaponMovesForward_ShortOneStays()
        {
            Assert.AreEqual(0f, ViewmodelController.ForwardShift(0.05f));
            Assert.Greater(ViewmodelController.ForwardShift(0.6f), 0.3f);
        }
    }
}
