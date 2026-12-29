using System;
using System.IO;
using Game.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Captures de contrôle visuel en ligne de commande (aucune fenêtre, aucune scène du projet modifiée) :
    /// Unity -batchmode -quit -executeMethod Game.Runtime.Editor.VisualCapture.Enemies -captureOut dossier -captureIds grenadier,bomber
    /// Méthodes : AssignAndCapture, Enemies, Masks, Weapons, Objects, EnemyActions, LoadoutProps. Rendu URP réel, modèles et clips du projet.
    public static class VisualCapture
    {
        const int W = 360, H = 460;
        static readonly float[] Turn = { 0f, 90f, 180f };

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }

        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
        static bool Wanted(string id) { string ids = Arg("-captureIds", ""); return ids == "" || Array.IndexOf(ids.Split(','), id) >= 0; }

        static Camera Stage()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.6f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.42f, 0.45f, 0.5f);
            cam.fieldOfView = 28f; cam.nearClipPlane = 0.02f;
            return cam;
        }

        static void Aim(Camera cam, Vector3 target, float yaw, float distance, float pitch = 6f)
        {
            cam.transform.position = target + Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward * distance;
            cam.transform.LookAt(target);
        }

        static void Shoot(Camera cam, Texture2D sheet, int col, int row, int rows)
        {
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt; cam.aspect = (float)W / H; cam.Render();
            RenderTexture.active = rt;
            sheet.ReadPixels(new Rect(0, 0, W, H), col * W, (rows - 1 - row) * H);
            RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        }

        static void Save(Texture2D sheet, string name)
        {
            string dir = Arg("-captureOut", "docs/captures-ennemis"); Directory.CreateDirectory(dir);
            sheet.Apply(); File.WriteAllBytes($"{dir}/{name}.jpg", sheet.EncodeToJPG(88));
            Debug.Log($"VisualCapture: {dir}/{name}.jpg");
        }

        static GameObject Spawn(GameObject model, float scale)
        {
            var go = UnityEngine.Object.Instantiate(model);
            go.transform.localScale = Vector3.one * scale;
            if (go.GetComponent<Animator>() == null) go.AddComponent<Animator>();
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            return go;
        }

        /// Applique la pose puis fige la peau dans un maillage statique : hors Play Mode, le skinning GPU
        /// ne se met pas à jour entre deux rendus de la même image.
        static void Pose(GameObject go, AnimationClip clip, float t)
        {
            if (clip != null) clip.SampleAnimation(go, t * clip.length);
            foreach (var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var baked = skin.transform.Find("Baked");
                if (baked == null)
                {
                    baked = new GameObject("Baked", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    baked.SetParent(skin.transform, false);
                    baked.GetComponent<MeshFilter>().sharedMesh = new Mesh();
                    baked.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                }
                skin.BakeMesh(baked.GetComponent<MeshFilter>().sharedMesh, true);
                baked.GetComponent<MeshFilter>().sharedMesh.RecalculateBounds();
                skin.enabled = false;
            }
        }

        /// Branche les modèles présents puis capture tout (un seul lancement de Unity).
        public static void AssignAndCapture() { AssignImportedArt.Assign(); Enemies(); Masks(); Weapons(); }

        /// Un passage pour tout ce qui dépend des nouveaux imports : art, danses, scène Utopia.
        public static void AssignAndBuildUtopia() { AssignImportedArt.Assign(); Dances(); UtopiaSceneBuilder.Build(); }

        /// Chaque danse sur le héros : 6 instants, de face.
        public static void Dances()
        {
            var cam = Stage(); var db = Db;
            foreach (var d in db.dances)
            {
                if (d == null || d.animationClip == null) { Debug.LogWarning($"VisualCapture: danse sans clip {d?.id}"); continue; }
                var go = Spawn(db.characters[0].ResolveModel(db.placeholders), 1f);
                var sheet = new Texture2D(W * 6, H, TextureFormat.RGB24, false);
                for (int i = 0; i < 6; i++)
                {
                    Pose(go, d.animationClip, (i + 0.5f) / 6f);
                    Aim(cam, new Vector3(0f, 0.95f, 0f), 0f, 5.6f); Shoot(cam, sheet, i, 0, 1);
                }
                Debug.Log($"VisualCapture: {d.id} {d.animationClip.length:0.0}s");
                Save(sheet, d.id.Replace(':', '_'));
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// À ~5 m : face, profil, dos × arrêt, marche, course.
        public static void Enemies()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary; // Stage d'abord : NewScene décharge les assets
            foreach (var e in db.enemies)
            {
                if (e == null || !Wanted(e.id)) continue;
                var go = Spawn(e.modelPrefab != null ? e.modelPrefab : db.placeholders.GetEnemyPlaceholder(), e.scale);
                var poses = new[] { (lib.idle, 0.3f), (lib.walk, 0.1f), (lib.run, 0.2f) };
                var sheet = new Texture2D(W * 9, H, TextureFormat.RGB24, false);
                for (int p = 0; p < poses.Length; p++)
                {
                    Pose(go, poses[p].Item1, poses[p].Item2);
                    for (int a = 0; a < 3; a++) { Aim(cam, new Vector3(0f, 0.92f * e.scale, 0f), Turn[a], 5f * e.scale); Shoot(cam, sheet, p * 3 + a, 0, 1); }
                }
                Save(sheet, $"ennemi-{e.id}");
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// Chaque arme avec modèle : vitrine, 3ᵉ personne (face, profil, dos en course) et 1ʳᵉ personne (hanche, visée).
        public static void Weapons()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary;
            foreach (var w in db.weapons)
            {
                if (w == null || w.modelPrefab == null || !Wanted(w.id)) continue;
                var sheet = new Texture2D(W * 6, H, TextureFormat.RGB24, false);
                var holder = new GameObject("Avatar");
                var avatar = holder.AddComponent<PlayerAvatar>();
                avatar.Init(db.characters[1].ResolveModel(db.placeholders), null, null, w.modelPrefab, w);
                for (int a = 0; a < 4; a++)
                {
                    var model = holder.transform.GetChild(0).gameObject;
                    Pose(model, a == 3 ? lib.run : lib.attack, a == 3 ? 0.2f : 0.35f);
                    Aim(cam, new Vector3(0f, 0.95f, 0f), new[] { 0f, 90f, -60f, 40f }[a], 4.2f);
                    Shoot(cam, sheet, a, 0, 1);
                }
                UnityEngine.Object.DestroyImmediate(holder);

                float fov = cam.fieldOfView; cam.fieldOfView = 60f; cam.nearClipPlane = 0.02f;
                cam.transform.SetPositionAndRotation(Vector3.up * 1.6f, Quaternion.identity);
                var vm = new GameObject("Viewmodel").AddComponent<ViewmodelController>();
                vm.Init(w, cam, null, null, null);
                for (int a = 0; a < 2; a++) { vm.ApplyPose(a); if (a == 1) cam.fieldOfView = AdsModel.FovAds; Shoot(cam, sheet, 4 + a, 0, 1); }
                UnityEngine.Object.DestroyImmediate(vm.gameObject); cam.fieldOfView = fov;
                Save(sheet, $"arme-{w.id}");
            }
        }

        /// Chaque héros sans costume ni masque : pose d'origine puis chaque animation (ligne 1 de face, ligne 2 de trois quarts).
        public static void Characters()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary;
            var clips = new System.Collections.Generic.List<AnimationClip> { null, lib.lobby, lib.idle, lib.walk, lib.run, lib.attack };
            foreach (var d in db.dances) if (d != null && d.animationClip != null && clips.Count < 9) clips.Add(d.animationClip);
            foreach (var hero in db.characters)
            {
                if (hero == null || !Wanted(hero.id)) continue;
                var sheet = new Texture2D(W * clips.Count, H * 2, TextureFormat.RGB24, false);
                for (int i = 0; i < clips.Count; i++)
                {
                    var go = Spawn(hero.ResolveModel(db.placeholders), 1f);
                    Pose(go, clips[i], 0.3f);
                    for (int a = 0; a < 2; a++) { Aim(cam, new Vector3(0f, 0.92f, 0f), a == 0 ? 0f : 55f, 4.4f); Shoot(cam, sheet, i, a, 2); }
                    UnityEngine.Object.DestroyImmediate(go);
                }
                Save(sheet, "perso-" + hero.id.Replace("perso:", ""));
            }
        }

        /// Comparaison de modèles côte à côte dans la vraie lumière d'une map : -compare a.glb,b.glb (chemins Assets/) [-captureScene scène].
        public static void Compare()
        {
            var idle = Db.animationLibrary.idle; var models = Arg("-compare", "").Split(',');
            EditorSceneManager.OpenScene(Arg("-captureScene", "Assets/_Game/Scenes/Urban.unity"));
            var cam = Camera.main; cam.transform.SetParent(null); cam.nearClipPlane = 0.02f; cam.fieldOfView = 28f;
            Physics.Raycast(new Vector3(0f, 6f, 9f), Vector3.down, out var ground);
            string dir = Arg("-captureOut", "tools/work/cap"); Directory.CreateDirectory(dir);
            foreach (var (name, turn, aim, distance) in new[] { ("face", 0f, 0.92f, 4.6f), ("dos", 180f, 0.92f, 4.6f), ("buste", 25f, 1.35f, 2.1f), ("visage", -50f, 1.5f, 1.5f), ("nuque", 130f, 1.42f, 2.4f) })
            {
                var sun = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : Vector3.forward;
                var toCam = Quaternion.Euler(0f, 35f, 0f) * -Vector3.ProjectOnPlane(sun, Vector3.up).normalized;
                var spawned = new System.Collections.Generic.List<GameObject>();
                for (int i = 0; i < models.Length; i++)
                {
                    var go = Spawn(AssetDatabase.LoadAssetAtPath<GameObject>(models[i]), 1f);
                    float gap = name == "visage" ? 0.42f : name == "buste" || name == "nuque" ? 0.75f : 1.1f;
                    go.transform.position = ground.point + Vector3.Cross(Vector3.up, -toCam) * ((i - (models.Length - 1) / 2f) * gap);
                    go.transform.rotation = Quaternion.LookRotation(toCam) * Quaternion.Euler(0f, turn, 0f);
                    Pose(go, idle, 0.3f); spawned.Add(go);
                }
                var target = ground.point + Vector3.up * aim;
                cam.transform.position = target + toCam * distance + Vector3.up * 0.15f; cam.transform.LookAt(target);
                var rt = new RenderTexture(1600, 1200, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
                var image = new Texture2D(1600, 1200, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1600, 1200), 0, 0); image.Apply();
                File.WriteAllBytes($"{dir}/compare-{name}.jpg", image.EncodeToJPG(92));
                RenderTexture.active = null; cam.targetTexture = null;
                foreach (var go in spawned) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        /// Une arme avant / après dans le décor (-compare avant.glb,apres.glb -captureIds raptor) : profil, hanche et visée, l'ancienne à gauche ou en haut.
        public static void CompareWeapon()
        {
            var models = Arg("-compare", "").Split(','); var weapon = Array.Find(Db.weapons, w => w != null && w.id == Arg("-captureIds", ""));
            EditorSceneManager.OpenScene(Arg("-captureScene", "Assets/_Game/Scenes/Urban.unity"));
            var cam = Camera.main; cam.transform.SetParent(null); cam.nearClipPlane = 0.02f;
            Physics.Raycast(new Vector3(0f, 6f, 9f), Vector3.down, out var ground);
            var eye = ground.point + Vector3.up * 1.6f; var look = Quaternion.LookRotation(Vector3.ProjectOnPlane(RenderSettings.sun.transform.forward, Vector3.up)) * Quaternion.Euler(0f, 35f, 0f);
            string dir = Arg("-captureOut", "tools/work/cap");
            for (int i = 0; i < models.Length; i++)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(models[i]);
                cam.transform.SetPositionAndRotation(eye, look); cam.fieldOfView = 28f;
                var go = Spawn(model, 1f);
                go.transform.SetPositionAndRotation(eye + look * new Vector3(0.03f, 0f, 1.75f), look * Quaternion.Euler(0f, -78f, 0f));
                Photo(cam, $"{dir}/arme-{i}-profil.jpg"); UnityEngine.Object.DestroyImmediate(go);
                var data = UnityEngine.Object.Instantiate(weapon); data.modelPrefab = model;
                var view = new GameObject("Viewmodel").AddComponent<ViewmodelController>(); view.Init(data, cam, null, null, null);
                for (int a = 0; a < 2; a++) { view.ApplyPose(a); cam.fieldOfView = a == 1 ? AdsModel.FovAds : 60f; Photo(cam, $"{dir}/arme-{i}-{(a == 0 ? "hanche" : "visee")}.jpg"); }
                UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
        }

        static void Photo(Camera cam, string path)
        {
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToJPG(92));
            RenderTexture.active = null; cam.targetTexture = null;
        }

        /// Attaque et mort de chaque ennemi, en trois instants.
        public static void EnemyActions()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary;
            var wanted = Array.FindAll(db.enemies, e => e != null && e.modelPrefab != null && Wanted(e.id));
            var sheet = new Texture2D(W * 6, H * wanted.Length, TextureFormat.RGB24, false);
            for (int i = 0; i < wanted.Length; i++)
            {
                var e = wanted[i];
                for (int a = 0; a < 6; a++)
                {
                    var go = Spawn(e.modelPrefab, 1f);
                    Pose(go, a < 3 ? lib.attack : lib.dead, new[] { 0.2f, 0.45f, 0.7f, 0.3f, 0.6f, 0.98f }[a]);
                    Aim(cam, new Vector3(0f, 0.8f, 0f), 35f, 5f, 12f);
                    Shoot(cam, sheet, a, i, wanted.Length);
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
            Save(sheet, "ennemis-attaque-mort");
        }

        /// Bonus de loadout tels que le jeu les crée : tourelle, mine, colis, chien (arrêt, marche, attaque), avec un héros pour l'échelle.
        public static void LoadoutProps()
        {
            AssignImportedArt.Assign();
            var cam = Stage(); var db = Db; var props = db.placeholders;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            var hero = Spawn(db.characters[1].ResolveModel(props), 1f); Pose(hero, db.animationLibrary.idle, 0.3f);
            hero.transform.position = Vector3.left * 1.1f;
            var spawn = new Func<GameObject>[]
            {
                () => Turret.Deploy(Vector3.zero, null, props.turretModel).gameObject,
                () => ProximityMine.Place(Vector3.zero, null, props.mineModel).gameObject,
                () => CarePackage.Spawn(Vector3.zero, null, null, null, 0, props.carePackageModel).gameObject,
                () => PetController.Summon(Vector3.zero, null, null, props.petModel).gameObject,
            };
            var sheet = new Texture2D(W * 4, H * 6, TextureFormat.RGB24, false);
            for (int row = 0; row < 6; row++)
            {
                var go = spawn[Mathf.Min(row, 3)]();
                if (row >= 3)
                {
                    var clips = props.petAnimations;
                    Pose(go.transform.GetChild(0).gameObject, row == 5 ? clips.attack : clips.walk, row == 3 ? 0f : row == 4 ? 0.3f : 0.55f);
                }
                for (int a = 0; a < 4; a++)
                {
                    Aim(cam, new Vector3(-0.4f, 0.7f, 0f), new[] { 0f, 40f, 90f, 180f }[a], 5f, 10f);
                    Shoot(cam, sheet, a, row, 6);
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
            Save(sheet, "bonus-loadout");
        }

        /// Tous les modèles du dossier Accessories (reliés ou non), une ligne chacun : face, trois-quarts, profil, dos.
        public static void Objects()
        {
            var cam = Stage();
            var guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/_Game/Art/Accessories" });
            var models = Array.ConvertAll(guids, g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)));
            models = Array.FindAll(models, m => m != null && Wanted(m.name));
            const int PerSheet = 12;
            for (int start = 0; start < models.Length; start += PerSheet)
            {
                int n = Mathf.Min(PerSheet, models.Length - start), rows = (n + 1) / 2;
                var sheet = new Texture2D(W * 8, H * rows, TextureFormat.RGB24, false);
                for (int i = 0; i < n; i++)
                {
                    var go = Spawn(models[start + i], 1f);
                    Pose(go, null, 0f);
                    var renderers = go.GetComponentsInChildren<MeshRenderer>();
                    if (renderers.Length == 0) { UnityEngine.Object.DestroyImmediate(go); continue; }
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    for (int a = 0; a < 4; a++)
                    {
                        Aim(cam, bounds.center, new[] { 0f, 40f, 90f, 180f }[a], bounds.size.magnitude * 2.3f, 12f);
                        Shoot(cam, sheet, i % 2 * 4 + a, i / 2, rows);
                    }
                    UnityEngine.Object.DestroyImmediate(go);
                }
                Save(sheet, $"objets-{start / PerSheet + 1}");
                Debug.Log("VisualCapture ordre: " + string.Join(", ", Array.ConvertAll(models, m => m.name), start, n));
            }
        }

        /// Chaque costume 3D sur chaque héros : face, profil, dos, puis idle, course et tir.
        public static void Suits()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary;
            foreach (var suit in db.accessories)
            {
                if (suit == null || suit.accessoryType != AccessoryType.Costume || suit.modelPrefab == null || !Wanted(suit.id)) continue;
                var sheet = new Texture2D(W * 6, H * db.characters.Length, TextureFormat.RGB24, false);
                for (int c = 0; c < db.characters.Length; c++)
                {
                    var go = SuitedModel.Spawn(null, db.characters[c], suit, null);
                    if (go == null) continue;
                    for (int a = 0; a < 6; a++)
                    {
                        Pose(go, a < 4 ? lib.lobby : a == 4 ? lib.idle : lib.run, 0.25f);
                        Aim(cam, new Vector3(0f, 0.95f, 0f), new[] { 0f, 90f, 180f, 35f, 30f, 60f }[a], a == 3 ? 3.4f : 4.6f);
                        Shoot(cam, sheet, a, c, db.characters.Length);
                    }
                    UnityEngine.Object.DestroyImmediate(go);
                }
                Save(sheet, "costume-" + suit.id.Replace("cost:", ""));
            }
        }

        /// Branche les nouveaux modèles puis photographie tout ce qui vient d'arriver, en un seul lancement d'Unity.
        public static void AssignAndCaptureNew()
        {
            AssignImportedArt.Assign();
            Suits(); Masks(); Enemies(); Weapons();
        }

        /// Chaque masque 3D sur chaque héros : face, profil, dos, trois-quarts (marche du lobby, idle, course).
        public static void Masks()
        {
            var cam = Stage(); var db = Db; var lib = db.animationLibrary; // Stage d'abord : NewScene décharge les assets
            foreach (var acc in db.accessories)
            {
                if (acc == null || acc.accessoryType != AccessoryType.Helmet || acc.modelPrefab == null || !Wanted(acc.id)) continue;
                var sheet = new Texture2D(W * 6, H * db.characters.Length, TextureFormat.RGB24, false);
                for (int c = 0; c < db.characters.Length; c++)
                {
                    var go = Spawn(db.characters[c].ResolveModel(db.placeholders), 1f);
                    Pose(go, lib.lobby, 0.2f);
                    var mask = HeadAccessory.Attach(go.transform, acc.modelPrefab, acc.fitScale, acc.fitOffset);
                    for (int a = 0; a < 6; a++)
                    {
                        if (a == 4) Pose(go, lib.idle, 0.3f);
                        if (a == 5) Pose(go, lib.run, 0.2f);
                        if (a < 4) Aim(cam, mask.transform.position, new[] { 0f, 90f, 180f, 35f }[a], 1.7f);
                        else Aim(cam, new Vector3(0f, 0.95f, 0f), 30f, 5f);
                        Shoot(cam, sheet, a, c, db.characters.Length);
                    }
                    UnityEngine.Object.DestroyImmediate(go);
                }
                Save(sheet, "masque-" + acc.id.Replace("helm:", ""));
            }
        }
    }
}
