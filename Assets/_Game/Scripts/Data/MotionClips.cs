using UnityEngine;

namespace Game.Data
{
    /// Boîte des clips joués une seule fois (morts, coups, gestes...), rangés dedans comme sous-assets.
    /// L'import des .glb met tous les clips en boucle ; ici, la boucle est coupée. Fichier binaire : le format texte pèserait des dizaines de Mo.
    [PreferBinarySerialization]
    public class MotionClips : ScriptableObject { }
}
