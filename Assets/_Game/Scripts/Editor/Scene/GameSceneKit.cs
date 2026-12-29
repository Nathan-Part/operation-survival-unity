using Game.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Game.Runtime.Editor
{
    /// Câblage gameplay commun aux scènes générées (Slice, Utopia) :
    /// contexte + joueur complet + vagues + bootstrap. Les builders ne gèrent
    /// que le décor (arène greybox / map GLB) et fournissent positions de spawn.
    public static class GameSceneKit
    {
        public const string DatabasePath = "Assets/_Game/Data/GameDatabase.asset";

        public static void BuildGameplay(Vector3 playerPosition, Vector3[] spawnPositions)
        {
            var contextGo = new GameObject("GameContext");
            var context = contextGo.AddComponent<GameContext>();
            context.database = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            if (context.database == null)
                Debug.LogError($"GameSceneKit: GameDatabase introuvable a {DatabasePath}");

            var player = new GameObject("Player");
            player.transform.position = playerPosition;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.radius = 0.35f;
            cc.stepOffset = 0.4f; // franchir des marches jusqu'à 40 cm (escaliers utopia)
            cc.slopeLimit = 55f;  // pentes/rampes raides

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(player.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; // tonemapping : sans lui les sols clairs brûlent

            var motor = player.AddComponent<PlayerMotor>();
            var look = player.AddComponent<PlayerLook>();
            look.cameraPivot = pivot.transform;
            var health = player.AddComponent<PlayerHealth>();
            var weapon = player.AddComponent<WeaponController>();
            weapon.aimCamera = cam;
            var bridge = player.AddComponent<PlayerInputBridge>();
            bridge.motor = motor;
            bridge.look = look;
            bridge.weapon = weapon;

            var wavesGo = new GameObject("Waves");
            var spawner = wavesGo.AddComponent<EnemySpawner>();
            spawner.context = context;
            spawner.player = player.transform;
            var waveManager = wavesGo.AddComponent<WaveManager>();
            waveManager.context = context;
            waveManager.spawner = spawner;
            var points = new Transform[spawnPositions.Length];
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                var p = new GameObject($"SpawnPoint{i}");
                p.transform.SetParent(wavesGo.transform);
                p.transform.position = spawnPositions[i];
                points[i] = p.transform;
            }
            waveManager.spawnPoints = points;

            var bootstrapGo = new GameObject("SliceBootstrap");
            var bootstrap = bootstrapGo.AddComponent<SliceBootstrap>();
            bootstrap.context = context;
            bootstrap.motor = motor;
            bootstrap.look = look;
            bootstrap.health = health;
            bootstrap.weapon = weapon;
            bootstrap.waveManager = waveManager;
        }

        /// Départ du joueur au plus près du centre et jusqu'à 6 apparitions autour, toutes joignables à pied (même composante NavMesh).
        public static bool FindSpawns(Vector3 centerGround, out Vector3 playerPos, out System.Collections.Generic.List<Vector3> spawns, out Vector3 start)
        {
            playerPos = start = centerGround; spawns = null;
            var probes = new System.Collections.Generic.List<Vector3>();
            TryAddProbe(probes, centerGround, centerGround.y);
            foreach (float radius in new[] { 6f, 10f, 14f, 18f, 22f, 26f })
                for (int deg = 0; deg < 360; deg += 30)
                {
                    var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                    var pos = new Vector3(centerGround.x, 0f, centerGround.z) + dir * radius;
                    if (Physics.Raycast(pos + Vector3.up * 60f, Vector3.down, out RaycastHit h, 120f))
                        TryAddProbe(probes, h.point, centerGround.y);
                }

            // Regroupement par composante connexe (chemin NavMesh complet vers le représentant).
            var groups = new System.Collections.Generic.List<System.Collections.Generic.List<Vector3>>();
            foreach (var probe in probes)
            {
                bool placed = false;
                foreach (var group in groups)
                {
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(group[0], probe, NavMesh.AllAreas, path)
                        && path.status == NavMeshPathStatus.PathComplete)
                    { group.Add(probe); placed = true; break; }
                }
                if (!placed) groups.Add(new System.Collections.Generic.List<Vector3> { probe });
            }
            groups.Sort((a, b) => b.Count - a.Count);
            var main = groups.Count > 0 ? groups[0] : new System.Collections.Generic.List<Vector3>();
            if (main.Count < 8)
            {
                Debug.LogError($"GameSceneKit: composante NavMesh principale trop petite ({main.Count} sondes / {probes.Count}) — vérifier le bake. Scène NON générée.");
                return false;
            }

            // Départ joueur : le point de la composante principale le plus proche du centre.
            main.Sort((a, b) =>
                (a - centerGround).sqrMagnitude.CompareTo((b - centerGround).sqrMagnitude));
            playerPos = main[0] + Vector3.up * 0.6f;

            // Spawns : 6 secteurs de 60° autour du joueur, un point par secteur à 10-30 m
            // (le plus proche de 16 m), tous garantis joignables (même composante).
            spawns = new System.Collections.Generic.List<Vector3>();
            for (int sector = 0; sector < 6; sector++)
            {
                Vector3 best = Vector3.zero;
                float bestScore = float.MaxValue;
                foreach (var candidate in main)
                {
                    Vector3 flat = candidate - main[0];
                    float dist = new Vector2(flat.x, flat.z).magnitude;
                    if (dist < 10f || dist > 30f) continue;
                    float angle = Mathf.Repeat(Mathf.Atan2(flat.z, flat.x) * Mathf.Rad2Deg, 360f);
                    if ((int)(angle / 60f) != sector) continue;
                    float score = Mathf.Abs(dist - 16f);
                    if (score < bestScore) { bestScore = score; best = candidate; }
                }
                if (bestScore < float.MaxValue) spawns.Add(best);
            }
            if (spawns.Count < 3)
            {
                Debug.LogError($"GameSceneKit: seulement {spawns.Count} spawns joignables trouvés — vérifier le bake. Scène NON générée.");
                return false;
            }
            start = main[0];
            return true;
        }

        /// Ajoute une sonde si un NavMesh existe à la surface visée : rejette les toits
        /// (écart de hauteur vs le centre) et la nappe souterraine (mesh loin du sol sondé).
        static void TryAddProbe(System.Collections.Generic.List<Vector3> probes, Vector3 groundPoint, float centerY)
        {
            if (Mathf.Abs(groundPoint.y - centerY) > 3f) return;                       // toit/balcon
            if (!NavMesh.SamplePosition(groundPoint, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return;
            if (Mathf.Abs(hit.position.y - groundPoint.y) > 1f) return;                // nappe sous la dalle
            probes.Add(hit.position);
        }

        /// Enregistre la scène dans les Build Settings (rechargement par nom + builds device).
        public static void RegisterInBuildSettings(string scenePath)
        {
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path == scenePath) return;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes)
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
