using Game.Data;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Game.Runtime
{
    /// Lecture de clips via Playables (pas d'AnimatorController asset) :
    /// un slot de mixer par rôle, fondus pilotés par CrossfadeModel (parité web).
    /// Clip absent → rôle ignoré, aucun plantage (règle : la logique n'exige jamais un asset).
    public class AnimationDriver : MonoBehaviour
    {
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationPlayableOutput output;
        AnimationClipPlayable[] playables;
        AnimationClip[] clips;
        CrossfadeModel fade;
        Animator animator;
        int currentSlot = -1;
        bool currentLoops = true;
        bool built;
        System.Action oneShotCallback; // Task 13 (danses) : invoqué une seule fois, à la fin naturelle du one-shot

        // Un slot par valeur d'AnimRole (Idle/Walk/Run/Attack/Dead/Lobby) — dérivé de l'enum plutôt
        // qu'un 5 en dur : l'ajout du rôle Lobby (2026-07-10) faisait entrer son index en collision
        // avec le slot one-shot et HasClip(Lobby) répondait toujours false.
        static readonly int RoleSlotCount = System.Enum.GetValues(typeof(AnimRole)).Length;
        // Task 13 (danses boutique) : slot supplémentaire dédié aux clips ad-hoc hors AnimRole
        // (DanceData.animationClip, pas dans l'AnimationLibrary) — un seul à la fois, recréé à
        // chaque PlayOneShot (retrigger inclus).
        static readonly int OneShotSlot = RoleSlotCount;
        static readonly int SlotCount = RoleSlotCount + 1;

        public void Bind(Animator animator, AnimationLibrary library)
        {
            if (animator == null || library == null) return;
            this.animator = animator;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Hips" || t.name == "mixamorig:Hips") { hips = t; break; }
            restPosition = transform.localPosition;

            graph = PlayableGraph.Create($"AnimDriver_{name}");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, SlotCount);
            playables = new AnimationClipPlayable[SlotCount];
            clips = new AnimationClip[SlotCount];
            fade = new CrossfadeModel(SlotCount);

            for (int slot = 0; slot < RoleSlotCount; slot++)
            {
                var clip = library.Get((AnimRole)slot);
                if (clip == null) continue;
                clips[slot] = clip;
                playables[slot] = AnimationClipPlayable.Create(graph, clip);
                graph.Connect(playables[slot], 0, mixer, slot);
                mixer.SetInputWeight(slot, 0f);
            }

            output = AnimationPlayableOutput.Create(graph, "Anim", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            built = true;
        }

        public bool HasClip(AnimRole role) => built && clips[(int)role] != null;

        /// Remplace le clip d'un rôle pour ce personnage. Clip vide : l'ancien reste.
        public bool SetClip(AnimRole role, AnimationClip clip)
        {
            int slot = (int)role;
            if (!built || clip == null) return false;
            if (clips[slot] == clip) return true;
            if (playables[slot].IsValid())
            {
                mixer.DisconnectInput(slot);
                playables[slot].Destroy();
            }
            playables[slot] = AnimationClipPlayable.Create(graph, clip);
            clips[slot] = clip;
            graph.Connect(playables[slot], 0, mixer, slot);
            mixer.SetInputWeight(slot, currentSlot < 0 ? 0f : fade.WeightOf(slot));
            return true;
        }

        /// Relance un rôle depuis le début, même s'il est déjà joué.
        public void Replay(AnimRole role, float fadeSeconds, bool loop = false)
        {
            if (!HasClip(role)) return;
            if (currentSlot != (int)role) { Play(role, fadeSeconds, loop); return; }
            playables[currentSlot].SetTime(0);
            playables[currentSlot].SetSpeed(1);
            currentLoops = loop;
        }

        // Geste du haut du corps, par-dessus la marche ou l'attente. La couche n'est créée qu'au premier geste.
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable gesture;
        AvatarMask upperBody;
        float gestureWeight, gesturePeak, gestureFade, gestureLength;
        bool gestureOn;

        public bool IsGesturing => gestureOn;

        /// Joue `clip` sur le buste, la tête et les bras, en `seconds` (0 = durée du clip). Faux si rien n'est jouable.
        public bool PlayGesture(AnimationClip clip, float seconds = 0f, float peak = 1f, float fadeSeconds = 0.12f)
        {
            if (!built || clip == null || !graph.IsValid()) return false;
            if (!layers.IsValid())
            {
                upperBody = UpperBodyMask();
                if (upperBody == null) return false;
                layers = AnimationLayerMixerPlayable.Create(graph, 2);
                graph.Connect(mixer, 0, layers, 0);
                layers.SetInputWeight(0, 1f);
                layers.SetLayerMaskFromAvatarMask(1, upperBody);
                output.SetSourcePlayable(layers);
            }
            if (gesture.IsValid()) { layers.DisconnectInput(1); gesture.Destroy(); }
            gesture = AnimationClipPlayable.Create(graph, clip);
            graph.Connect(gesture, 0, layers, 1);
            gestureLength = clip.length;
            gesture.SetSpeed(seconds > 0f ? gestureLength / seconds : 1f);
            layers.SetInputWeight(1, gestureWeight);
            gesturePeak = peak; gestureFade = Mathf.Max(0.01f, fadeSeconds); gestureOn = true;
            return true;
        }

        public void StopGesture() => gestureOn = false;

        void TickGesture(float dt)
        {
            if (!gesture.IsValid()) return;
            float left = (gestureLength - (float)gesture.GetTime()) / Mathf.Max(0.01f, (float)gesture.GetSpeed());
            if (left <= gestureFade) gestureOn = false;
            gestureWeight = Mathf.MoveTowards(gestureWeight, gestureOn ? gesturePeak : 0f, dt * gesturePeak / gestureFade);
            layers.SetInputWeight(1, gestureWeight);
            if (gestureOn || gestureWeight > 0f) return;
            layers.DisconnectInput(1);
            gesture.Destroy();
        }

        AvatarMask UpperBodyMask()
        {
            Transform spine = null;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == "Spine" || t.name == "mixamorig:Spine") { spine = t; break; }
            if (spine == null || hips == null) return null;
            var bones = hips.GetComponentsInChildren<Transform>(true);
            var mask = new AvatarMask { transformCount = bones.Length };
            for (int i = 0; i < bones.Length; i++)
            {
                string path = bones[i].name;
                for (var up = bones[i].parent; up != null && up != transform; up = up.parent) path = up.name + "/" + path;
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, bones[i].IsChildOf(spine));
            }
            return mask;
        }

        public void Play(AnimRole role, float fadeSeconds, bool loop = true)
        {
            int slot = (int)role;
            if (!built || clips[slot] == null || slot == currentSlot) return;
            playables[slot].SetTime(0);
            playables[slot].SetSpeed(1);
            if (currentSlot < 0) fade.SnapTo(slot);
            else fade.FadeTo(slot, fadeSeconds);
            currentSlot = slot;
            currentLoops = loop;
        }

        /// Vitesse de lecture du clip courant (0 = pose figée, comme walkAction.paused du web).
        public void SetRate(float rate)
        {
            if (built && currentSlot >= 0) playables[currentSlot].SetSpeed(rate);
        }

        /// Rejoue à l'envers le clip courant, depuis la pose où il en est (se relever = la chute à rebours).
        public void Rewind(AnimRole role, float rate)
        {
            if (!built || currentSlot != (int)role) return;
            var playable = playables[currentSlot];
            playable.SetTime(System.Math.Min(playable.GetTime(), clips[currentSlot].length - 0.01f));
            playable.SetSpeed(-Mathf.Abs(rate));
        }

        public bool IsPlaying(AnimRole role) => currentSlot == (int)role;

        /// Task 13 (danses boutique) : joue un clip ad-hoc (hors AnimRole, ex. DanceData.animationClip)
        /// une seule fois, puis invoque `onFinished` à la fin naturelle du clip (jamais en boucle — c'est
        /// à l'appelant de relancer la loco walk/idle depuis ce callback, voir LobbyCharacterStage.PlayDance).
        /// Rejouer un clip (même le même) recrée toujours le Playable du slot : un retrigger (re-clic ▶,
        /// ou clic sur une autre danse pendant que la précédente joue) remplace proprement l'ancien one-shot
        /// sans jamais laisser deux clips actifs en même temps sur ce slot.
        public void PlayOneShot(AnimationClip clip, float fadeSeconds, System.Action onFinished)
        {
            if (!built || clip == null) return; // pas de clip assigné : no-op propre, jamais de plantage

            if (playables[OneShotSlot].IsValid())
            {
                mixer.DisconnectInput(OneShotSlot);
                playables[OneShotSlot].Destroy();
            }

            var playable = AnimationClipPlayable.Create(graph, clip);
            playables[OneShotSlot] = playable;
            clips[OneShotSlot] = clip;
            graph.Connect(playable, 0, mixer, OneShotSlot);
            playable.SetTime(0);
            playable.SetSpeed(1);

            if (currentSlot < 0) fade.SnapTo(OneShotSlot);
            else fade.FadeTo(OneShotSlot, fadeSeconds);

            currentSlot = OneShotSlot;
            currentLoops = false;
            oneShotCallback = onFinished;
        }

        public bool IsPlayingOneShot => currentSlot == OneShotSlot;

        /// Interruption explicite (ex. fermeture de la boutique pendant une danse, voir
        /// LobbyCharacterStage.StopDance) : annule le callback de fin en attente SANS l'invoquer (c'est
        /// une interruption, pas une fin naturelle) — laisse volontairement l'état de lecture inchangé,
        /// c'est à l'appelant d'enchaîner avec Play(role, ...) pour transitionner hors du one-shot
        /// (mêmes règles de repli walk/idle que Bind()/ShowCharacter, pas dupliquées ici).
        public void CancelOneShot() => oneShotCallback = null;

        public float TimeIn(AnimRole role)
        {
            int slot = (int)role;
            if (!built || clips[slot] == null) return 0f;
            return (float)playables[slot].GetTime();
        }

        public float ClipLength(AnimRole role)
        {
            int slot = (int)role;
            return built && clips[slot] != null ? clips[slot].length : 0f;
        }

        /// Continue pendant la pause du jeu : l'écran de fin gelait le joueur au milieu de sa chute.
        public void IgnorePause()
        {
            if (!built) return;
            ignorePause = true;
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
        }
        bool ignorePause;
        const float EndGap = 0.002f;

        /// Clip non bouclé arrivé au bout et tenu sur sa dernière pose.
        public bool IsOver(AnimRole role) => built && currentSlot == (int)role && !currentLoops && playables[currentSlot].GetTime() >= clips[currentSlot].length - EndGap * 1.5f;

        /// Fige la pose courante (fin d'anim de mort) : coupe l'évaluation, coût quasi nul.
        public void FreezePose()
        {
            if (!built) return;
            if (graph.IsValid()) graph.Stop();
            if (animator != null) animator.enabled = false;
        }

        void Update()
        {
            if (!built || !graph.IsPlaying()) return;
            float step = ignorePause ? Time.unscaledDeltaTime : Time.deltaTime;
            fade.Tick(step);
            TickGesture(step);
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (clips[slot] == null) continue;
                mixer.SetInputWeight(slot, fade.WeightOf(slot));
            }
            if (currentSlot < 0) return;
            var active = playables[currentSlot];
            float length = clips[currentSlot].length;
            if (currentLoops)
            {
                if (active.GetTime() > length) active.SetTime(active.GetTime() % length); // boucle manuelle (wrap mode d'import non garanti)
            }
            else if (active.GetSpeed() > 0 && active.GetTime() + step * active.GetSpeed() >= length - EndGap)
            {
                // Un clip importé en boucle revient à sa première image dès qu'il atteint sa durée (un mort se retrouverait debout) :
                // on s'arrête juste avant, sans laisser l'image suivante dépasser la fin.
                active.SetTime(length - EndGap);
                active.SetSpeed(0); // maintien de la dernière frame (clampWhenFinished du web)

                // Task 13 : fin naturelle d'un one-shot (danse) — callback consommé une seule fois (pas
                // à chaque frame suivante tant que rien n'a relancé de lecture) ; ne concerne jamais les
                // rôles AnimRole non bouclés (aucun n'utilise onFinished aujourd'hui, ex. Dead/FreezePose).
                if (currentSlot == OneShotSlot && oneShotCallback != null)
                {
                    var callback = oneShotCallback;
                    oneShotCallback = null;
                    callback.Invoke();
                }
            }
        }

        Transform hips;
        Vector3 restPosition;
        bool shifted;

        /// Certaines danses se déplacent de plusieurs mètres : on garde le bassin au-dessus du point de départ.
        void LateUpdate()
        {
            float weight = built && hips != null ? fade.WeightOf(OneShotSlot) : 0f;
            if (weight <= 0f)
            {
                if (shifted) { transform.localPosition = restPosition; shifted = false; }
                return;
            }
            if (!shifted) { restPosition = transform.localPosition; shifted = true; }
            Vector3 drift = transform.localRotation * Vector3.Scale(transform.InverseTransformPoint(hips.position), transform.localScale);
            drift.y = 0f;
            transform.localPosition = restPosition - drift * weight;
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (upperBody != null) Destroy(upperBody);
        }
    }
}
