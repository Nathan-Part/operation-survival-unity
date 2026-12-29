using Game.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Branche les fonds par carte dans la scène d'accueil. À lancer une seule fois ; les réglages de LobbyBackdrops.asset sont gardés.
    public static class LobbyBackdropInstaller
    {
        const string LibraryPath = "Assets/_Game/Data/Config/LobbyBackdrops.asset";
        const string ShaderPath = "Assets/_Game/Art/UI/LobbyBackdrops/LobbyBackdrop.shader";
        const string MaterialPath = "Assets/_Game/Art/UI/LobbyBackdrops/LobbyBackdrop.mat";
        const string ScenePath = "Assets/_Game/Scenes/Home.unity";

        [MenuItem("Tools/Game/Installer les fonds par carte")]
        public static void Install()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Setup(GameObject.Find("LobbyBackground"), Find("Key Light"), Find("Rim Light"), GameObject.Find("LobbyCharacterStage").transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static Light Find(string name) => GameObject.Find(name)?.GetComponent<Light>();

        /// Le matériau de la scène n'a pas d'image : sinon celle d'Utopia resterait toujours en mémoire.
        public static void Setup(GameObject background, Light key, Light rim, Transform stage)
        {
            var library = AssetDatabase.LoadAssetAtPath<LobbyBackdropLibrary>(LibraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<LobbyBackdropLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) { material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath)); AssetDatabase.CreateAsset(material, MaterialPath); }
            AssetDatabase.SaveAssets();

            background.GetComponent<MeshRenderer>().sharedMaterial = material;
            var backdrop = background.GetComponent<LobbyBackdrop>();
            if (backdrop == null) backdrop = background.AddComponent<LobbyBackdrop>();
            var glow = stage.Find("Stand Light")?.GetComponent<Light>();
            if (glow == null)
            {
                glow = new GameObject("Stand Light").AddComponent<Light>();
                glow.type = LightType.Point; glow.range = 1.3f;
                glow.transform.SetParent(stage, false);
                glow.transform.localPosition = new Vector3(0f, 0.12f, 0.55f); // devant les pieds, côté caméra
            }
            backdrop.Init(library, key, rim, glow);
            EditorUtility.SetDirty(backdrop);
            Debug.Log($"LobbyBackdropInstaller: {library.entries.Length} fonds branchés.");
        }
    }
}
