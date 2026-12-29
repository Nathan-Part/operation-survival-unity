using System;
using UnityEngine;

namespace Game.Data
{
    public enum AccessoryType { Helmet, Costume }

    [Serializable]
    public class AccessoryBonus
    {
        public string icon;
        public string name;
        public string desc;
    }

    [CreateAssetMenu(menuName = "Game/Accessory Data", fileName = "AccessoryData")]
    public class AccessoryData : ScriptableObject
    {
        public string id;
        public string displayName;
        public AccessoryType accessoryType;
        public int price;
        public Rarity rarity;
        public string desc;
        public AccessoryBonus[] bonuses = Array.Empty<AccessoryBonus>();

        public Sprite image;
        public GameObject modelPrefab;

        // Réglages d'art facultatifs du modèle 3D (pas d'équilibrage), relatifs à l'ajustement automatique
        // sur la tête du porteur — voir HeadAccessory.
        public float fitScale = 1f;
        public Vector3 fitOffset;

        [Tooltip("Masque fermé : la tête du porteur disparaît dessous. Recopié de GearConfig")]
        public bool coversHead;
        [Tooltip("Scaphandre : casque et costume rigides, la tête ne bouge plus quand on porte les deux. Recopié de GearConfig")]
        public bool rigidNeck;
        [Tooltip("Costume au buste épais : l'arme est tenue plus loin, en mètres. Recopié de GearConfig")]
        public float chestDepth;

        // Miroir de WeaponData.ResolveIcon/CharacterData.ResolveIcon (Task 13) : repli sur l'icône
        // générique si aucune image n'est assignée — la logique n'exige jamais un asset.
        public Sprite ResolveIcon(PlaceholderLibrary placeholders) =>
            image != null ? image : placeholders.GetGenericIcon();
    }
}
