#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : les mouvements en plus, joués par le vrai jeu dans l'arène Slice. → tools/work/cap/mvt/<nom>-<n>.jpg
    [Explicit]
    public class EnemyMotionCaptures
    {
        const string Out = "tools/work/cap/mvt";
        EnemySpawner spawner;
        AnimationLibrary library;
        MotionLibrary all;
        Camera cam;
        Vector3 place, toCamera;
        Transform player;

        [TearDown] public void End() { Time.captureDeltaTime = 0f; Time.timeScale = 1f; if (library != null && all != null) { library.motions = all; } }

        IEnumerator Load()
        {
            Time.timeScale = 1f; TestPulse.Begin();
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            spawner = Object.FindAnyObjectByType<EnemySpawner>();
            library = spawner.context.database.animationLibrary; all = library.motions;
            spawner.player.GetComponentInParent<PlayerHealth>().incomingMult = 0f;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var gun in Object.FindObjectsByType<WeaponController>(FindObjectsInactive.Exclude)) gun.enabled = false;
            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
            player = Object.FindAnyObjectByType<PlayerMotor>().transform;
            foreach (var body in player.GetComponentsInChildren<Renderer>()) body.enabled = false;
            var main = Camera.main;
            cam = new GameObject("PhotoCam").AddComponent<Camera>();
            cam.CopyFrom(main); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.fieldOfView = 40f; cam.cullingMask &= ~(1 << 5);
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return null;
            if (!Open(player.position, out place, out toCamera)) place = new Vector3(0f, player.position.y, 0f);
            Time.captureDeltaTime = 1f / 60f;
        }

        /// Endroit plat, libre sur 5 m autour, soleil dans le dos du photographe.
        static bool Open(Vector3 near, out Vector3 spot, out Vector3 way)
        {
            var sun = Vector3.forward;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) sun = l.transform.forward;
            sun.y = 0f; way = -sun.normalized; spot = default;
            for (float r = 6f; r < 60f; r += 2f)
                for (int a = 0; a < 360; a += 15)
                {
                    var at = near + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(at, out var hit, 0.6f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - near.y) > 0.5f) continue;
                    bool free = true;
                    for (int b = 0; b < 360 && free; b += 20)
                        free = !Physics.Raycast(hit.position + Vector3.up * 0.8f, Quaternion.Euler(0f, b, 0f) * Vector3.forward, 6.5f)
                            && !NavMesh.Raycast(hit.position, hit.position + Quaternion.Euler(0f, b, 0f) * Vector3.forward * 4f, out _, NavMesh.AllAreas);
                    if (!free) continue;
                    spot = hit.position; return true;
                }
            return false;
        }

        EnemyHealth Spawn(string id, float yaw, float still)
        {
            var enemy = spawner.Spawn(spawner.context.database.enemies.First(e => e != null && e.id == id), place, 1);
            enemy.transform.rotation = Quaternion.LookRotation(toCamera) * Quaternion.Euler(0f, yaw, 0f);
            if (still > 0f) enemy.GetComponent<EnemyController>().Suppress(still);
            return enemy;
        }

        void Only(params string[] keys)
        {
            var some = ScriptableObject.CreateInstance<MotionLibrary>();
            some.motions = all.motions.Where(m => keys.Contains(m.key) || !m.key.StartsWith("death_")).ToArray();
            library.motions = some;
        }

        IEnumerator Film(string name, EnemyHealth enemy, float size, params float[] at)
        {
            float start = Time.time;
            for (int i = 0; i < at.Length; i++)
            {
                while (Time.time - start < at[i])
                {
                    if (Time.timeScale == 0f) // menu ouvert, partie finie... : on le dit et on continue
                    {
                        var hero = player.GetComponent<PlayerHealth>();
                        Debug.Log($"[planche] temps arrêté pendant {name}-{i + 1} : vie {hero.Health}, joueur en {player.position}");
                        Time.timeScale = 1f;
                    }
                    yield return null;
                }
                string shot = $"{name}-{i + 1}";
                Late.Do(() =>
                {
                var spine = enemy.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Hips");
                var look = spine != null ? new Vector3(spine.position.x, enemy.transform.position.y + 0.8f * size, spine.position.z) : place;
                cam.transform.position = look + (toCamera * 3.5f + Vector3.up * 0.7f) * size;
                cam.transform.LookAt(look);
                Shot(shot);
                });
                yield return null;
            }
            Object.Destroy(enemy.gameObject);
            yield return null;
        }

        void Shot(string name)
        {
            var rt = new RenderTexture(720, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(720, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 720, 720), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            string folder = name.StartsWith("neuf") ? "tools/work/animations/tmp" : Out; // contrôle, hors planche
            Directory.CreateDirectory(folder);
            File.WriteAllBytes($"{folder}/{name}.jpg", tex.EncodeToJPG(90));
            Object.Destroy(rt); Object.Destroy(tex);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Deaths_Hits_Blast()
        {
            yield return Load();
            foreach (var (key, id) in new[] { ("death_back", "shooter"), ("death_front", "cryo"), ("death_drop", "medic"), ("death_blown", "grenadier"), ("death_belly", "toxic"), ("death_slow", "boss"), ("death_shock", "shooter") })
            {
                Only(key);
                var enemy = Spawn(id, 60f, 0f);
                enemy.GetComponent<EnemyController>().Suppress(9f, key == "death_shock" ? SuppressCause.Shock : SuppressCause.None);
                yield return new WaitForSeconds(0.5f);
                enemy.ApplyDamage(999999);
                float end = all.Find(key).clip.length;
                yield return Film(key, enemy, enemy.Data.scale, 0.15f, end * 0.4f, end * 0.65f, end + 0.1f);
            }
            library.motions = all;
            foreach (var (key, height) in new[] { ("hit_corps", 1f), ("hit_face", 1.7f) })
            {
                var enemy = Spawn("shooter", 40f, 0f);
                yield return new WaitForSeconds(0.5f);
                enemy.TakeHit(enemy.transform.position + Vector3.up * height, 0.01f);
                yield return Film(key, enemy, 1f, 0.1f, 0.3f, 0.55f, 1f);
            }
            foreach (var (name, id) in new[] { ("souffle", "shooter"), ("souffle-tank", "tank"), ("souffle-vivant", "shooter") })
            {
                var enemy = Spawn(id, 80f, 9f);
                yield return new WaitForSeconds(0.5f);
                var centre = enemy.transform.position + enemy.transform.forward * 1.6f;
                BlastEffect.Spawn(centre + Vector3.up * 0.4f, 5f);
                if (name == "souffle-vivant") typeof(EnemyHealth).GetProperty("Health").SetValue(enemy, 5000);
                AreaDamage.Apply(new[] { enemy }, centre, 5f, name == "souffle-vivant" ? 40f : 999999f);
                yield return Film(name, enemy, enemy.Data.scale, 0.12f, 0.32f, 0.6f, 1.9f);
            }
            {
                var enemy = Spawn("bomber", 80f, 9f);
                yield return new WaitForSeconds(0.5f);
                enemy.Kill();
                yield return Film("bomber", enemy, 1f, 0.12f, 0.3f, 0.6f, 1.9f);
            }
            foreach (var (name, cause) in new[] { ("emp", SuppressCause.Shock), ("flash", SuppressCause.Flash) })
            {
                var enemy = Spawn("shooter", 40f, 0f);
                enemy.GetComponent<EnemyController>().Suppress(5f, cause);
                yield return Film(name, enemy, 1f, 0.5f, 1.2f, 2f, 3f);
            }
        }

        /// Le joueur, invisible, à cette distance sur le côté : l'ennemi se voit de profil.
        void PlayerAt(float distance)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            var side = Quaternion.Euler(0f, 90f, 0f) * toCamera;
            var to = place + side * distance;
            for (float d = distance; d > 1f; d -= 1f) // jamais hors de l'arène
            {
                if (NavMesh.SamplePosition(place + side * d, out var hit, 0.6f, NavMesh.AllAreas)) { to = hit.position; break; }
                if (NavMesh.SamplePosition(place - side * d, out hit, 0.6f, NavMesh.AllAreas)) { to = hit.position; break; }
            }
            player.position = to + Vector3.up * 0.1f;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        /// Projections : voiture, explosion proche, explosion plus loin.
        [UnityTest, Timeout(240000), Explicit]
        public IEnumerator NewThrows()
        {
            yield return Load();
            {
                var enemy = Spawn("shooter", 90f, 9f);
                yield return new WaitForSeconds(0.5f);
                EnemyThrow.On(enemy).Launch(ImpactRules.Launch(-enemy.transform.forward, 11f, 0f, 1f, true), 1f, 1f, null, new Bounds(place, Vector3.one * 60f));
                var thrown = enemy.GetComponent<EnemyThrow>();
                float start = Time.time;
                IEnumerator Take(string name)
                {
                    Late.Do(() =>
                    {
                        var hips = enemy.GetComponentsInChildren<Transform>().First(t => t.name == "Hips");
                        cam.transform.position = hips.position + toCamera * 3.6f + Vector3.up * 0.8f; cam.transform.LookAt(hips.position);
                        Shot(name);
                    });
                    yield return null;
                }
                while (Time.time - start < 0.18f) yield return null;
                yield return Take("neuf-vol-1");
                while (Time.time - start < 0.36f) yield return null;
                yield return Take("neuf-vol-2");
                while (thrown.Phase != ThrowPhase.Lying && Time.time - start < 6f) yield return null;
                for (int i = 0; i < 20; i++) yield return null;
                yield return Take("neuf-sol");
                while (thrown.Phase != ThrowPhase.Rising && Time.time - start < 8f) yield return null;
                for (int i = 0; i < 28; i++) yield return null;
                Debug.Log($"[planche] relevé {enemy.GetComponentInChildren<EnemyAnimator>().LastMotion}");
                yield return Take("neuf-releve");
                Object.Destroy(enemy.gameObject);
            }
            {
                var enemy = Spawn("shooter", 90f, 9f);
                yield return new WaitForSeconds(0.5f);
                var centre = enemy.transform.position + enemy.transform.forward * 1.2f;
                BlastEffect.Spawn(centre + Vector3.up * 0.4f, 4f);
                AreaDamage.Apply(new[] { enemy }, centre, 4f, 400f);
                yield return Film("neuf-grenade", enemy, 1f, 0.15f, 0.28f, 0.45f, 1.6f);
            }
            {
                var enemy = Spawn("shooter", 20f, 9f); // de travers : il doit se tourner
                yield return new WaitForSeconds(0.5f);
                var centre = enemy.transform.position + Quaternion.Euler(0f, 90f, 0f) * toCamera * 2.8f;
                BlastEffect.Spawn(centre + Vector3.up * 0.4f, 4f);
                AreaDamage.Apply(new[] { enemy }, centre, 4f, 9999f);
                yield return Film("neuf-grenade-loin", enemy, 1f, 0.15f, 0.4f, 0.8f, 1.7f);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Attacks_And_Actions()
        {
            yield return Load();
            foreach (var (id, far) in new[] { ("rusher", 1.6f), ("berserker", 1.6f), ("juggernaut", 1.9f), ("boss", 5.5f), ("shooter", 6f), ("sniper", 7f), ("toxic", 6f), ("shielder", 6f) })
            {
                PlayerAt(far);
                var enemy = Spawn(id, 90f, 0f);
                var animator = enemy.GetComponentInChildren<EnemyAnimator>();
                if (id == "juggernaut" || id == "boss") enemy.GetComponent<EnemyActions>().enabled = false;
                float limit = Time.time + 4f;
                while (enemy.GetComponent<EnemyController>().State != EnemyState.Attack && Time.time < limit) yield return null;
                yield return Film("attaque-" + id, enemy, enemy.Data.scale, 0.25f, 0.5f, 0.8f, 1.2f);
                Debug.Log($"[planche] {id} : {animator.LastMotion}");
            }
            foreach (var id in new[] { "shooter", "rusher", "berserker", "bomber", "juggernaut", "ghost", "boss", "tank" }) // allures
            {
                PlayerAt(11f);
                var enemy = Spawn(id, 90f, 0f);
                yield return Film("allure-" + id, enemy, enemy.Data.scale, 0.8f, 1f, 1.2f, 1.4f);
            }
            var acted = typeof(EnemyAnimator).GetMethod("OnActed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var (id, act) in new[] { ("grenadier", SpecialAct.Throw), ("medic", SpecialAct.Heal), ("commander", SpecialAct.Order) })
            {
                PlayerAt(6f);
                var enemy = Spawn(id, 60f, 0f);
                yield return new WaitForSeconds(1.5f);
                acted.Invoke(enemy.GetComponentInChildren<EnemyAnimator>(), new object[] { act });
                yield return Film("geste-" + id, enemy, 1f, 0.3f, 0.7f, 1.1f, 1.6f);
            }
            {
                PlayerAt(14f);
                var enemy = Spawn("sniper", 90f, 0f);
                yield return null;
                var actions = enemy.GetComponent<EnemyActions>();
                Debug.Log($"[planche] sniper couché {actions.TryProne()}");
                yield return Film("couche", enemy, 1f, 0.5f, 1.2f, 2f, 3f);
            }
            foreach (string id in new[] { "rusher", "ghost" })
            {
                PlayerAt(11f);
                var enemy = Spawn(id, 90f, 0f);
                yield return new WaitForSeconds(0.5f);
                Debug.Log($"[planche] roulade {enemy.GetComponent<EnemyActions>().TryRoll(1f)}");
                yield return Film("roulade-" + id, enemy, 1f, 0.15f, 0.35f, 0.55f, 0.85f);
            }
            foreach (string id in new[] { "boss", "juggernaut" })
            {
                PlayerAt(2.8f);
                var enemy = Spawn(id, 90f, 0f);
                var actions = enemy.GetComponent<EnemyActions>();
                float limit = Time.time + 12f;
                while (actions.Current != EnemyActions.Slam && Time.time < limit) yield return null;
                yield return Film("frappe-" + id, enemy, enemy.Data.scale * 1.35f, 0.5f, 1.1f, 1.55f, 2.2f);
            }
        }

        /// Les 16 ennemis avec leur arme, puis le Tank qui frappe. → arme-<ennemi>-1.jpg (tenue), -2.jpg (visée ou coup)
        [UnityTest, Timeout(240000)]
        public IEnumerator Weapons()
        {
            yield return Load();
            foreach (var data in spawner.context.database.enemies.Where(e => e != null))
            {
                PlayerAt(data.melee ? 1.9f : 6f);
                var enemy = Spawn(data.id, 55f, 1.2f);
                enemy.GetComponent<EnemyActions>().enabled = false;
                yield return Film("arme-" + data.id, enemy, data.scale, 0.9f);
            }
            {
                PlayerAt(2.2f);
                var tank = Spawn("tank", 90f, 0f);
                for (int blow = 0; blow < 3; blow++)
                {
                    bool landed = false; System.Action<bool> on = _ => landed = true;
                    var controller = tank.GetComponent<EnemyController>();
                    controller.PunchLanded += on;
                    float limit = Time.time + 6f;
                    while (!landed && Time.time < limit) yield return null;
                    controller.PunchLanded -= on;
                    Debug.Log($"[planche] tank {blow} {tank.GetComponentInChildren<EnemyAnimator>().LastMotion} {landed}");
                    string shot = $"tank-coup-{blow + 1}";
                    Late.Do(() =>
                    {
                        var look = tank.transform.position + Vector3.up * 1.05f;
                        cam.transform.position = look + (toCamera * 3.5f + Vector3.up * 0.7f) * 1.34f; cam.transform.LookAt(look);
                        Shot(shot);
                    });
                    yield return null;
                }
                Object.Destroy(tank.gameObject);
                yield return null;
            }
            { // la pierre en vol, vers un joueur perché
                PlayerAt(6f);
                var perch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                perch.transform.localScale = new Vector3(2f, 1f, 2f);
                perch.transform.position = player.position + Vector3.up * 4f;
                var body = player.GetComponent<CharacterController>();
                body.enabled = false; player.position = perch.transform.position + Vector3.up * 0.6f; body.enabled = true;
                Physics.SyncTransforms();
                var tank = Spawn("tank", 90f, 0f);
                GameObject rock = null;
                float limit = Time.time + 20f;
                while ((rock = GameObject.Find("TankRock")) == null && Time.time < limit) yield return null;
                Debug.Log($"[planche] pierre {rock != null}");
                foreach (int shot in new[] { 1, 2 })
                {
                    for (int i = 0; i < 15 && rock != null; i++) yield return null;
                    if (rock == null) break;
                    Late.Do(() =>
                    {
                        if (rock == null) return;
                        var middle = (tank.transform.position + Vector3.up * 1.2f + rock.transform.position) * 0.5f;
                        cam.transform.position = middle + toCamera * 9f + Vector3.up * 0.8f; cam.transform.LookAt(middle);
                        Shot($"tank-pierre-{shot}");
                    });
                    yield return null;
                }
                Object.Destroy(tank.gameObject); Object.Destroy(perch);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Hero()
        {
            yield return Load();
            foreach (var body in player.GetComponentsInChildren<Renderer>(true)) body.enabled = true;
            player.GetComponent<PlayerInputBridge>().enabled = false;
            player.GetComponent<PlayerViewController>().SetMode(ViewMode.Third);
            var motor = player.GetComponent<PlayerMotor>(); var avatar = player.GetComponent<PlayerAvatar>();
            foreach (var (name, move, run, yaw) in new[] { ("recule", Vector2.down, false, 60f), ("cote-gauche", Vector2.left, false, 40f), ("cote-droit", Vector2.right, false, 40f), ("glissade", Vector2.up, true, 90f), ("saut", Vector2.up, false, 90f), ("recharge", Vector2.zero, false, 40f) })
            {
                PlayerAt(0f);
                player.rotation = Quaternion.LookRotation(toCamera) * Quaternion.Euler(0f, yaw, 0f);
                motor.SetMoveInput(move, run);
                yield return new WaitForSeconds(0.6f);
                if (name == "glissade") Debug.Log($"[planche] glissade {motor.RequestSlide()}");
                if (name == "saut") motor.RequestJump();
                if (name == "recharge") avatar.PlayReload(2f);
                float start = Time.time; float[] at = name == "glissade" ? new[] { 0.1f, 0.3f, 0.5f, 0.7f } : new[] { 0.2f, 0.4f, 0.6f, 0.9f };
                for (int i = 0; i < 4; i++)
                {
                    while (Time.time - start < at[i]) yield return null;
                    string shot = $"heros-{name}-{i + 1}";
                    Late.Do(() =>
                    {
                        var look = player.position + Vector3.up * 0.8f;
                        cam.transform.position = look + toCamera * 4f + Vector3.up * 0.7f; cam.transform.LookAt(look);
                        Shot(shot);
                    });
                    yield return null;
                }
                motor.SetMoveInput(Vector2.zero, false);
                yield return new WaitForSeconds(2f);
            }
        }
    }
}
#endif
