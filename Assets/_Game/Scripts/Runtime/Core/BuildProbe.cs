using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    /// Contrôle d'un build sans jouer : `OperationSurvie.exe -probe <dossier>` ouvre l'accueil puis Utopia, prend
    /// une photo de chaque, écrit la fluidité moyenne et quitte. Inactif sans l'argument ; sauvegarde jetable.
    public class BuildProbe : MonoBehaviour
    {
        string folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-probe");
            if (i < 0 || i + 1 >= args.Length) return;
            MetaProgress.PathOverride = Path.Combine(Application.temporaryCachePath, "probe-save.json");
            var probe = new GameObject("BuildProbe").AddComponent<BuildProbe>();
            probe.folder = args[i + 1];
            DontDestroyOnLoad(probe.gameObject);
        }

        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Directory.CreateDirectory(folder);
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("build-accueil");
            float loadStart = Time.realtimeSinceStartup;
            yield return SceneManager.LoadSceneAsync("Utopia");
            float load = Time.realtimeSinceStartup - loadStart;
            yield return new WaitForSecondsRealtime(4f);
            int frames = Time.frameCount;
            float start = Time.realtimeSinceStartup, worst = 0f;
            while (Time.realtimeSinceStartup - start < 10f) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - start);
            yield return Shot("build-utopia");
            File.WriteAllText(Path.Combine(folder, "build-perf.txt"),
                $"chargement {load:0.0} s, {fps:0} images/s, pire image {worst * 1000f:0} ms, {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}");
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null; yield return null;
        }
    }
}
