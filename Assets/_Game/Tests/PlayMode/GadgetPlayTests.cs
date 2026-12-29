#if UNITY_EDITOR
using System.Collections;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Effet réel de chaque gadget, dans la vraie scène, avec une sauvegarde isolée (IsolatedSave).
    public class GadgetPlayTests
    {
        PlayerHealth health; ConsumableThrower thrower; MetaProgress meta; WaveManager waves; GadgetController gadgets;

        [UnitySetUp]
        public IEnumerator LoadGame()
        {
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            yield return new WaitForSeconds(0.5f);
            thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
            waves = Object.FindAnyObjectByType<WaveManager>();
            health = thrower.GetComponent<PlayerHealth>();
            gadgets = thrower.Gadgets;
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 1;
        }

        /// Le contrôleur de séries réécrit incomingMult à chaque image : on le coupe pour rendre le joueur invulnérable.
        void Protect()
        {
            foreach (var k in Object.FindObjectsByType<KillstreakController>(FindObjectsInactive.Exclude)) k.enabled = false;
            health.incomingMult = 0f;
        }

        [UnityTest]
        public IEnumerator EnergyCell_RefillsShield_AndKeepsStockWhenFull()
        {
            health.shield = new ShieldModel();
            thrower.UseGadget(GadgetController.EnergyCellKey);
            Assert.AreEqual(1, meta.Data.consumables[GadgetController.EnergyCellKey], "bouclier plein : rien n'est dépensé");
            health.shield.Absorb(20f);
            thrower.UseGadget(GadgetController.EnergyCellKey);
            Assert.AreEqual(ShieldModel.Max, health.shield.Current);
            Assert.AreEqual(0, meta.Data.consumables[GadgetController.EnergyCellKey]);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RepairDrone_FollowsAndHeals_ThenStops()
        {
            health.shield = null;
            health.TakeDamage(60f);
            float before = health.Health;
            thrower.UseGadget(GadgetController.RepairDroneKey);
            Assert.IsTrue(gadgets.HasDrone);
            yield return new WaitForSeconds(2f);
            Assert.Greater(health.Health, before, "le drone soigne");
            Assert.Less(Vector3.Distance(Object.FindAnyObjectByType<RepairDrone>().transform.position, health.transform.position), 4f, "le drone suit");
            Time.timeScale = 10f;
            yield return new WaitForSeconds(21f);
            Time.timeScale = 1f;
            Assert.IsFalse(gadgets.HasDrone, "durée limitée");
        }

        [UnityTest]
        public IEnumerator Scanner_MarksNearbyEnemies_ForAFewSeconds()
        {
            for (float t = 0f; t < 15f && waves.Alive.Count == 0; t += 0.25f) yield return new WaitForSeconds(0.25f);
            Assert.Greater(waves.Alive.Count, 0);
            var cam = thrower.GetComponentInChildren<Camera>();
            if (cam == null) cam = Camera.main;
            waves.Alive[0].transform.position = cam.transform.position + cam.transform.forward * 8f - Vector3.up;
            thrower.UseGadget(GadgetController.ScannerKey);
            yield return null; yield return null;
            var pulse = Object.FindAnyObjectByType<ScannerPulse>();
            Assert.IsNotNull(pulse);
            Assert.Greater(pulse.Visible, 0, "un repère par ennemi visible à l'écran");
            Protect();
            Time.timeScale = 8f;
            yield return new WaitForSeconds(7f);
            Time.timeScale = 1f;
            Assert.IsNull(Object.FindAnyObjectByType<ScannerPulse>(), "s'éteint tout seul");
        }

        [UnityTest]
        public IEnumerator Beacon_PlacesThenReturns_ForOneUnit()
        {
            Protect();
            var player = thrower.transform;
            Vector3 start = player.position;
            thrower.UseGadget(GadgetController.BeaconKey);
            Assert.IsTrue(gadgets.HasBeacon);
            Assert.AreEqual(0, meta.Data.consumables[GadgetController.BeaconKey]);
            var body = player.GetComponent<CharacterController>();
            body.enabled = false; player.position = start - player.forward * 6f + Vector3.up * 0.1f; body.enabled = true;
            yield return new WaitForSeconds(GadgetController.BeaconReturnDelay + 0.2f);
            thrower.UseGadget(GadgetController.BeaconKey);
            Assert.IsFalse(gadgets.HasBeacon);
            Assert.Less(Vector3.Distance(player.position, start), 2.5f, "retour près du point de pose");
        }

        [UnityTest]
        public IEnumerator Beacon_RefusesWallAndVoid()
        {
            var player = thrower.transform;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = player.position + player.forward * 5f; wall.transform.localScale = Vector3.one * 3f;
            Physics.SyncTransforms();
            Assert.IsFalse(gadgets.TryStandAt(wall.transform.position - Vector3.up, out _), "dans un mur");
            Assert.IsFalse(gadgets.TryStandAt(player.position + Vector3.up * 200f, out _), "dans le vide");
            Assert.IsTrue(gadgets.TryStandAt(player.position, out _), "là où le joueur tient déjà");
            Object.Destroy(wall);
            yield return null;
        }

        [Test]
        public void OldSave_WithoutGadgets_StillLoads()
        {
            var old = SaveMigration.FromJson("{\"money\":500,\"consumables\":{\"frag\":2}}");
            Assert.AreEqual(500, old.money);
            Assert.AreEqual(2, old.consumables["frag"]);
            Assert.IsFalse(old.consumables.TryGetValue(GadgetController.BeaconKey, out int n) && n > 0);
        }
    }
}
#endif
