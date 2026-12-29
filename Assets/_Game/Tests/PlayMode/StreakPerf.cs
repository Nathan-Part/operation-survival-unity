#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : temps d'image médian sur ce PC, HUD du PC et du téléphone, jauges en charge puis prêtes → Logs/batch/series-perf.txt
    [Explicit]
    public class StreakPerf
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator FrameTime()
        {
            LogAssert.ignoreFailingMessages = true;
            string when = typeof(HudController).Assembly.GetType("Game.Runtime.StreakGauge") != null ? "après" : "avant";
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            foreach (bool phone in new[] { false, true, false, true })
            {
                Time.timeScale = 1f;
                var save = new SaveData { selectedLoadout = new List<string> { "turret", "airstrike", "dog" } };
                save.settings.defaultView = "third";
                File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
                var screen = phone ? InputSystem.AddDevice<Touchscreen>() : null;
                yield return TouchScreenStates.Open("Orion");
                var loadout = Object.FindAnyObjectByType<LoadoutController>();
                loadout.GetComponent<PlayerHealth>().incomingMult = 0f;
                var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                    if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
                yield return new WaitForSeconds(2f);
                foreach (bool ready in new[] { false, true })
                {
                    var times = new List<float>();
                    if (ready) loadout.Model.FillAll();
                    yield return new WaitForSeconds(0.6f);
                    for (int i = 0; i < 900; i++)
                    {
                        if (!ready && i % 30 == 0) { if (i % 180 == 0) foreach (var k in loadout.Model.Selected) loadout.Model.Reset(k); loadout.Model.OnKill(); }
                        yield return null;
                        times.Add(Time.unscaledDeltaTime * 1000f);
                    }
                    times.Sort();
                    Directory.CreateDirectory("Logs/batch");
                    File.AppendAllText("Logs/batch/series-perf.txt", $"{when} · {(phone ? "téléphone simulé" : "PC")} · {(ready ? "prêtes" : "en charge")} : médiane {times[450]:0.00} ms, 95 % sous {times[855]:0.00} ms\n");
                }
                cam.targetTexture = null;
                if (screen != null) InputSystem.RemoveDevice(screen);
                Object.Destroy(rt);
            }
        }

        /// Coût propre des jauges : affichées puis cachées, par blocs alternés dans la même partie, pour annuler le bruit de la machine.
        [UnityTest, Timeout(600000)]
        public IEnumerator GaugeCost()
        {
            LogAssert.ignoreFailingMessages = true;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            foreach (bool phone in new[] { false, true })
            {
                Time.timeScale = 1f;
                var save = new SaveData { selectedLoadout = new List<string> { "turret", "airstrike", "dog" } };
                save.settings.defaultView = "third";
                File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
                var screen = phone ? InputSystem.AddDevice<Touchscreen>() : null;
                yield return TouchScreenStates.Open("Orion");
                var loadout = Object.FindAnyObjectByType<LoadoutController>();
                loadout.GetComponent<PlayerHealth>().incomingMult = 0f;
                var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt;
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                    if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
                yield return new WaitForSeconds(3f);
                var gauges = new List<GameObject>();
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) if (c.name.StartsWith("StreakGauge_")) gauges.Add(c.gameObject);
                Assert.AreEqual(3, gauges.Count);
                foreach (bool ready in new[] { false, true })
                {
                    var on = new List<float>(); var off = new List<float>();
                    if (ready) loadout.Model.FillAll();
                    for (int block = 0; block < 40; block++)
                    {
                        bool show = block % 2 == 0;
                        foreach (var g in gauges) g.SetActive(show);
                        for (int i = 0; i < 110; i++)
                        {
                            if (!ready && i % 30 == 0) { if (i % 90 == 0) foreach (var k in loadout.Model.Selected) loadout.Model.Reset(k); loadout.Model.OnKill(); }
                            yield return null;
                            if (i >= 10) (show ? on : off).Add(Time.unscaledDeltaTime * 1000f);
                        }
                    }
                    on.Sort(); off.Sort();
                    File.AppendAllText("Logs/batch/series-perf.txt", $"même partie · {(phone ? "téléphone simulé" : "PC")} · {(ready ? "prêtes" : "en charge")} : avec jauges {on[on.Count / 2]:0.00} ms, sans {off[off.Count / 2]:0.00} ms (médianes)\n");
                }
                cam.targetTexture = null;
                if (screen != null) InputSystem.RemoveDevice(screen);
                Object.Destroy(rt);
            }
        }
    }
}
#endif
