using System;
using UnityEngine;

namespace Game.Data
{
    /// Puissance des séries de points. Une « part » se compte en PV d'un ennemi ordinaire de la vague : la série garde
    /// sa valeur quand les ennemis grossissent. Le « min » est le dégât plancher des premières vagues.
    [Serializable]
    public class StreakPower
    {
        [Tooltip("Dégâts de toutes les séries contre le Boss")]
        public float bossMult = 0.5f;

        [Header("Tourelle")]
        public float turretShare = 0.15f;
        public int turretMin = 15;
        public float turretSeconds = 25f;

        [Header("Mine (dégâts au centre)")]
        public float mineShare = 3f;
        public int mineMin = 300;
        public float mineRadius = 5f;

        [Header("Frappe aérienne (dégâts au centre)")]
        public float strikeShare = 4f;
        public int strikeMin = 400;
        public float strikeRadius = 8f;

        [Header("Familier")]
        public float petShare = 0.3f;
        public int petMin = 30;
        public float petHealth = 250f;

        [Header("Caisse : une des trois récompenses")]
        public int crateMoney = 250;
        public int crateGrenades = 3;
        public float crateHeal = 50f;
        public int crateMedkits = 2;

        [Header("Raptor")]
        public float raptorShare = 0.4f;
        public int raptorTargets = 2;

        [Header("Robot (canon : dégâts au torse)")]
        public float cannonShare = 0.35f;
        public int cannonMin = 75;
        public float punchShare = 1f;
        public int punchMin = 140;
        public float robotArmour = 500f;
    }
}
