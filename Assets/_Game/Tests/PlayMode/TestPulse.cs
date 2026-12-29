using System;
using System.IO;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.PlayTests
{
    /// Garde-fou des séries de tests : note toutes les 3 s réelles où en est le test (Logs/batch/pouls.txt).
    /// Temps gelé plus de 60 s : le test échoue. Fil principal bloqué plus de 90 s : Unity s'arrête au lieu de bloquer la file.
    public class TestPulse : MonoBehaviour
    {
        const string LogPath = "Logs/batch/pouls.txt";
        static Timer watchdog;
        static long lastBeat;
        static volatile string state = "";

        string test;
        float next, frozenSince = -1f;

        public static void Begin()
        {
            var self = FindAnyObjectByType<TestPulse>();
            if (self == null) { self = new GameObject("TestPulse").AddComponent<TestPulse>(); DontDestroyOnLoad(self.gameObject); }
            self.test = TestContext.CurrentContext.Test.Name;
            self.next = 0f;
        }

        void OnEnable()
        {
            Directory.CreateDirectory("Logs/batch");
            Interlocked.Exchange(ref lastBeat, DateTime.UtcNow.Ticks);
            if (Application.isBatchMode) watchdog = new Timer(_ => Check(), null, 5000, 5000);
        }

        void OnDisable() { watchdog?.Dispose(); watchdog = null; }

        static void Check()
        {
            double silent = TimeSpan.FromTicks(DateTime.UtcNow.Ticks - Interlocked.Read(ref lastBeat)).TotalSeconds;
            if (silent < 90) return;
            File.AppendAllText(LogPath, $"BLOQUÉ : fil principal muet depuis {silent:0} s, dernier état : {state}\n");
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        void Update()
        {
            Interlocked.Exchange(ref lastBeat, DateTime.UtcNow.Ticks);
            float now = Time.realtimeSinceStartup;
            frozenSince = Time.timeScale > 0f ? -1f : frozenSince < 0f ? now : frozenSince;
            if (frozenSince >= 0f && now - frozenSince > 60f)
            {
                File.AppendAllText(LogPath, $"GELÉ : temps arrêté depuis 60 s dans {test}\n");
                Time.timeScale = 1f;
                Debug.LogError($"{test} : temps du jeu gelé depuis 60 s");
            }
            if (now < next) return;
            next = now + 3f;
            var health = FindAnyObjectByType<PlayerHealth>();
            state = $"{DateTime.Now:HH:mm:ss} {test} temps={Time.time:0.0} vitesse={Time.timeScale} vie={(health != null ? health.Health : -1f)}";
            File.AppendAllText(LogPath, state + "\n");
        }
    }
}
