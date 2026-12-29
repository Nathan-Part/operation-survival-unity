using System;
using System.Collections;
using System.Collections.Generic;
using Game.Data;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Petites photos de l'accueil (arme choisie, portrait, série de points) prises sur les vrais modèles, avec leurs
    /// vraies couleurs. Une photo n'est refaite que si son sujet change : aucun coût par image.
    /// Le sujet est posé loin sous la scène, éclairé par ses propres lampes, photographié puis détruit.
    public class HomeStudio : MonoBehaviour
    {
        static readonly Vector3 Place = new Vector3(0f, -300f, 0f);

        class Photo { public string key; public RenderTexture texture; }

        readonly Dictionary<string, Photo> photos = new Dictionary<string, Photo>();
        Camera lens;
        Light keyLight, rimLight;
        GameDatabase db;

        /// Portrait prêt (il demande quelques images : le personnage prend d'abord sa pose).
        public event Action<Texture> PortraitReady;
        /// Photos perdues par la carte graphique (retour d'arrière-plan sur téléphone) : à redemander.
        public event Action Lost;

        public static HomeStudio Create(GameDatabase database)
        {
            var studio = new GameObject("HomeStudio").AddComponent<HomeStudio>();
            studio.db = database;
            studio.Build();
            return studio;
        }

        void Build()
        {
            lens = new GameObject("Lens").AddComponent<Camera>();
            lens.transform.SetParent(transform, false);
            lens.enabled = false; // déclenché à la main
            lens.orthographic = true;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.allowHDR = false;
            lens.nearClipPlane = 0.05f;
            lens.farClipPlane = 40f;
            keyLight = Lamp("Key", new Vector3(38f, 25f, 0f), new Color(1f, 0.97f, 0.93f), 2.1f);
            rimLight = Lamp("Rim", new Vector3(25f, 205f, 0f), new Color(0.70f, 0.55f, 1f), 1.6f);
        }

        Light Lamp(string label, Vector3 euler, Color color, float intensity)
        {
            var lamp = new GameObject(label).AddComponent<Light>();
            lamp.transform.SetParent(lens.transform, false);
            lamp.transform.localRotation = Quaternion.Euler(euler);
            lamp.type = LightType.Directional;
            lamp.color = color; lamp.intensity = intensity; lamp.enabled = false;
            return lamp;
        }

        /// Arme vue de trois quarts, canon à gauche, dans la couleur choisie par le joueur.
        public Texture Weapon(string slot, WeaponData weapon, SaveData save)
        {
            if (weapon == null || weapon.modelPrefab == null) return null;
            string hex = db.economyConfig != null ? db.economyConfig.PaintHex(Game.Data.Rules.ShopRules.PaintOf(save, weapon.id)) : null;
            return Shoot(slot, $"{weapon.id} {hex}", 640, 320, () =>
            {
                var model = Instantiate(weapon.modelPrefab, Place, Quaternion.Euler(0f, 74f, 0f) * Quaternion.Euler(weapon.modelEuler));
                ModelPainter.Apply(model, db, save, weapon.id);
                return model;
            });
        }

        /// Objet quelconque (tourelle, robot, caisse…) vu de trois quarts.
        public Texture Model(string slot, string key, GameObject prefab) =>
            prefab == null ? null : Shoot(slot, key, 400, 320, () => Instantiate(prefab, Place, Quaternion.Euler(0f, 32f, 0f)));

        Texture Shoot(string slot, string key, int width, int height, Func<GameObject> build)
        {
            var photo = Slot(slot, width, height);
            if (photo.key == key) return photo.texture;
            photo.key = key;
            var model = build();
            var bounds = new Bounds();
            bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (any) bounds.Encapsulate(r.bounds); else { bounds = r.bounds; any = true; }
            }
            if (any)
            {
                lens.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.14f, -1f));
                lens.transform.position = bounds.center - lens.transform.forward * 12f;
                lens.orthographicSize = Mathf.Max(bounds.extents.y + bounds.extents.z * 0.14f, bounds.extents.x * height / width) * 1.04f;
                Take(photo.texture);
            }
            Discard(model);
            return photo.texture;
        }

        Photo Slot(string slot, int width, int height)
        {
            if (photos.TryGetValue(slot, out var photo)) return photo;
            photo = new Photo { texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Photo " + slot, antiAliasing = 4 } };
            photos[slot] = photo;
            return photo;
        }

        /// Les lampes de l'accueil s'éteignent le temps de la photo : même éclairage quelle que soit la carte.
        void Take(RenderTexture target)
        {
            var others = new List<Light>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.enabled && l != keyLight && l != rimLight) { others.Add(l); l.enabled = false; }
            keyLight.enabled = rimLight.enabled = true;
            lens.aspect = target.width / (float)target.height;
            lens.targetTexture = target;
            lens.Render();
            lens.targetTexture = null;
            keyLight.enabled = rimLight.enabled = false;
            foreach (var l in others) l.enabled = true;
        }

        static void Discard(GameObject model)
        {
            model.SetActive(false); // Destroy n'agit qu'en fin d'image
            Destroy(model);
        }

        string wantedPortrait;
        bool shooting;

        /// Portrait du personnage tel qu'il est habillé : masque, costume et couleur compris.
        public void Portrait(CharacterData character, SaveData save)
        {
            if (character == null) return;
            save.equipped.TryGetValue("helmet", out var helmet);
            save.equipped.TryGetValue("costume", out var costume);
            wantedPortrait = $"{character.id}|{helmet}|{costume}|{Game.Data.Rules.ShopRules.PaintOf(save, character.id)}";
            if (!shooting && Slot("portrait", 256, 256).key != wantedPortrait) StartCoroutine(ShootPortrait(character, save, helmet, costume, wantedPortrait));
        }

        IEnumerator ShootPortrait(CharacterData character, SaveData save, string helmetId, string costumeId, string key)
        {
            shooting = true;
            var stand = new GameObject("PortraitStand").transform;
            stand.position = Place + Vector3.right * 40f;
            var model = SuitedModel.Spawn(character.ResolveModel(db.placeholders), character, Accessory(costumeId), stand);
            Transform head = null;
            if (model != null)
            {
                ModelPainter.Apply(model, db, save, character.id);
                var mask = Accessory(helmetId);
                SuitedModel.PaintGear(model, SuitedModel.AttachMask(model.transform, mask, character), Accessory(costumeId), mask, character,
                    (part, id) => ModelPainter.Apply(part, db, save, id));
                var animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                if (db.animationLibrary != null)
                {
                    var driver = model.AddComponent<AnimationDriver>();
                    driver.Bind(animator, db.animationLibrary);
                    if (driver.HasClip(AnimRole.Idle)) driver.Play(AnimRole.Idle, 0f);
                }
                foreach (var t in model.GetComponentsInChildren<Transform>())
                    if (t.name == "Head" || t.name == "mixamorig:Head") { head = t; break; }
                yield return null; yield return null; yield return null;
            }
            if (head != null)
            {
                var photo = Slot("portrait", 256, 256);
                lens.transform.rotation = Quaternion.LookRotation(new Vector3(-0.22f, -0.06f, -1f));
                lens.transform.position = head.position + Vector3.up * 0.08f - lens.transform.forward * 4f;
                lens.orthographicSize = 0.185f;
                Take(photo.texture);
                photo.key = key;
                PortraitReady?.Invoke(photo.texture);
            }
            Discard(stand.gameObject);
            shooting = false;
            if (head != null && wantedPortrait != key) Lost?.Invoke(); // changé entre-temps : redemander
        }

        AccessoryData Accessory(string id) => string.IsNullOrEmpty(id) ? null : Array.Find(db.accessories, a => a != null && a.id == id);

        void OnApplicationFocus(bool focused)
        {
            if (!focused) return;
            bool lost = false;
            foreach (var photo in photos.Values)
                if (photo.key != null && !photo.texture.IsCreated()) { photo.key = null; lost = true; }
            if (lost) Lost?.Invoke();
        }

        void OnDestroy()
        {
            foreach (var photo in photos.Values) { photo.texture.Release(); Destroy(photo.texture); }
            photos.Clear();
        }
    }
}
