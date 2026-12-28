using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.PlayTests
{
    /// Les tests PlayMode chargent les vraies scènes : ils utilisent une sauvegarde jetable,
    /// jamais celle du joueur (persistentDataPath/cod-save-v1.json).
    [SetUpFixture]
    public class IsolatedSave
    {
        [OneTimeSetUp]
        public void Redirect()
        {
            MetaProgress.PathOverride = Path.Combine(Application.temporaryCachePath, "playmode-tests-save.json");
            if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride);
        }

        [OneTimeTearDown]
        public void Restore() => MetaProgress.PathOverride = null;
    }
}
