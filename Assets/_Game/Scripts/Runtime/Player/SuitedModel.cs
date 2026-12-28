using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Costume 3D : il couvre tout le corps, donc il remplace le modèle du héros, et la tête du héros
    /// est accrochée à son squelette (mêmes os et mêmes animations). Sans modèle de costume ou de tête,
    /// on garde le héros normal : la logique n'exige jamais un asset.
    public static class SuitedModel
    {
        public const string HeadName = "HeroHead";

        public static bool CanWear(CharacterData character, AccessoryData costume) =>
            character != null && character.headModel != null && costume != null && costume.modelPrefab != null
            && costume.accessoryType == AccessoryType.Costume;

        /// Instancie `hero`, ou le costume coiffé de la tête du héros.
        public static GameObject Spawn(GameObject hero, CharacterData character, AccessoryData costume, Transform parent)
        {
            if (CanWear(character, costume))
            {
                var suit = Object.Instantiate(costume.modelPrefab, parent);
                var head = HeadAccessory.Attach(suit.transform, character.headModel);
                if (head != null) { head.name = HeadName; return suit; }
                Debug.LogWarning($"SuitedModel: '{costume.id}' n'a pas d'os de tête — costume non porté.");
                suit.SetActive(false);
                Object.Destroy(suit);
            }
            return hero != null ? Object.Instantiate(hero, parent) : null;
        }
    }
}
