using System.Collections;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Étape « modèles d'ennemis » : en jeu, un type avec GLB dédié l'utilise et s'anime ;
    /// un type sans GLB garde le modèle générique.
    public class DedicatedModelsPlayTests
    {
        static IEnumerator LoadSlice()
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                "Assets/_Game/Scenes/Slice.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryEnemyType_UsesItsModel_AndAnimates()
        {
            yield return LoadSlice();
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            Assert.IsNotNull(spawner, "EnemySpawner absent");
            var db = spawner.context.database;

            foreach (var data in db.enemies.Where(e => e != null))
            {
                var health = spawner.Spawn(data, spawner.player.position + new Vector3(4f, 0f, 4f), 1);
                Assert.IsNotNull(health, data.id);
                var skin = health.GetComponentInChildren<SkinnedMeshRenderer>();
                var expected = data.modelPrefab != null ? data.modelPrefab : db.placeholders.enemyPlaceholder;
                Assert.AreSame(expected.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh, skin.sharedMesh, data.id);
                Assert.AreEqual(1.8f * data.scale, health.GetComponent<CapsuleCollider>().height, 1e-3f, data.id);

                var arm = skin.bones.First(b => b.name == "LeftForeArm");
                yield return null;
                Quaternion before = arm.localRotation;
                float until = Time.time + 0.4f;
                while (Time.time < until) yield return null;
                Assert.Greater(Quaternion.Angle(before, arm.localRotation), 0.05f, $"{data.id} ne s'anime pas");
                Object.Destroy(health.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator EquippedHelmet_IsWornInGame()
        {
            yield return LoadSlice();
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            var avatar = Object.FindAnyObjectByType<PlayerAvatar>();
            Assert.IsNotNull(avatar, "PlayerAvatar absent");
            var db = Object.FindAnyObjectByType<EnemySpawner>().context.database;
            var ram = db.accessories.First(a => a != null && a.id == "helm:skull-ram");
            Assert.IsNotNull(ram.modelPrefab, "Crâne Bélier sans modèle");

            meta.Data.equipped.TryGetValue("helmet", out string worn);
            var wornData = db.accessories.FirstOrDefault(a => a != null && a.id == worn);
            bool expected = wornData != null && wornData.modelPrefab != null;
            Assert.AreEqual(expected, HasHelmet(avatar), "le masque porté doit suivre la sauvegarde");
            if (!expected) Assert.IsNotNull(avatar.AttachHelmet(ram));
            Assert.IsTrue(HasHelmet(avatar));
        }

        static bool HasHelmet(PlayerAvatar avatar) =>
            avatar.GetComponentsInChildren<Transform>(true).Any(t => t.name == HeadAccessory.ObjectName && t.parent.name == "Head");
    }
}
