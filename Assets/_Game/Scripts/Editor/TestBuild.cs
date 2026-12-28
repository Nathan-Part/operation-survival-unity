using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Builds de test, hors stores. En ligne de commande :
    /// bash tools/unity.sh run Game.Runtime.Editor.TestBuild.Android -buildTarget Android
    /// bash tools/unity.sh run Game.Runtime.Editor.TestBuild.Windows -buildTarget Win64
    /// Si Windows (Smart App Control) bloque Burst, ajouter --burst-disable-compilation.
    public static class TestBuild
    {
        // Identifiant provisoire : celui du store est définitif, il sera choisi avec le compte Google Play.
        const string TestId = "com.operationsurvie.test";

        [MenuItem("Tools/Game/Build Android (test)")]
        public static void Android()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("module Android absent : Unity Hub → Installs → 6000.5.2f1 → Add modules → Android Build Support (avec SDK/NDK et OpenJDK).");
                return;
            }
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TestId);
                Build(BuildTarget.Android, "Build/Android/OperationSurvie-test.apk");
            }
            finally { PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id); }
        }

        [MenuItem("Tools/Game/Build Windows (test)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Build/Windows/OperationSurvie.exe");

        static void Build(BuildTarget target, string path)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled && s.path.StartsWith("Assets/_Game/")).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                options = BuildOptions.CompressWithLz4
            });
            if (report.summary.result != BuildResult.Succeeded) { Fail($"{target} : {report.summary.result}, {report.summary.totalErrors} erreur(s)"); return; }
            Debug.Log($"TestBuild: OK {path} ({report.summary.totalSize / 1048576} Mo, {report.summary.totalTime.TotalMinutes:0.0} min)");
        }

        static void Fail(string message)
        {
            Debug.LogError("TestBuild: " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
