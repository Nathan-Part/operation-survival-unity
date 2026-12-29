namespace Game.Data.Save
{
    /// Progression d'un familier. Absente de la sauvegarde = niveau 1, forme 1, jamais acheté.
    public class PetProgress
    {
        public bool owned;     // inutile pour un familier gratuit
        public int xp;
        public int form = 1;   // plus haute forme gagnée, jamais perdue
        public int look;       // forme affichée, 0 = la plus haute
        public int killsBy, killsWith, waves, bosses; // missions
    }
}
