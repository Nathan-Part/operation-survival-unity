#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : photos de l'accueil complet, assemblées par tools/home_sheet.py en accueil-nouveau.jpg.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.HomeHubCaptures → tools/work/cap/accueil/*.png
    [Explicit]
    public class HomeHubCaptures
    {
        const string Out = "tools/work/cap/accueil";

        static Color[] Read(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            var pixels = tex.GetPixels(); Object.Destroy(tex);
            return pixels;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Home([Values("utopia-1920-aeterna-blue-soldier", "utopia-2400-raptor-robot", "orion-1920-ember-robot", "urban-1920-raptor-titane", "utopia-1920-default-blue-soldier-ecrans")] string shot)
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out);
            var part = shot.Split('-');
            int width = int.Parse(part[1]);
            string character = part[3] == "blue" ? "perso:blue-soldier" : "perso:" + part[3];
            var save = new SaveData { money = 1240, selectedCharacterId = character, selectedWeapon = part[2], bestWave = 7, bestCombo = 23 };
            foreach (var c in new[] { "perso:robot", "perso:titane" }) save.ownedCharacters.Add(c);
            foreach (var w in new[] { "aeterna", "raptor", "ember" }) save.ownedWeapons.Add(w);
            save.settings.mapId = part[0];
            save.leaderboard.Add(new LeaderboardEntry { score = 15300, wave = 7, kills = 88, headshots = 20, accuracy = 0.42f, date = "2026-12-01" });
            HomeSeen.Forget();
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;

            var document = Object.FindAnyObjectByType<UIDocument>();
            var ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            var dev = root.Q("dev-button");
            if (dev != null) dev.style.display = DisplayStyle.None; // absent de la version publiée
            var home = Object.FindAnyObjectByType<HomeController>();
            yield return new WaitForSeconds(1f);

            IEnumerator Shot(string name)
            {
                yield return null; yield return null;
                Color[] a = Read(world), b = Read(ui);
                for (int i = 0; i < a.Length; i++) { a[i] = b[i] + a[i] * (1f - b[i].a); a[i].a = 1f; }
                var tex = new Texture2D(width, 1080, TextureFormat.RGB24, false);
                tex.SetPixels(a); tex.Apply();
                File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
            }
            if (!shot.EndsWith("ecrans")) yield return Shot(shot);
            else
                foreach (var panel in new[] { "quests", "achievements", "scores" })
                {
                    home.OpenPanel(panel);
                    yield return Shot("ecran-" + panel);
                    home.CloseActivePanel();
                }
            Camera.main.targetTexture = null;
        }
    }
}
#endif
