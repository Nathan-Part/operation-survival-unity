#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : une arme avant / après, dans le jeu (en main, en visée, tenue par le héros, orbe à trois instants).
    /// L'ancien modèle se pose dans Assets/_Game/Art/TmpWeapon/avant.glb le temps des photos.
    [Explicit]
    public class WeaponCaptures
    {
        const string Out = "tools/work/cap/arme", Old = "Assets/_Game/Art/TmpWeapon/avant.glb", Id = "aeterna";
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [UnityTest, Timeout(400000)]
        public IEnumerator BeforeAndAfter()
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out);
            var save = new SaveData { selectedWeapon = Id };
            save.ownedWeapons.Add(Id);
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var view = Object.FindAnyObjectByType<PlayerAvatar>().GetComponent<PlayerViewController>();
            var current = Db.weapons.First(w => w.id == Id);
            var previous = Object.Instantiate(current);
            previous.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Old);
            previous.viewScale = 1f; previous.hipOffset = Vector3.zero; previous.hipYaw = 0f; // comme avant le changement
            foreach (var (name, data) in new[] { ("avant", previous), ("apres", current) })
            {
                if (data.modelPrefab == null) continue;
                view.SetMode(ViewMode.First);
                view.HoldWeapon(data);
                yield return new WaitForSeconds(0.6f);
                var viewmodel = UnityEngine.Camera.main.GetComponentInChildren<ViewmodelController>();
                viewmodel.enabled = false;
                viewmodel.ApplyPose(0f); Photo(UnityEngine.Camera.main, 1600, 900, name + "-main");
                viewmodel.ApplyPose(1f); Photo(UnityEngine.Camera.main, 1600, 900, name + "-visee");
                viewmodel.ApplyPose(0f);
                if (name == "apres")
                {
                    var orb = viewmodel.GetComponentInChildren<EnergyOrb>().transform;
                    var close = NewCamera(26f);
                    close.transform.position = orb.position - UnityEngine.Camera.main.transform.right * 0.42f + UnityEngine.Camera.main.transform.up * 0.05f;
                    close.transform.LookAt(orb.position, UnityEngine.Camera.main.transform.up);
                    for (int i = 0; i < 3; i++) { Photo(close, 900, 900, "orbe-" + i); yield return new WaitForSeconds(1.2f); }
                }
                viewmodel.enabled = true;
                view.SetMode(ViewMode.Third);
                yield return new WaitForSeconds(0.5f);
                var body = Object.FindAnyObjectByType<PlayerAvatar>();
                body.HoldWeapon(data.modelPrefab, data);
                yield return new WaitForSeconds(0.3f);
                var avatar = body.transform;
                var cam = NewCamera(30f);
                var center = avatar.position + Vector3.up * 1.15f;
                foreach (var (angle, side) in new[] { ("gauche", -1f), ("droite", 1f) })
                {
                    cam.transform.position = center + avatar.rotation * new Vector3(2.3f * side, 0.15f, 1.1f);
                    cam.transform.LookAt(center + avatar.forward * 0.25f);
                    Photo(cam, 1200, 1000, name + "-" + angle);
                }
            }
        }

        /// Tir de plasma image par image (30 par seconde) : à la hanche, en visée, puis de côté. Film et planche faits ensuite hors de Unity.
        [UnityTest, Timeout(400000)]
        public IEnumerator Shots()
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out + "/film");
            var save = new SaveData { selectedWeapon = Id };
            save.ownedWeapons.Add(Id);
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var view = Object.FindAnyObjectByType<PlayerAvatar>().GetComponent<PlayerViewController>();
            var weapon = Object.FindAnyObjectByType<WeaponController>();
            view.inputBridge.enabled = false;
            view.SetMode(ViewMode.First);
            view.HoldWeapon(Db.weapons.First(w => w.id == Id));
            yield return new WaitForSeconds(0.6f);
            Time.captureDeltaTime = 1f / 30f;
            try
            {
                int n = 0;
                for (int i = 0; i < 135; i++)
                {
                    bool aim = i >= 70;
                    view.AimHeld = weapon.AimHeld = aim;
                    weapon.FireHeld = i >= 18 && i < 58 || i >= 86 && i < 122;
                    yield return null; // mode sans fenêtre : pas de fin d'image
                    Photo(UnityEngine.Camera.main, 1280, 720, $"film/{n++:000}");
                }
                weapon.FireHeld = view.AimHeld = weapon.AimHeld = false;
                for (int i = 0; i < 20; i++) yield return null;
                Time.captureDeltaTime = 1f / 60f;
                view.SetMode(ViewMode.Third);
                for (int i = 0; i < 40; i++) yield return null;
                var body = Object.FindAnyObjectByType<PlayerAvatar>().transform;
                var side = NewCamera(45f);
                for (int i = 0; i < 16; i++)
                {
                    weapon.FireHeld = true;
                    yield return null; // mode sans fenêtre : pas de fin d'image
                    side.transform.position = body.position + body.rotation * new Vector3(-3.2f, 1.7f, 0.2f);
                    side.transform.LookAt(body.position + body.rotation * new Vector3(0f, 1.25f, 2.2f));
                    Photo(side, 1280, 720, $"cote-{i:00}");
                    Photo(UnityEngine.Camera.main, 1280, 720, $"tiers-{i:00}");
                }
                weapon.FireHeld = false;
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        /// Raptor X5 peint en rouge par la boutique, en main.
        [UnityTest, Timeout(180000)]
        public IEnumerator RedRaptor()
        {
            Assert.IsNotNull(MetaProgress.PathOverride);
            Directory.CreateDirectory(Out);
            var save = new SaveData { selectedWeapon = "raptor" };
            save.ownedWeapons.Add("raptor");
            save.ownedPaints["raptor"] = new System.Collections.Generic.List<string> { "red" };
            save.selectedPaints["raptor"] = "red";
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var view = Object.FindAnyObjectByType<PlayerAvatar>().GetComponent<PlayerViewController>();
            view.SetMode(ViewMode.First);
            yield return new WaitForSeconds(1.5f);
            Photo(UnityEngine.Camera.main, 1600, 900, "raptor-rouge");
        }

        static Camera NewCamera(float fov)
        {
            var cam = new GameObject("Photo").AddComponent<Camera>();
            cam.CopyFrom(UnityEngine.Camera.main);
            cam.enabled = false; cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
            return cam;
        }

        static void Photo(Camera cam, int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var previous = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = previous;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex); Object.Destroy(rt);
        }
    }
}
#endif
