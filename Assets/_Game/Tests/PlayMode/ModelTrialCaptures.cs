#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : héros du jeu contre leur ancienne version, costume et masque à l'essai, dans la vraie map puis sur l'accueil.
    /// Anciens et essais se posent dans Assets/_Game/Art/TmpModels le temps des photos ; rien ne change dans les données du jeu.
    [Explicit]
    public class ModelTrialCaptures
    {
        const string Out = "tools/work/cap/essai", Folder = "Assets/_Game/Art/TmpModels/";
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [UnityTest, Timeout(400000)]
        public IEnumerator Utopia()
        {
            Directory.CreateDirectory(Out);
            Assert.IsNotNull(MetaProgress.PathOverride);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var db = Load<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var player = Object.FindAnyObjectByType<PlayerMotor>().transform;
            Vector3 place = player.position; Quaternion facing = player.rotation;
            var cam = new GameObject("Photo").AddComponent<Camera>();
            cam.CopyFrom(Camera.main); cam.enabled = false; cam.cullingMask = ~0; cam.nearClipPlane = 0.05f; cam.fieldOfView = 30f;
            foreach (var r in player.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            Camera.main.cullingMask = 0;
            var weapon = db.weapons.First(w => w.id == "aeterna");
            var soldier = db.characters.First(c => c != null && c.id.Contains("blue-soldier"));
            var bone = Load<AccessoryData>("Assets/_Game/Data/Items/Accessories/cost_bone.asset");
            var mask = Load<AccessoryData>("Assets/_Game/Data/Items/Accessories/helm_skull-ram.asset");

            IEnumerator Shoot(GameObject visual, string name, bool armed, bool closeUp)
            {
                visual.transform.SetPositionAndRotation(place + facing * new Vector3(0f, 0f, 1.5f), facing * Quaternion.Euler(0f, 180f, 0f));
                if (Physics.Raycast(visual.transform.position + Vector3.up * 2f, Vector3.down, out var floor, 10f)) visual.transform.position = floor.point;
                foreach (var s in visual.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
                var animator = visual.GetComponent<Animator>();
                if (animator == null) animator = visual.AddComponent<Animator>();
                var driver = visual.AddComponent<AnimationDriver>(); driver.Bind(animator, db.animationLibrary);
                if (armed) WeaponHolder.Attach(visual, weapon.modelPrefab, weapon);
                void Look(float side, float height, float distance, float aim)
                {
                    cam.transform.position = visual.transform.position + Quaternion.Euler(0f, side, 0f) * visual.transform.forward * distance + Vector3.up * height;
                    cam.transform.LookAt(visual.transform.position + Vector3.up * aim);
                }
                foreach (var (role, label) in new[] { (AnimRole.Idle, "debout"), (AnimRole.Run, "course"), (AnimRole.Walk, "marche") })
                {
                    driver.Play(role, 0f);
                    for (float t = 0f; t < 0.45f; t += Time.deltaTime) yield return null;
                    Look(15f, 1.15f, 4f, 0.95f); Photo(cam, 800, 1100, $"{name}-{label}-face");
                    // Dos : le personnage se retourne, la caméra reste (un mur la gênerait de l'autre côté).
                    visual.transform.Rotate(0f, 180f, 0f); Photo(cam, 800, 1100, $"{name}-{label}-dos"); visual.transform.Rotate(0f, 180f, 0f);
                    if (role == AnimRole.Idle && closeUp) { Look(20f, 1.6f, 1.45f, 1.5f); Photo(cam, 1000, 1000, $"{name}-tete"); Look(90f, 1.6f, 1.6f, 1.5f); Photo(cam, 1000, 1000, $"{name}-tete-profil"); }
                }
                Object.Destroy(visual);
                yield return null;
            }

            foreach (var (name, suit, head) in new[] { ("belier-avant", bone.modelPrefab, mask.modelPrefab), ("belier-apres", Load<GameObject>(Folder + "skeleton-ram-suit.glb"), Load<GameObject>(Folder + "crane-belier.glb")) })
            {
                var costume = Object.Instantiate(bone); costume.modelPrefab = suit;
                foreach (var (hero, armed) in new[] { (soldier, false) }.Concat(db.characters.Where(c => c != null && c != soldier && name == "belier-apres").Select(c => (c, false))))
                {
                    var visual = SuitedModel.Spawn(null, hero, costume, null);
                    Assert.IsNotNull(HeadAccessory.Attach(visual.transform, head, mask.fitScale, mask.fitOffset), name);
                    yield return Shoot(visual, hero == soldier ? name : $"{name}-{hero.id.Replace(':', '_')}", armed, true);
                }
            }
            foreach (var file in new[] { "robot", "guard", "blue-soldier" })
                foreach (var (label, path) in new[] { ("avant", Folder), ("apres", "Assets/_Game/Art/Characters/") })
                {
                    var model = Load<GameObject>(path + file + ".glb");
                    if (model != null) yield return Shoot(Object.Instantiate(model), $"{file}-{label}", true, true);
                }
            // Masque neuf posé directement sur les trois nouveaux héros, sans costume.
            foreach (var file in new[] { "robot", "guard", "blue-soldier" })
            {
                var visual = Object.Instantiate(Load<GameObject>("Assets/_Game/Art/Characters/" + file + ".glb"));
                HeadAccessory.Attach(visual.transform, Load<GameObject>(Folder + "crane-belier.glb"), mask.fitScale, mask.fitOffset);
                yield return Shoot(visual, $"{file}-masque", false, true);
            }
        }

        /// Socle de l'accueil : même décor, même lumière, ancien puis nouveau modèle.
        [UnityTest, Timeout(300000)]
        public IEnumerator Home([Values("robot", "guard", "blue-soldier")] string file)
        {
            Directory.CreateDirectory(Out);
            Assert.IsNotNull(MetaProgress.PathOverride);
            var hero = Load<GameDatabase>("Assets/_Game/Data/GameDatabase.asset").characters.First(c => c != null && c.id == "perso:" + file);
            var current = hero.modelPrefab;
            try
            {
                foreach (var label in new[] { "avant", "apres" })
                {
                    hero.modelPrefab = label == "avant" ? Load<GameObject>(Folder + file + ".glb") : current;
                    var save = new Game.Data.Save.SaveData { selectedCharacterId = hero.id, selectedWeapon = "aeterna" };
                    save.ownedCharacters.Add(hero.id); save.ownedWeapons.Add("aeterna");
                    save.settings.mapId = "utopia";
                    File.WriteAllText(MetaProgress.PathOverride, Game.Data.Save.SaveMigration.ToJson(save));
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity", new LoadSceneParameters(LoadSceneMode.Single));
                    yield return null; yield return null; yield return null;
                    for (float t = 0f; t < 1.2f; t += Time.deltaTime) yield return null;
                    Photo(Camera.main, 1600, 900, $"accueil-{file}-{label}");
                    for (float t = 0f; t < 3f; t += Time.deltaTime) yield return null;
                    Photo(Camera.main, 1600, 900, $"accueil-{file}-{label}-2");
                }
            }
            finally { hero.modelPrefab = current; }
        }

        static void Photo(Camera cam, int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(rt);
        }
    }
}
#endif
