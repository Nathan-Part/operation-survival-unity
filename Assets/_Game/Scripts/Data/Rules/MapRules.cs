namespace Game.Data.Rules
{
    /// Résolution mapId → scène jouable et disponibilité des maps (web main.js:268-272, MAP_VISUALS).
    /// "utopia", "urban" et "orion" sont livrées ; "portal" est abandonnée.
    /// Repli pur : ne mute jamais la save, se contente de renvoyer la scène jouable la plus proche.
    public static class MapRules
    {
        public static string SceneNameFor(string mapId)
        {
            // Tout autre id ("portal", null, inconnu) retombe sur Utopia plutôt que de planter — aucune mutation de la save ici.
            return mapId == "urban" ? "Urban" : mapId == "orion" ? "Orion" : "Utopia";
        }

        public static bool IsAvailable(string mapId) => mapId == "utopia" || mapId == "urban" || mapId == "orion";
    }
}
