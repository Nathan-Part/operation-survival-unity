#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : photos du rayon Familiers, vignettes et relevé de puissance par niveau.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PetCaptures → tools/work/cap/familiers/*.png
    [Explicit]
    public class PetCaptures
    {
        const string Out = "tools/work/cap/familiers";

        [UnityTest, Timeout(300000)]
        public IEnumerator Shop()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            const int width = 2400;
            var save = PetShopPlayTests.Trained(6200);
            save.pets["creature"].xp = 240; save.pets["creature"].killsBy = 18;
            yield return PetShopPlayTests.Load("Home", save);
            var document = Object.FindAnyObjectByType<UIDocument>();
            var ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            yield return new WaitForSeconds(0.6f);

            IEnumerator Shot(string name)
            {
                yield return null;
                Color[] a = Read(world), b = Read(ui);
                for (int i = 0; i < a.Length; i++) { a[i] = b[i] + a[i] * (1f - b[i].a); a[i].a = 1f; }
                Write(a, width, 1080, $"{Out}/{name}.png", TextureFormat.RGB24);
            }

            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.5f);
            PetShopPlayTests.Click(root.Q("shop-tab-pets"));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("1-creature");
            root.Q<ScrollView>("pets-scroll").ScrollTo(root.Q("pet-form-3")); yield return null; yield return null;
            PetShopPlayTests.Click(root.Q("pet-form-3"));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("2-creature-silhouette");
            PetShopPlayTests.Click(root.Q("pet-robot"));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("3-robot");
            var needs = root.Q("pets-needs");
            root.Q<ScrollView>("pets-scroll").ScrollTo(needs); yield return null; yield return null;
            yield return Shot("4-robot-conditions");
            PetShopPlayTests.Click(root.Q("pets-evolve"));
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("5-evolution-silhouette");
            float limit = Time.realtimeSinceStartup + 6f;
            while (root.Q("pets-evolution-name").resolvedStyle.opacity < 0.9f && Time.realtimeSinceStartup < limit) yield return null;
            yield return new WaitForSecondsRealtime(0.5f); // après l'éclat
            yield return Shot("6-evolution-forme-2");
            while (Object.FindAnyObjectByType<ShopScreenController>().Pets.Evolving) yield return null;
            yield return new WaitForSeconds(1f);
            yield return Shot("7-robot-forme-2");
            Camera.main.targetTexture = null;
        }

        /// Les 3 formes en partie, même cadrage.
        [UnityTest, Timeout(300000)]
        public IEnumerator Forms()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            foreach (var id in new[] { "creature", "robot" })
                for (int form = 1; form <= 3; form++)
                {
                    var save = PetShopPlayTests.Trained();
                    save.selectedPet = id == "robot" ? "robot" : "";
                    save.pets[id].xp = form == 1 ? 0 : form == 2 ? 1000 : 4500; save.pets[id].form = form;
                    yield return PetShopPlayTests.Load("Utopia", save);
                    Object.FindAnyObjectByType<WaveManager>().StopWaves();
                    var motor = Object.FindAnyObjectByType<PlayerMotor>();
                    yield return new WaitForSeconds(0.6f);
                    var pet = motor.GetComponent<PetSession>().Summon(motor.transform.position + motor.transform.forward * 2f);
                    yield return new WaitForSeconds(2.5f);
                    var cam = new GameObject("Photo").AddComponent<Camera>();
                    cam.CopyFrom(Camera.main); cam.enabled = false; cam.fieldOfView = 34f; cam.nearClipPlane = 0.05f;
                    var center = pet.transform.position + Vector3.up * 0.5f;
                    cam.transform.position = center + pet.transform.right * 2.3f + pet.transform.forward * 2.3f + Vector3.up * 1.1f;
                    cam.transform.LookAt(center);
                    var rt = new RenderTexture(800, 600, 24) { antiAliasing = 4 };
                    cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                    var pixels = Read(rt); for (int i = 0; i < pixels.Length; i++) pixels[i].a = 1f;
                    Write(pixels, 800, 600, $"{Out}/jeu-{id}-{form}.png", TextureFormat.RGB24);
                }
        }

        /// Vignettes sur fond transparent, rendues depuis les vrais modèles.
        [UnityTest, Timeout(120000)]
        public IEnumerator Icons()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return PetShopPlayTests.Load("Home", new SaveData());
            var library = UnityEditor.AssetDatabase.LoadAssetAtPath<PlaceholderLibrary>("Assets/_Game/Data/Config/PlaceholderLibrary.asset");
            foreach (var pet in PetCatalog.Shown(library))
            {
                var stage = new PetStage();
                stage.Show(pet.id, PetCatalog.Variant(library, pet, 1), 1f, pet.glowColor, 0f, false);
                yield return new WaitForSeconds(0.5f);
                foreach (var t in stage.Shown.GetComponentsInChildren<Transform>()) t.gameObject.layer = 31;
                var bounds = new Bounds(stage.Shown.transform.position, Vector3.zero);
                foreach (var r in stage.Shown.GetComponentsInChildren<Renderer>()) if (r.enabled) bounds.Encapsulate(r.bounds);
                var cam = new GameObject("Vignette").AddComponent<Camera>();
                cam.enabled = false; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
                cam.fieldOfView = 25f; cam.nearClipPlane = 0.01f;
                var from = Camera.main.transform.forward;
                cam.transform.position = bounds.center - from * (bounds.extents.magnitude / Mathf.Sin(12.5f * Mathf.Deg2Rad) * 0.85f);
                cam.transform.LookAt(bounds.center);
                var rt = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                Write(Read(rt), 768, 768, $"{Out}/icone-{PetRules.Key(pet.id)}.png", TextureFormat.RGBA32);
                Object.Destroy(cam.gameObject);
                stage.Clear();
                yield return null;
            }
        }

        /// Ennemis tués par familier, aux vagues 1, 5, 10 et 20 et aux niveaux 1, 5 et 10 → Logs/batch/familiers-mesure.txt
        [UnityTest, Timeout(1200000)]
        public IEnumerator Power()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            foreach (int level in new[] { 1, 5, 10 })
                foreach (int wave in new[] { 1, 5, 10, 20 })
                {
                    var cfg = PetCatalog.Config;
                    var save = new SaveData(); save.pets["creature"] = new PetProgress { xp = PetRules.XpFor(cfg, level) };
                    yield return PetShopPlayTests.Load("Slice", save);
                    var motor = Object.FindAnyObjectByType<PlayerMotor>();
                    motor.GetComponent<PlayerHealth>().incomingMult = 0f;
                    Object.FindAnyObjectByType<WeaponController>().enabled = false;
                    var waves = Object.FindAnyObjectByType<WaveManager>();
                    waves.enabled = false; waves.StopAllCoroutines();
                    var alive = (List<EnemyHealth>)typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(waves);
                    alive.Clear();
                    yield return new WaitForSeconds(0.3f);
                    Time.captureDeltaTime = 1f / 30f;
                    var at = motor.transform.position + motor.transform.forward * 3f;
                    var pet = motor.GetComponent<PetSession>().Summon(at);
                    var data = GameContext.Instance.database.enemies.First(e => e != null && e.id == "shooter");
                    int kills = 0; float start = Time.time; EnemyHealth foe = null;
                    while (pet != null && !pet.Leaving)
                    {
                        if (foe == null || foe.IsDead)
                        {
                            if (foe != null) { kills++; alive.Remove(foe); Object.Destroy(foe.gameObject); }
                            foe = Object.FindAnyObjectByType<EnemySpawner>().Spawn(data, at + motor.transform.forward * 1.5f, wave);
                            foe.GetComponent<EnemyController>().Suppress(9999f);
                            alive.Add(foe);
                        }
                        yield return null;
                    }
                    Time.captureDeltaTime = 0f;
                    Directory.CreateDirectory("Logs/batch");
                    File.AppendAllText("Logs/batch/familiers-mesure.txt", $"niveau {level,2} · vague {wave,2} : {kills} ennemis tués en {Time.time - start:0} s\n");
                }
        }

        [TearDown] public void Reset() => Time.captureDeltaTime = 0f;

        internal static Color[] Read(RenderTexture rt)
        {
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = null;
            var pixels = tex.GetPixels(); Object.Destroy(tex);
            return pixels;
        }

        internal static void Write(Color[] pixels, int w, int h, string path, TextureFormat format)
        {
            var tex = new Texture2D(w, h, format, false);
            tex.SetPixels(pixels); tex.Apply();
            Directory.CreateDirectory(Out);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
#endif
