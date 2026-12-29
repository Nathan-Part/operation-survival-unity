#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Contrôles à lancer à la main (tools/work/cap/check-*.jpg), avec `save-session.json` comme sauvegarde de départ :
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.CheckSession.Loading | Hero | Hands | Sights | Waves | DeathLoop
    [Explicit]
    public class CheckSession
    {
        const string Out = "tools/work/cap";
        Keyboard keyboard;

        static void Open(string scene) => UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));

        static void Seed()
        {
            LogAssert.ignoreFailingMessages = true; // Windows peut refuser une DLL Burst du cache (erreur 4551) : sans rapport avec le jeu
            Time.timeScale = 1f;
            Directory.CreateDirectory(Out);
            if (File.Exists("save-session.json")) File.Copy("save-session.json", MetaProgress.PathOverride, true);
        }

        void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        void PlugKeyboard()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        /// Rend la caméra et renvoie la part de pixels cyan « shader en cours de compilation ».
        static float Shoot(Camera cam, int w, int h, string name)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var previous = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = previous;
            int cyan = 0; var px = tex.GetPixels32();
            foreach (var p in px) if (p.r < 60 && p.g > 150 && p.b > 150) cyan++;
            if (name != null) File.WriteAllBytes($"{Out}/check-{name}.jpg", tex.EncodeToJPG(88));
            Object.Destroy(rt); Object.Destroy(tex);
            return cyan / (float)px.Length;
        }

        /// Première partie après une installation : cache des shaders vidé, puis vrai bouton « Déployer ».
        [UnityTest, Timeout(600000)]
        public IEnumerator Loading()
        {
            Seed();
            Open("Home");
            yield return null; yield return null;
            ShaderUtil.allowAsyncCompilation = EditorSettings.asyncShaderCompilation; // toujours coupé en ligne de commande
            Debug.Log($"CHECK async={ShaderUtil.allowAsyncCompilation} reglage={EditorSettings.asyncShaderCompilation}");
            foreach (var name in new[] { "Universal Render Pipeline/Lit", "Shader Graphs/glTF-pbrMetallicRoughness", "glTF/PbrMetallicRoughness", "Skybox/Procedural" })
            {
                var shader = Shader.Find(name);
                if (shader != null) { ShaderUtil.ClearCachedData(shader); Debug.Log($"CHECK cache vide {name}"); }
            }
            var home = Object.FindAnyObjectByType<GameLauncher>();
            home.Deploy(Object.FindAnyObjectByType<MetaProgress>(), false);
            float limit = Time.realtimeSinceStartup + 200f;
            while (Object.FindAnyObjectByType<SliceBootstrap>() == null && Time.realtimeSinceStartup < limit) yield return null;
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials) if (m != null) seen.Add(m.shader.name);
            Debug.Log("CHECK shaders : " + string.Join(", ", seen));
            for (int i = 0; i < 40; i++)
            {
                float cyan = Shoot(Camera.main, 960, 540, i < 4 || i % 10 == 0 ? $"charge-{i:00}" : null);
                Debug.Log($"CHECK image {i} cyan={cyan:P1} compile={ShaderUtil.anythingCompiling} t={Time.timeSinceLevelLoad:F2}");
                yield return null;
            }
        }

        /// Le perso équipé, vu de près : arrêt, course, visée, danse × face, profil, dos.
        [UnityTest, Timeout(600000)]
        public IEnumerator Hero()
        {
            Seed(); PlugKeyboard(); Open("Utopia");
            yield return null; yield return null;
            var view = Object.FindAnyObjectByType<PlayerViewController>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.StopAllCoroutines();
            view.SetMode(ViewMode.Third);
            yield return new WaitForSeconds(1f); Turn(view, "arret");
            Keys(Key.Q); yield return new WaitForSeconds(0.8f); Turn(view, "visee"); Keys();
            yield return new WaitForSeconds(0.5f);
            Keys(Key.W, Key.LeftShift); yield return new WaitForSeconds(0.6f); Turn(view, "course"); Keys();
            yield return new WaitForSeconds(0.5f);
            Keys(Key.Digit1); yield return new WaitForSeconds(0.2f); Keys(); yield return new WaitForSeconds(1.2f); Turn(view, "danse");
        }

        static void Turn(PlayerViewController view, string name)
        {
            var cam = new GameObject("CheckCamera").AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f;
            var center = view.transform.position + Vector3.up * 1f;
            for (int a = 0; a < 4; a++)
            {
                cam.transform.position = center + Quaternion.Euler(0f, new[] { 0f, 45f, 90f, 180f }[a], 0f) * view.transform.forward * 3.9f + Vector3.up * 0.15f;
                cam.transform.LookAt(center);
                Shoot(cam, 640, 800, $"perso-{name}-{a}");
            }
            Object.Destroy(cam.gameObject);
        }

        /// Visée en jeu, HUD compris : au repos puis pendant un tir, une partie par arme.
        [UnityTest, Timeout(600000)]
        public IEnumerator Sights()
        {
            foreach (var id in new[] { "default", "cyclone", "pistol", "shotgun", "sniper" })
            {
                Seed(); PlugKeyboard();
                var json = File.ReadAllText(MetaProgress.PathOverride);
                json = System.Text.RegularExpressions.Regex.Replace(json, "\"selectedWeapon\": *\"[^\"]*\"", $"\"selectedWeapon\": \"{id}\"")
                    .Replace("\"ownedWeapons\": [", "\"ownedWeapons\": [\"shotgun\", ");
                File.WriteAllText(MetaProgress.PathOverride, json);
                Open("Utopia");
                yield return null; yield return null;
                var view = Object.FindAnyObjectByType<PlayerViewController>();
                var weapon = view.GetComponent<WeaponController>();
                view.GetComponent<PlayerHealth>().Heal(1000f);
                Keys(Key.Q); yield return new WaitForSeconds(1.2f);
                Debug.Log($"CHECK visee {id} : arme={weapon.Weapon.id} viseur={view.viewmodel.Sight != null} lunette={view.ScopeOn} reticuleHud={GameObject.Find("Sight") != null}");
                Assert.AreEqual(id, weapon.Weapon.id);
                Assert.IsNull(GameObject.Find("Sight"), "le réticule du HUD doublerait le viseur");
                WithHud($"visee-{id}");
                view.viewmodel.Recoil.Kick(weapon.EffectiveRecoil); yield return null;
                WithHud($"visee-{id}-tir");
                Keys(); InputSystem.RemoveDevice(keyboard);
            }
        }

        static void WithHud(string name)
        {
            var cam = Camera.main;
            var changed = new System.Collections.Generic.List<Canvas>();
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { changed.Add(c); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            Shoot(cam, 1280, 720, name);
            cam.targetTexture = null; Object.Destroy(rt);
            foreach (var c in changed) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        /// Vagues 1 à 6 enchaînées, puis le chien appelé avec la touche 4 face à une vraie vague.
        [UnityTest, Timeout(600000)]
        public IEnumerator Waves()
        {
            Seed(); PlugKeyboard(); Open("Utopia");
            yield return null; yield return null;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var view = Object.FindAnyObjectByType<PlayerViewController>();
            var health = view.GetComponent<PlayerHealth>();
            var loadout = view.GetComponent<LoadoutController>();
            var weapon = view.GetComponent<WeaponController>();
            bool dogDone = false;
            for (int wave = 1; wave <= 6; wave++)
            {
                float limit = Time.time + 30f;
                while ((waves.CurrentWave < wave || waves.AliveCount == 0) && Time.time < limit) { health.Heal(1000f); yield return null; }
                var kinds = new System.Collections.Generic.List<string>();
                foreach (var e in waves.Alive) kinds.Add(e.Data.id);
                Debug.Log($"CHECK vague {waves.CurrentWave} : {waves.AliveCount} ennemis [{string.Join(",", kinds)}]");
                var start = new System.Collections.Generic.Dictionary<EnemyHealth, Vector3>();
                foreach (var e in waves.Alive) start[e] = e.transform.position;
                for (float t = 0; t < 4f; t += Time.deltaTime) { health.Heal(1000f); yield return null; }
                foreach (var kv in start) if (kv.Key != null && !kv.Key.IsDead)
                    Debug.Log($"CHECK   {kv.Key.Data.id} deplacement={Vector3.Distance(kv.Value, kv.Key.transform.position):F1} m distance={Vector3.Distance(kv.Key.transform.position, view.transform.position):F1} m etat={kv.Key.GetComponent<EnemyController>().State}");
                Shoot(Camera.main, 1280, 720, $"vague-{wave}");

                if (!dogDone && loadout.Model.IsReady("dog") && waves.AliveCount > 0)
                {
                    dogDone = true;
                    weapon.enabled = false; // seul le chien doit pouvoir blesser
                    foreach (var e in waves.Alive) e.GetComponent<UnityEngine.AI.NavMeshAgent>()?.Warp(view.transform.position + view.transform.forward * 5f);
                    yield return null;
                    Keys(Key.Digit4); yield return null; yield return null; Keys(); yield return null;
                    var dog = PetController.Current;
                    Debug.Log($"CHECK chien apparu={dog != null}");
                    if (dog != null)
                    {
                        int before = 0; foreach (var e in waves.Alive) before += e.Health;
                        float walked = 0f; var last = dog.transform.position; int shots = 0;
                        for (float t = 0; t < 12f && dog != null; t += Time.deltaTime)
                        {
                            health.Heal(1000f);
                            walked += Vector3.Distance(last, dog.transform.position); last = dog.transform.position;
                            if (t > shots * 1.5f + 0.5f && shots < 6) DogShot(dog, shots++);
                            yield return null;
                        }
                        int after = 0; foreach (var e in waves.Alive) after += e.Health;
                        Debug.Log($"CHECK chien marche={walked:F1} m, PV ennemis {before} -> {after}, PV chien={(dog != null ? dog.Hp : 0f)}");
                    }
                    weapon.enabled = true;
                }
                foreach (var e in new System.Collections.Generic.List<EnemyHealth>(waves.Alive)) if (e != null) e.Kill();
                yield return new WaitForSeconds(0.3f);
            }
        }

        /// Chaque arme à feu dans les mains de chaque héros : au repos et en visée, vue du côté de la main gauche.
        [UnityTest, Timeout(600000)]
        public IEnumerator Hands()
        {
            Seed(); Open("Home");
            yield return null; yield return null;
            var db = AssetDatabase.LoadAssetAtPath<Game.Data.GameDatabase>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:GameDatabase")[0]));
            var cam = new GameObject("CheckCamera").AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.42f, .45f, .5f);
            var at = new Vector3(0f, 500f, 0f);
            foreach (var hero in db.characters)
                foreach (var weapon in db.weapons)
                {
                    if (hero == null || weapon == null || weapon.melee || weapon.category == Game.Data.WeaponCategory.Melee) continue;
                    var visual = Object.Instantiate(hero.modelPrefab, at, Quaternion.identity);
                    var holder = WeaponHolder.Attach(visual, weapon.ResolveWorldModel(db.placeholders), weapon);
                    foreach (bool aiming in new[] { false, true })
                    {
                        holder.Aiming = aiming;
                        yield return new WaitForSeconds(0.35f);
                        cam.transform.position = at + new Vector3(-2.6f, 1.45f, 2.2f); cam.transform.LookAt(at + Vector3.up * 1.2f);
                        Shoot(cam, 480, 400, $"main-{hero.id.Replace("perso:", "")}-{weapon.id}-{(aiming ? 1 : 0)}");
                    }
                    Object.Destroy(visual);
                }
        }

        /// Mourir → Rejouer → mourir → Menu → redéployer, avec les vrais boutons.
        [UnityTest, Timeout(600000)]
        public IEnumerator DeathLoop()
        {
            Seed(); Open("Utopia");
            yield return null; yield return null;
            for (int round = 0; round < 2; round++)
            {
                var waves = Object.FindAnyObjectByType<WaveManager>();
                float limit = Time.time + 30f;
                while (waves.AliveCount == 0 && Time.time < limit) yield return null;
                Debug.Log($"CHECK partie {round} : vague={waves.CurrentWave} ennemis={waves.AliveCount} temps={Time.timeScale} curseur={Cursor.lockState}");
                var health = Object.FindAnyObjectByType<PlayerHealth>();
                for (int k = 0; k < 4; k++) { health.TakeDamage(100000f, health.transform.position + Vector3.forward); yield return new WaitForSecondsRealtime(0.3f); }
                yield return new WaitForSecondsRealtime(3f);
                WithHud($"mort-{round}");
                var buttons = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None);
                string wanted = round == 0 ? "Rejouer" : "Menu";
                var button = System.Array.Find(buttons, b => b.GetComponentInChildren<UnityEngine.UI.Text>() is { } t && t.text.Contains(wanted));
                Debug.Log($"CHECK mort {round} : bouton {wanted}={button != null} curseur={Cursor.lockState} visible={Cursor.visible}");
                Assert.IsNotNull(button);
                button.onClick.Invoke();
                yield return null; yield return null; yield return null;
            }
            var home = Object.FindAnyObjectByType<GameLauncher>();
            Assert.IsNotNull(home, "retour à l'accueil");
            Debug.Log($"CHECK accueil : temps={Time.timeScale} curseur={Cursor.lockState} argent={Object.FindAnyObjectByType<MetaProgress>().Data.money}");
            home.Deploy(Object.FindAnyObjectByType<MetaProgress>(), false);
            float end = Time.realtimeSinceStartup + 90f;
            while ((Object.FindAnyObjectByType<SliceBootstrap>() == null || Object.FindAnyObjectByType<LoadingVeil>() != null) && Time.realtimeSinceStartup < end) yield return null;
            var again = Object.FindAnyObjectByType<WaveManager>();
            yield return new WaitForSeconds(8f);
            Debug.Log($"CHECK redéploiement : vague={again.CurrentWave} ennemis={again.AliveCount} temps={Time.timeScale}");
        }

        static void DogShot(PetController dog, int index)
        {
            var cam = new GameObject("CheckCamera").AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f;
            var center = dog.transform.position + Vector3.up * 0.5f;
            cam.transform.position = center + dog.transform.right * 2.2f + dog.transform.forward * 1.6f + Vector3.up * 0.7f;
            cam.transform.LookAt(center);
            Shoot(cam, 720, 540, $"chien-{index}");
            Object.Destroy(cam.gameObject);
        }
    }
}
#endif
