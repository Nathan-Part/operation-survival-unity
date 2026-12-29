#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Tir de plasma de l'Aeterna, dans la vraie scène : seulement du dessin. Dégâts, munitions et cadence restent ceux de l'arme.
    public class PlasmaShotPlayTests
    {
        WeaponController weapon; PlayerViewController view; WaveManager waves; PlayerHealth health;
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
        static WeaponData Weapon(string id) => Db.weapons.First(w => w != null && w.id == id);

        IEnumerator Play()
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            health = Object.FindAnyObjectByType<PlayerHealth>(); waves = Object.FindAnyObjectByType<WaveManager>();
            weapon = Object.FindAnyObjectByType<WeaponController>(); view = health.GetComponent<PlayerViewController>();
            waves.StopWaves();
            health.incomingMult = 0f;
            view.inputBridge.enabled = false;
            view.SetMode(ViewMode.First);
        }

        IEnumerator Hold(WeaponData data)
        {
            weapon.Init(data);
            view.HoldWeapon(data);
            yield return null;
        }

        static PlasmaShots Pool => Object.FindObjectsByType<PlasmaShots>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();

        [Test]
        public void Aeterna_KeepsItsBalance()
        {
            var w = Weapon("aeterna");
            Assert.AreEqual(40, w.mag); Assert.AreEqual(0.11f, w.cooldown, 1e-5f); Assert.AreEqual(1.15f, w.dmgMult, 1e-5f);
            Assert.AreEqual(85f, w.range, 1e-4f); Assert.AreEqual(1.3f, w.recoil, 1e-5f); Assert.AreEqual(2.6f, w.reload, 1e-5f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Plasma_OneBallPerBullet_ReusesItsObjects_AndGoesOut()
        {
            yield return Play();
            yield return Hold(Weapon("aeterna"));
            var pool = Pool;
            Assert.IsNotNull(pool, "l'Aeterna tire du plasma");
            int objects = pool.GetComponentsInChildren<Transform>(true).Length;
            int shots = 0, ammo = -1, most = 0;
            weapon.Fired += () => shots++;
            weapon.AmmoChanged += (inMag, _) => ammo = inMag;
            float flow = view.viewmodel.GetComponentInChildren<EnergyOrb>().Flow;
            weapon.FireHeld = true;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) { most = Mathf.Max(most, pool.ActiveCount); yield return null; }
            weapon.FireHeld = false;
            yield return null;
            Assert.Greater(shots, 5);
            Assert.AreEqual(40 - shots, ammo, "une munition par tir");
            Assert.Greater(most, 0, "boules visibles");
            Assert.Greater(view.viewmodel.GetComponentInChildren<EnergyOrb>().Flow - flow, EnergyOrb.FlowPerSecond * 3f, "le liquide accélère au tir");
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(0, pool.ActiveCount, "tout s'éteint");
            Assert.AreEqual(objects, pool.GetComponentsInChildren<Transform>(true).Length, "aucun objet créé en tirant");

            yield return Hold(Weapon("raptor"));
            yield return null;
            Assert.IsNull(Pool, "les autres armes gardent leurs tirs");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Plasma_DealsTheSameDamageAsAPlainShot()
        {
            yield return Play();
            var plain = Object.Instantiate(Weapon("aeterna"));
            var model = Object.Instantiate(plain.modelPrefab);
            model.GetComponentInChildren<EnergyOrb>().plasma = null;
            model.transform.position = Vector3.down * 100f;
            plain.modelPrefab = model;
            var damage = new int[2];
            for (int i = 0; i < 2; i++)
            {
                weapon.enabled = false;
                yield return Hold(i == 0 ? plain : Weapon("aeterna"));
                yield return null;
                Assert.AreEqual(i == 1, Pool != null);
                var eye = view.playerCamera.transform;
                var enemy = waves.SpawnExtra(Db.enemies.First(e => e != null && e.id == "tank"), health.transform.position + health.transform.forward * 4f);
                Assert.IsNotNull(enemy);
                foreach (var b in enemy.GetComponentsInChildren<Behaviour>()) if (!(b is EnemyHealth)) b.enabled = false;
                yield return new WaitForFixedUpdate();
                var chest = enemy.GetComponentInChildren<Collider>().bounds.center;
                view.look.enabled = false;
                int before = enemy.Health, shots = 0;
                System.Action stop = () => { shots++; weapon.enabled = false; };
                weapon.Fired += stop;
                weapon.enabled = true;
                for (float t = 0f; t < 3f && shots == 0; t += Time.deltaTime) { eye.LookAt(chest); weapon.FireHeld = true; yield return null; }
                weapon.Fired -= stop;
                weapon.FireHeld = false;
                Assert.AreEqual(1, shots);
                damage[i] = before - enemy.Health;
                Object.Destroy(enemy.gameObject);
                yield return null;
            }
            Object.Destroy(model);
            Assert.Greater(damage[0], 0, "le tir touche");
            Assert.AreEqual(damage[0], damage[1], "mêmes dégâts avec le plasma");
        }
    }
}
#endif
