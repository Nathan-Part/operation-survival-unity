using System;
using UnityEngine;

namespace Game.Data
{
    /// Ce qu'un article ou un ensemble ajoute. Les parts sont en fraction : 0,05 = 5 %.
    [Serializable]
    public class GearStats
    {
        [Tooltip("Points de vie en plus")] public float health;
        [Tooltip("Points de vie rendus par seconde en plus")] public float regen;
        [Tooltip("Part de vitesse en plus (négatif : plus lent)")] public float speed;
        [Tooltip("Part des dégâts reçus en moins")] public float resistance;
        [Tooltip("Part de hauteur de saut en plus")] public float jump;
        [Tooltip("Part du temps de rechargement en moins")] public float reload;
        [Tooltip("Part de dispersion des balles en moins")] public float precision;

        public void Add(GearStats other)
        {
            if (other == null) return;
            health += other.health; regen += other.regen; speed += other.speed; resistance += other.resistance;
            jump += other.jump; reload += other.reload; precision += other.precision;
        }
    }

    [Serializable]
    public class GearHero
    {
        public string id, displayName, desc;
        public int price;
        public Rarity rarity;
        [Tooltip("Nom des modèles : Art/Characters/<nom>.glb et Heads/<nom>-head.glb. Vide : on garde ceux de la fiche")]
        public string file;
        public float health = 100f, regen = 10f, speed = 1f;
        [Tooltip("Résistance et saut propres au personnage")]
        public GearStats stats = new GearStats();
    }

    [Serializable]
    public class GearItem
    {
        public string id, displayName, desc;
        public int price;
        public Rarity rarity;
        [Tooltip("Nom des modèles : Art/Accessories/<nom>-mask.glb ou Art/Suits/<nom>-suit.glb. Vide : on garde celui de la fiche")]
        public string file;
        [Tooltip("Masque fermé : la tête du porteur disparaît dessous")]
        public bool coversHead;
        [Tooltip("Scaphandre : casque et costume rigides, la tête ne bouge plus quand on porte les deux")]
        public bool rigidNeck;
        [Tooltip("Costume au buste épais : l'arme est tenue plus loin, en mètres")]
        public float chestDepth;
        public GearStats stats = new GearStats();
    }

    [Serializable]
    public class GearSet
    {
        public string displayName, helmet, costume;
        public GearStats stats = new GearStats();
    }

    /// Tous les chiffres des personnages, masques, costumes et ensembles. Les fiches (prix, vie...) sont recopiées
    /// d'ici par GearInstaller dès que ce fichier est enregistré : ne pas les modifier à la main.
    [CreateAssetMenu(menuName = "Game/Config/Gear Config", fileName = "GearConfig")]
    public class GearConfig : ScriptableObject
    {
        [Header("Plafonds, tout compris : personnage, masque, costume et ensemble")]
        public float maxResistance = 0.3f;
        public float maxReload = 0.25f, maxPrecision = 0.3f;

        public GearHero[] heroes = Array.Empty<GearHero>();
        public GearItem[] helmets = Array.Empty<GearItem>();
        public GearItem[] costumes = Array.Empty<GearItem>();
        public GearSet[] sets = Array.Empty<GearSet>();
    }
}
