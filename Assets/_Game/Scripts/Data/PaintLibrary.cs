using System;
using UnityEngine;

namespace Game.Data
{
    /// Zone de couleur principale d'une texture. Remplie par PaintInstaller à partir de tools/paint_masks.py.
    [Serializable]
    public class PaintZone
    {
        public string target;    // identifiant de l'arme ou du personnage
        public Texture baseMap;  // texture de couleur du modèle d'origine
        public string mask;      // nom du masque dans Resources/PaintMasks, chargé seulement le temps de peindre
        public float reference;  // luminosité de la peinture d'origine
        public float contrast = 1f;
        public string originalHex;
    }

    [CreateAssetMenu(menuName = "Game/Config/Paint Library", fileName = "PaintLibrary")]
    public class PaintLibrary : ScriptableObject
    {
        public const string MaskFolder = "PaintMasks/";

        public Shader bakeShader; // référencé ici pour être présent dans le jeu compilé
        public PaintZone[] zones = Array.Empty<PaintZone>();

        public PaintZone Find(string target, Texture baseMap)
        {
            if (baseMap == null) return null;
            foreach (var zone in zones)
                if (zone.baseMap == baseMap && zone.target == target) return zone;
            return null;
        }

        public bool Has(string target) => Array.Exists(zones, z => z.target == target);

        /// Couleur d'origine montrée dans la boutique (zones rangées du modèle principal aux secondaires).
        public string OriginalHex(string target) => Array.Find(zones, z => z.target == target)?.originalHex ?? "#9aa3b2";
    }
}
