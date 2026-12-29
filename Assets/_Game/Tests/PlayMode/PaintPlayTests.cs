#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Couleur principale : la bonne zone change, le reste non, et la couleur suit le joueur de la boutique à la partie.
    public class PaintPlayTests
    {
        static GameDatabase Db => UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [SetUp] public void Prepare() { Time.timeScale = 1f; DevMode.Exit(); }

        [TearDown]
        public void Clean()
        {
            DevMode.Exit(); Time.timeScale = 1f;
            if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride);
        }

        static IEnumerator Load(string scene, SaveData save)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
        }

        static SaveData Painted()
        {
            var save = new SaveData { money = 1000, selectedCharacterId = "perso:robot", selectedWeapon = "raptor" };
            save.ownedCharacters.Add("perso:robot"); save.ownedWeapons.Add("raptor");
            save.ownedPaints["perso:robot"] = new System.Collections.Generic.List<string> { "red" };
            save.ownedPaints["raptor"] = new System.Collections.Generic.List<string> { "blue" };
            save.selectedPaints["perso:robot"] = "red"; save.selectedPaints["raptor"] = "blue";
            return save;
        }

        static Color32[] Pixels(Texture source, bool linear = false)
        {
            var rt = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(512, 512, TextureFormat.RGBA32, false, linear);
            copy.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); copy.Apply();
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
            var pixels = copy.GetPixels32(); Object.Destroy(copy);
            return pixels;
        }

        static Texture BaseOf(GameObject root, string target)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    var t = ModelPainter.BaseTexture(m);
                    if (t is RenderTexture || Db.paintLibrary.Find(target, t) != null) return t;
                }
            return null;
        }

        [UnityTest]
        public IEnumerator EveryModel_ChangesOnlyInsideItsMask([Values("#1f5fd6", "#f0f1f3", "#17181c")] string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var wanted);
            var db = Db;
            foreach (var zone in db.paintLibrary.zones)
            {
                var data = db.weapons.FirstOrDefault(w => w.id == zone.target);
                var hero = db.characters.FirstOrDefault(c => c.id == zone.target);
                var models = data != null ? new[] { data.modelPrefab, data.worldModelPrefab } : hero != null ? new[] { hero.modelPrefab, hero.headModel, hero.maskedHeadModel }
                    : new[] { db.accessories.First(x => x.id == zone.target).modelPrefab };
                var go = Object.Instantiate(models.First(m => m != null && BaseOf(m, zone.target) == zone.baseMap));
                var shared = go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).ToArray();
                ModelPainter.Paint(go, db.paintLibrary, zone.target, hex);
                var painted = go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Select(ModelPainter.BaseTexture).OfType<RenderTexture>().First();

                Color32[] before = Pixels(zone.baseMap), after = Pixels(painted), mask = Pixels(Resources.Load<Texture2D>(PaintLibrary.MaskFolder + zone.mask), true);
                int inside = 0, outside = 0, spilled = 0; float r = 0, g = 0, b = 0;
                for (int i = 0; i < mask.Length; i++)
                {
                    int change = Mathf.Max(Mathf.Abs(before[i].r - after[i].r), Mathf.Abs(before[i].g - after[i].g), Mathf.Abs(before[i].b - after[i].b));
                    if (mask[i].r < 3) { outside++; if (change > 12) spilled++; }
                    else if (mask[i].r > 250) { inside++; r += after[i].r; g += after[i].g; b += after[i].b; }
                }
                Assert.Greater(inside, 500, zone.mask);
                Assert.Less(spilled, Mathf.Max(20, outside / 200), zone.mask + " : le reste du modèle a bougé");
                var mean = new Color(r / inside / 255f, g / inside / 255f, b / inside / 255f);
                Assert.Less(Mathf.Abs(mean.r - wanted.r) + Mathf.Abs(mean.g - wanted.g) + Mathf.Abs(mean.b - wanted.b), 0.75f, $"{zone.mask} : {mean} au lieu de {wanted}");

                ModelPainter.Paint(go, db.paintLibrary, zone.target, null);
                CollectionAssert.AreEqual(shared, go.GetComponentsInChildren<Renderer>().SelectMany(x => x.sharedMaterials).ToArray(), zone.mask + " : origine non rendue");
                Object.Destroy(go);
                yield return null;
            }
            Assert.AreEqual(0, ModelPainter.CoatCount, "textures peintes non libérées");
        }

        [UnityTest]
        public IEnumerator InGame_BodyWeaponAndViewmodelArePainted_EnemiesAreNot()
        {
            yield return Load("Slice", Painted());
            var avatar = Object.FindAnyObjectByType<PlayerAvatar>();
            var view = avatar.GetComponent<PlayerViewController>();
            var waves = Object.FindAnyObjectByType<WaveManager>(); waves.StopWaves();
            StringAssert.Contains("robot #cf1f26", BaseOf(avatar.VisualRoot.gameObject, "perso:robot").name);
            StringAssert.Contains("raptor-x5 #1f5fd6", BaseOf(avatar.Holder.Weapon, "raptor").name);
            StringAssert.Contains("raptor-x5 #1f5fd6", BaseOf(view.viewmodel.gameObject, "raptor").name);
            Assert.AreEqual(2, ModelPainter.CoatCount, "l'arme en main et l'arme vue de l'extérieur partagent la même texture");

            var data = Object.Instantiate(Db.enemies.First(e => e.id == "shooter"));
            data.weapon = Db.weapons.First(w => w.id == "raptor");
            var enemy = waves.SpawnExtra(data, avatar.transform.position + avatar.transform.right * 3f);
            Assert.IsInstanceOf<Texture2D>(BaseOf(enemy.gameObject, "raptor"), "l'arme des ennemis garde sa couleur");

            view.HoldWeapon(Db.weapons.First(w => w.id == "default"));
            Assert.IsInstanceOf<Texture2D>(BaseOf(view.viewmodel.gameObject, "default"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Costume_KeepsItsLook_AndTheHeroHeadIsPainted()
        {
            var save = Painted();
            save.ownedAccessories.Add("cost:bone"); save.equipped["costume"] = "cost:bone";
            yield return Load("Slice", save);
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var root = Object.FindAnyObjectByType<PlayerAvatar>().VisualRoot;
            var head = root.GetComponentsInChildren<Transform>().First(t => t.name == SuitedModel.HeadName).gameObject;
            StringAssert.Contains("robot-head", BaseOf(head, "perso:robot").name);
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                Assert.IsNotInstanceOf<RenderTexture>(ModelPainter.BaseTexture(skin.sharedMaterial), "costume repeint");
        }

        static void Click(VisualElement target)
        {
            Assert.IsNotNull(target);
            Vector2 at = target.worldBound.center;
            var hit = target.panel.Pick(at);
            Assert.IsTrue(hit == target || target.Contains(hit), $"{target.name} recouvert par {hit?.name}");
            var tree = target.panel.visualTree;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(up);
        }

        [UnityTest]
        public IEnumerator Shop_TryBuyEquip_AndLobbyFollows()
        {
            var start = new SaveData { money = 500, selectedCharacterId = "perso:robot", selectedWeapon = "raptor" };
            start.ownedCharacters.Add("perso:robot"); start.ownedWeapons.Add("raptor");
            yield return Load("Home", start);
            var home = Object.FindAnyObjectByType<HomeController>();
            var stage = Object.FindAnyObjectByType<LobbyCharacterStage>().gameObject;
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            home.OpenPanel("shop");
            yield return new WaitForSeconds(0.4f);
            var showcase = GameObject.Find("ShopShowcase");
            var bar = root.Q("shop-paint");
            Assert.AreEqual(11, bar.Query(className: "paint-cell").ToList().Count);
            Assert.GreaterOrEqual(bar.Q("paint-pink").worldBound.width, 79f, "pastille trop petite pour un doigt");

            Click(bar.Q("paint-green")); yield return null;
            StringAssert.Contains("#2c9a3f", BaseOf(showcase, "raptor").name, "essai immédiat");
            Assert.AreEqual(500, meta.Data.money, "essayer est gratuit");
            Click(bar.Q("paint-action")); yield return null;
            Assert.AreEqual(500 - Db.economyConfig.weaponPaintPrice, meta.Data.money);
            Assert.AreEqual(meta.Data.money.ToString(), root.Q<Label>("shop-credits").text);
            Click(bar.Q("paint-action")); yield return null;
            Assert.AreEqual("green", ShopRules.PaintOf(meta.Data, "raptor"));

            Click(root.Q("shop-tab-player")); yield return new WaitForSeconds(0.3f);
            bar = root.Q("shop-cpaint");
            Click(bar.Q("paint-purple")); yield return null;
            StringAssert.Contains("#7a35d1", BaseOf(stage, "perso:robot").name);
            Click(root.Q("shop-close")); yield return null; yield return null;
            Assert.IsInstanceOf<Texture2D>(BaseOf(stage, "perso:robot"), "couleur seulement essayée : retirée en sortant");

            home.OpenPanel("shop"); yield return new WaitForSeconds(0.3f);
            Click(bar.Q("paint-purple")); yield return null;
            Click(bar.Q("paint-action")); yield return null;
            Click(bar.Q("paint-action")); yield return null;
            Click(root.Q("shop-close")); yield return null; yield return null;
            StringAssert.Contains("#7a35d1", BaseOf(stage, "perso:robot").name, "l'accueil montre la couleur portée");
            var disk = SaveMigration.FromJson(File.ReadAllText(MetaProgress.PathOverride));
            Assert.AreEqual("purple", ShopRules.PaintOf(disk, "perso:robot"));
            Assert.AreEqual("green", ShopRules.PaintOf(disk, "raptor"));

            home.OpenPanel("shop"); yield return new WaitForSeconds(0.3f);
            Click(bar.Q("paint-original")); yield return null;
            Click(bar.Q("paint-action")); yield return null;
            Assert.IsInstanceOf<Texture2D>(BaseOf(stage, "perso:robot"), "retour à l'origine");
            Assert.AreEqual("", ShopRules.PaintOf(meta.Data, "perso:robot"));
        }

        [UnityTest]
        public IEnumerator DevMode_UnlocksEveryPaint_WithoutTouchingTheSave()
        {
            yield return Load("Home", new SaveData());
            string before = File.ReadAllText(MetaProgress.PathOverride);
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            DevMode.Enter(Db); meta.LoadOrCreate();
            foreach (var id in Db.weapons.Select(w => w.id).Concat(Db.characters.Select(c => c.id)))
                foreach (var p in Db.economyConfig.paints) Assert.IsTrue(ShopRules.EquipPaint(meta.Data, id, p.id), id + " " + p.id);
            meta.Persist();
            Assert.AreEqual(before, File.ReadAllText(MetaProgress.PathOverride));
        }
    }
}
#endif
