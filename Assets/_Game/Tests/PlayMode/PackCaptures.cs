#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : photos du rayon Packs et de l'ouverture, en 16:9 et 20:9.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PackCaptures → tools/work/cap/packs/*.png
    [Explicit]
    public class PackCaptures
    {
        const string Out = "tools/work/cap/packs";

        [UnityTest, Timeout(600000)]
        public IEnumerator Shop([Values(1920, 2400)] int width)
        {
            Directory.CreateDirectory(Out);
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            PackCatalog.Clock = () => new DateTime(2030, 1, 15);
            var save = new SaveData { money = 9000 }; save.packs.sinceLegendary = 6; save.packs.bossPacks = 1;
            yield return PetShopPlayTests.Load("Home", save);
            var document = Object.FindAnyObjectByType<UIDocument>();
            var ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            var tab = Object.FindAnyObjectByType<ShopScreenController>().Packs;
            yield return new WaitForSeconds(0.8f);

            IEnumerator Shot(string name)
            {
                yield return null;
                Color[] a = PetCaptures.Read(world), b = PetCaptures.Read(ui);
                for (int i = 0; i < a.Length; i++) { a[i] = b[i] + a[i] * (1f - b[i].a); a[i].a = 1f; }
                PetCaptures.Write(a, width, 1080, $"{Out}/{width}-{name}.png", TextureFormat.RGB24);
            }

            yield return Shot("0-accueil");
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.4f);
            PetShopPlayTests.Click(root.Q("shop-tab-packs")); yield return new WaitForSeconds(0.8f);
            yield return Shot("1-onglet");
            PetShopPlayTests.Click(root.Q("pack-legende")); yield return new WaitForSeconds(0.8f);
            yield return Shot("2-legende");
            PetShopPlayTests.Click(root.Q("packs-odds-button")); yield return null; yield return null;
            yield return Shot("3-chances");
            PetShopPlayTests.Click(root.Q("packs-odds-close")); yield return null; yield return null;

            // Cadeaux choisis pour la photo : mis en attente dans la copie en mémoire, jamais dans un vrai tirage.
            var live = Object.FindAnyObjectByType<MetaProgress>().Data;
            live.ownedPaints["default"] = new List<string> { "gold" };
            var sets = new[]
            {
                ("legende", new[] { Gift(PackGiftKind.Consumable, Rarity.Common, "frag", null, 3), Gift(PackGiftKind.Accessory, Rarity.Rare, "helm:tele"), Gift(PackGiftKind.Accessory, Rarity.Legendary, "cost:lion") }),
                ("elite", new[] { Gift(PackGiftKind.Credits, Rarity.Common, "credits", null, 100), Gift(PackGiftKind.Accessory, Rarity.Epic, "helm:abysse"), Gift(PackGiftKind.PackPaint, Rarity.Legendary, "gold", "default") }),
                ("commando", new[] { Gift(PackGiftKind.Consumable, Rarity.Common, "medkit"), Gift(PackGiftKind.WeaponPaint, Rarity.Rare, "blue", "default"), Gift(PackGiftKind.Boost, Rarity.Rare, "boost:boots1") }),
                ("recrue", new[] { Gift(PackGiftKind.Credits, Rarity.Common, "credits", null, 40), Gift(PackGiftKind.Consumable, Rarity.Common, "smoke", null, 3), Gift(PackGiftKind.Character, Rarity.Legendary, "perso:robot") }),
            };
            foreach (var (pack, gifts) in sets)
            {
                live.packs.pending = new PackResult { pack = pack, gifts = new List<PackGift>(gifts) };
                tab.Preview();
                foreach (float at in new[] { 0.95f, 1.45f, 2.3f, 3.25f })
                {
                    while (tab.Stage.Opening && tab.Stage.Elapsed < at) yield return null;
                    yield return Shot($"{pack}-{at * 100f:000}");
                }
                while (tab.Stage.Opening) yield return null;
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot($"{pack}-fin");
                PetShopPlayTests.Click(root.Q("packs-finish")); yield return null; yield return null;
            }
            Camera.main.targetTexture = null;
            PackCatalog.Clock = () => DateTime.Now;
        }

        /// Film du légendaire (images pour tools/film.py), étapes, tous les costumes seuls, cadeaux flottants.
        [UnityTest, Timeout(900000)]
        public IEnumerator Legend()
        {
            Directory.CreateDirectory(Out);
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            yield return PetShopPlayTests.Load("Home", new SaveData { money = 9000 });
            var document = Object.FindAnyObjectByType<UIDocument>();
            const int W = 1280, H = 720;
            var ui = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            var world = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
            var root = document.rootVisualElement;
            var tab = Object.FindAnyObjectByType<ShopScreenController>().Packs;
            var live = Object.FindAnyObjectByType<MetaProgress>().Data;
            yield return new WaitForSeconds(0.8f);
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop"); yield return new WaitForSeconds(0.4f);
            PetShopPlayTests.Click(root.Q("shop-tab-packs")); yield return new WaitForSeconds(0.5f);

            void Shot(string path)
            {
                Color[] a = PetCaptures.Read(world), b = PetCaptures.Read(ui);
                for (int i = 0; i < a.Length; i++) { a[i] = b[i] + a[i] * (1f - b[i].a); a[i].a = 1f; }
                PetCaptures.Write(a, W, H, path, TextureFormat.RGB24);
            }

            PackGift frag = Gift(PackGiftKind.Consumable, Rarity.Common, "frag", null, 3), tele = Gift(PackGiftKind.Accessory, Rarity.Rare, "helm:tele");
            var films = new[] { ("legendaire", "legende", Gift(PackGiftKind.Accessory, Rarity.Legendary, "cost:lion")), ("jackpot", "recrue", Gift(PackGiftKind.Weapon, Rarity.Legendary, "aeterna")) };
            foreach (var (name, pack, gift) in films)
            {
                Directory.CreateDirectory($"{Out}/film-{name}");
                live.packs.pending = new PackResult { pack = pack, gifts = new List<PackGift> { frag, tele, gift } };
                ShopPacksTab.FilmStep = 1f / 30f;
                tab.Preview();
                for (int i = 0; i < 225; i++) { yield return null; Shot($"{Out}/film-{name}/{i:0000}.png"); }
                ShopPacksTab.FilmStep = 0f;
                PetShopPlayTests.Click(root.Q("packs-finish")); yield return null; yield return null;
            }

            // Trois costumes par photo, tous les costumes du jeu.
            var suits = new List<PackGift>();
            foreach (var item in Resources.FindObjectsOfTypeAll<GameDatabase>()[0].accessories)
                if (item != null && item.accessoryType == AccessoryType.Costume && item.modelPrefab != null) suits.Add(Gift(PackGiftKind.Accessory, item.rarity == Rarity.Legendary ? Rarity.Epic : item.rarity, item.id));
            for (int i = 0; suits.Count % 3 != 0; i++) suits.Add(suits[i]);
            for (int i = 0; i < suits.Count; i += 3)
            {
                live.packs.pending = new PackResult { pack = "elite", gifts = suits.GetRange(i, Mathf.Min(3, suits.Count - i)) };
                tab.Preview();
                while (tab.Stage.Opening) yield return null;
                yield return new WaitForSecondsRealtime(0.4f);
                Shot($"{Out}/costumes-{i / 3}.png");
                var eye = Camera.main.transform; Vector3 at = eye.position; var look = eye.rotation;
                var back = Object.FindAnyObjectByType<LobbyBackdrop>().transform; Vector3 backAt = back.position; // le décor suit la caméra : le remettre aussi
                eye.position = at + Vector3.up * 1.6f; eye.rotation = look * Quaternion.Euler(28f, 0f, 0f); // d'en haut : le col
                yield return null; yield return null;
                Shot($"{Out}/costumes-{i / 3}-haut.png");
                eye.SetPositionAndRotation(at, look); back.SetPositionAndRotation(backAt, look);
                PetShopPlayTests.Click(root.Q("packs-finish")); yield return null; yield return null;
            }
            Camera.main.targetTexture = null;
        }

        static PackGift Gift(PackGiftKind kind, Rarity rarity, string id, string target = null, int amount = 1) => new PackGift { kind = kind, rarity = rarity, id = id, target = target, amount = amount };
    }
}
#endif
