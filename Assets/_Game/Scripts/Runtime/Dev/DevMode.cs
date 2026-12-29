using System.Linq;
using Game.Data;
using Game.Data.Save;
using UnityEngine;

namespace Game.Runtime
{
    /// Mode développeur : tout est débloqué, sur une sauvegarde gardée en mémoire. La vraie n'est ni modifiée ni réécrite
    /// (voir MetaProgress). N'existe que dans l'éditeur et les Development Build ; éteint à chaque lancement.
    public static class DevMode
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool Available => true;
#else
        public static bool Available => false;
#endif
        public static bool Active { get; private set; }

        /// Panneau ouvert, ou refermé pendant cette image : la touche qui le ferme ne doit rien déclencher d'autre.
        public static bool PanelOpen => open || Time.frameCount == closedAt;

        public const int Stock = 99, Credits = 999999;

        static GameDatabase database;
        static SaveData session;
        static bool open;
        static int closedAt = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Exit(); open = false; closedAt = -1; }

        /// Recharger la sauvegarde ensuite (MetaProgress.LoadOrCreate).
        public static void Enter(GameDatabase db)
        {
            if (!Available) return;
            Active = true; database = db; session = null;
        }

        public static void Exit() { Active = false; database = null; session = null; }

        public static void SetPanel(bool isOpen)
        {
            if (open && !isOpen) closedAt = Time.frameCount;
            open = isOpen;
        }

        /// Copie de travail, gardée d'une scène à l'autre : part des choix du joueur, tout débloqué.
        public static SaveData SessionSave(SaveData real)
        {
            if (session != null) return session;
            session = SaveMigration.FromJson(SaveMigration.ToJson(real));
            if (database != null) Unlock(session, database);
            return session;
        }

        static void Unlock(SaveData save, GameDatabase db)
        {
            save.money = Mathf.Max(save.money, Credits);
            save.ownedWeapons = save.ownedWeapons.Union(db.weapons.Where(w => w != null).Select(w => w.id)).ToList();
            save.ownedCharacters = save.ownedCharacters.Union(db.characters.Where(c => c != null).Select(c => c.id)).ToList();
            save.ownedAccessories = save.ownedAccessories.Union(db.accessories.Where(a => a != null).Select(a => a.id)).ToList();
            save.ownedDances = save.ownedDances.Union(db.dances.Where(d => d != null).Select(d => d.id)).ToList();
            save.ownedBoosts = save.ownedBoosts.Union(db.boosts.Where(b => b != null).Select(b => b.id)).ToList();
            if (db.economyConfig != null)
                foreach (var target in save.ownedWeapons.Concat(save.ownedCharacters))
                    save.ownedPaints[target] = db.economyConfig.paints.Concat(db.economyConfig.packPaints).Select(p => p.id).ToList();
            FillStock(save, db);
        }

        public static void FillStock(SaveData save, GameDatabase db)
        {
            foreach (var c in db.consumables)
                if (c != null && !string.IsNullOrEmpty(c.key)) save.consumables[c.key] = Mathf.Max(Stock, c.maxStock);
        }
    }
}
