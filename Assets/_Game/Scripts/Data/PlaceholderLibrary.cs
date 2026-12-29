using System;
using UnityEngine;

namespace Game.Data
{
    [Serializable]
    public class WeaponCategoryPlaceholder
    {
        public WeaponCategory category;
        public GameObject prefab;
    }

    /// Compagnon au choix : seuls l'apparence et le nom changent, le comportement reste celui de PetController.
    [Serializable]
    public class PetVariant
    {
        public string id;
        public string displayName;
        public GameObject model;
        public AnimationLibrary animations;
        /// Vitesse (m/s) à laquelle les pattes ne glissent pas quand la marche est lue à sa vitesse normale.
        public float strideSpeed = 3.4f;
    }

    [CreateAssetMenu(menuName = "Game/Config/Placeholder Library", fileName = "PlaceholderLibrary")]
    public class PlaceholderLibrary : ScriptableObject
    {
        public WeaponCategoryPlaceholder[] weaponPlaceholders = Array.Empty<WeaponCategoryPlaceholder>();
        public GameObject enemyPlaceholder;
        public GameObject characterPlaceholder;
        public Sprite genericIcon;

        [Header("Bonus de loadout (vide = primitive de secours)")]
        public GameObject turretModel;
        public GameObject mineModel;
        public GameObject carePackageModel;
        public GameObject petModel;
        public AnimationLibrary petAnimations;
        public GameObject exosuitModel; // robot à piloter (Série de points)
        public GameObject carModel, helicopterModel; // R-79 et HX-47, amenés par le mode développeur sur les cartes sans véhicule
        /// Raptor monture (Série de points) : modèle avec un os « Seat », clips, et vitesses auxquelles les pattes ne glissent pas.
        public GameObject raptorModel;
        public AnimationLibrary raptorAnimations;
        public AnimationClip raptorArrive, raptorJump, raptorLeave;
        public float raptorWalkStride = 2f, raptorRunStride = 7f;
        public float petStrideSpeed = 3.4f;
        /// Compagnons en plus de la créature, qui reste celui par défaut.
        public PetVariant[] extraPets = Array.Empty<PetVariant>();

        /// Créature par défaut si l'identifiant est vide ou inconnu (anciennes sauvegardes, pet retiré).
        public PetVariant ResolvePet(string id)
        {
            foreach (var pet in extraPets)
                if (pet != null && pet.model != null && !string.IsNullOrEmpty(id) && pet.id == id) return pet;
            return new PetVariant { id = "", displayName = "Créature", model = petModel, animations = petAnimations, strideSpeed = petStrideSpeed };
        }

        /// Compagnon suivant dans la liste, en boucle : créature, puis les autres.
        public string NextPet(string id)
        {
            int current = Array.FindIndex(extraPets, p => p != null && p.id == ResolvePet(id).id);
            for (int i = current + 1; i < extraPets.Length; i++)
                if (extraPets[i] != null && extraPets[i].model != null) return extraPets[i].id;
            return "";
        }

        public GameObject GetWeaponPlaceholder(WeaponCategory category)
        {
            foreach (var entry in weaponPlaceholders)
                if (entry.category == category)
                    return entry.prefab;
            return null;
        }

        public GameObject GetEnemyPlaceholder() => enemyPlaceholder;
        public GameObject GetCharacterPlaceholder() => characterPlaceholder;
        public Sprite GetGenericIcon() => genericIcon;
    }
}
