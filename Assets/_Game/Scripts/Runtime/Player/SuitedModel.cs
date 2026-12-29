using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Costume 3D : il couvre tout le corps, donc il remplace le modèle du héros, et la tête du héros
    /// est accrochée à son squelette (mêmes os et mêmes animations). Sans modèle de costume ou de tête,
    /// on garde le héros normal : la logique n'exige jamais un asset.
    public static class SuitedModel
    {
        public const string HeadName = "HeroHead", MaskedHeadName = "HeroHeadMasked";

        public static bool CanWear(CharacterData character, AccessoryData costume) =>
            character != null && character.headModel != null && costume != null && costume.modelPrefab != null
            && costume.accessoryType == AccessoryType.Costume;

        /// Instancie `hero`, ou le costume coiffé de la tête du héros.
        public static GameObject Spawn(GameObject hero, CharacterData character, AccessoryData costume, Transform parent)
        {
            if (CanWear(character, costume))
            {
                var suit = Object.Instantiate(costume.modelPrefab, parent);
                var head = HeadAccessory.Attach(suit.transform, character.headModel, headScale: 1f);
                if (head != null) { head.name = HeadName; SuitFit.Add(suit, costume.rigidNeck, costume.chestDepth); return suit; }
                Debug.LogWarning($"SuitedModel: '{costume.id}' n'a pas d'os de tête — costume non porté.");
                suit.SetActive(false);
                Object.Destroy(suit);
            }
            return hero != null ? Object.Instantiate(hero, parent) : null;
        }

        /// Pose le masque sur `visual` (héros nu ou en costume). Un masque fermé cache la tête du porteur ;
        /// sous un masque ouvert, le héros peut porter une autre tête (maskedHeadModel).
        public static GameObject AttachMask(Transform visual, AccessoryData mask, CharacterData character)
        {
            if (visual == null || mask == null || mask.modelPrefab == null) return null;
            Transform heroHead = null;
            foreach (var t in visual.GetComponentsInChildren<Transform>(true))
                if (t.name == HeadName) { heroHead = t; break; }
            var go = HeadAccessory.Attach(visual, mask.modelPrefab, mask.fitScale, mask.fitOffset,
                mask.coversHead && heroHead == null ? MaskedHead.CoveredScale : MaskedHead.Scale);
            if (go == null || heroHead == null) return go;
            var fit = visual.GetComponentInChildren<SuitFit>(true);
            if (fit != null) fit.rigidHelmet = mask.rigidNeck ? go : null;

            var under = !mask.coversHead && character != null ? HeadAccessory.Attach(visual, character.maskedHeadModel, headScale: 1f) : null;
            if (under != null) under.name = MaskedHeadName;
            if (mask.coversHead || under != null) go.GetComponent<MaskedHead>().Cover(heroHead.gameObject, under);
            return go;
        }

        /// Peint la tenue à part du héros : costume et masque ont leur propre couleur (Sentinel), et la tête mise
        /// sous un masque ouvert prend celle du héros. `paint` reçoit un modèle et l'identifiant de sa couleur.
        public static void PaintGear(GameObject visual, GameObject mask, AccessoryData costume, AccessoryData helmet, CharacterData character, System.Action<GameObject, string> paint)
        {
            if (paint == null) return;
            if (visual != null && costume != null)
                foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true)) paint(skin.gameObject, costume.id);
            if (mask == null || helmet == null) return;
            paint(mask, helmet.id);
            if (character != null)
                foreach (Transform t in mask.transform.parent) if (t.name == MaskedHeadName) paint(t.gameObject, character.id);
        }
    }
}
