#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Le décor de l'accueil suit la carte choisie.
    public class LobbyBackdropPlayTests
    {
        LobbyBackdrop backdrop;
        VisualElement root;

        IEnumerator Load(string mapId)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new SaveData();
            save.settings.mapId = mapId;
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            backdrop = Object.FindAnyObjectByType<LobbyBackdrop>();
            root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        }

        void Choose(string mapId)
        {
            var button = root.Q<Button>("map-item-" + mapId);
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
        }

        IEnumerator Settle()
        {
            float limit = Time.realtimeSinceStartup + 10f;
            do yield return null; while (backdrop.Switching && Time.realtimeSinceStartup < limit);
            Assert.IsFalse(backdrop.Switching, "le fondu ne finit pas");
            yield return null;
        }

        void AssertShown(string mapId)
        {
            Assert.AreEqual(mapId, backdrop.ShownMap);
            Assert.IsNotNull(backdrop.Image, "image absente");
            Assert.AreEqual(mapId, backdrop.Image.name);
            Assert.AreSame(backdrop.Image, backdrop.GetComponent<MeshRenderer>().sharedMaterial.mainTexture);
            Assert.AreEqual(backdrop.Dark, root.Q("home-root").ClassListContains("dark-backdrop"));
        }

        void AssertOnPedestal()
        {
            var cam = Camera.main;
            Vector3 foot = cam.WorldToViewportPoint(Object.FindAnyObjectByType<LobbyCharacterStage>().transform.position);
            Vector3 stand = cam.WorldToViewportPoint(backdrop.transform.TransformPoint(backdrop.Pedestal.x - 0.5f, backdrop.Pedestal.y - 0.5f, 0f));
            Assert.AreEqual(stand.x, foot.x, 0.002f, "perso décalé du socle");
            Assert.AreEqual(stand.y, foot.y, 0.002f, "perso au-dessus ou au-dessous du socle");
        }

        [UnityTest]
        public IEnumerator Start_ShowsTheSavedMap([Values("utopia", "orion", "urban")] string mapId)
        {
            yield return Load(mapId);
            AssertShown(mapId);
            foreach (float aspect in new[] { 16f / 9f, 20f / 9f })
            {
                Camera.main.aspect = aspect;
                yield return null; yield return null;
                AssertOnPedestal();
            }
        }

        static int Characters() => Object.FindAnyObjectByType<LobbyCharacterStage>().GetComponentsInChildren<Animator>().Length;

        [UnityTest]
        public IEnumerator Lobby_ShowsOneCharacter_AndTheCharacterTabShowsThree()
        {
            yield return Load("utopia");
            Assert.AreEqual(1, Characters(), "un seul perso à l'accueil");
            var home = Object.FindAnyObjectByType<HomeController>();
            home.OpenPanel("shop"); yield return null;
            var tab = root.Q<Button>("shop-tab-player");
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = tab; tab.SendEvent(submit); }
            yield return null; yield return null;
            Assert.AreEqual(3, Characters(), "le perso et ses deux voisins");
            home.CloseActivePanel(); yield return null; yield return null;
            Assert.AreEqual(1, Characters(), "un seul perso au retour");
        }

        [UnityTest]
        public IEnumerator UnknownMap_ShowsUtopia()
        {
            yield return Load("carte-disparue");
            AssertShown("utopia");
        }

        [UnityTest]
        public IEnumerator ChoosingAMap_FadesToItsBackdrop_AndBackToUtopia()
        {
            yield return Load("utopia");
            var key = GameObject.Find("Key Light").GetComponent<Light>();
            Color day = key.color;

            Choose("orion");
            Assert.IsTrue(backdrop.Switching, "le changement doit partir au toucher");
            yield return Settle();
            AssertShown("orion");
            Assert.AreNotEqual(day, key.color, "la lumière du perso suit la carte");
            Assert.IsNull(backdrop.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_FromMap"), "l'ancien fond ne doit plus être tenu");
            AssertOnPedestal();

            Choose("urban");
            yield return Settle();
            AssertShown("urban");

            Choose("utopia");
            yield return Settle();
            AssertShown("utopia");
            Assert.AreEqual(day, key.color);
        }

        [UnityTest]
        public IEnumerator QuickChoices_EndOnTheLastOne()
        {
            yield return Load("utopia");
            Choose("orion"); yield return null;
            Choose("urban"); yield return null;
            Choose("orion"); yield return new WaitForSecondsRealtime(0.15f);
            Choose("utopia");
            yield return Settle();
            AssertShown("utopia");
        }

        [UnityTest]
        public IEnumerator Shop_KeepsTheMapBackdrop()
        {
            yield return Load("orion");
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.3f);
            AssertShown("orion");
            Assert.IsTrue(backdrop.isActiveAndEnabled);
        }
    }
}
#endif
