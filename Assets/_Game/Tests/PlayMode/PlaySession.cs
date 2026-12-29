#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Session pilotée à la souris dans l'accueil et la boutique, photographiée à chaque étape (à lancer à la main) :
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PlaySession → tools/work/cap/session-*.png
    /// Les clics passent par la position à l'écran : un élément recouvert ou inerte ne réagit pas, comme en vrai.
    /// `save-session.json` à la racine (facultatif) sert de sauvegarde de départ.
    [Explicit]
    public class PlaySession
    {
        const string Out = "tools/work/cap";
        const string SeedSave = "save-session.json";
        RenderTexture ui, world;
        VisualElement root;
        int step;

        [UnityTest, Timeout(300000)]
        public IEnumerator HomeAndShop()
        {
            Time.timeScale = 1f; // l'écran de fin du contrôle précédent met le temps en pause
            Directory.CreateDirectory(Out);
            if (File.Exists(SeedSave)) File.Copy(SeedSave, MetaProgress.PathOverride, true);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var document = Object.FindAnyObjectByType<UIDocument>();
            ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            world = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            root = document.rootVisualElement;
            yield return new WaitForSeconds(1f);

            yield return Shot("accueil");
            yield return Click(root.Q("char-next"), "accueil-perso-suivant", 0.6f);
            yield return Click(root.Q("char-prev"), "accueil-perso-precedent", 0.6f);
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.6f);
            yield return Shot("armes");
            yield return Click(root.Q("shop-tab-player"), "perso", 0.8f);
            yield return Click(root.Q("shop-next"), "perso-suivant", 0.8f);
            yield return Click(root.Q("shop-next"), "perso-suivant2", 0.8f);
            yield return Click(root.Q("shop-tab-accessories"), "masques", 0.8f);
            yield return Click(Tile("shop-acc-grid", 2), "masque-clic", 0.8f);
            yield return Click(root.Q("shop-acc-equip"), "masque-equipe", 0.8f);
            yield return Click(root.Q("shop-acc-subtab-costume"), "costumes", 0.8f);
            yield return Click(Tile("shop-acc-grid", 0), "costume-aucun", 0.8f);
            yield return Click(root.Q("shop-acc-equip"), "costume-aucun-equipe", 0.8f);
            yield return Click(Tile("shop-acc-grid", 1), "costume1-clic", 0.8f);
            yield return Click(Tile("shop-acc-grid", 2), "costume2-clic", 0.8f);
            yield return Click(root.Q("shop-acc-equip"), "costume-equipe", 0.8f);
            yield return Click(root.Q("shop-acc-subtab-dance"), "danses", 0.8f);
            var dances = root.Q<ScrollView>("shop-dance-grid").Query(className: "dcard").ToList();
            for (int i = 0; i < 2; i++)
            {
                yield return Click(dances[i], $"danse{i}-a", 0.7f);
                yield return new WaitForSeconds(0.8f);
                yield return Shot($"danse{i}-b");
            }
            yield return Click(root.Q("shop-tab-boost"), "boosts", 0.8f);
            yield return Click(root.Q<ScrollView>("shop-boost-grid").Query(className: "gridcell").AtIndex(1), "boost-clic", 0.8f);
            yield return Click(root.Q("shop-tab-consumables"), "consommables", 0.8f);
            yield return Click(Tile("shop-consumables-grid", 3), "consommable-clic", 0.8f);
            yield return Click(root.Q("shop-close"), "accueil-retour", 0.8f);
            Camera.main.targetTexture = null;
        }

        /// Une vraie partie au clavier (jeu-*.jpg) : marcher, courir, danser, tirer, recharger, encaisser, mourir.
        /// Les gros plans « ennemi » viennent d'une caméra de côté : on y voit l'arme et les jambes.
        [UnityTest, Timeout(300000)]
        public IEnumerator Game()
        {
            Directory.CreateDirectory(Out);
            if (File.Exists(SeedSave)) File.Copy(SeedSave, MetaProgress.PathOverride, true);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; // fenêtre de jeu sans focus
            keyboard = InputSystem.AddDevice<Keyboard>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            var view = Object.FindAnyObjectByType<PlayerViewController>();
            var weapon = Object.FindAnyObjectByType<WeaponController>();
            var health = motor.GetComponent<PlayerHealth>();
            view.SetMode(ViewMode.First);
            int shots = 0, hits = 0; weapon.Fired += () => shots++; weapon.HitConfirmed += (_, __, ___) => hits++;
            yield return new WaitForSeconds(0.5f);
            yield return GameShot("depart-1p");

            yield return Hold(0.6f, Key.Digit1);
            Debug.Log($"SESSION-danse en cours={motor.GetComponent<PlayerDance>().IsDancing} vue={view.Mode}");
            yield return GameShot("danse-a");
            yield return new WaitForSeconds(0.7f);
            yield return GameShot("danse-b");

            var from = motor.transform.position;
            yield return Hold(0.7f, Key.W);
            Debug.Log($"SESSION-marche {Vector3.Distance(from, motor.transform.position):F1} m, danse stoppée={!motor.GetComponent<PlayerDance>().IsDancing} vue={view.Mode}");
            yield return Hold(0.1f, Key.V);
            keys = new[] { Key.W, Key.LeftShift }; Send();
            yield return new WaitForSeconds(0.8f);
            yield return GameShot("course-3p");
            Release();
            yield return new WaitForSeconds(0.6f);
            HeroShot(motor.transform, "heros-face", 25f); HeroShot(motor.transform, "heros-dos", 200f);

            float limit = Time.time + 25f;
            while (waves.AliveCount == 0 && Time.time < limit) yield return null;
            Debug.Log($"SESSION-vague {waves.CurrentWave} vivants={waves.AliveCount} apres {Time.timeSinceLevelLoad:F0}s");
            var enemies = new System.Collections.Generic.List<EnemyHealth>(waves.Alive);
            for (int e = 0; e < Mathf.Min(3, enemies.Count); e++)
                for (int k = 0; k < 3; k++) { yield return new WaitForSeconds(0.22f); EnemyShot(enemies[e], $"ennemi{e}-{k}"); }

            for (int k = 0; k < 4; k++)
            {
                var target = Nearest(waves, motor.transform.position);
                if (target != null) Aim(motor, target.transform.position + Vector3.up * 1.2f);
                if (health.Health < 60f) health.Heal(100f);
                yield return new WaitForSeconds(1.2f);
                if (k == 1) { yield return Hold(0.1f, Key.V); }
                if (k == 3) { keys = new[] { Key.Q }; Send(); yield return new WaitForSeconds(0.4f); yield return GameShot("visee"); Release(); yield return Hold(0.1f, Key.V); }
                yield return GameShot($"combat{k}");
                if (target != null) { var c = target.GetComponent<EnemyController>(); Debug.Log($"SESSION-ennemi {target.name} etat={c.State} vitesse={c.MoveSpeed:F1} distance={Vector3.Distance(target.transform.position, motor.transform.position):F0}"); EnemyShot(target, $"proche{k}"); }
            }
            Debug.Log($"SESSION-tir tirs={shots} touches={hits} vie={health.Health:F0} vivants={waves.AliveCount}");
            yield return Hold(0.3f, Key.F);
            yield return GameShot("recharge");
            for (int k = 0; k < 3 && !view.IsDead; k++)
            {
                health.TakeDamage(100000f, motor.transform.position + Vector3.forward * 4f);
                yield return new WaitForSecondsRealtime(0.2f); // la mort met le temps en pause
            }
            yield return new WaitForSecondsRealtime(0.9f);
            yield return GameShot("mort");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return GameShot("fin");
        }

        Keyboard keyboard;
        Key[] keys = new Key[0];

        void Send() { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
        void Release() { keys = new Key[0]; Send(); }
        IEnumerator Hold(float seconds, params Key[] pressed)
        {
            keys = pressed; Send();
            yield return new WaitForSeconds(seconds);
            Release();
            yield return null; yield return null;
        }

        static void Aim(PlayerMotor motor, Vector3 at)
        {
            var look = motor.GetComponent<PlayerLook>();
            var want = Quaternion.LookRotation(at - look.cameraPivot.position).eulerAngles;
            look.AddLook(new Vector2(Mathf.DeltaAngle(motor.transform.eulerAngles.y, want.y), look.Pitch - Mathf.DeltaAngle(0f, want.x)) / look.sensitivity);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 0.01f ? v : Vector3.forward; }

        static EnemyHealth Nearest(WaveManager waves, Vector3 from)
        {
            EnemyHealth best = null;
            foreach (var e in waves.Alive)
                if (e != null && (best == null || (e.transform.position - from).sqrMagnitude < (best.transform.position - from).sqrMagnitude)) best = e;
            return best;
        }

        /// Le héros arme en main, vu de près : cou, épaules et nuque.
        void HeroShot(Transform hero, string name, float side)
        {
            var go = new GameObject("SideCamera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f;
            Vector3 center = hero.position + Vector3.up * 1.3f;
            go.transform.position = center + hero.rotation * Quaternion.Euler(0f, side, 0f) * Vector3.forward * 2.2f + Vector3.up * 0.2f;
            go.transform.LookAt(center);
            Save(cam, 1000, 1000, name);
            Object.Destroy(go);
        }

        void EnemyShot(EnemyHealth enemy, string name)
        {
            if (enemy == null) return;
            var go = new GameObject("SideCamera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f;
            Vector3 center = enemy.transform.position + Vector3.up;
            go.transform.position = center + enemy.transform.right * 2.2f + enemy.transform.forward * 1.9f + Vector3.up * 0.3f;
            go.transform.LookAt(center);
            Save(cam, 720, 720, name);
            Object.Destroy(go);
        }

        /// Un canvas « overlay » n'est pas rendu par Camera.Render : on l'attache à la caméra le temps du cliché.
        IEnumerator GameShot(string name)
        {
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            var hd = new RenderTexture(1920, 1080, 24); cam.targetTexture = hd; // le HUD se dessine à la taille du cliché
            yield return null;
            foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)) t.SetAllDirty(); // lettres recalculées en 1080p
            Canvas.ForceUpdateCanvases();
            Save(cam, 1920, 1080, name);
            cam.targetTexture = null; Object.Destroy(hd);
            foreach (var c in canvases) if (c != null && c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        void Save(Camera cam, int width, int height, string name)
        {
            var rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
            var previous = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = previous;
            File.WriteAllBytes($"{Out}/jeu-{step++:00}-{name}.jpg", tex.EncodeToJPG(85));
            Object.Destroy(rt); Object.Destroy(tex);
        }

        VisualElement Tile(string grid, int index) => root.Q<ScrollView>(grid).Query(className: "gridcell").AtIndex(index);

        /// Appui + relâchement au centre de l'élément, distribués par le panneau à ce qui se trouve vraiment dessous.
        IEnumerator Click(VisualElement target, string name, float wait)
        {
            if (target == null) { Debug.LogError($"SESSION {name}: élément absent"); yield break; }
            Vector2 at = target.worldBound.center;
            var hit = target.panel.Pick(at);
            bool reached = hit != null && (hit == target || target.Contains(hit));
            Debug.Log($"SESSION {name}: clic {at} visible={target.resolvedStyle.display == DisplayStyle.Flex && target.worldBound.width > 1} atteint={reached} ({hit?.name}/{hit?.GetType().Name})");
            var tree = target.panel.visualTree;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(down);
            yield return null;
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(up);
            yield return new WaitForSeconds(wait);
            yield return Shot(name);
        }

        IEnumerator Shot(string name)
        {
            yield return null;
            Color[] a = Read(world), b = Read(ui);
            for (int i = 0; i < a.Length; i++) a[i] = b[i] + a[i] * (1f - b[i].a);
            var tex = new Texture2D(world.width, world.height, TextureFormat.RGB24, false);
            tex.SetPixels(a); tex.Apply();
            File.WriteAllBytes($"{Out}/session-{step++:00}-{name}.jpg", tex.EncodeToJPG(85));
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
    }
}
#endif
