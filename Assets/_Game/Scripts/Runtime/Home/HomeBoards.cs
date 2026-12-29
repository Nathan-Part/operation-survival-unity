using System;
using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Panneaux Quêtes (contrats du jour), Succès et Classement de l'accueil. Affichage seul : les règles
    /// (tirage, progression, récompense versée en partie) restent dans DailyContractRules, AchievementRules et RunTracker.
    public class HomeBoards
    {
        readonly GameDatabase db;
        readonly VisualElement quests, achievements, scores;

        public HomeBoards(GameDatabase database, VisualElement root, Action close)
        {
            db = database;
            quests = Frame(root.Q("quests-panel"), "// AUJOURD'HUI", "CONTRATS DU JOUR", close);
            achievements = Frame(root.Q("achievements-panel"), "// PARCOURS", "SUCCÈS", close);
            scores = Frame(root.Q("scores-panel"), "// RECORDS", "CLASSEMENT", close);
        }

        static VisualElement Frame(VisualElement panel, string eyebrow, string title, Action close)
        {
            if (panel == null) return null;
            panel.Clear();
            var frame = new TacticalModalFrame();
            frame.style.maxWidth = 1100;
            panel.Add(frame);
            frame.Content.AddToClassList("board");
            frame.Content.Add(Text(eyebrow, "eyebrow", "eyebrow-purple"));
            frame.Content.Add(Text(title, "board-title"));
            var body = new VisualElement();
            frame.Content.Add(body);
            var back = new Button(close) { text = "◀ RETOUR", name = panel.name + "-back" };
            back.AddToClassList("panel-back"); back.AddToClassList("board-back");
            frame.Content.Add(back);
            return body;
        }

        static Label Text(string text, params string[] classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) label.AddToClassList(c);
            return label;
        }

        static VisualElement Row(VisualElement parent, params string[] classes)
        {
            var row = new VisualElement();
            foreach (var c in classes) row.AddToClassList(c);
            parent.Add(row);
            return row;
        }

        /// 1240 → « 1 240 » (espace insécable).
        public static string Number(long value) => value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u00a0');

        // ------------------------------------------------------------------ contrats du jour

        /// Contrats d'aujourd'hui, tirés comme en partie (même graine) : l'accueil et la partie montrent les mêmes.
        public static void EnsureToday(SaveData save, GameDatabase db)
        {
            if (db.contracts == null || db.contracts.Length == 0) return;
            DailyContractRules.EnsureToday(save.daily, Seed, db.contracts);
        }

        public static long Seed { get { var now = DateTime.Now; return DailyContractRules.SeedFor(now.Year, now.Month, now.Day); } }

        public static (int done, int total, int toWin) Contracts(SaveData save, GameDatabase db)
        {
            int done = 0, total = 0, toWin = 0;
            foreach (var c in save.daily.contracts)
            {
                var def = Array.Find(db.contracts, d => d != null && d.id == c.id);
                if (def == null) continue;
                total++;
                if (c.done) done++; else toWin += def.reward;
            }
            return (done, total, toWin);
        }

        public void RenderQuests(SaveData save)
        {
            if (quests == null) return;
            quests.Clear();
            foreach (var c in save.daily.contracts)
            {
                var def = Array.Find(db.contracts, d => d != null && d.id == c.id);
                if (def == null) continue;
                var row = Row(quests, "board-row", "quest-row");
                row.EnableInClassList("board-done", c.done);
                var middle = Row(row, "board-grow");
                middle.Add(Text(def.desc.ToUpperInvariant(), "board-name"));
                var track = Row(middle, "board-track");
                var fill = Row(track, "board-fill");
                fill.style.width = Length.Percent(c.done ? 100f : Mathf.Clamp01(c.progress / Mathf.Max(1f, def.target)) * 100f);
                row.Add(Text(c.done ? "✓ FAIT" : $"{Mathf.Min(c.progress, def.target)}/{def.target}", "board-state"));
                row.Add(Text($"+{Number(def.reward)} CR", "board-reward"));
            }
            quests.Add(Text("La récompense est versée dès que le contrat est rempli, en pleine partie. Trois nouveaux contrats chaque jour.", "board-note"));
        }

        // ------------------------------------------------------------------ succès

        public void RenderAchievements(SaveData save)
        {
            if (achievements == null) return;
            achievements.Clear();
            var all = db.achievements.Where(a => a != null).ToList();
            achievements.Add(Text($"{all.Count(a => save.unlockedAchievements.Contains(a.id))} SUR {all.Count} DÉBLOQUÉS", "board-count"));
            var list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.AddToClassList("board-list");
            list.contentContainer.AddToClassList("board-grid");
            achievements.Add(list);
            foreach (var a in all.OrderByDescending(x => save.unlockedAchievements.Contains(x.id)))
            {
                bool got = save.unlockedAchievements.Contains(a.id);
                var row = Row(list, "board-row", "achievement-row");
                row.EnableInClassList("board-done", got);
                row.Add(TacticalIcon.Create(got ? TacticalIconType.Cup : TacticalIconType.Lock, got ? new Color(0.93f, 0.62f, 0.05f) : new Color(0.55f, 0.58f, 0.66f), 38f));
                var text = Row(row, "board-grow", "board-indent");
                text.Add(Text(a.displayName.ToUpperInvariant(), "board-name"));
                text.Add(Text(a.desc, "board-desc"));
            }
        }

        // ------------------------------------------------------------------ records et classement

        public void RenderScores(SaveData save)
        {
            if (scores == null) return;
            scores.Clear();
            var records = Row(scores, "board-records");
            void Record(string label, string value) { var box = Row(records, "board-record"); box.Add(Text(value, "board-value")); box.Add(Text(label, "board-label")); }
            Record("MEILLEURE VAGUE", save.bestWave.ToString());
            Record("MEILLEUR COMBO", save.bestCombo.ToString());
            Record("MEILLEUR SCORE", Number(save.leaderboard.Count > 0 ? save.leaderboard[0].score : save.bestScore));
            Record("RANG", RankRules.OperatorRank(save.bestWave).ToString());
            if (save.prestige > 0) Record("PRESTIGE", "x" + save.prestige);

            if (save.leaderboard.Count == 0) { scores.Add(Text("Termine une partie : tes cinq meilleurs scores s'afficheront ici.", "board-note")); return; }
            void Line(bool header, params string[] cells)
            {
                var row = Row(scores, "score-row");
                row.EnableInClassList("score-header", header);
                foreach (var cell in cells) row.Add(Text(cell, "score-cell"));
            }
            Line(true, "#", "SCORE", "VAGUE", "ÉLIMINATIONS", "TÊTES", "PRÉCISION", "DATE");
            for (int i = 0; i < save.leaderboard.Count; i++)
            {
                var e = save.leaderboard[i];
                Line(false, (i + 1).ToString(), Number(e.score), e.wave.ToString(), e.kills.ToString(), e.headshots.ToString(), $"{Mathf.RoundToInt(e.accuracy * 100f)} %", Day(e.date));
            }
        }

        static string Day(string date) => DateTime.TryParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var day) ? day.ToString("dd/MM/yy", System.Globalization.CultureInfo.InvariantCulture) : date ?? "";
    }

    /// Ce que le joueur a déjà regardé : une pastille rouge ne s'affiche que s'il y a du nouveau.
    /// Rangé sur l'appareil, hors de la sauvegarde ; en mémoire seulement pour les tests et le mode développeur.
    public static class HomeSeen
    {
        static readonly Dictionary<string, long> memory = new Dictionary<string, long>();
        static bool InMemory => MetaProgress.PathOverride != null || DevMode.Active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => memory.Clear();

        public static long Get(string key) => InMemory ? (memory.TryGetValue(key, out long v) ? v : 0L)
            : long.TryParse(PlayerPrefs.GetString("home-seen-" + key, "0"), out long saved) ? saved : 0L;

        public static void Set(string key, long value)
        {
            if (InMemory) { memory[key] = value; return; }
            PlayerPrefs.SetString("home-seen-" + key, value.ToString());
            PlayerPrefs.Save();
        }
    }
}
