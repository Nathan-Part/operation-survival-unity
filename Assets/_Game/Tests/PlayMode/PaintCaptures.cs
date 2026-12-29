#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : photos des couleurs, assemblées par tools/paint_sheet.py en couleurs-boutique.jpg.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PaintCaptures → tools/work/cap/couleurs/*.png
    [Explicit]
    public class PaintCaptures
    {
        const string Out = "tools/work/cap/couleurs";
        static readonly string[] Colors = { "", "red", "yellow", "black" };
        static GameDatabase Db => UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        static IEnumerator Load(string scene, SaveData save)
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out);
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
        }

        static SaveData Save(string paint)
        {
            var save = new SaveData { money = 1240, selectedCharacterId = "perso:robot", selectedWeapon = "aeterna" };
            save.ownedCharacters.Add("perso:robot"); save.ownedWeapons.Add("aeterna"); save.ownedWeapons.Add("raptor");
            foreach (var id in new[] { "perso:robot", "aeterna", "raptor" })
            {
                save.ownedPaints[id] = new System.Collections.Generic.List<string> { "red", "yellow", "black" };
                save.selectedPaints[id] = paint;
            }
            return save;
        }

        static Color[] Read(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            var pixels = tex.GetPixels(); Object.Destroy(tex);
            return pixels;
        }

        static void Write(Color[] pixels, int w, int h, string name)
        {
            for (int i = 0; i < pixels.Length; i++) pixels[i].a = 1f;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(pixels); tex.Apply();
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Shop([Values(1920, 2400)] int width)
        {
            yield return Load("Home", Save(""));
            var document = Object.FindAnyObjectByType<UIDocument>();
            var ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            var home = Object.FindAnyObjectByType<HomeController>();
            yield return new WaitForSeconds(0.6f);

            IEnumerator Shot(string name)
            {
                yield return null;
                Color[] a = Read(world), b = Read(ui);
                for (int i = 0; i < a.Length; i++) a[i] = b[i] + a[i] * (1f - b[i].a);
                Write(a, width, 1080, $"boutique-{width}-{name}");
            }
            void Click(VisualElement target)
            {
                Vector2 at = target.worldBound.center;
                var tree = target.panel.visualTree;
                using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(down);
                using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(up);
            }

            home.OpenPanel("shop");
            yield return new WaitForSeconds(0.5f);
            Click(root.Q("shop-paint").Q("paint-red"));
            yield return Shot("arme-rouge");
            Click(root.Q("shop-ameliorer"));
            yield return new WaitForSeconds(0.2f);
            yield return Shot("arme-ameliorer");
            Click(root.Q("shop-tab-player"));
            yield return new WaitForSeconds(1f);
            yield return Shot("perso-origine");
            Click(root.Q("shop-cpaint").Q("paint-pink"));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("perso-rose");
            Camera.main.targetTexture = null;
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Game()
        {
            foreach (var paint in Colors)
            {
                string label = paint == "" ? "origine" : paint;
                yield return Load("Utopia", Save(paint));
                Object.FindAnyObjectByType<WaveManager>().StopWaves();
                var avatar = Object.FindAnyObjectByType<PlayerAvatar>();
                var view = avatar.GetComponent<PlayerViewController>();
                view.SetMode(ViewMode.First);
                yield return new WaitForSeconds(0.6f);
                Photo(Camera.main, 1600, 900, "vue1-aeterna-" + label);
                view.HoldWeapon(Db.weapons.First(w => w.id == "raptor"));
                yield return new WaitForSeconds(0.3f);
                Photo(Camera.main, 1600, 900, "vue1-raptor-" + label);
                view.SetMode(ViewMode.Third);
                yield return new WaitForSeconds(0.5f);
                var cam = new GameObject("Photo").AddComponent<Camera>();
                cam.CopyFrom(Camera.main); cam.enabled = false; cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f;
                var center = avatar.transform.position + Vector3.up * 0.95f;
                cam.transform.position = center + avatar.transform.rotation * new Vector3(1.4f, 0.25f, 3.6f);
                cam.transform.LookAt(center);
                Photo(cam, 900, 1200, "perso-" + label);
            }
        }

        static void Photo(Camera cam, int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var previous = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = previous;
            Write(Read(rt), w, h, name);
            Object.Destroy(rt);
        }
    }
}
#endif
