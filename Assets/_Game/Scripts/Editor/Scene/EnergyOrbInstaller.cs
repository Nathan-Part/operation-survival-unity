using Game.Data;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Emballe une arme à orbe dans un prefab (même nom que le .glb, à côté de lui) : orbe animée et matière d'éclairs.
    /// À relancer si le .glb change d'objets. bash tools/unity.sh run Game.Runtime.Editor.EnergyOrbInstaller.Install
    public static class EnergyOrbInstaller
    {
        const string Folder = "Assets/_Game/Art/Weapons/", Energy = Folder + "Energy/";
        const string WeaponPath = "Assets/_Game/Data/Weapons/aeterna.asset";

        [MenuItem("Tools/Game/Installer l'orbe de l'Aeterna")]
        public static void Install()
        {
            var material = Matter("energy-orb", "EnergyOrb");
            var liquid = Matter("energy-tube", "EnergyTube");
            var plasma = Matter("plasma-shot", "PlasmaShot");

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "aeterna-c1.glb");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var nodes = instance.GetComponentsInChildren<Transform>(true);
                var tubes = System.Array.Find(nodes, t => t.name == EnergyOrb.TubesNodeName).GetComponent<Renderer>();
                tubes.sharedMaterial = liquid;
                var node = System.Array.Find(nodes, t => t.name == EnergyOrb.NodeName);
                node.GetComponent<Renderer>().sharedMaterial = material;
                var orb = node.gameObject.AddComponent<EnergyOrb>();
                orb.tubes = tubes;
                orb.plasma = plasma;
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, Folder + "aeterna-c1.prefab");
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponData>(WeaponPath);
                weapon.modelPrefab = prefab;
                weapon.viewScale = 1.15f;
                weapon.hipOffset = new Vector3(0f, 0.035f, 0.05f);
                weapon.hipYaw = -4f;
                EditorUtility.SetDirty(weapon);
                AssetDatabase.SaveAssets();
                Debug.Log($"EnergyOrbInstaller: {prefab.GetComponentsInChildren<EnergyOrb>(true).Length} orbe installée sur {prefab.name}.");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        /// Matière du dossier Energy, créée au premier passage ; ses réglages sont gardés ensuite.
        static Material Matter(string name, string shaderName)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Energy + shaderName + ".shader");
            var material = AssetDatabase.LoadAssetAtPath<Material>(Energy + name + ".mat");
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, Energy + name + ".mat"); }
            material.shader = shader;
            material.SetTexture("_Veins", AssetDatabase.LoadAssetAtPath<Texture2D>(Energy + "energy-veins.png"));
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
