using System;
using System.Collections.Generic;
using Game.Data;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Caisses 3D du rayon Packs, puis ouverture : chute, tremblement, lumière, couvercle, 3 cadeaux un par un.
    public class PackStage
    {
        public const float LandAt = 0.45f, OpenAt = 1.25f, FirstGift = 1.5f, GiftEvery = 0.55f, Flight = 0.45f, End = 3.3f;
        const float Distance = 3f, CrateWidth = 1.5f, HeroHeight = 1.95f; // largeur de caisse vue de trois quarts

        class Crate { public string id; public Transform body, lid; public float x, y, size; }

        class Gift { public Transform root; public SpriteRenderer halo; public Color color; public bool standing, shown; public Vector3 slot; public float yaw; }

        readonly Transform root = new GameObject("PackStage").transform;
        readonly List<Crate> crates = new List<Crate>();
        readonly List<Gift> gifts = new List<Gift>();
        Crate opened;
        SpriteRenderer curtain, glow, beam, floor;
        Color light;
        float time = -1f, sway;
        bool landed, lidOpen;

        /// Sons du jeu, joués par l'onglet.
        public event Action<string> Sound;

        public bool Opening => time >= 0f && time < End;
        public float Elapsed => time;
        public int CrateCount => crates.Count;
        public int GiftsShown { get { int n = 0; foreach (var g in gifts) if (g.shown) n++; return n; } }

        static Camera Cam => Camera.main;
        static float ViewHeight(float distance) => 2f * distance * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        static Vector3 At(float x, float y, float distance) => Cam.ViewportToWorldPoint(new Vector3(x, y, distance));

        /// L'avant des modèles (+Z) vers la caméra.
        static Quaternion Facing { get { var back = -Cam.transform.forward; back.y = 0f; return Quaternion.LookRotation(back); } }

        // --- Rayon
        /// Les caisses côte à côte entre `left` et `right` (part de la largeur d'écran), la choisie plus grande.
        public void ShowRow(PackDef[] packs, string selected, float left, float right, bool snap)
        {
            if (Cam == null || time >= 0f) return;
            if (crates.Count == 0)
            {
                snap = true;
                foreach (var pack in packs) { var c = Spawn(pack.id); if (c != null) crates.Add(c); }
            }
            const float big = 1.75f;
            float unit = (right - left) / (crates.Count - 1 + big), x = left;
            foreach (var c in crates)
            {
                bool chosen = c.id == selected;
                float slot = unit * (chosen ? big : 1f);
                c.x = x + slot * 0.5f; c.y = chosen ? 0.25f : 0.31f;
                c.size = slot * 0.84f * ViewHeight(Distance) * Cam.aspect / CrateWidth;
                x += slot;
                if (snap) Place(c, 1f);
            }
        }

        static void Place(Crate c, float k)
        {
            c.body.position = Vector3.Lerp(c.body.position, At(c.x, c.y, Distance), k);
            c.body.localScale = Vector3.Lerp(c.body.localScale, Vector3.one * c.size, k);
        }

        /// Caisse la plus proche de ce point de l'écran.
        public string Pick(float viewportX)
        {
            string best = null; float near = float.MaxValue;
            foreach (var c in crates)
                if (Mathf.Abs(c.x - viewportX) < near) { near = Mathf.Abs(c.x - viewportX); best = c.id; }
            return best;
        }

        Crate Spawn(string id)
        {
            var prefab = Resources.Load<GameObject>("Packs/" + id);
            if (prefab == null) return null; // sans modèle, l'onglet reste utilisable
            var body = UnityEngine.Object.Instantiate(prefab, root).transform;
            body.name = "Crate-" + id;
            Transform lid = null;
            foreach (var t in body.GetComponentsInChildren<Transform>()) if (t.name == "Lid") lid = t;
            var shade = Quad("Shade", Soft, new Color(0f, 0f, 0f, 0.5f), -5, body);
            shade.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            shade.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shade.transform.localScale = new Vector3(2f, 1.4f, 1f);
            body.rotation = Facing * Quaternion.Euler(0f, 28f, 0f);
            return new Crate { id = id, body = body, lid = lid };
        }

        // --- Ouverture
        public void Open(string packId, IReadOnlyList<PackGift> content, Color best, GameDatabase db, SaveData save)
        {
            Clear();
            if (Cam == null) return;
            light = best; sway = 0f;
            opened = Spawn(packId);
            float h = ViewHeight(Distance), far = Distance * 2f;
            curtain = Quad("Curtain", Plain, new Color(0.02f, 0.02f, 0.045f, 0f), -20, root);
            Face(curtain, 0.5f, 0.5f, far, ViewHeight(far) * Cam.aspect * 1.2f, ViewHeight(far) * 1.2f);
            glow = Quad("Glow", Soft, Color.clear, -10, root);
            Face(glow, 0.5f, 0.42f, Distance * 1.35f, h * 2f, h * 1.7f);
            beam = Quad("Beam", Ray, Color.clear, -9, root);
            Face(beam, 0.5f, 0.76f, Distance, h * 0.85f, h * 0.84f); // au milieu de la caisse : sort de derrière le bord avant
            floor = Quad("Floor", Soft, Color.clear, -8, root);
            Face(floor, 0.5f, 0.17f, Distance * 1.15f, h * 1.5f, h * 0.22f);
            for (int i = 0; i < content.Count; i++) gifts.Add(Build(content[i], i, content.Count, db, save));
            time = 0f; landed = lidOpen = false;
            if (opened != null) opened.size = 0.52f * h / CrateWidth;
            Pose();
        }

        /// Passe directement aux 3 cadeaux.
        public void Skip() { if (Opening) { time = End; Pose(); } }

        /// Résultat gardé d'une ouverture interrompue : les cadeaux sans la mise en scène.
        public void ShowResult(string packId, IReadOnlyList<PackGift> content, Color best, GameDatabase db, SaveData save)
        {
            Open(packId, content, best, db, save);
            if (Cam != null) { landed = lidOpen = true; Skip(); }
        }

        Gift Build(PackGift data, int index, int count, GameDatabase db, SaveData save)
        {
            // Le plus beau, tiré en dernier, prend le milieu.
            float[] places = count == 3 ? new[] { 0.2f, 0.8f, 0.5f } : null;
            float x = places != null ? places[index] : (index + 1f) / (count + 1f);
            bool best = index == count - 1;
            float h = ViewHeight(Distance), size = h * (best ? 0.46f : 0.38f);
            var gift = new Gift { root = new GameObject("Gift" + index).transform, color = ShopTiles.RarityColor(data.rarity) };
            gift.root.SetParent(root, false);
            var model = new GameObject("Model").transform;
            model.SetParent(gift.root, false);
            try { gift.standing = Fill(model, data, db, save); }
            catch (Exception e) { Debug.LogException(e); } // un modèle abîmé ne bloque jamais l'ouverture
            if (gift.standing)
            {
                model.localScale = Vector3.one * (size * 1.18f / HeroHeight);
                model.localPosition = Vector3.down * size * 0.59f;
            }
            else Fit(model, gift.root, size);
            gift.halo = Quad("Halo", Soft, Color.clear, -7, root);
            gift.slot = At(x, 0.62f, Distance);
            gift.halo.transform.SetPositionAndRotation(gift.slot + Cam.transform.forward * 0.8f, Cam.transform.rotation);
            gift.halo.transform.localScale = Vector3.one * size * 2.1f;
            gift.root.gameObject.SetActive(false);
            return gift;
        }

        /// Pose le modèle du cadeau. Vrai pour un personnage debout.
        static bool Fill(Transform parent, PackGift gift, GameDatabase db, SaveData save)
        {
            GameObject prefab = null; var turn = Quaternion.identity;
            CharacterData hero = null; AccessoryData suit = null;
            WeaponData weapon = null; string paint = null;
            switch (gift.kind)
            {
                case PackGiftKind.Credits: prefab = Resources.Load<GameObject>("Packs/credits"); turn = Quaternion.Euler(18f, 0f, 0f); break;
                case PackGiftKind.Consumable: prefab = Array.Find(db.consumables, c => c != null && c.key == gift.id)?.modelPrefab; break;
                case PackGiftKind.Boost: prefab = Array.Find(db.boosts, b => b != null && b.id == gift.id)?.modelPrefab; break;
                case PackGiftKind.Weapon: weapon = PackCatalog.Weapon(db, gift.id); break;
                case PackGiftKind.Character: hero = PackCatalog.Character(db, gift.id); break;
                case PackGiftKind.Accessory:
                    var item = PackCatalog.Accessory(db, gift.id);
                    if (item != null && item.accessoryType == AccessoryType.Costume) { suit = item; hero = PackCatalog.Character(db, save.selectedCharacterId) ?? PackCatalog.Character(db, SaveMigration.DefaultHero); }
                    else prefab = item?.modelPrefab;
                    break;
                default:
                    weapon = PackCatalog.Weapon(db, gift.target);
                    if (weapon == null) hero = PackCatalog.Character(db, gift.target);
                    paint = db.economyConfig.PaintHex(gift.id);
                    break;
            }
            if (hero != null)
            {
                var body = SuitedModel.Spawn(hero.ResolveModel(db.placeholders), hero, suit, parent);
                if (body == null) return false;
                body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
                if (paint != null) ModelPainter.Paint(body, db.paintLibrary, hero.id, paint);
                if (db.animationLibrary != null)
                {
                    var animator = body.GetComponent<Animator>();
                    if (animator == null) animator = body.AddComponent<Animator>();
                    var driver = body.AddComponent<AnimationDriver>();
                    driver.Bind(animator, db.animationLibrary);
                    driver.Play(driver.HasClip(AnimRole.Lobby) ? AnimRole.Lobby : AnimRole.Idle, 0f);
                }
                return true;
            }
            if (weapon != null) { prefab = weapon.ResolveModel(db.placeholders); turn = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(weapon.modelEuler); }
            if (prefab == null) return false;
            var model = UnityEngine.Object.Instantiate(prefab, parent);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = turn;
            if (paint != null) ModelPainter.Paint(model, db.paintLibrary, gift.target, paint);
            return false;
        }

        /// Centre le modèle : un objet trapu paraît moins gros, une arme prend la largeur.
        static void Fit(Transform model, Transform pivot, float size)
        {
            var bounds = new Bounds(); bool any = false;
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                if (any) bounds.Encapsulate(r.bounds); else { bounds = r.bounds; any = true; }
            if (!any) return;
            float wide = Mathf.Max(bounds.size.x, bounds.size.z, 1e-4f);
            float k = size * Mathf.Min(1.15f / wide, 0.78f / Mathf.Max(bounds.size.y, 1e-4f), wide < bounds.size.y * 2f ? 0.86f / wide : float.MaxValue);
            var center = pivot.InverseTransformPoint(bounds.center);
            model.localScale = Vector3.one * k;
            model.localPosition = -center * k;
        }

        /// Libère tout (autre onglet, boutique fermée, pack suivant).
        public void Clear()
        {
            time = -1f; opened = null; crates.Clear(); gifts.Clear();
            curtain = glow = beam = floor = null;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.transform.SetParent(null); child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        // --- Image par image
        public void Tick(float dt)
        {
            if (Cam == null) return;
            if (time < 0f)
            {
                sway += dt;
                foreach (var c in crates)
                {
                    Place(c, 1f - Mathf.Exp(-12f * dt));
                    c.body.rotation = Facing * Quaternion.Euler(0f, 28f + 7f * Mathf.Sin(sway * 0.9f), 0f);
                }
                return;
            }
            float before = time;
            time = Mathf.Min(time + Mathf.Min(dt, 0.1f), End); // une image lente ne mange pas l'animation
            sway += dt;
            for (int k = 0; k < 4; k++) { float at = LandAt + 0.12f + k * 0.17f; if (before < at && time >= at) Sound?.Invoke("reload"); }
            Pose();
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        static Color Tint(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Pose()
        {
            float h = ViewHeight(Distance), charge = Mathf.Clamp01((time - LandAt) / (OpenAt - LandAt)), open = Ease((time - OpenAt) / 0.3f);
            curtain.color = Tint(curtain.color, 0.9f * Ease(time / 0.3f));
            if (!landed && time >= LandAt) { landed = true; Sound?.Invoke("ram"); }
            if (!lidOpen && time >= OpenAt) { lidOpen = true; Sound?.Invoke("streakReady"); }

            float leave = Ease((time - (FirstGift + GiftEvery * (gifts.Count - 1) - 0.1f)) / 0.45f); // elle laisse la place au dernier
            if (opened != null)
            {
                float drop = 1f - Mathf.Clamp01(time / LandAt); drop *= drop;
                float squash = time > LandAt ? Mathf.Exp(-(time - LandAt) * 14f) * 0.14f : 0f;
                float shake = time > LandAt && time < OpenAt ? charge : 0f;
                opened.body.position = At(0.5f, 0.2f, Distance) + Vector3.up * (drop * h * 1.1f + Mathf.Abs(Mathf.Sin(time * 31f)) * shake * h * 0.018f) + Vector3.down * leave * h * 0.25f;
                opened.body.rotation = Facing * Quaternion.Euler(Mathf.Sin(time * 47f) * 2.2f * shake, 18f + Mathf.Sin(time * 39f) * 2f * shake, Mathf.Sin(time * 53f) * 2.8f * shake);
                opened.body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash) * (opened.size * (1f - leave));
                opened.body.gameObject.SetActive(leave < 0.99f);
                float lift = 3f * charge * Mathf.Abs(Mathf.Sin(time * 31f)) * (1f - open) + 112f * open;
                if (opened.lid != null) opened.lid.localRotation = Quaternion.Euler(-lift, 0f, 0f);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(sway * 5f), rest = 1f - 0.55f * leave;
            glow.color = Tint(light, (0.35f * charge + 0.4f * open) * pulse * rest);
            floor.color = Tint(light, (0.35f * charge + 0.3f * open) * rest);
            beam.color = Tint(Color.Lerp(light, Color.white, 0.35f), 0.75f * open * (1f - 0.8f * leave) * pulse);

            for (int i = 0; i < gifts.Count; i++)
            {
                var g = gifts[i];
                float t = (time - FirstGift - GiftEvery * i) / Flight;
                if (t < 0f) continue;
                if (!g.shown) { g.shown = true; g.root.gameObject.SetActive(true); Sound?.Invoke("hit"); }
                t = Mathf.Clamp01(t);
                float s = t - 1f, pop = 1f + 2.4f * s * s * s + 1.4f * s * s; // dépasse un peu puis se pose
                g.root.position = Vector3.Lerp(At(0.5f, 0.36f, Distance), g.slot, Ease(t));
                g.root.localScale = Vector3.one * Mathf.Max(0.02f, pop);
                g.root.rotation = Facing * Quaternion.Euler(0f, 22f * Mathf.Sin(sway * 0.9f + i) + 200f * (1f - Ease(t)), 0f);
                g.halo.color = Tint(g.color, 0.55f * t * pulse);
            }
        }

        // --- Dessins doux, sans lumière réelle
        static void Face(SpriteRenderer quad, float x, float y, float distance, float width, float height)
        {
            quad.transform.SetPositionAndRotation(At(x, y, distance), Cam.transform.rotation);
            quad.transform.localScale = new Vector3(width, height, 1f);
        }

        static SpriteRenderer Quad(string name, Sprite sprite, Color color, int order, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite; r.color = color; r.sortingOrder = order;
            return r;
        }

        static Sprite plain, soft, ray;
        static Sprite Plain => plain != null ? plain : plain = Paint((x, y) => 1f);
        static Sprite Soft => soft != null ? soft : soft = Paint((x, y) => { float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a * (3f - 2f * a); });
        /// Cône de lumière : étroit en bas, large et effacé en haut.
        static Sprite Ray => ray != null ? ray : ray = Paint((x, y) =>
        {
            float up = (y + 1f) * 0.5f, across = Mathf.Abs(x) / Mathf.Lerp(0.55f, 1f, up);
            return Mathf.SmoothStep(1f, 0f, across) * (1f - up) * Mathf.Clamp01(up * 14f);
        });

        static Sprite Paint(Func<float, float, float> alpha)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
