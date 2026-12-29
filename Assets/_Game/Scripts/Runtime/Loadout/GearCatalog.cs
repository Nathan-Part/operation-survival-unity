using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Réglages des personnages, masques et costumes : Resources/GearConfig.
    public static class GearCatalog
    {
        static GearConfig config;
        public static GearConfig Config => config != null ? config : config = Resources.Load<GearConfig>("GearConfig");
    }
}
