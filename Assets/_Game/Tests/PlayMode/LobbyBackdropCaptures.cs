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
    /// À lancer à la main : photos des fonds par carte, assemblées par tools/backdrop_sheet.py en fonds-par-carte.jpg.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.LobbyBackdropCaptures → tools/work/cap/fonds/*.png
    [Explicit]
    public class LobbyBackdropCaptures
    {
        const string Out = "tools/work/cap/fonds";
        static IEnumerator Load(string scene, SaveData save)
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out);
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
        }

        static SaveData Save(string map)
        {
            var save = new SaveData { money = 1240, selectedCharacterId = "perso:robot", selectedWeapon = "aeterna" };
            save.ownedCharacters.Add("perso:robot"); save.ownedWeapons.Add("aeterna");
            save.settings.mapId = map;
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
        public IEnumerator Home([Values("utopia", "orion", "urban")] string map, [Values(1920, 2400)] int width)
        {
            yield return Load("Home", Save(map));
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
                Write(a, width, 1080, $"{map}-{width}-{name}");
            }
            root.Q("lobby").style.display = DisplayStyle.None; // le décor et le personnage seuls
            yield return Shot("accueil");
            home.OpenPanel("shop");
            yield return new WaitForSeconds(0.5f);
            yield return Shot("boutique");
            Camera.main.targetTexture = null;
        }
    }
}
#endif
