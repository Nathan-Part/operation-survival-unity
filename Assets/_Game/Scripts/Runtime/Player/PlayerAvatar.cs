using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Modèle 3D du joueur (visible en 3ᵉ personne) : locomotion animée depuis le
    /// PlayerMotor, arme clonée dans la main droite (parité web attachWeaponToHand).
    public class PlayerAvatar : MonoBehaviour
    {
        GameObject visual;
        AnimationDriver driver;
        PlayerMotor motor;
        AnimationLibrary library;
        MotionClip slide, walkBack, strafeLeft, strafeRight, airborne;
        CharacterData character;
        string special;
        AnimRole current = AnimRole.Idle;
        bool dying;
        bool dancing;
        bool started;

        const float LocoFade = 0.2f;  // web: crossfade loco
        const float DeathFade = 0.18f;

        public void Init(GameObject modelPrefab, AnimationLibrary library, PlayerMotor motor, GameObject weaponModel, WeaponData weapon = null,
            CharacterData character = null, AccessoryData costume = null)
        {
            this.motor = motor;
            this.character = character;
            if (modelPrefab == null) return;

            visual = SuitedModel.Spawn(modelPrefab, character, costume, transform);
            if (character != null) Painter?.Invoke(visual, character.id);
            SuitedModel.PaintGear(visual, null, costume, null, character, Painter);
            visual.transform.localPosition = Vector3.zero; // pivot GLB aux pieds (hypothèse — corrigée ci-dessous si fausse)
            visual.transform.localRotation = Quaternion.identity;

            // Playtest Phase 5.1 (2026-07-09), bug D3 (avatar "flotte" en 3e personne) : diagnostiqué
            // via execute_code sur blue-soldier.glb (le même rig que le bug d'arme géante, Phase 4
            // Task 2) — le pivot du GLB n'est PAS exactement aux pieds : les bones LeftFoot/RightFoot
            // sont mesurés ~0.11 m AU-DESSUS de l'origine du modèle en pose de bind. Plutôt que de
            // corriger cette valeur en dur (spécifique à ce rig, pas garanti pour un futur modèle),
            // on mesure la position des pieds à l'instanciation et on translate le visuel pour que
            // les pieds touchent bien y=0 — mesuré AVANT le premier Update() (donc en pose de bind,
            // pas au milieu d'un clip d'idle qui pourrait fausser la lecture).
            float groundOffset = ComputeGroundOffset(visual.transform);
            if (Mathf.Abs(groundOffset) > 0.001f)
                visual.transform.localPosition -= new Vector3(0f, groundOffset, 0f);

            if (library != null)
            {
                var animator = visual.GetComponent<Animator>();
                if (animator == null) animator = visual.AddComponent<Animator>();
                driver = visual.AddComponent<AnimationDriver>();
                driver.Bind(animator, library);
                this.library = library;
                walkBack = library.Motion("back_fire");
                strafeLeft = library.Motion("strafe_left");
                strafeRight = library.Motion("strafe_right");
                airborne = library.Motion("airborne");
                slide = library.Motion("slide");
            }

            HoldWeapon(weaponModel, weapon);
        }

        /// Arme en main, à deux mains (WeaponHolder) : remplaçable en cours de partie (arme ramassée).
        public void HoldWeapon(GameObject weaponModel, WeaponData weapon)
        {
            if (visual == null) return;
            if (Holder != null)
            {
                if (Holder.Weapon != null) Destroy(Holder.Weapon.transform.parent.gameObject);
                Destroy(Holder);
            }
            Holder = WeaponHolder.Attach(visual, weaponModel, weapon);
            if (Holder != null && weapon != null) Painter?.Invoke(Holder.Weapon, weapon.id);
        }

        public WeaponHolder Holder { get; private set; }
        /// Couleurs du joueur (modèle, identifiant) : à poser avant Init.
        [System.NonSerialized] public System.Action<GameObject, string> Painter;
        /// Racine du modèle affiché (null sans modèle).
        public Transform VisualRoot => visual != null ? visual.transform : null;

        /// Danse (web playDance) : une fois, puis retour à la locomotion. Faux si le clip manque.
        public bool PlayDance(AnimationClip clip, System.Action finished)
        {
            if (driver == null || clip == null || dying) return false;
            dancing = true;
            if (Holder != null) Holder.Stowed = true;
            driver.PlayOneShot(clip, LocoFade, () => { StopDance(); finished?.Invoke(); });
            return true;
        }

        public void StopDance()
        {
            if (!dancing) return;
            dancing = false;
            driver.CancelOneShot();
            started = false; // la locomotion reprend à la prochaine frame
            if (Holder != null) Holder.Stowed = false;
        }

        /// Rechargement vu de l'extérieur : le buste seul, en la durée de l'arme.
        public void PlayReload(float seconds)
        {
            if (!dying && !dancing && Holder != null && Holder.PlayReload(seconds)) return;
            var reload = library != null ? library.Motion("reload") : null;
            if (reload == null || driver == null || dying || dancing) return;
            driver.PlayGesture(reload.clip, seconds);
        }

        public void StopReload() { if (Holder != null) Holder.StopReload(); if (driver != null) driver.StopGesture(); }

        /// Mouvement propre à la situation (en l'air, pas arrière, pas de côté), null = marche et course communes.
        MotionClip Situation()
        {
            if (motor.IsSliding) return slide;
            if (motor.AirTime > 0.25f) return airborne;
            if (!motor.IsMoving || motor.IsRunning) return null;
            var way = motor.MoveInput;
            if (Mathf.Abs(way.x) > Mathf.Abs(way.y) * 1.5f) return way.x < 0f ? strafeLeft : strafeRight;
            return way.y < -0.3f ? walkBack : null;
        }

        /// Les pieds suivent la vitesse réelle ; la glissade dure ce que dure le déplacement.
        void Pace(MotionClip motion)
        {
            if (motion == slide) driver.SetRate(motion.clip.length / Mathf.Max(0.1f, motor.SlideSeconds));
            else if (motion.speed > 0f) driver.SetRate(Mathf.Clamp(motor.GroundSpeed / motion.speed, 0.6f, 2.2f));
        }

        /// Masque équipé (save.equipped["helmet"]) : suit la tête, et la visibilité du visuel (1ʳᵉ personne).
        public GameObject AttachHelmet(AccessoryData helmet)
        {
            if (visual == null || helmet == null || helmet.modelPrefab == null) return null;
            var go = SuitedModel.AttachMask(visual.transform, helmet, character);
            if (go != null) SuitedModel.PaintGear(null, go, null, helmet, character, Painter);
            else Debug.LogWarning($"PlayerAvatar: tête introuvable — '{helmet.id}' non attaché.");
            return go;
        }

        /// Mesure de combien (en Y local, espace du GameObject `visual`) les pieds du rig
        /// dépassent au-dessus (ou en dessous) de l'origine du modèle en pose de bind — voir le
        /// commentaire d'appel dans Init(). Renvoie 0 si aucun bone de pied n'est trouvé (aucune
        /// correction appliquée plutôt qu'une supposition).
        static float ComputeGroundOffset(Transform visualRoot)
        {
            Transform left = null, right = null;
            foreach (var t in visualRoot.GetComponentsInChildren<Transform>())
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(t.name, "left.?foot|foot.?l|lfoot", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    left = t;
                else if (System.Text.RegularExpressions.Regex.IsMatch(t.name, "right.?foot|foot.?r|rfoot", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    right = t;
            }
            if (left == null && right == null) return 0f;

            float sum = 0f; int count = 0;
            if (left != null) { sum += visualRoot.InverseTransformPoint(left.position).y; count++; }
            if (right != null) { sum += visualRoot.InverseTransformPoint(right.position).y; count++; }
            return sum / count;
        }

        public static Transform FindHandBone(Transform root)
        {
            Transform fallback = null;
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                // Noms exacts prioritaires (Mixamo/GLB), puis repli regex.
                if (t.name == "mixamorig:RightHand" || t.name == "RightHand" || t.name == "Hand_R") return t;
                if (fallback == null && System.Text.RegularExpressions.Regex.IsMatch(
                        t.name, "right.?hand|hand.?r|rhand", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    fallback = t;
            }
            return fallback;
        }

        public void SetVisible(bool visible)
        {
            if (visual != null && visual.activeSelf != visible) visual.SetActive(visible);
        }

        public void PlayDeath()
        {
            StopDance();
            dying = true;
            if (Holder != null) Holder.Stowed = true;
            if (driver == null) return;
            driver.StopGesture();
            var death = library.Motion("death_drop");
            if (death != null && Random.value < 0.5f) driver.SetClip(AnimRole.Dead, death.clip);
            driver.Play(AnimRole.Dead, DeathFade, loop: false);
            driver.IgnorePause();
        }

        void Update()
        {
            if (driver == null || motor == null || dying || dancing) return;
            if (Holder != null) Holder.FreeArms = driver.IsGesturing;
            var motion = Situation();
            if (motion != null)
            {
                if (started && current == AnimRole.Special && special == motion.key) { Pace(motion); return; }
                driver.SetClip(AnimRole.Special, motion.clip);
                driver.Replay(AnimRole.Special, motion == slide ? 0.1f : LocoFade, loop: motion.loop);
                current = AnimRole.Special; special = motion.key; started = true;
                Pace(motion);
                return;
            }
            var role = !motor.IsMoving ? AnimRole.Idle : motor.IsRunning ? AnimRole.Run : AnimRole.Walk;
            if (!started || role != current)
            {
                driver.Play(role, LocoFade);
                current = role;
                started = true;
            }
        }
    }
}
