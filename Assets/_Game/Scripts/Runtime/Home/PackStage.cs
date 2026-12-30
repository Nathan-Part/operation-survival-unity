using System;
using System.Collections.Generic;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Caisses 3D du rayon Packs, puis ouverture : chute, tremblement, lumière, couvercle, 3 cadeaux un par un.
    public class PackStage
    {
        public const float LandAt = 0.45f, OpenAt = 1.25f, FirstGift = 1.5f, GiftEvery = 0.55f, Flight = 0.45f, End = 3.3f;
        /// Moment du légendaire, après les autres cadeaux : la caisse se fissure, noir, rayon doré, l'objet surgit en grand puis prend sa place.
        const float DarkAt = 0.7f, BurstAt = 0.95f, Near = 1.75f;
        const float Distance = 3f, CrateWidth = 1.5f, HeroHeight = 1.95f; // largeur de caisse vue de trois quarts

        class Crate { public string id; public Transform body, lid; public float x, y, size; }

        class Gift { public Transform root; public SpriteRenderer halo; public Color color; public bool standing, shown, legendary; public Vector3 slot; }

        class Spark { public SpriteRenderer dot; public Vector2 direction; public float speed, life, size; }

        readonly Transform root = new GameObject("PackStage").transform;
        readonly List<Crate> crates = new List<Crate>();
        readonly List<Gift> gifts = new List<Gift>();
        Crate opened;
        SpriteRenderer curtain, glow, beam, floor;
        SpriteRenderer crack, seam, veil, column, ring, ring2, rays;
        readonly List<Spark> sparks = new List<Spark>();
        Color light;
        bool legend, jackpot;
        int legendStep;
        float yaw;
        float time = -1f, sway;
        bool landed, lidOpen;

        /// Sons du jeu, joués par l'onglet.
        public event Action<string> Sound;

        /// Durée totale : plus longue quand un légendaire a droit à son moment.
        public float Length => legend ? LegendAt + (jackpot ? 2.95f : 2.45f) : End;
        float LegendAt => FirstGift + GiftEvery * (gifts.Count - 1) + 0.15f;
        float LandingAt => Length - 0.5f; // l'objet rejoint sa place
        public bool Opening => time >= 0f && time < Length;
        public bool HasLegend => legend;
        /// Vrai tant que le moment du légendaire n'est pas fini.
        public bool LegendPlaying => legend && Opening && time >= LegendAt;
        /// Affichage du mot « LÉGENDAIRE », de 0 à 1.
        public float Word => !LegendPlaying ? 0f : Ease((time - LegendAt - BurstAt - 0.12f) / 0.22f) * (1f - Ease((time - LandingAt) / 0.25f));
        /// Assombrissement des autres cadeaux, de 0 à 1.
        public float Dim => !LegendPlaying ? 0f : Ease((time - LegendAt - DarkAt + 0.2f) / 0.2f) * (1f - Ease((time - LandingAt) / 0.45f));
        /// Instant où le cadeau est posé à sa place.
        public float SettledAt(int index) => legend && index == gifts.Count - 1 ? LandingAt + 0.3f : FirstGift + GiftEvery * index + 0.15f;
        public float Elapsed => time;
        public Transform GiftAt(int index) => gifts[index].root;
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
            legend = content.Count > 0 && content[content.Count - 1].rarity == Rarity.Legendary; // le plus beau est toujours tiré en dernier
            jackpot = legend && PackRules.IsJackpot(content[content.Count - 1].kind);
            legendStep = 0; yaw = 0f;
            if (legend) BuildLegend(h);
            time = 0f; landed = lidOpen = false;
            if (opened != null) opened.size = 0.52f * h / CrateWidth;
            Pose();
        }

        /// Un appui passe au moment du légendaire, le suivant aux 3 cadeaux.
        public void Skip()
        {
            if (!Opening) return;
            time = legend && time < LegendAt ? LegendAt : Length;
            Pose();
        }

        /// Résultat gardé d'une ouverture interrompue : les cadeaux, avec seulement le moment du légendaire.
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
            var gift = new Gift { root = new GameObject("Gift" + index).transform, color = ShopTiles.RarityColor(data.rarity), legendary = data.rarity == Rarity.Legendary };
            gift.root.SetParent(root, false);
            var model = new GameObject("Model").transform;
            model.SetParent(gift.root, false);
            float tall = 0f;
            try { tall = Fill(model, data, db, save); gift.standing = tall > 0f; }
            catch (Exception e) { Debug.LogException(e); } // un modèle abîmé ne bloque jamais l'ouverture
            if (gift.standing)
            {
                model.localScale = Vector3.one * (size * 1.18f / tall);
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

        /// Pose le modèle du cadeau. Hauteur d'un personnage ou d'un costume debout, 0 pour un objet.
        static float Fill(Transform parent, PackGift gift, GameDatabase db, SaveData save)
        {
            GameObject prefab = null; var turn = Quaternion.identity;
            CharacterData hero = null;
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
                    if (item != null && item.accessoryType == AccessoryType.Costume) { var suit = SuitDisplay.Spawn(item, parent); return suit != null ? SuitDisplay.Height(suit) : 0f; }
                    prefab = item?.modelPrefab;
                    break;
                default:
                    weapon = PackCatalog.Weapon(db, gift.target);
                    if (weapon == null) hero = PackCatalog.Character(db, gift.target);
                    paint = db.economyConfig.PaintHex(gift.id);
                    break;
            }
            if (hero != null)
            {
                var body = SuitedModel.Spawn(hero.ResolveModel(db.placeholders), hero, null, parent);
                if (body == null) return 0f;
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
                return HeroHeight;
            }
            if (weapon != null) { prefab = weapon.ResolveModel(db.placeholders); turn = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(weapon.modelEuler); }
            if (prefab == null) return 0f;
            var model = UnityEngine.Object.Instantiate(prefab, parent);
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = turn;
            if (paint != null) ModelPainter.Paint(model, db.paintLibrary, gift.target, paint);
            return 0f;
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
            time = -1f; opened = null; crates.Clear(); gifts.Clear(); sparks.Clear();
            legend = jackpot = false;
            curtain = glow = beam = floor = crack = seam = veil = column = ring = ring2 = rays = null;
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
            time = Mathf.Min(time + Mathf.Min(dt, 0.1f), Length); // une image lente ne mange pas l'animation
            sway += dt;
            if (legend && time > LegendAt + BurstAt) yaw += dt * (42f + 260f * Mathf.Exp(-(time - LegendAt - BurstAt) * 2.2f)); // vif, puis lent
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

            float l = legend ? time - LegendAt : -1f; // temps du moment légendaire
            float strain = l > 0f ? Mathf.Clamp01(l / DarkAt) : 0f;
            float leave = Ease((legend ? l - BurstAt - 0.05f : time - (FirstGift + GiftEvery * (gifts.Count - 1) - 0.1f)) / 0.45f); // elle laisse la place au dernier
            if (opened != null)
            {
                float drop = 1f - Mathf.Clamp01(time / LandAt); drop *= drop;
                float squash = time > LandAt ? Mathf.Exp(-(time - LandAt) * 14f) * 0.14f : 0f;
                float shake = time > LandAt && time < OpenAt ? charge : l > 0f && l < BurstAt ? 0.4f + 1.3f * strain : 0f;
                float back = l > 0f ? 1f + 0.4f * Ease(l / 0.5f) : 1f; // recule sans changer de taille à l'écran : le voile noir passe devant
                opened.body.position = At(0.5f, 0.2f, Distance * back) + Vector3.up * (drop * 1.1f + Mathf.Abs(Mathf.Sin(time * 31f)) * shake * 0.018f - leave * 0.25f) * h * back;
                opened.body.rotation = Facing * Quaternion.Euler(Mathf.Sin(time * 47f) * 2.2f * shake, 18f + Mathf.Sin(time * 39f) * 2f * shake, Mathf.Sin(time * 53f) * 2.8f * shake);
                opened.body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash) * (opened.size * back * (1f - leave));
                opened.body.gameObject.SetActive(leave < 0.99f);
                float lift = 3f * charge * Mathf.Abs(Mathf.Sin(time * 31f)) * (1f - open) + 112f * open;
                if (l > 0f) lift = l < BurstAt ? Mathf.Lerp(112f, 1f + 4f * strain * Mathf.Abs(Mathf.Sin(time * 27f)), Ease(l / 0.14f)) : 112f * Ease((l - BurstAt) / 0.12f);
                if (opened.lid != null) opened.lid.localRotation = Quaternion.Euler(-lift, 0f, 0f);
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(sway * 5f), rest = 1f - 0.55f * leave;
            glow.color = Tint(light, (0.35f * charge + 0.4f * open) * pulse * rest);
            floor.color = Tint(light, (0.35f * charge + 0.3f * open) * rest);
            beam.color = Tint(Color.Lerp(light, Color.white, 0.35f), 0.75f * open * (1f - 0.8f * leave) * pulse * (l > 0f && l < BurstAt ? 1f - Ease(l / 0.14f) : 1f));
            if (l >= 0f) PoseLegend(l, strain, h);

            for (int i = 0; i < gifts.Count; i++)
            {
                var g = gifts[i];
                float bob = h * 0.016f * Mathf.Sin(sway * 1.9f + i * 1.7f); // tous flottent, seul le légendaire tourne
                var facing = Toward(g.slot);
                if (legend && i == gifts.Count - 1)
                {
                    if (l < BurstAt) continue;
                    if (!g.shown) { g.shown = true; g.root.gameObject.SetActive(true); }
                    float rise = Mathf.Clamp01((l - BurstAt) / 0.35f), home = Ease((time - LandingAt) / 0.5f), k = rise - 1f;
                    float y = g.standing ? 0.585f : 0.54f; // debout : un peu plus petit et plus haut, les pieds au-dessus du mot
                    var big = Vector3.Lerp(At(0.5f, 0.3f, Near), At(0.5f, y, Near), 1f + 1.6f * k * k * k + 0.6f * k * k);
                    g.root.position = Vector3.Lerp(big, g.slot, home) + Vector3.up * bob * home;
                    g.root.localScale = Vector3.one * Mathf.Max(0.02f, Mathf.Lerp((g.standing ? 0.7f : 0.85f) * (1f + 2.4f * k * k * k + 1.4f * k * k), 1f, home));
                    g.root.rotation = facing * Quaternion.Euler(0f, yaw, 0f);
                    g.halo.color = Tint(g.color, 0.6f * home * pulse);
                    continue;
                }
                float t = (time - FirstGift - GiftEvery * i) / Flight;
                if (t < 0f) continue;
                if (!g.shown) { g.shown = true; g.root.gameObject.SetActive(true); Sound?.Invoke("hit"); }
                t = Mathf.Clamp01(t);
                float s = t - 1f, pop = 1f + 2.4f * s * s * s + 1.4f * s * s; // dépasse un peu puis se pose
                g.root.position = Vector3.Lerp(At(0.5f, 0.36f, Distance), g.slot, Ease(t)) + Vector3.up * bob * t;
                g.root.localScale = Vector3.one * Mathf.Max(0.02f, pop);
                g.root.rotation = facing;
                g.halo.color = Tint(g.color, 0.55f * t * pulse);
            }
        }

        /// Tourné vers le joueur, même sur les côtés.
        static Quaternion Toward(Vector3 from) { var to = Cam.transform.position - from; to.y = 0f; return Quaternion.LookRotation(to); }

        // --- Moment du légendaire
        static readonly Color Gold = new Color(1f, 0.76f, 0.22f), Pale = new Color(1f, 0.95f, 0.74f), Violet = new Color(0.72f, 0.42f, 1f);

        void BuildLegend(float h)
        {
            if (opened != null)
            {
                crack = Quad("Crack", Cracks, Color.clear, 2, opened.body); // sur la face avant de la caisse
                crack.transform.localPosition = new Vector3(0f, 0.31f, 0.47f); crack.transform.localScale = new Vector3(1.2f, 0.52f, 1f);
                seam = Quad("Seam", Soft, Color.clear, 3, opened.body); // la lumière sous le couvercle
                seam.transform.localPosition = new Vector3(0f, 0.56f, 0.48f); seam.transform.localScale = new Vector3(1.7f, 0.22f, 1f);
            }
            float near = ViewHeight(2.42f);
            veil = Quad("Veil", Plain, Color.clear, 5, root); Face(veil, 0.5f, 0.5f, 2.45f, near * Cam.aspect * 1.2f, near * 1.2f);
            if (jackpot) rays = Quad("Rays", Star, Color.clear, 6, root);
            column = Quad("Column", Pillar, Color.clear, 7, root);
            ring = Quad("Ring", Hoop, Color.clear, 8, root);
            if (jackpot) ring2 = Quad("Ring2", Hoop, Color.clear, 8, root);
            var random = new System.Random(7);
            for (int i = 0; i < (jackpot ? 44 : 26); i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                sparks.Add(new Spark
                {
                    dot = Quad("Spark", Soft, Color.clear, 10, root), direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                    speed = 0.35f + 0.5f * (float)random.NextDouble(), life = 0.7f + 0.8f * (float)random.NextDouble(), size = 0.012f + 0.02f * (float)random.NextDouble(),
                });
            }
        }

        void PoseLegend(float l, float strain, float h)
        {
            void Step(int n, float at, string sound) { if (legendStep < n && l >= at) { legendStep = n; if (time < Length) Sound?.Invoke(sound); } }
            Step(1, 0f, "legendRise");
            Step(2, BurstAt, jackpot ? "jackpot" : "legend");

            float burst = l - BurstAt, end = 1f - Ease((time - LandingAt) / 0.45f), shown = burst > 0f ? Ease(burst / 0.15f) : 0f;
            if (crack != null)
            {
                float lit = burst < 0f ? strain * strain : 0f;
                crack.color = Tint(Pale, lit);
                seam.color = Tint(Gold, lit * 0.9f);
            }
            // Un seul fondu au noir, jamais de clignotement.
            float dark = 0.97f * Ease((l - DarkAt) / 0.14f) * (burst > 0f ? Mathf.Lerp(1f, 0.8f, Ease(burst / 0.3f)) : 1f);
            veil.color = new Color(0.012f, 0.008f, 0.03f, dark * end);
            float height = ViewHeight(2.4f), breathe = 0.92f + 0.08f * Mathf.Sin(sway * 4f);
            Face(column, 0.5f, 0.5f, 2.4f, height * (jackpot ? 0.75f : 0.55f) * Mathf.Lerp(0.15f, 1f, Ease(burst / 0.3f)), height * 1.15f);
            column.color = Tint(Color.Lerp(Gold, Pale, 0.35f), 0.85f * shown * end * breathe);
            Hoops(ring, burst, height, end, Pale);
            if (jackpot)
            {
                Hoops(ring2, burst - 0.22f, height, end, Violet);
                Face(rays, 0.5f, 0.54f, 2.42f, height * 1.9f, height * 1.9f);
                rays.transform.Rotate(0f, 0f, sway * 14f, Space.Self);
                rays.color = Tint(Violet, 0.6f * shown * end);
            }
            foreach (var s in sparks)
            {
                float age = burst / s.life;
                if (age <= 0f || age >= 1f || end <= 0f) { s.dot.color = Color.clear; continue; }
                float reach = s.speed * (1f - Mathf.Exp(-3.2f * burst));
                Face(s.dot, 0.5f + s.direction.x * reach / Cam.aspect, 0.52f + s.direction.y * reach - 0.12f * burst * burst, 1.2f, 1f, 1f);
                s.dot.transform.localScale = Vector3.one * ViewHeight(1.2f) * s.size * (1.4f - age);
                s.dot.color = Tint(jackpot && s.life > 1.1f ? Color.Lerp(Violet, Color.white, 0.4f) : Pale, (1f - age) * end);
            }
        }

        /// Onde qui s'élargit une seule fois.
        static void Hoops(SpriteRenderer hoop, float age, float height, float end, Color color)
        {
            float t = Mathf.Clamp01(age / 0.7f);
            Face(hoop, 0.5f, 0.54f, 2.38f, height * Mathf.Lerp(0.2f, 1.7f, 1f - (1f - t) * (1f - t)), height * Mathf.Lerp(0.2f, 1.7f, 1f - (1f - t) * (1f - t)));
            hoop.color = Tint(color, age > 0f ? 0.75f * (1f - t) * end : 0f);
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

        static Sprite plain, soft, ray, cracks, pillar, hoop, star;
        static Sprite Plain => plain != null ? plain : plain = Paint((x, y) => 1f);
        static Sprite Soft => soft != null ? soft : soft = Paint((x, y) => { float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return a * a * (3f - 2f * a); });
        /// Cône de lumière : étroit en bas, large et effacé en haut.
        static Sprite Ray => ray != null ? ray : ray = Paint((x, y) =>
        {
            float up = (y + 1f) * 0.5f, across = Mathf.Abs(x) / Mathf.Lerp(0.55f, 1f, up);
            return Mathf.SmoothStep(1f, 0f, across) * (1f - up) * Mathf.Clamp01(up * 14f);
        });

        static Sprite Pillar => pillar != null ? pillar : pillar = Paint((x, y) => { float a = 1f - Mathf.Abs(x); return a * a * a * Mathf.Lerp(1f, 0.35f, (y + 1f) * 0.5f); });
        static Sprite Hoop => hoop != null ? hoop : hoop = Paint((x, y) => { float d = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.86f) / 0.13f; return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d); }, 128);
        static Sprite Star => star != null ? star : star = Paint((x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = 0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(y, x) * 12f);
            return a * a * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 5f);
        }, 128);
        /// Fissures : lignes brisées qui partent du bord du couvercle.
        static Sprite Cracks => cracks != null ? cracks : cracks = PaintCracks();
        static Sprite PaintCracks()
        {
            var random = new System.Random(11); var lines = new List<Vector4>();
            void Branch(Vector2 from, float angle, int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    float turn = angle + ((float)random.NextDouble() - 0.5f) * 1.5f, step = 0.16f + 0.16f * (float)random.NextDouble();
                    var to = from + new Vector2(Mathf.Cos(turn) * 0.55f, Mathf.Sin(turn)) * step * 1.5f;
                    lines.Add(new Vector4(from.x, from.y, to.x, to.y));
                    if (steps > 2 && i == 1) Branch(to, angle + (random.Next(2) == 0 ? 0.9f : -0.9f), 2);
                    from = to;
                }
            }
            for (int i = 0; i < 6; i++) Branch(new Vector2(-0.82f + 0.33f * i, 0.98f), -Mathf.PI * 0.5f, 5);
            return Paint((x, y) =>
            {
                float near = 1f;
                foreach (var s in lines)
                {
                    var a = new Vector2(s.x, s.y); var ab = new Vector2(s.z, s.w) - a; var p = new Vector2(x, y) - a;
                    var d = p - ab * Mathf.Clamp01(Vector2.Dot(p, ab) / ab.sqrMagnitude); d.x *= 2.3f; // la face est 2,3 fois plus large que haute
                    near = Mathf.Min(near, d.magnitude);
                }
                return Mathf.Clamp01(1f - near / 0.035f) + 0.45f * Mathf.Pow(Mathf.Clamp01(1f - near / 0.17f), 2f);
            }, 128);
        }

        static Sprite Paint(Func<float, float, float> alpha, int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
