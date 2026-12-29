using System.Collections.Generic;

namespace Game.Data.Save
{
    /// Packs mystère : compteur, packs gratuits et dernier pack ouvert. Absent de la sauvegarde = jamais ouvert.
    public class PackProgress
    {
        public int opened;
        public int sinceLegendary;   // packs d'affilée sans légendaire
        public long dailyDay;        // jour du dernier Recrue gratuit, AAAAMMJJ
        public long bossDay;         // jour du dernier pack gagné sur un Boss
        public int bossToday, bossPacks; // gagnés ce jour-là, en attente d'ouverture
        public PackResult pending;   // tiré et déjà donné, mais pas encore montré en entier
    }

    public class PackResult
    {
        public string pack;
        public List<PackGift> gifts = new List<PackGift>();
    }

    public class PackGift
    {
        public PackGiftKind kind;
        public Rarity rarity;
        public string id;      // article, couleur ou consommable
        public string target;  // couleur : arme ou personnage à peindre
        public int amount;     // crédits ou nombre de consommables
    }
}
