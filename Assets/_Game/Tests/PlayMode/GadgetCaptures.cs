#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Captures des gadgets et grenades en jeu, HUD compris (à lancer à la main) → tools/work/cap/jeu-gadget-*.png
    [Explicit]
    public class GadgetCaptures
    {
        [UnityTest, Timeout(180000)]
        public IEnumerator Gadgets()
        {
            Directory.CreateDirectory("tools/work/cap");
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var health = thrower.GetComponent<PlayerHealth>();
            Object.FindAnyObjectByType<PlayerViewController>().SetMode(ViewMode.First);
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 2;
            foreach (var k in Object.FindObjectsByType<KillstreakController>(FindObjectsInactive.Exclude)) k.enabled = false;
            health.incomingMult = 0f;
            for (float t = 0f; t < 20f && waves.AliveCount == 0; t += 0.25f) yield return new WaitForSeconds(0.25f);
            thrower.UseGadget(GadgetController.RepairDroneKey);
            yield return new WaitForSeconds(1f);
            yield return GameCaptures.Shot("jeu-gadget-drone");
            thrower.UseGadget(GadgetController.BeaconKey);
            Camera.main.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            yield return null;
            yield return GameCaptures.Shot("jeu-gadget-balise");
            if (waves.AliveCount > 0) thrower.transform.LookAt(new Vector3(waves.Alive[0].transform.position.x, thrower.transform.position.y, waves.Alive[0].transform.position.z));
            foreach (var enemy in waves.Alive) enemy.transform.position = thrower.transform.position + thrower.transform.forward * Random.Range(9f, 22f) + thrower.transform.right * Random.Range(-6f, 6f);
            Camera.main.transform.localRotation = Quaternion.identity;
            thrower.UseGadget(GadgetController.ScannerKey);
            yield return new WaitForSeconds(1.2f);
            yield return GameCaptures.Shot("jeu-gadget-scanner");
        }
    }
}
#endif
