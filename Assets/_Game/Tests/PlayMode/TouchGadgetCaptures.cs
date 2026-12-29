#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Captures à lancer à la main : boutons tactiles au format téléphone et boutique → tools/work/cap/gadgets-*.png
    [Explicit]
    public class TouchGadgetCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(180000)]
        public IEnumerator Phone()
        {
            Directory.CreateDirectory(Out);
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            Time.timeScale = 1f;
            var screen = InputSystem.AddDevice<Touchscreen>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 1;
            meta.Data.consumables[GadgetController.EnergyCellKey] = 3;
            yield return new WaitForSeconds(1.5f);
            yield return Shot("gadgets-telephone-4");
            meta.Data.consumables[GadgetController.RepairDroneKey] = 0;
            meta.Data.consumables[GadgetController.ScannerKey] = 0;
            Object.FindAnyObjectByType<ConsumableThrower>().UseGadget(GadgetController.BeaconKey);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("gadgets-telephone-balise-posee");
            InputSystem.RemoveDevice(screen);
        }

        static IEnumerator Shot(string name)
        {
            const int width = 2340, height = 1080; // 19,5:9
            float speed = Time.timeScale;
            Time.timeScale = 0.0001f;
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            yield return null;
            foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            foreach (var c in canvases) if (c != null && c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Time.timeScale = speed;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Shop()
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var document = Object.FindAnyObjectByType<UIDocument>();
            var home = Object.FindAnyObjectByType<HomeController>();
            var ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(1920, 1080, 24);
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            yield return new WaitForSeconds(1.5f);
            home.OpenPanel("shop");
            var shop = Object.FindAnyObjectByType<ShopScreenController>();
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(ShopScreenController).GetMethod("SwitchTab", hidden).Invoke(shop, new object[] { "consumables" });
            var tab = typeof(ShopScreenController).GetField("consumablesTab", hidden).GetValue(shop);
            typeof(ShopConsumablesTab).GetField("selectedKey", hidden).SetValue(tab, GadgetController.RepairDroneKey);
            ((ShopConsumablesTab)tab).Render();
            yield return new WaitForSeconds(0.5f);
            var grid = document.rootVisualElement.Q<ScrollView>("shop-consumables-grid");
            grid.scrollOffset = new Vector2(0f, 100000f); // les gadgets sont en fin de liste
            yield return new WaitForSeconds(1f);
            yield return GameCaptures.HomeShot("gadgets-boutique", ui, world);
            home.OpenPanel("howto");
            var aide = document.rootVisualElement.Q<VisualElement>("howto-tab-gadgets");
            yield return new WaitForSeconds(0.5f);
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = aide; aide.SendEvent(submit); }
            yield return new WaitForSeconds(0.5f);
            yield return GameCaptures.HomeShot("gadgets-aide", ui, world);
            Camera.main.targetTexture = null;
        }
    }
}
#endif
