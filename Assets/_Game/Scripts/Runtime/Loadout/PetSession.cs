using System;
using System.Collections.Generic;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Le familier choisi pendant la partie : arrivée avec son niveau et sa forme, expérience, missions et pouvoirs.
    public class PetSession : MonoBehaviour
    {
        MetaProgress meta;
        PlaceholderLibrary library;
        WaveManager waves;
        PlayerHealth health;
        PetConfig cfg;
        PetEntry pet;
        PetController current;
        PetTrackerView tracker;
        int bites;

        /// Montée de niveau : « NIVEAU 5 ».
        public event Action<string> LeveledUp;

        public PetEntry Pet => pet;
        public int Level => PetRules.Level(cfg, PetRules.Of(meta.Data, pet.id).xp);
        SaveData Save => meta.Data;
        bool InLoadout => Save.selectedLoadout.Contains("dog");

        public static PetSession Install(GameObject player, MetaProgress meta, PlaceholderLibrary library, WaveManager waves, PlayerHealth health)
        {
            if (library == null || PetCatalog.Config == null) return null;
            var pet = PetCatalog.Selected(meta.Data, library);
            if (pet == null) return null;
            var session = player.AddComponent<PetSession>();
            session.meta = meta; session.library = library; session.waves = waves; session.health = health;
            session.cfg = PetCatalog.Config; session.pet = pet;
            waves.EnemyKilled += session.OnKill;
            waves.WaveCleared += session.OnWaveCleared;
            return session;
        }

        void OnDestroy()
        {
            if (health != null) health.petGuard = 1f;
            if (waves == null) return;
            waves.EnemyKilled -= OnKill;
            waves.WaveCleared -= OnWaveCleared;
        }

        public PetController Summon(Vector3 at)
        {
            int look = PetRules.Look(Save, pet), level = Level;
            var form = PetCatalog.FormOf(pet, look);
            current = PetController.Summon(at, transform, waves, PetCatalog.Variant(library, pet, look));
            Strengthen();
            current.Hp = current.MaxHp;
            current.Extend(PetRules.Seconds(cfg, level));
            current.transform.localScale = Vector3.one * (form != null ? form.scale : 1f);
            PetGlow.Attach(current.gameObject, pet.glowColor, PetCatalog.Glow(cfg, pet, look, level), 1.1f);
            current.Bitten += OnBite;
            bites = 0;
            if (PetRules.Has(Save, pet, PetPower.Howl)) Howl(at);
            if (PetRules.Has(Save, pet, PetPower.Tracker))
            {
                if (tracker == null) tracker = PetTrackerView.Create(waves, cfg.trackerRange);
                tracker.Pet = current;
            }
            return current;
        }

        void Strengthen()
        {
            float before = current.MaxHp;
            current.Level = Level;
            current.BiteMult = PetRules.BiteMult(cfg, Level);
            current.MaxHp = PetRules.Health(cfg, StreakRules.Power.petHealth, Level);
            if (current.Hp > 0f) current.Hp += Mathf.Max(0f, current.MaxHp - before);
        }

        void OnKill(EnemyHealth enemy, int money)
        {
            bool boss = enemy != null && enemy.Data != null && enemy.Data.id == "boss";
            if (boss && InLoadout) PetRules.CountBoss(Save, pet.id);
            if (current == null || current.Leaving) return;
            bool byPet = PetController.Striking;
            PetRules.CountKill(Save, pet.id, byPet);
            Gain(byPet ? cfg.xpKillByPet : cfg.xpKillWithPet);
        }

        void OnWaveCleared(int wave)
        {
            if (current != null && !current.Leaving) PetRules.CountWave(Save, pet.id);
            if (InLoadout) Gain(cfg.xpWave);
        }

        void Gain(int xp)
        {
            if (!PetRules.AddXp(Save, cfg, pet.id, xp)) return;
            if (current != null && !current.Leaving) Strengthen();
            meta.Persist();
            AudioKit.Instance?.Play("streakReady");
            LeveledUp?.Invoke($"{PetCatalog.Variant(library, pet, PetRules.Look(Save, pet)).displayName.ToUpperInvariant()} : NIVEAU {Level}");
        }

        /// Éclair : une attaque sur trois touche aussi les ennemis les plus proches de la cible.
        void OnBite(EnemyHealth target)
        {
            if (!PetRules.Has(Save, pet, PetPower.Lightning) || ++bites % cfg.lightningEvery != 0) return;
            var from = target.transform.position + Vector3.up;
            var near = new List<EnemyHealth>();
            foreach (var e in waves.Alive)
                if (e != null && e != target && !e.IsDead && Vector3.Distance(e.transform.position, target.transform.position) <= cfg.lightningRange) near.Add(e);
            near.Sort((a, b) => (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));
            for (int i = 0; i < near.Count && i < cfg.lightningTargets; i++)
            {
                Bolt(from, near[i].transform.position + Vector3.up);
                current.Strike(near[i], cfg.lightningShare);
            }
        }

        void Bolt(Vector3 from, Vector3 to)
        {
            var line = new GameObject("PetBolt").AddComponent<LineRenderer>();
            line.sharedMaterial = BlastEffect.SoftMaterial();
            line.startColor = line.endColor = pet.glowColor;
            line.startWidth = 0.14f; line.endWidth = 0.05f;
            line.positionCount = 7;
            for (int i = 0; i < 7; i++) line.SetPosition(i, Vector3.Lerp(from, to, i / 6f) + (i % 6 == 0 ? Vector3.zero : UnityEngine.Random.insideUnitSphere * 0.25f));
            Destroy(line.gameObject, 0.15f);
        }

        /// Cri d'arrivée : ralentit les ennemis proches, sauf le Boss.
        void Howl(Vector3 at)
        {
            BlastEffect.Spawn(at + Vector3.up * 0.3f, cfg.howlRange);
            foreach (var e in waves.Alive)
                if (e != null && !e.IsDead && (e.Data == null || e.Data.id != "boss") && Vector3.Distance(e.transform.position, at) <= cfg.howlRange)
                    e.GetComponent<EnemyController>()?.Slow(cfg.howlSpeed, cfg.howlSeconds);
        }

        void Update()
        {
            bool guarded = current != null && !current.Leaving && PetRules.Has(Save, pet, PetPower.Guard)
                && Vector3.Distance(current.transform.position, transform.position) <= cfg.guardRange;
            health.petGuard = guarded ? cfg.guardMult : 1f;
        }
    }

    /// Repérage : un losange rouge à l'écran sur chaque ennemi proche du familier, même derrière un mur.
    public class PetTrackerView : MonoBehaviour
    {
        const int Pool = 16;
        WaveManager waves;
        float range;
        readonly Image[] marks = new Image[Pool];

        [NonSerialized] public PetController Pet;
        public int Shown { get; private set; }

        public static PetTrackerView Create(WaveManager waves, float range)
        {
            var go = new GameObject("PetTracker");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -2; // sous le HUD
            var view = go.AddComponent<PetTrackerView>();
            view.waves = waves; view.range = range;
            for (int i = 0; i < Pool; i++)
            {
                var mark = view.marks[i] = HudBuild.MakeImage((RectTransform)go.transform, new Color(1f, 0.3f, 0.25f, 0.85f), "Mark");
                mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                mark.enabled = false;
            }
            return view;
        }

        void LateUpdate()
        {
            Shown = 0;
            var cam = Camera.main;
            if (Pet != null && !Pet.Leaving && cam != null)
                foreach (var e in waves.Alive)
                {
                    if (Shown >= Pool) break;
                    if (e == null || e.IsDead || Vector3.Distance(e.transform.position, Pet.transform.position) > range) continue;
                    var at = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 1.2f);
                    if (at.z <= 0f) continue;
                    var mark = marks[Shown++];
                    mark.enabled = true;
                    mark.rectTransform.position = new Vector3(at.x, at.y, 0f);
                    mark.rectTransform.sizeDelta = Vector2.one * (Screen.height * 0.011f);
                }
            for (int i = Shown; i < Pool; i++) marks[i].enabled = false;
        }
    }
}
