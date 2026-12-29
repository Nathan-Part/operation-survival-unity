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

        static PackGift Gift(PackGiftKind kind, Rarity rarity, string id, string target = null, int amount = 1) => new PackGift { kind = kind, rarity = rarity, id = id, target = target, amount = amount };
    }
}
#endif
