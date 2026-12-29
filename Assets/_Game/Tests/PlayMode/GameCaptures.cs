#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Captures du vrai jeu, HUD compris (à lancer à la main, jamais dans la suite) :
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.GameCaptures → tools/work/cap/jeu-*.png
    [Explicit]
    public class GameCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(180000)] public IEnumerator Utopia() => Play("Utopia");
        [UnityTest, Timeout(180000)] public IEnumerator Urban() => Play("Urban");
        [UnityTest, Timeout(180000)] public IEnumerator Orion() => Play("Orion");
        [UnityTest, Timeout(180000)] public IEnumerator Slice() => Play("Slice");

        /// Accueil et boutique tels que vus en Play : accueil-*.png
        [UnityTest, Timeout(180000)]
        public IEnumerator Home()
        {
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var document = Object.FindAnyObjectByType<UIDocument>();
            var home = Object.FindAnyObjectByType<HomeController>();
            var ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(1920, 1080, 24);
            var settings = Object.Instantiate(document.panelSettings); // copie : l'asset du projet reste intact
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            yield return new WaitForSeconds(1.5f);
            yield return HomeShot("accueil-lobby", ui, world);
            home.OpenPanel("shop");
            yield return new WaitForSeconds(1f);
            yield return HomeShot("accueil-boutique", ui, world);
            home.OpenPanel("map");
            yield return new WaitForSeconds(1f);
            yield return HomeShot("accueil-terrains", ui, world);
            Camera.main.targetTexture = null;
        }

        internal static IEnumerator HomeShot(string name, RenderTexture ui, RenderTexture world)
        {
            yield return null; // WaitForEndOfFrame ne revient jamais en mode batch
            Color[] a = Read(world), b = Read(ui);
            for (int i = 0; i < a.Length; i++) a[i] = new Color(b[i].r + a[i].r * (1f - b[i].a), b[i].g + a[i].g * (1f - b[i].a), b[i].b + a[i].b * (1f - b[i].a), 1f);
            var tex = new Texture2D(world.width, world.height, TextureFormat.RGB24, false);
            tex.SetPixels(a); tex.Apply();
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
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

        static IEnumerator Play(string scene)
        {
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            var view = Object.FindAnyObjectByType<PlayerViewController>();
            view.SetMode(ViewMode.First);
            float limit = Time.time + 20f;
            while (waves.AliveCount == 0 && Time.time < limit) yield return null;
            motor.GetComponent<PowerUpRuntime>().Activate("slowmo", 8f, false);
            for (int turn = 0; turn < 4; turn++)
            {
                motor.transform.rotation = Quaternion.Euler(0f, turn * 90f, 0f);
                yield return new WaitForSeconds(0.4f);
                yield return Shot($"jeu-{scene}-{turn}");
            }
            foreach (var enemy in new System.Collections.Generic.List<EnemyHealth>(waves.Alive))
            {
                enemy.TakeHit(enemy.transform.position + Vector3.up * 1.6f, 1000f);
                break;
            }
            view.SetMode(ViewMode.Third);
            yield return new WaitForSeconds(0.4f);
            yield return Shot($"jeu-{scene}-3p");
        }

        /// Un canvas « overlay » n'est pas rendu par Camera.Render : on l'attache à la caméra le temps du cliché.
        internal static IEnumerator Shot(string name)
        {
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            yield return null;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            foreach (var c in canvases) if (c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
