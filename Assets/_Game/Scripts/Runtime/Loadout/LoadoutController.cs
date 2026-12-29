using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Câblage runtime de la série de points loadout (web #156) : accumule les points sur kill,
    /// et déclenche le gadget correspondant (spawn branché par SliceBootstrap, T13-T15) quand la
    /// touche est pressée et que la jauge est prête.
    public class LoadoutController : MonoBehaviour
    {
        public LoadoutModel Model { get; private set; }
        readonly Dictionary<string, Action> triggers = new Dictionary<string, Action>();

        public void Init(IReadOnlyList<string> selected, IReadOnlyDictionary<string, int> thresholds, WaveManager waves)
        { Model = new LoadoutModel(selected, thresholds); waves.EnemyKilled += (_, __) => Model.OnKill(); }

        public void SetTrigger(string key, Action spawn) => triggers[key] = spawn; // branché par SliceBootstrap (T13-15)

        readonly Dictionary<string, Func<bool>> conditional = new Dictionary<string, Func<bool>>();

        /// Bonus qui peut être refusé (pas de place, déjà monté…) : les points ne sont dépensés que si `spawn` répond vrai.
        public void SetTriggerIf(string key, Func<bool> spawn) => conditional[key] = spawn;

        /// Tous les bonus branchés, choisis ou non.
        public IEnumerable<string> Keys { get { foreach (var k in triggers.Keys) yield return k; foreach (var k in conditional.Keys) yield return k; } }

        /// Mode développeur : même déclenchement, sans jauge ni limite par vague. Faux si le bonus est refusé.
        public bool ForceTrigger(string key)
        {
            if (conditional.TryGetValue(key, out var spawn))
            {
                bool done = spawn();
                if (done) Model?.Unlock(key);
                return done;
            }
            if (!triggers.TryGetValue(key, out var launch) || launch == null) return false;
            launch();
            return true;
        }

        public void TryTrigger(string key)
        {
            if (Model != null && conditional.TryGetValue(key, out var spawn))
            {
                if (Model.IsReady(key) && spawn()) Model.Reset(key); // `spawn` a pu verrouiller le bonus
                return;
            }
            if (Model == null || !triggers.ContainsKey(key)) return;
            if (Model.TryConsume(key)) triggers[key]?.Invoke();
        }
    }
}
