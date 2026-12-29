using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Game.Data.Save
{
    /// Chargement/écriture du save (parité web loadSave/persist) : merge sur les
    /// défauts (un champ absent garde sa valeur par défaut), garanties de
    /// migration (knife possédé, medkit présent), JSON corrompu → save neuve.
    public static class SaveMigration
    {
        public static SaveData FromJson(string json)
        {
            var save = new SaveData(); // porte tous les défauts web
            if (string.IsNullOrWhiteSpace(json)) return save;
            try
            {
                var parsed = JToken.Parse(json);
                if (parsed.Type != JTokenType.Object) return new SaveData();
                // Migration : l'ancien schéma Unity stockait un niveau unique par arme
                // (weaponUpgrades:{"ak":3}) appliqué aux 4 stats en jeu — on le reporte sur
                // chaque stat du schéma web (weaponUpgrades:{"ak":{damage:3,...}}).
                var weaponUpgrades = parsed["weaponUpgrades"] as JObject;
                if (weaponUpgrades != null)
                {
                    foreach (var prop in weaponUpgrades.Properties())
                    {
                        if (prop.Value.Type != JTokenType.Integer) continue;
                        int legacyLevel = (int)prop.Value;
                        var perStat = new JObject();
                        foreach (var key in Rules.WeaponStatKeys.All) perStat[key] = legacyLevel;
                        prop.Value = perStat;
                    }
                    json = parsed.ToString();
                }
                // merge champ à champ : les clés présentes écrasent les défauts,
                // les collections fournies REMPLACENT (comme Object.assign du web)
                JsonConvert.PopulateObject(json, save, new JsonSerializerSettings
                {
                    ObjectCreationHandling = ObjectCreationHandling.Replace,
                    Error = (_, args) => args.ErrorContext.Handled = true // champ illisible → défaut conservé
                });
                if (save.settings == null) save.settings = new SaveSettings();
                if (save.lifetime == null) save.lifetime = new SaveLifetime();
                if (save.ownedWeapons == null) save.ownedWeapons = new SaveData().ownedWeapons;
                if (save.consumables == null) save.consumables = new SaveData().consumables;
                if (save.ownedPaints == null) save.ownedPaints = new Dictionary<string, List<string>>();
                if (save.selectedPaints == null) save.selectedPaints = new Dictionary<string, string>();
                if (save.daily == null) save.daily = new SaveDaily();
                if (save.daily.contracts == null) save.daily.contracts = new List<SaveContract>();
                if (!save.ownedWeapons.Contains("knife")) save.ownedWeapons.Add("knife");       // web #50
                if (!save.consumables.ContainsKey("medkit")) save.consumables["medkit"] = 3;    // web #178
                return save;
            }
            catch (JsonException)
            {
                return new SaveData();
            }
        }

        public static string ToJson(SaveData save) => JsonConvert.SerializeObject(save);
    }
}
