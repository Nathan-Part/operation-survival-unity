using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Disposition du HUD sur téléphone, en unités d'un écran de 1920 de large. Le HUD est construit comme sur PC, puis chaque bloc est
    /// déplacé ici : informations en haut, pouces en bas, centre dégagé, rien sous une encoche ni sous la barre d'accueil.
    public static class TouchHudLayout
    {
        public const float Side = 140f, Bottom = 60f; // encoche (7,2 % de la largeur, d'un côté ou de l'autre) et barre d'accueil

        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = Vector2.one, TopCenter = new Vector2(0.5f, 1f),
            BottomLeft = Vector2.zero, BottomCenter = new Vector2(0.5f, 0f);

        /// nom → coin d'ancrage (et pivot), position, taille (null : gardée).
        static readonly Dictionary<string, (Vector2 anchor, Vector2 at, Vector2? size)> Places = new Dictionary<string, (Vector2, Vector2, Vector2?)>
        {
            // Haut gauche : crédits, série, vie, sprint, bouclier, niveau, défis, éliminations.
            ["MoneyBlock"] = (TopLeft, new Vector2(Side, -8f), null),
            ["StreakCount"] = (TopLeft, new Vector2(Side + 200f, -11f), new Vector2(130f, 40f)),
            ["HealFlash"] = (TopLeft, new Vector2(Side - 6f, -56f), null),
            ["HealthBar"] = (TopLeft, new Vector2(Side, -62f), null),
            ["SprintLabel"] = (TopLeft, new Vector2(Side, -86f), null),
            ["SprintBar"] = (TopLeft, new Vector2(Side, -112f), null),
            ["ShieldLabel"] = (TopLeft, new Vector2(Side, -122f), new Vector2(322f, 22f)),
            ["ShieldBack"] = (TopLeft, new Vector2(Side, -147f), new Vector2(322f, 7f)),
            ["Level"] = (TopLeft, new Vector2(Side, -156f), null),
            ["XpBar"] = (TopLeft, new Vector2(Side, -181f), null),
            ["ChallengesTitle"] = (TopLeft, new Vector2(Side, -191f), null),
            ["ChallengeBack_2"] = (TopLeft, new Vector2(Side, -216f), null),
            ["ChallengeBack_1"] = (TopLeft, new Vector2(Side, -260f), null),
            ["ChallengeBack_0"] = (TopLeft, new Vector2(Side, -304f), null),

            // À gauche du radar : à bord, le panneau du véhicule.
            ["VehiclePanel"] = (TopRight, new Vector2(-Side - 218f, -8f), null),

            // Haut centre, de haut en bas : vague, boss, compagnon, raptor, annonces. Le combo est à côté de la vague.
            ["ComboHud"] = (TopCenter, new Vector2(190f, -49f), null),
            ["BossBar"] = (TopCenter, new Vector2(0f, -98f), null),
            ["PetBar"] = (TopCenter, new Vector2(0f, -120f), null),
            ["RaptorBar"] = (TopCenter, new Vector2(0f, -142f), null),
            ["Toast"] = (TopCenter, new Vector2(0f, -180f), new Vector2(900f, 40f)),
            ["VehicleWarning"] = (TopCenter, new Vector2(0f, -224f), new Vector2(900f, 42f)),
            ["KillCallout"] = (TopCenter, new Vector2(0f, -268f), new Vector2(900f, 52f)),

            // Bas centre : munitions, mode de tir, invite des véhicules ; bonus actifs entre le joystick et les munitions.
            ["AmmoBlock"] = (BottomCenter, new Vector2(0f, Bottom), null),
            ["FireMode"] = (BottomCenter, new Vector2(0f, Bottom + 100f), new Vector2(182f, 24f)),
            ["VehiclePrompt"] = (BottomCenter, new Vector2(0f, Bottom + 158f), new Vector2(600f, 58f)),
        };

        /// En double avec les boutons tactiles ou la bannière de vague, ou touche de clavier sans objet ici.
        static bool Redundant(string name) => name.StartsWith("Consumable_") || name == "LoadoutGauges" || name == "EnemiesBanner";

        public static void Apply(Transform root)
        {
            int kills = 0;
            foreach (Transform child in root)
            {
                if (!(child is RectTransform rect)) continue;
                string name = child.name;
                if (Redundant(name)) child.gameObject.SetActive(false);
                else if (Places.TryGetValue(name, out var place)) Move(rect, place.anchor, place.at, place.size);
                else if (name == "KillFeedLine") Move(rect, TopLeft, new Vector2(Side, -350f - 35f * kills++), null); // sous les défis
                else if (name == "Radar") Move(rect, TopRight, new Vector2(-Side, -26f), null);
                else if (name == "WaveProgress") Move(rect, TopRight, new Vector2(-Side, -12f), null);
                else if (name.StartsWith("PowerUpLine_")) Move(rect, BottomLeft, new Vector2(430f, Bottom + 26f * int.Parse(name.Substring(12))), null);

                if (name == "FireMode") child.GetComponent<Text>().alignment = TextAnchor.MiddleCenter;
            }
        }

        static void Move(RectTransform rect, Vector2 anchor, Vector2 at, Vector2? size)
        {
            bool centered = rect.name == "ComboHud"; // construit autour de son centre
            rect.anchorMin = rect.anchorMax = anchor;
            if (!centered) rect.pivot = anchor;
            rect.anchoredPosition = at;
            if (size.HasValue) rect.sizeDelta = size.Value;
        }
    }
}
