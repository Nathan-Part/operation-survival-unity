#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Runtime.PlayTests
{
    /// Écran tactile : aucun élément n'en recouvre un autre, dans tous les états et trois formats, encoche et barre d'accueil comprises.
    public class TouchLayoutPlayTests
    {
        /// Voiles plein écran, zone de visée, et repères attachés au centre ou aux ennemis : ils ne sont pas des blocs de l'écran.
        static readonly string[] Ignored = { "LookArea", "BloodScreen", "FlashbangScreen", "HealFlash", "Crosshair", "Sight", "Scope", "Hitmarker", "Damage", "EnemyBar", "HeliSight" };

        readonly TouchScreenStates states = new TouchScreenStates();

        [SetUp] public void Plug() => states.Plug();
        [TearDown] public void Unplug() => states.Unplug();

        [UnityTest, Timeout(120000)]
        public IEnumerator NothingOverlaps([ValueSource(typeof(TouchScreenStates), nameof(TouchScreenStates.All))] string state)
        {
            yield return states.Enter(state);
            var problems = new List<string>();
            foreach (int width in new[] { 1920, 2340, 2400 }) yield return Check(state, width, problems);
            Assert.IsEmpty(problems, "\n" + string.Join("\n", problems));
        }

        static IEnumerator Check(string state, int width, List<string> problems)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(width, 1080, 24);
            cam.targetTexture = rt;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c.isRootCanvas).ToList();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();

            var blocks = new List<(string name, Rect rect, bool button)>();
            foreach (var c in canvases)
                foreach (Transform child in c.transform)
                {
                    if (!child.gameObject.activeInHierarchy || Ignored.Any(child.name.StartsWith)) continue;
                    Rect? all = null;
                    foreach (var g in child.GetComponentsInChildren<Graphic>())
                    {
                        if (!g.enabled || g.color.a < 0.02f || g.canvasRenderer.GetInheritedAlpha() < 0.02f) continue;
                        if (g is Text t && string.IsNullOrEmpty(t.text)) continue;
                        var r = Bounds(g, cam);
                        all = all.HasValue ? Rect.MinMaxRect(Mathf.Min(all.Value.xMin, r.xMin), Mathf.Min(all.Value.yMin, r.yMin), Mathf.Max(all.Value.xMax, r.xMax), Mathf.Max(all.Value.yMax, r.yMax)) : r;
                    }
                    if (all.HasValue) blocks.Add((child.name, all.Value, child.name.StartsWith("Button_") || child.name == "MoveStick"));
                }
            Assert.Greater(blocks.Count(b => b.button), 2, "les boutons sont mesurés");
            Assert.Greater(blocks.Count(b => !b.button), 10, "le HUD est mesuré");

            string where = $"{state} {width}×1080 : ";
            var safe = Rect.MinMaxRect(width * 0.071f, 1080f * 0.054f, width * 0.929f, 1080f);
            var center = new Rect(width * 0.5f - 110f, 540f - 110f, 220f, 220f);
            for (int i = 0; i < blocks.Count; i++)
            {
                var (name, rect, button) = blocks[i];
                if (rect.xMin < safe.xMin || rect.xMax > safe.xMax || rect.yMin < safe.yMin || rect.yMax > safe.yMax) problems.Add($"{where}{name} sous l'encoche ou hors écran {rect}");
                if (rect.Overlaps(center)) problems.Add($"{where}{name} gêne le viseur {rect}");
                if (button && name != "MoveStick" && (rect.xMin < width * 0.5f || rect.width < width * 0.06f || rect.height < width * 0.045f)) problems.Add($"{where}{name} loin du pouce ou trop petit {rect}");
                for (int k = i + 1; k < blocks.Count; k++)
                    if (rect.Overlaps(blocks[k].rect)) problems.Add($"{where}{name} {rect} / {blocks[k].name} {blocks[k].rect}");
            }
            cam.targetTexture = null;
            foreach (var c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(rt);
            yield return null;
        }

        /// Un texte compte pour ce qui est écrit, pas pour sa boîte.
        static Rect Bounds(Graphic g, Camera cam)
        {
            var r = g.rectTransform.rect;
            if (g is Text t)
            {
                float w = t.resizeTextForBestFit ? Mathf.Min(r.width, t.preferredWidth) : t.preferredWidth, h = t.fontSize; // hauteur des lettres
                int column = (int)t.alignment % 3, row = (int)t.alignment / 3;
                float x = column == 0 ? r.xMin : column == 1 ? r.center.x - w * 0.5f : r.xMax - w;
                float y = row == 0 ? r.yMax - h : row == 1 ? r.center.y - h * 0.5f : r.yMin;
                r = new Rect(x, y, w, h);
            }
            Vector2 a = cam.WorldToScreenPoint(g.rectTransform.TransformPoint(r.min)), b = cam.WorldToScreenPoint(g.rectTransform.TransformPoint(r.max));
            return Rect.MinMaxRect(a.x + 0.5f, a.y + 0.5f, b.x - 0.5f, b.y - 0.5f);
        }
    }
}
#endif
