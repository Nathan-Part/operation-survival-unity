using System;
using UnityEngine;

namespace Game.Data
{
    /// Mouvement en plus des clips communs. `speed` : vitesse (m/s) à laquelle les pieds ne glissent pas, 0 si sans objet.
    /// `reach` : jusqu'où le corps s'étend au sol à la fin (repère du personnage), pour ne pas tomber à travers un mur.
    [Serializable]
    public class MotionClip
    {
        public string key;
        public AnimationClip clip;
        public float speed;
        public Vector2 reach;
        /// Tourne sans fin (marche, course, attente...) ; sinon joué une fois et tenu sur sa dernière pose.
        public bool loop;
    }

    /// Mouvements par nom (morts, coups reçus, gestes...). Un nom absent ou un clip vide renvoie null : rien ne plante.
    [CreateAssetMenu(menuName = "Game/Config/Motion Library", fileName = "MotionLibrary")]
    public class MotionLibrary : ScriptableObject
    {
        /// Projection (clip d'envol, puis relevé) quand un véhicule percute un ennemi. Éteint : ancienne chute.
        public bool carThrows = true;
        /// Un ennemi tué par une explosion est projeté. Éteint : il meurt sur place.
        public bool blastThrows = true;
        /// Part du rayon : tué plus près du centre, il s'envole ; plus loin, il est soufflé en arrière sans décoller.
        [Range(0f, 1f)] public float blastNear = 0.5f;
        public MotionClip[] motions = Array.Empty<MotionClip>();

        public MotionClip Find(string key)
        {
            if (string.IsNullOrEmpty(key) || motions == null) return null;
            foreach (var motion in motions)
                if (motion != null && motion.key == key) return motion.clip != null ? motion : null;
            return null;
        }
    }
}
