using System;
using UnityEngine;

namespace Game.Data
{
    /// Décor de l'accueil et de la boutique pour une carte. Nouvelle image : tools/lobby_backdrops.py, puis `pedestal` ici.
    [Serializable]
    public class LobbyBackdropEntry
    {
        public string mapId;
        public string image; // dans Resources/LobbyBackdrops : chargée seulement quand la carte est choisie
        [Tooltip("Centre du plateau du socle dans l'image, de 0 à 1, depuis le coin bas gauche.")]
        public Vector2 pedestal = new Vector2(0.48f, 0.272f);
        [Tooltip("Image sombre : les textes posés sur le décor passent en clair.")]
        public bool dark;

        // Lumière du personnage.
        public Color keyColor = new Color(1f, 0.965f, 0.91f);
        public float keyIntensity = 1.5f;
        public Color rimColor = new Color(0.72f, 0.78f, 1f);
        public float rimIntensity = 1.1f;
        [Tooltip("Lueur du socle sur les jambes.")]
        public Color standColor = new Color(0.75f, 0.88f, 1f);
        public float standIntensity = 0.5f;
        public Color ambientSky = new Color(0.66f, 0.72f, 0.86f);
        public Color ambientEquator = new Color(0.60f, 0.58f, 0.64f);
        public Color ambientGround = new Color(0.46f, 0.42f, 0.44f);
    }

    [CreateAssetMenu(menuName = "Game/Config/Lobby Backdrops", fileName = "LobbyBackdrops")]
    public class LobbyBackdropLibrary : ScriptableObject
    {
        public const string Folder = "LobbyBackdrops/", DefaultMap = "utopia";

        public float fadeSeconds = 0.4f;

        public LobbyBackdropEntry[] entries =
        {
            new LobbyBackdropEntry { mapId = "utopia", image = "utopia" },
            new LobbyBackdropEntry
            {
                mapId = "orion", image = "orion", dark = true,
                keyColor = new Color(0.86f, 0.80f, 1f), keyIntensity = 1.2f,
                rimColor = new Color(0.36f, 0.56f, 1f), rimIntensity = 2f, standColor = new Color(0.25f, 0.55f, 1f), standIntensity = 1.6f,
                ambientSky = new Color(0.44f, 0.42f, 0.72f), ambientEquator = new Color(0.46f, 0.38f, 0.56f), ambientGround = new Color(0.24f, 0.24f, 0.40f),
            },
            new LobbyBackdropEntry
            {
                mapId = "urban", image = "urban",
                keyColor = new Color(1f, 0.82f, 0.62f), keyIntensity = 1.45f,
                rimColor = new Color(1f, 0.62f, 0.36f), rimIntensity = 1.6f, standColor = new Color(1f, 0.6f, 0.28f), standIntensity = 1.1f,
                ambientSky = new Color(0.72f, 0.58f, 0.56f), ambientEquator = new Color(0.62f, 0.50f, 0.44f), ambientGround = new Color(0.42f, 0.32f, 0.26f),
            },
        };

        /// Décor de la carte ; une carte inconnue donne celui d'Utopia.
        public LobbyBackdropEntry Find(string mapId) =>
            Array.Find(entries, e => e.mapId == mapId) ?? Array.Find(entries, e => e.mapId == DefaultMap);
    }
}
