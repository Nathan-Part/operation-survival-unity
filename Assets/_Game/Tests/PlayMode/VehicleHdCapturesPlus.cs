#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Suite de VehicleHdCaptures : hélicoptère (Heli) et robot (Robot), nouveau modèle puis ancien, au même endroit.
    public partial class VehicleHdCaptures
    {
        static readonly View[] HeliViews =
        {
            Toward("photo", new Vector3(13.2f, 9.2f, 1.9f), new Vector3(-0.6f, -0.4f, 2f), 1.42f),
            Toward("queue", new Vector3(-14f, 7f, 2.6f), new Vector3(-3.5f, 0f, 2.3f), 1.1f),
            Toward("lampes", new Vector3(8.4f, 4.6f, 1.6f), new Vector3(2.6f, 0.9f, 1.4f), 1.25f),
            Toward("20m", new Vector3(16f, -12f, 1.7f), new Vector3(0f, 0f, 1.8f), 0.9f)
        };

        static readonly View[] RobotViews =
        {
            Toward("photo", new Vector3(6.2f, -2.7f, 1.1f), new Vector3(0.1f, 0f, 1.42f), 1.55f),
            Toward("dos", new Vector3(-5f, 3.2f, 1.9f), new Vector3(0f, 0f, 1.45f), 1.4f),
            Toward("buste", new Vector3(3.1f, -1.7f, 2.1f), new Vector3(0.1f, 0f, 2.05f), 1.4f),
            Toward("20m", new Vector3(16f, -12f, 1.7f), new Vector3(0f, 0f, 1.4f), 0.9f)
        };

        static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        static IEnumerator Open(string map)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            Directory.CreateDirectory(Out);
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{map}.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            Object.FindAnyObjectByType<PlayerHealth>().incomingMult = 0f;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false;
            foreach (var d in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude)) d.enabled = false;
        }

        static void HidePlayer()
        {
            var player = Object.FindAnyObjectByType<PlayerHealth>();
            player.GetComponent<PlayerViewController>().enabled = false;
            foreach (var m in player.GetComponentsInChildren<Renderer>()) m.enabled = false;
        }

        static IEnumerator Compare(Component thing, string prefix, View[] views, List<string> report)
        {
            var cam = Camera.main;
            foreach (int q in Levels)
            {
                yield return Quality(q);
                foreach (var view in Light ? new[] { views[0] } : views)
                {
                    Aim(cam, thing.transform, view);
                    yield return null;
                    yield return Shot($"{prefix}-{Name(q)}-{view.name}", 1672, 941, () => Aim(cam, thing.transform, view));
                }
                Aim(cam, thing.transform, views[0]);
                yield return Cost(cam, thing, $"{prefix} {Name(q)}", report);
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Heli()
        {
            var pipeline = QualitySettings.renderPipeline;
            var report = new List<string>();
            string map = File.Exists(Out + "../carte.txt") ? File.ReadAllText(Out + "../carte.txt").Trim() : "Orion";
            yield return Open(map);
            Vehicle heli = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Helicopter) heli = v;
            if (heli == null)
            {
                var start = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
                heli = VehicleBuilder.Build(VehicleKind.Helicopter, Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "hx-47.glb")),
                    start + Vector3.up * 12f, Quaternion.identity, VehicleBuilder.PlayArea(start));
                yield return null;
            }
            var pad = heli.transform.position; float padTurn = heli.transform.eulerAngles.y;
            var driver = Object.FindAnyObjectByType<VehicleDriver>();
            Assert.IsTrue(driver != null || map != "Orion", "pas de conducteur");
            if (driver != null)
            {
            driver.Enter(heli);
            yield return new WaitForSeconds(0.3f);
            var first = typeof(VehicleDriver).GetField("firstPerson", Hidden);
            first.SetValue(driver, true);
            yield return null; yield return null;
            foreach (int q in Levels) { yield return Quality(q); yield return Shot($"hx-apres-{Name(q)}-cockpit", 1672, 941); }
            first.SetValue(driver, false);
            yield return null; yield return null;
            driver.enabled = false;
            }
            else heli.Occupy(0f);
            HidePlayer();
            pad.y = Object.FindAnyObjectByType<PlayerHealth>().transform.position.y;
            heli.enabled = false;
            heli.Body.isKinematic = true;
            if (!Stage(pad, heli, HeliViews, new Vector3(2.4f, 1.6f, 7f), out var spot, out float turn)) { spot = Slab(pad); turn = padTurn; }
            foreach (string label in new[] { "apres", "avant" })
            {
                if (label == "avant")
                {
                    var old = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "hx-47-avant.glb");
                    if (old == null) break;
                    heli.gameObject.SetActive(false);
                    heli = VehicleBuilder.Build(VehicleKind.Helicopter, Object.Instantiate(old), pad + Vector3.up * 30f, Quaternion.identity, VehicleBuilder.PlayArea(pad));
                    yield return null;
                    heli.enabled = false;
                    heli.Body.isKinematic = true;
                    heli.Body.interpolation = RigidbodyInterpolation.None;
                }
                heli.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, turn, 0f));
                heli.Body.position = spot; heli.Body.rotation = heli.transform.rotation;
                Physics.SyncTransforms();
                for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                yield return null;
                ShadowState(heli);
                yield return Compare(heli, "hx-" + label, HeliViews, report);
            }
            QualitySettings.renderPipeline = pipeline;
            File.WriteAllLines(Out + "cout-hx.txt", report);
        }

        /// L'hélicoptère tel que posé dans Orion : cockpit vu par le pilote, puis en vol.
        [UnityTest, Timeout(600000)]
        public IEnumerator HeliFlight()
        {
            var pipeline = QualitySettings.renderPipeline;
            yield return Open("Orion");
            Vehicle heli = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Helicopter) heli = v;
            Assert.IsNotNull(heli, "pas d'hélicoptère dans Orion");
            var driver = Object.FindAnyObjectByType<VehicleDriver>();
            driver.Enter(heli);
            yield return new WaitForSeconds(0.3f);
            var first = typeof(VehicleDriver).GetField("firstPerson", Hidden);
            first.SetValue(driver, true);
            yield return null; yield return null;
            yield return Quality(1);
            yield return Shot("hx-mixte-cockpit", 1672, 941);
            first.SetValue(driver, false);
            yield return null; yield return null;
            driver.enabled = false;
            HidePlayer();
            heli.enabled = false;
            heli.Body.isKinematic = true;
            heli.Body.interpolation = RigidbodyInterpolation.None;
            var at = heli.transform.position + Vector3.up * 14f;
            var tilt = Quaternion.Euler(7f, heli.transform.eulerAngles.y, -5f);
            heli.transform.SetPositionAndRotation(at, tilt);
            heli.Body.position = at; heli.Body.rotation = tilt;
            Physics.SyncTransforms();
            yield return null;
            var cam = Camera.main;
            foreach (var view in new[] { HeliViews[0] }) yield return Shot("hx-mixte-vol-" + view.name, 1672, 941, () => Aim(cam, heli.transform, view));
            QualitySettings.renderPipeline = pipeline;
        }

        /// Dalle dégagée au-dessus de la map, quand aucune place au sol n'est assez grande : même ciel, mêmes lumières, rien devant.
        static Vector3 Slab(Vector3 near)
        {
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "DalleCapture";
            slab.transform.position = new Vector3(near.x, near.y + 40f, near.z);
            slab.transform.localScale = new Vector3(70f, 1f, 70f);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.10f, 0.10f, 0.11f) };
            material.SetFloat("_Smoothness", 0.55f);
            slab.GetComponent<Renderer>().sharedMaterial = material;
            Physics.SyncTransforms();
            return new Vector3(near.x, near.y + 40.5f, near.z);
        }

        /// État de l'ombre de contact, pour comprendre une ombre absente.
        static void ShadowState(Component vehicle)
        {
            foreach (var s in vehicle.GetComponentsInChildren<ContactShadow>(true))
            {
                var r = s.GetComponent<MeshRenderer>();
                var block = new MaterialPropertyBlock(); r.GetPropertyBlock(block);
                Debug.Log($"OMBRE {vehicle.name} : visible {r.enabled}, actif {s.gameObject.activeInHierarchy}, y {s.transform.position.y:F3} (véhicule {vehicle.transform.position.y:F3}), couleur {r.sharedMaterial.color}, bloc vide {block.isEmpty}, bloc _Color {block.GetColor("_Color")}, matière {r.sharedMaterial.shader.name}, bornes {r.bounds}");
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator Robot()
        {
            var pipeline = QualitySettings.renderPipeline;
            var report = new List<string>();
            yield return Open(File.Exists(Out + "../carte.txt") ? File.ReadAllText(Out + "../carte.txt").Trim() : "Orion");
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            var weapon = Object.FindAnyObjectByType<WeaponController>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var pilot = motor.GetComponent<ExosuitPilot>();
            if (pilot == null) // robot non choisi dans l'équipement : on le branche pour la capture
            {
                var health = motor.GetComponent<PlayerHealth>();
                var mount = PlayerMount.For(motor, motor.GetComponent<PlayerLook>(), health, weapon, motor.GetComponent<PlayerViewController>(), motor.GetComponent<PlayerDance>(), motor.GetComponentInChildren<PlayerAvatar>());
                pilot = ExosuitPilot.Install(motor, health, weapon, mount, waves, Object.FindAnyObjectByType<HudController>(),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "exosuit-mk2.glb"));
            }
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(pilot.TryCall(), "pas de place pour le robot");
            yield return new WaitForSeconds(2.2f);
            pilot.Board();
            Assert.IsTrue(pilot.IsPiloting);
            yield return new WaitForSeconds(0.3f);
            var first = typeof(ExosuitPilot).GetField("firstPerson", Hidden);
            first.SetValue(pilot, true);
            yield return null; yield return null;
            foreach (int q in Levels) { yield return Quality(q); yield return Shot($"exo-apres-{Name(q)}-cockpit", 1672, 941); }
            first.SetValue(pilot, false);
            yield return null; yield return null;
            var near = pilot.Suit.transform.position;
            pilot.enabled = false;
            HidePlayer();
            Assert.IsTrue(Stage(near, pilot.Suit, RobotViews, new Vector3(1f, 1.2f, 1f), out var spot, out float turn), "aucune place dégagée");
            pilot.Suit.gameObject.SetActive(false);
            foreach (string label in new[] { "apres", "avant" })
            {
                var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + (label == "avant" ? "exosuit-mk2-avant.glb" : "exosuit-mk2.glb"));
                if (model == null) break;
                var suit = Exosuit.Create(model, spot, turn, weapon, waves);
                yield return new WaitForSeconds(2.4f);
                suit.transform.position = spot;
                float low = float.MaxValue;
                foreach (var r in suit.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Foot_") || r.transform.parent.name.StartsWith("Foot_")) low = Mathf.Min(low, r.bounds.min.y);
                report.Add($"{label} : bas des pieds {(low - spot.y) * 100f:F1} cm par rapport au sol");
                yield return Compare(suit, "exo-" + label, RobotViews, report);
                if (label == "apres")
                {
                    yield return Quality(1);
                    var cam = Camera.main;
                    var view = Toward("", new Vector3(4.2f, 3.4f, 1.7f), new Vector3(0.9f, 0.4f, 1.3f), 1.1f);
                    suit.AimRay = new Ray(suit.transform.position + Vector3.up * 1.8f, suit.transform.forward);
                    Aim(cam, suit.transform, view);
                    typeof(Exosuit).GetMethod("Fire", Hidden).Invoke(suit, null);
                    yield return Shot("exo-apres-pc-tir", 1672, 941, () => Aim(cam, suit.transform, view));
                }
                Object.Destroy(suit.gameObject);
                yield return null;
            }
            QualitySettings.renderPipeline = pipeline;
            File.WriteAllLines(Out + "cout-exo.txt", report);
        }
    }
}
#endif
