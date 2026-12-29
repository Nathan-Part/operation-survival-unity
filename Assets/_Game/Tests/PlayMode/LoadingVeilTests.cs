using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    public class LoadingVeilTests
    {
        [TearDown]
        public void Restore()
        {
            LoadingVeil.Compiling = LoadingVeil.DefaultCompiling;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Deploy_KeepsTheMapHidden_UntilMaterialsAreReady()
        {
            bool compiling = true;
            LoadingVeil.Compiling = () => compiling;
            SceneManager.LoadScene("Home");
            yield return null; yield return null;
            Object.FindAnyObjectByType<GameLauncher>().Deploy(Object.FindAnyObjectByType<MetaProgress>(), false);

            float limit = Time.realtimeSinceStartup + 60f;
            while (Object.FindAnyObjectByType<SliceBootstrap>() == null && Time.realtimeSinceStartup < limit) yield return null;
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<LoadingVeil>(), "voile retiré pendant la compilation");
            Assert.AreEqual(0f, Time.timeScale, "la partie doit attendre");

            compiling = false;
            limit = Time.realtimeSinceStartup + 10f;
            while (Object.FindAnyObjectByType<LoadingVeil>() != null && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<LoadingVeil>(), "voile resté affiché");
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
