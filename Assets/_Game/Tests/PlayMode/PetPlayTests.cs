#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Choix du compagnon dans l'accueil, et contrôle visuel des deux compagnons en jeu.
    public class PetPlayTests
    {
        static void Open(string scene) => UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
            new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));

        static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator LoadoutPanel_ChangesPet_AndSavesIt()
        {
            Time.timeScale = 1f;
            if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride);
            Open("Home");
            yield return null; yield return null;
            var panel = Object.FindAnyObjectByType<LoadoutPanelController>();
            var meta = Object.FindAnyObjectByType<MetaProgress>();
            var root = panel.GetComponent<UIDocument>().rootVisualElement;
            panel.Render(meta.Data);
            var button = root.Q<Button>("loadout-pet");
            StringAssert.StartsWith("Créature", button.text);
            root.Q<VisualElement>("loadout-panel").style.display = DisplayStyle.Flex; // un bouton masqué ne reçoit pas de clic
            for (var e = button.parent; e != null; e = e.parent) e.style.display = DisplayStyle.Flex;
            yield return null; yield return null;
            Click(button); yield return null;
            Assert.AreEqual("robot", meta.Data.selectedPet);
            StringAssert.StartsWith("Chien robot", button.text);
            StringAssert.Contains("robot", File.ReadAllText(MetaProgress.PathOverride));
            Click(button); yield return null;
            Assert.AreEqual("", meta.Data.selectedPet);
        }

        /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.PetPlayTests.Captures -> tools/work/cap/check-pet-*.jpg
        [UnityTest, Explicit, Timeout(600000)]
        public IEnumerator Captures()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            Open("Utopia");
            yield return null; yield return null;
            var props = AssetDatabase.LoadAssetAtPath<PlaceholderLibrary>("Assets/_Game/Data/Config/PlaceholderLibrary.asset");
            var view = Object.FindAnyObjectByType<PlayerViewController>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var health = view.GetComponent<PlayerHealth>();
            view.GetComponent<WeaponController>().enabled = false; // seul le compagnon blesse
            foreach (var id in new[] { "", "robot" })
            {
                string name = id == "" ? "creature" : id;
                float limit = Time.time + 40f;
                while (waves.AliveCount == 0 && Time.time < limit) { health.Heal(1000f); yield return null; }
                var enemies = waves.Alive.Where(e => e != null && !e.IsDead).ToList();
                foreach (var e in enemies) { var a = e.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (a) a.enabled = false; e.transform.position += Vector3.up * 300f; }
                var start = view.transform.position;
                UnityEngine.AI.NavMesh.SamplePosition(start, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas);
                var lead = new GameObject("Lead").transform; lead.position = hit.position;
                var pet = PetController.Summon(hit.position, lead, waves, props.ResolvePet(id));
                yield return new WaitForSeconds(0.6f); Shoot(pet, $"pet-{name}-arret");
                // cible à 14 m, dans la direction la plus dégagée
                float best = 0f; Vector3 goal = hit.position;
                for (int i = 0; i < 16; i++)
                {
                    var to = hit.position + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * 14f;
                    UnityEngine.AI.NavMesh.Raycast(hit.position, to, out var edge, UnityEngine.AI.NavMesh.AllAreas);
                    if (edge.distance > best && !float.IsInfinity(edge.distance)) { best = edge.distance; goal = edge.position; }
                    else if (float.IsInfinity(edge.distance)) { best = 14f; goal = to; }
                }
                lead.position = goal;
                var paws = pet.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith("_Paw")).ToArray();
                var last = paws.Select(p => p.position).ToArray();
                var back = new System.Collections.Generic.List<float>(); var local = paws.Select(p => pet.transform.InverseTransformPoint(p.position)).ToArray();
                var rest = paws.Select(p => p.position.y - pet.transform.position.y).ToArray(); // pattes posées à l'arrêt
                float speed = 0f, speedTime = 0f, low = 99f; int shots = 0;
                for (float t = 0f; t < 2.6f; t += Time.deltaTime)
                {
                    health.Heal(1000f);
                    yield return null;
                    float v = pet.GetComponent<UnityEngine.AI.NavMeshAgent>().velocity.magnitude;
                    float floor = paws.Min(p => p.position.y); low = Mathf.Min(low, floor - pet.transform.position.y);
                    if (v > 3f)
                    {
                        speed += v * Time.deltaTime; speedTime += Time.deltaTime;
                        if (shots < 3 && t > 0.5f + shots * 0.31f) Shoot(pet, $"pet-{name}-marche-{shots++}");
                    }
                    for (int i = 0; i < paws.Length; i++)
                    {
                        last[i] = paws[i].position;
                        var now = pet.transform.InverseTransformPoint(paws[i].position);
                        if (v > 3f && now.y < rest[i] + 0.02f && Time.deltaTime > 0f) back.Add((local[i].z - now.z) / Time.deltaTime); // recul de la patte posée sous le corps
                        local[i] = now;
                    }
                }
                Debug.Log($"CHECK pet {name} : vitesse={speed / Mathf.Max(speedTime, 1e-3f):F2} m/s os le plus bas={low:F3} m");
                back.Sort();
                if (back.Count > 0) Debug.Log($"CHECK pet {name} : recul patte posée médiane={back[back.Count / 2]:F2} q80={back[back.Count * 4 / 5]:F2} m/s ({back.Count} mesures, {1f / Time.smoothDeltaTime:F0} i/s)");
                var foe = enemies.FirstOrDefault(e => e != null && !e.IsDead);
                if (foe != null)
                {
                    foe.transform.position = pet.transform.position + pet.transform.forward * 1.5f;
                    int before = foe.Health; float hp = pet.Hp; limit = Time.time + 5f;
                    while (foe != null && foe.Health == before && Time.time < limit) { health.Heal(1000f); yield return null; }
                    for (int i = 0; i < 4 && pet != null; i++) { yield return new WaitForSeconds(0.18f); Shoot(pet, $"pet-{name}-attaque-{i}"); }
                    Debug.Log($"CHECK pet {name} : PV ennemi {before} -> {(foe != null ? foe.Health : 0)}, PV compagnon {hp} -> {(pet != null ? pet.Hp : 0f)}, nom={pet?.DisplayName}");
                }
                if (pet != null) Object.Destroy(pet.gameObject);
                Object.Destroy(lead.gameObject);
                foreach (var e in enemies) if (e != null) e.Kill();
                yield return new WaitForSeconds(0.5f);
            }
        }

        static void Shoot(PetController pet, string name)
        {
            var cam = new GameObject("CheckCamera").AddComponent<Camera>();
            cam.enabled = false; cam.fieldOfView = 34f; cam.nearClipPlane = 0.05f;
            var center = pet.transform.position + Vector3.up * 0.5f;
            cam.transform.position = center + pet.transform.right * 2.9f + pet.transform.forward * 1.7f + Vector3.up * 0.6f;
            cam.transform.LookAt(center);
            var rt = new RenderTexture(960, 720, 24) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            Directory.CreateDirectory("tools/work/cap");
            File.WriteAllBytes($"tools/work/cap/check-{name}.jpg", tex.EncodeToJPG(90));
            Object.Destroy(tex); Object.Destroy(rt); Object.Destroy(cam.gameObject);
        }
    }
}
#endif
