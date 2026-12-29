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
            if (modelPrefab == null) return;

            visual = SuitedModel.Spawn(modelPrefab, character, costume, transform);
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
        }

        public WeaponHolder Holder { get; private set; }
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

        /// Masque équipé (save.equipped["helmet"]) : suit la tête, et la visibilité du visuel (1ʳᵉ personne).
        public GameObject AttachHelmet(AccessoryData helmet)
        {
            if (visual == null || helmet == null || helmet.modelPrefab == null) return null;
            var go = HeadAccessory.Attach(visual.transform, helmet.modelPrefab, helmet.fitScale, helmet.fitOffset);
            if (go == null) Debug.LogWarning($"PlayerAvatar: tête introuvable — '{helmet.id}' non attaché.");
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
            driver.Play(AnimRole.Dead, DeathFade, loop: false);
            driver.IgnorePause();
        }

        void Update()
        {
            if (driver == null || motor == null || dying || dancing) return;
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
