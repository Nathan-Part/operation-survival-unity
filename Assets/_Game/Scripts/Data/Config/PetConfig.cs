using System;
using UnityEngine;

namespace Game.Data
{
    /// Mission à remplir pour débloquer une forme.
    public enum PetMission { None, KillsByPet, KillsWithPet, WavesWithPet, BossesWithPet }

    /// Pouvoir gagné avec une forme ; la forme 3 garde aussi celui de la forme 2.
    public enum PetPower { None, Lightning, Howl, Tracker, Guard }

    [Serializable]
    public class PetForm
    {
        public string displayName;
        public PetPower power;
        public string powerText;

        [Header("Conditions d'évolution (ignorées pour la forme 1)")]
        public int level;
        public PetMission mission;
        public int missionCount;
        public int price;

        [Header("Aspect. Sans modèle : celui du familier, à cette taille et avec cette lueur")]
        public GameObject model;
        public AnimationLibrary animations; // vide : celles du familier
        public float strideSpeed;           // 0 : celle du familier
        public float scale = 1f;
        public float glow;
    }

    [Serializable]
    public class PetEntry
    {
        [Tooltip("Vide = Créature, le familier par défaut (même règle que la sauvegarde)")]
        public string id;
        public string displayName;
        public string description;
        [Tooltip("0 = gratuit et déjà possédé par tout le monde")]
        public int price;
        public Color glowColor = Color.white;

        [Header("Modèle. Vide : celui de PlaceholderLibrary qui porte cet identifiant. Sans aucun modèle, le familier n'apparaît nulle part")]
        public GameObject model;
        public AnimationLibrary animations;
        public float strideSpeed;

        public PetForm[] forms = Array.Empty<PetForm>();
    }

    [Serializable]
    public class PetDuration { public int level; public float seconds; }

    /// Tous les chiffres des familiers : prix, niveaux, évolutions, pouvoirs. Dégâts et vie de départ : EconomyConfig.streakPower.
    [CreateAssetMenu(menuName = "Game/Config/Pet Config", fileName = "PetConfig")]
    public class PetConfig : ScriptableObject
    {
        [Header("Expérience")]
        public int maxLevel = 10;
        [Tooltip("Passer du niveau n au suivant coûte n fois ce nombre")]
        public int xpPerLevel = 100;
        public int xpKillByPet = 10, xpKillWithPet = 5, xpWave = 15;

        [Header("Gain par niveau")]
        public float bitePerLevel = 0.05f;
        public float healthPerLevel = 10f;
        public float glowPerLevel = 0.04f;
        public PetDuration[] durations = { new PetDuration { level = 1, seconds = 30f } };

        [Header("Pouvoirs")]
        public int lightningEvery = 3;
        public int lightningTargets = 2;
        public float lightningRange = 6f;
        [Tooltip("Dégâts de l'éclair, en part d'une morsure")]
        public float lightningShare = 1f;
        public float howlRange = 6f, howlSeconds = 4f, howlSpeed = 0.5f;
        public float trackerRange = 25f;
        public float guardRange = 5f;
        [Tooltip("Dégâts reçus près du familier : 0,8 = 20 % de moins. La meilleure protection compte, sans cumul")]
        public float guardMult = 0.8f;

        public PetEntry[] pets = Array.Empty<PetEntry>();

        public PetEntry Find(string id) => Array.Find(pets, p => p != null && p.id == (id ?? ""));
    }
}
