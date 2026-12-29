#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : photos des personnages et des tenues en partie, et de la boutique au format téléphone.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.GearCaptures → tools/work/cap/tenues/*.png, assemblées par tools/gear_sheet.py
    [Explicit]
    public class GearCaptures
    {
        const string Out = "tools/work/cap/tenues";

        /// héros | masque | costume, vus de face, en course et de dos.
        static readonly string[] Looks =
        {
            "blue-soldier|none|none", "robot|none|none", "titane|none|none", "croa|none|none",
            "blue-soldier|skull-ram|bone", "robot|akemi|akemi", "titane|lion|lion", "croa|requin|requin", "blue-soldier|tele|tele",
            "robot|chevalier|chevalier", "titane|none|camo", "croa|abysse|abysse", "blue-soldier|garde|garde", "robot|sentinel|sentinel",
            "croa|garde|none", "titane|skull-ram|camo", "croa|none|camo", "blue-soldier|none|chevalier", "titane|lion|none", "robot|insect|insect",
            "blue-soldier|skull-soldier|skull-soldier", "robot|dino|dino", "titane|orbita|orbita", "croa|none|orbita",
            "croa|lion|camo", "robot|dino|camo", "croa|none|dino", "blue-soldier|akemi|dino", "robot|dino|none", "croa|none|abysse", "blue-soldier|none|camo", "robot|none|camo", "robot|abysse|akemi", "croa|requin|none",
        };

        [UnityTest, Timeout(900000)]
        public IEnumerator InGame()
        {
            LogAssert.ignoreFailingMessages = true;
            foreach (var look in Looks)
            {
                var part = look.Split('|');
                yield return PetShopPlayTests.Load("Utopia", GearPlayTests.Dressed("perso:" + part[0], "helm:" + part[1], "cost:" + part[2]));
                Object.FindAnyObjectByType<WaveManager>().StopWaves();
                var motor = Object.FindAnyObjectByType<PlayerMotor>();
                motor.GetComponent<PlayerInputBridge>().enabled = false;
                var visual = Object.FindAnyObjectByType<PlayerAvatar>().VisualRoot;
                visual.gameObject.SetActive(true);
                Stand(motor);
                yield return new WaitForSeconds(1.2f);
                string name = look.Replace('|', '_');
                Shot(motor.transform, visual, 28f, 0.1f, $"{name}-face");
                Shot(motor.transform, visual, 205f, 0.1f, $"{name}-dos");
                Shot(motor.transform, visual, 20f, 0.66f, $"{name}-visage", 0.75f);
                motor.SetMoveInput(Vector2.up, true);
                yield return new WaitForSeconds(0.7f);
                Shot(motor.transform, visual, 50f, 0.1f, $"{name}-course");
            }
        }

        /// Place le joueur sur un sol plat au soleil, sans rien à moins de 5 m, face à la lumière.
        static void Stand(PlayerMotor motor)
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).First(l => l.type == LightType.Directional).transform.forward;
            var start = motor.transform.position;
            for (float r = 0f; r < 70f; r += 4f)
                for (int a = 0; a < 360; a += 20)
                {
                    var from = start + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r + Vector3.up * 6f;
                    if (!Physics.Raycast(from, Vector3.down, out var hit, 9f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.99f) continue;
                    var chest = hit.point + Vector3.up * 1.6f;
                    if (Physics.CheckSphere(chest, 1.3f, ~0, QueryTriggerInteraction.Ignore) || Physics.Raycast(chest, -sun, 60f)) continue;
                    if (Enumerable.Range(0, 24).Any(k => Physics.SphereCast(chest, 0.4f, Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward, out _, 5.5f))) continue;
                    if (Enumerable.Range(0, 12).Any(k => !Physics.Raycast(chest + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * 4f, Vector3.down, 1.8f))) continue;
                    var body = motor.GetComponent<CharacterController>();
                    body.enabled = false;
                    motor.transform.position = hit.point + Vector3.up * 0.1f;
                    motor.transform.rotation = Quaternion.LookRotation(new Vector3(-sun.x, 0f, -sun.z));
                    body.enabled = true;
                    motor.ResetFall();
                    return;
                }
            Debug.LogWarning("GearCaptures: aucun lieu dégagé.");
        }

        /// Tenue d'arme d'un costume épais : 4 héros, 3 tailles d'arme, au repos, en visée, en course, en glissade et au rechargement.
        [UnityTest, Timeout(900000)]
        public IEnumerator DivingSuitHold()
        {
            LogAssert.ignoreFailingMessages = true;
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            foreach (var look in new[] { "croa|abysse", "blue-soldier|abysse", "robot|none", "titane|none" })
            {
                var part = look.Split('|');
                yield return PetShopPlayTests.Load("Utopia", GearPlayTests.Dressed("perso:" + part[0], "helm:" + part[1], "cost:abysse"));
                Object.FindAnyObjectByType<WaveManager>().StopWaves();
                var motor = Object.FindAnyObjectByType<PlayerMotor>();
                motor.GetComponent<PlayerInputBridge>().enabled = false;
                var avatar = Object.FindAnyObjectByType<PlayerAvatar>();
                var view = Object.FindAnyObjectByType<PlayerViewController>();
                var visual = avatar.VisualRoot;
                visual.gameObject.SetActive(true);
                Stand(motor);
                foreach (var file in new[] { "ar-15", "specter-p", "phantom-l115" })
                {
                    var weapon = db.weapons.First(w => w != null && w.modelPrefab != null && w.modelPrefab.name == file);
                    avatar.HoldWeapon(weapon.ResolveWorldModel(db.placeholders), weapon);
                    string name = $"abysse4-{part[0]}-{file}";
                    void Angles(string pose, params float[] yaws) { foreach (float yaw in yaws) Shot(motor.transform, visual, yaw, 0.1f, $"{name}-{pose}-{yaw:0}", 1.6f, 0.3f); }
                    yield return new WaitForSeconds(0.8f);
                    Angles("repos", 0f, 45f, 90f, -45f);
                    view.enabled = false;
                    avatar.Holder.AimPoint = () => motor.transform.position + motor.transform.forward * 30f + Vector3.up * 1.4f;
                    avatar.Holder.Aiming = true;
                    yield return new WaitForSeconds(0.6f);
                    Angles("visee", 0f, 45f, 90f, -45f);
                    avatar.Holder.Aiming = false;
                    yield return new WaitForSeconds(0.4f);
                    avatar.PlayReload(2f);
                    yield return new WaitForSeconds(0.34f); Angles("recharge-a", -20f, 60f);
                    yield return new WaitForSeconds(0.5f); Angles("recharge-b", -20f, 60f);
                    yield return new WaitForSeconds(1.3f);
                    var place = motor.transform.position;
                    motor.SetMoveInput(Vector2.up, true);
                    yield return new WaitForSeconds(0.6f); Angles("course", 0f, 60f);
                    if (motor.RequestSlide()) { yield return new WaitForSeconds(0.3f); Angles("glissade", -40f, 60f); }
                    motor.SetMoveInput(Vector2.zero, false);
                    yield return new WaitForSeconds(0.8f);
                    var body = motor.GetComponent<CharacterController>();
                    body.enabled = false; motor.transform.position = place; body.enabled = true;
                    view.enabled = true;
                }
            }
        }

        static void Shot(Transform body, Transform visual, float yaw, float up, string name, float size = 2.25f, float raise = 0f)
        {
            float feet = visual.position.y;
            var cam = new GameObject("Photo").AddComponent<Camera>();
            cam.CopyFrom(Camera.main); cam.enabled = false; cam.cullingMask = ~0; cam.fieldOfView = 28f; cam.nearClipPlane = 0.05f;
            Vector3 center = new Vector3(visual.position.x, feet + 0.95f + raise, visual.position.z);
            if (size < 1f) center = visual.GetComponentsInChildren<Transform>(true).First(t => t.name == "Head").position + Vector3.up * 0.05f;
            var direction = Quaternion.Euler(0f, yaw, 0f) * visual.forward;
            cam.transform.position = center + direction * (size / 2f / Mathf.Tan(14f * Mathf.Deg2Rad)) + Vector3.up * up * size * 0.5f;
            cam.transform.LookAt(center);
            var rt = new RenderTexture(600, 800, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            Save(Read(rt), 600, 800, name);
            rt.Release(); Object.Destroy(cam.gameObject);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Shop()
        {
            LogAssert.ignoreFailingMessages = true;
            const int width = 2400;
            var save = GearPlayTests.Dressed("perso:croa", "helm:lion", "cost:none");
            save.money = 6200;
            yield return PetShopPlayTests.Load("Home", save);
            var document = Object.FindAnyObjectByType<UIDocument>();
            var ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            var dev = root.Q("dev-button"); if (dev != null) dev.style.display = DisplayStyle.None;
            yield return new WaitForSeconds(1f);

            IEnumerator Photo(string name)
            {
                yield return new WaitForSeconds(0.6f);
                Color[] a = Read(world), b = Read(ui);
                for (int i = 0; i < a.Length; i++) { a[i] = b[i] + a[i] * (1f - b[i].a); a[i].a = 1f; }
                Save(a, width, 1080, name);
            }
            IEnumerator Pick(string id)
            {
                root.Q<ScrollView>("shop-acc-grid").ScrollTo(root.Q(id)); yield return null; yield return null;
                PetShopPlayTests.Click(root.Q(id));
            }

            yield return Photo("accueil");
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.5f);
            PetShopPlayTests.Click(root.Q("shop-tab-accessories")); yield return new WaitForSeconds(0.4f);
            yield return Photo("boutique-masque");
            PetShopPlayTests.Click(root.Q("shop-acc-subtab-costume")); yield return new WaitForSeconds(0.3f);
            yield return Pick("cost:lion");
            yield return new WaitForSeconds(5f); // fin de la pose
            yield return Photo("boutique-ensemble");
            yield return Pick("cost:camo");
            yield return new WaitForSeconds(5f);
            yield return Photo("boutique-camo");
            PetShopPlayTests.Click(root.Q("shop-tab-player")); yield return new WaitForSeconds(5f);
            yield return Photo("boutique-perso");
            Camera.main.targetTexture = null;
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

        static void Save(Color[] pixels, int w, int h, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.SetPixels(pixels); tex.Apply();
            Directory.CreateDirectory(Out);
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
#endif
