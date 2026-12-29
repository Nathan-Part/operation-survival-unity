using System.Collections.Generic;
using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Perso 3D du lobby (parité web `spawnModel`/`playLobbyIdle`, main.js:497-536) : instancie
    /// le GLB du perso sélectionné devant la caméra fixe (HomeSceneBuilder) et boucle le MÊME clip
    /// que le web : Casual_Walk (AnimRole.Lobby, anim-lobby.glb copié du web le 2026-07-10) — voir
    /// PlayLobbyLocomotion pour l'ordre des replis.
    public class LobbyCharacterStage : MonoBehaviour
    {
        // [SerializeField] (pas juste un champ privé) : assigné par HomeSceneBuilder à l'édition,
        // doit survivre à la sérialisation de la scène pour être encore présent quand le Play Mode
        // recharge le domaine et réinstancie la scène depuis le disque (contrairement à un champ
        // privé nu, qui repartirait à null au runtime réel).
        [SerializeField] GameDatabase db;
        GameObject visual;
        AnimationDriver driver;
        string currentCharacterId;
        GameObject leftNeighbor, rightNeighbor; // trio 3D de l'onglet Personnages (Phase 5 bis, point 9)

        // Task 13 (essai boutique) : un SpriteRenderer par type d'accessoire (Masque/Costume), pas un
        // seul partagé — parité web (`shopAccPreview = {helmet:null, costume:null}`, main.js:220) où
        // les deux slots sont indépendants : prévisualiser un masque n'efface pas un costume déjà en
        // essai (et inversement). Attachés à `transform` (pas à `visual`) : ils survivent à un Render()
        // de l'onglet, seul ShowCharacter (changement de perso) ou ClearAccessoryPreview les masque.
        readonly Dictionary<AccessoryType, SpriteRenderer> accessoryPreviewRenderers = new Dictionary<AccessoryType, SpriteRenderer>();

        const float FadeSeconds = 0.2f; // web: crossfade loco générique du projet

        // Masque 3D porté par le perso central : celui de la save, ou celui en essai dans la boutique.
        string equippedHelmetId, previewHelmetId;
        GameObject helmetVisual;
        // Idem pour le costume, qui remplace le corps du perso (SuitedModel).
        string equippedCostumeId, previewCostumeId;
        AccessoryData wornCostume;

        // Arme choisie par le joueur, tenue à l'accueil ; rangée pendant la boutique et les danses.
        WeaponData heldWeapon;
        WeaponHolder holder;
        /// Arme visible dans les mains du héros (null si aucune).
        public WeaponData HeldWeapon => holder != null && !holder.Stowed && visual.activeInHierarchy ? heldWeapon : null;
        public GameObject HeldWeaponModel => holder != null ? holder.Weapon : null;

        public void Init(GameDatabase database) => db = database;

        /// Le héros est reconstruit : l'arme se cale sur les bras au repos, avant toute animation.
        public void SetWeapon(WeaponData weapon)
        {
            if (heldWeapon == weapon) return;
            heldWeapon = weapon;
            var data = db != null ? System.Array.Find(db.characters, c => c != null && c.id == currentCharacterId) : null;
            if (visual != null && data != null) Respawn(data);
        }

        void AttachWeapon()
        {
            holder = visual != null && heldWeapon != null ? WeaponHolder.Attach(visual, heldWeapon.ResolveWorldModel(db.placeholders), heldWeapon) : null;
            PaintWeapon();
            StowWeapon();
        }

        void PaintWeapon()
        {
            if (holder != null && paints != null) ModelPainter.Apply(holder.Weapon, db, paints, heldWeapon.id);
        }

        void StowWeapon()
        {
            if (holder != null) holder.Stowed = framing != Framing.Lobby || driver != null && driver.IsPlayingOneShot;
        }

        /// Masque/ré-affiche le perso courant sans le détruire (vitrine Armes de la boutique,
        /// Phase 5 bis point 8) — l'anim et l'état de sélection survivent au passage d'onglet.
        public void SetVisible(bool visible)
        {
            if (visual != null) visual.SetActive(visible);
            if (shadow != null) shadow.SetActive(visible);
        }

        /// Ombre douce au sol : sans elle, le perso a l'air de flotter devant l'image.
        GameObject shadow;

        void EnsureShadow()
        {
            if (shadow != null) return;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = new Vector2(x - size * 0.5f + 0.5f, y - size * 0.5f + 0.5f).magnitude / (size * 0.5f);
                    texture.SetPixel(x, y, new Color(0.05f, 0.06f, 0.16f, 0.6f * Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f)));
                }
            texture.Apply();
            shadow = new GameObject("ContactShadow");
            shadow.transform.SetParent(transform, false);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(1.15f, 0.9f, 1f);
            var renderer = shadow.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            renderer.sortingOrder = -1;
        }

        public void ShowCharacter(string characterId)
        {
            if (db == null || string.IsNullOrEmpty(characterId) || characterId == currentCharacterId) return;

            var data = System.Array.Find(db.characters, c => c != null && c.id == characterId);
            if (data == null) return; // id de save inconnu au catalogue : on ignore proprement, jamais de crash UI

            currentCharacterId = characterId;
            previewPaint = null;
            Respawn(data);
        }

        void Respawn(CharacterData data)
        {
            bool hidden = visual != null && !visual.activeSelf; // vitrine Armes : le perso reste masqué
            if (visual != null) { visual.SetActive(false); Destroy(visual); }
            driver = null;
            head = face = null;

            var model = data.ResolveModel(db.placeholders);
            if (model == null) return; // pas de placeholder configuré : rien à afficher, pas de plantage

            wornCostume = FindAccessory(VisibleCostumeId);
            visual = SpawnAnimatedVisual(data, Vector3.zero, out driver, wornCostume);
            if (previewPaint != null) RefreshPaint();
            AttachWeapon();
            if (visual != null) PlayLobbyLocomotion();
            if (visual != null && (holder == null || holder.Stowed)) PlayPose(data.id); // bras levés : jamais avec une arme
            RefreshHelmet();
            EnsureShadow();
            if (hidden) SetVisible(false);
        }

        /// Instancie un perso animé (loco lobby) enfant du stage — partagé entre le perso central
        /// (ShowCharacter) et les voisins du trio de l'onglet Personnages (point 9).
        GameObject SpawnAnimatedVisual(CharacterData data, Vector3 localPos, out AnimationDriver spawnedDriver, AccessoryData costume = null)
        {
            spawnedDriver = null;
            var model = data.ResolveModel(db.placeholders);
            if (model == null) return null; // pas de placeholder configuré : rien à afficher, pas de plantage

            var go = SuitedModel.Spawn(model, data, costume, transform);
            Paint(go, data.id, null);
            SuitedModel.PaintGear(go, null, costume, null, data, PaintPart);
            go.transform.localPosition = localPos; // pivot GLB aux pieds
            go.transform.localRotation = Quaternion.identity;

            if (db.animationLibrary != null)
            {
                var animator = go.GetComponent<Animator>();
                if (animator == null) animator = go.AddComponent<Animator>();
                spawnedDriver = go.AddComponent<AnimationDriver>();
                spawnedDriver.Bind(animator, db.animationLibrary);
            }
            return go;
        }

        /// Trio de l'onglet Personnages (parité shop-perso.png) : le voisin précédent à gauche,
        /// le suivant à droite, légèrement en retrait. Idempotent (re-appel = remplace).
        public void ShowNeighbors(CharacterData left, CharacterData right)
        {
            ClearNeighbors();
            // Le stage fait face à la caméra : sa droite (+X) est la gauche de l'écran.
            leftNeighbor = SpawnNeighbor(left, new Vector3(1.25f, 0f, -0.9f));
            rightNeighbor = SpawnNeighbor(right, new Vector3(-1.25f, 0f, -0.9f));
        }

        /// Cadrage : le perso se tient au centre du socle peint sur le fond, à une hauteur d'écran voulue.
        /// La place du socle est réglée par carte (LobbyBackdropLibrary). Il suit l'image (« cover ») : le perso reste posé dessus quel que soit le format d'écran.
        const float CharacterHeight = 1.8f;
        const float LobbyFraction = 0.54f;      // part de la hauteur d'écran occupée par le perso
        const float CharactersFraction = 0.40f; // onglet Personnage : place pour le panneau de stats dessous
        const float FittingFraction = 0.52f;    // essayage (accessoires)

        public enum Framing { Lobby, Characters, Fitting }
        Framing framing;
        LobbyBackdrop background;
        float currentDistance;

        /// Distance caméra → perso pour qu'il occupe `fraction` de la hauteur de vue (logique pure).
        public static float DistanceForFraction(float height, float fraction, float verticalFovDegrees) =>
            height / (Mathf.Max(0.01f, fraction) * 2f * Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad));

        public void SetFraming(Framing value)
        {
            if (framing == value) return;
            framing = value;
            // Choix du perso : on montre son vrai corps, sinon le costume rend tous les persos identiques.
            RefreshCostume();
            StowWeapon();
            if (driver != null && !driver.IsPlayingOneShot) PlayLobbyLocomotion();
        }

        // Couleurs de la boutique : celles de la sauvegarde, ou celle en essai sur le perso central.
        Game.Data.Save.SaveData paints;
        string previewPaint;

        public void SetPaints(Game.Data.Save.SaveData save)
        {
            paints = save;
            previewPaint = null;
            RefreshPaint();
            PaintWeapon();
        }

        /// Essai d'une couleur (vide = origine), null = retour à la couleur portée.
        public void PreviewPaint(string paintId)
        {
            previewPaint = paintId;
            RefreshPaint();
        }

        void RefreshPaint() => Paint(visual, currentCharacterId, previewPaint);

        void Paint(GameObject model, string characterId, string paintId)
        {
            if (model == null || db == null || db.economyConfig == null) return;
            ModelPainter.Paint(model, db.paintLibrary, characterId, db.economyConfig.PaintHex(paintId ?? Game.Data.Rules.ShopRules.PaintOf(paints, characterId)));
        }

        void LateUpdate()
        {
            PlaceOnPedestal();
            FaceTheCamera();
        }

        Transform head, face;

        /// Arme en main, la posture de combat regarde de côté : la tête revient vers le joueur, après l'animation.
        void FaceTheCamera()
        {
            if (!HoldsWeapon || holder.Stowed || visual == null) return;
            if (head == null)
                foreach (var t in visual.GetComponentsInChildren<Transform>())
                    if (t.name == "Head" || t.name == "mixamorig:Head") head = t;
                    else if (t.name == "headfront" || t.name == "mixamorig:headfront") face = t;
            if (head == null || face == null) return;
            Vector3 look = Vector3.ProjectOnPlane(face.position - head.position, Vector3.up);
            float turn = Vector3.SignedAngle(look, transform.forward, Vector3.up);
            head.rotation = Quaternion.AngleAxis(turn * 0.85f, Vector3.up) * head.rotation;
        }

        void PlaceOnPedestal()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (background == null) background = FindAnyObjectByType<LobbyBackdrop>();
            if (background == null) return;

            float fraction = framing == Framing.Characters ? CharactersFraction : framing == Framing.Fitting ? FittingFraction : LobbyFraction;
            float target = DistanceForFraction(CharacterHeight, fraction, cam.fieldOfView);
            currentDistance = currentDistance <= 0f ? target : Mathf.Lerp(currentDistance, target, 1f - Mathf.Exp(-8f * Time.deltaTime));

            Vector3 eye = cam.transform.position;
            Vector3 toPedestal = background.transform.TransformPoint(background.Pedestal.x - 0.5f, background.Pedestal.y - 0.5f, 0f) - eye;
            transform.position = eye + toPedestal * (currentDistance / Vector3.Dot(toPedestal, cam.transform.forward));
            Vector3 toCamera = eye - transform.position;
            toCamera.y = 0f;
            if (toCamera.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toCamera);
        }

        public void ClearNeighbors()
        {
            if (leftNeighbor != null) Destroy(leftNeighbor);
            if (rightNeighbor != null) Destroy(rightNeighbor);
            leftNeighbor = rightNeighbor = null;
        }

        GameObject SpawnNeighbor(CharacterData data, Vector3 localPos)
        {
            if (data == null || data.id == currentCharacterId) return null; // jamais de doublon du perso central
            var go = SpawnAnimatedVisual(data, localPos, out var neighborDriver);
            if (go != null) AttachMask(go, equippedHelmetId, data);
            if (go != null && neighborDriver != null)
            {
                if (neighborDriver.HasClip(AnimRole.Lobby)) neighborDriver.Play(AnimRole.Lobby, FadeSeconds);
                else if (neighborDriver.HasClip(AnimRole.Idle)) neighborDriver.Play(AnimRole.Idle, FadeSeconds);
            }
            return go;
        }

        /// Masque réellement équipé (save) : porté en permanence dans le lobby s'il a un modèle 3D.
        public void SetEquippedHelmet(string accessoryId)
        {
            if (equippedHelmetId == accessoryId) return;
            equippedHelmetId = accessoryId;
            RefreshHelmet();
        }

        /// Costume réellement équipé (save) : porté en permanence dans le lobby s'il a un modèle 3D.
        public void SetEquippedCostume(string accessoryId)
        {
            if (equippedCostumeId == accessoryId) return;
            equippedCostumeId = accessoryId;
            RefreshCostume();
        }

        /// Reconstruit le perso seulement si le costume visible change.
        void RefreshCostume()
        {
            if (visual == null || db == null) return;
            var data = System.Array.Find(db.characters, c => c != null && c.id == currentCharacterId);
            var costume = FindAccessory(VisibleCostumeId);
            if (data == null || SuitedModel.CanWear(data, costume) == SuitedModel.CanWear(data, wornCostume)
                && (costume == wornCostume || !SuitedModel.CanWear(data, costume))) return;
            Respawn(data);
        }

        AccessoryData FindAccessory(string id) =>
            db == null || id == null ? null : System.Array.Find(db.accessories, a => a != null && a.id == id);

        void RefreshHelmet()
        {
            if (helmetVisual != null) { helmetVisual.SetActive(false); Destroy(helmetVisual); }
            helmetVisual = null;
            if (visual == null || db == null) return;
            helmetVisual = AttachMask(visual, previewHelmetId ?? equippedHelmetId, System.Array.Find(db.characters, c => c != null && c.id == currentCharacterId));
        }

        void PaintPart(GameObject part, string id) => ModelPainter.Apply(part, db, paints, id);

        GameObject AttachMask(GameObject wearer, string accessoryId, CharacterData character)
        {
            var data = FindAccessory(accessoryId);
            var mask = SuitedModel.AttachMask(wearer.transform, data, character);
            SuitedModel.PaintGear(null, mask, null, data, character, PaintPart);
            return mask;
        }

        string VisibleCostumeId => previewCostumeId ?? (framing == Framing.Characters ? null : equippedCostumeId);

        /// Essai d'un accessoire sur le perso 3D (parité web `attachToBoneWorld`, main.js:189-198+226-227) :
        /// un masque qui a un modèle 3D est accroché à la tête. Sinon (costume, masque sans modèle),
        /// repli Task 13 : surimpression de l'image PNG sur un plan 2D près de la tête (Masque) ou du
        /// torse (Costume), sans accroche squelette. Utilise `AccessoryData.image` directement (PAS `ResolveIcon`) :
        /// un repli sur l'icône générique donnerait un aperçu mensonger (silhouette générique flottant
        /// près du perso comme si c'était l'article réel) — id inconnu/pas d'image assignée → aucune
        /// surimpression, jamais de plantage (règle : la logique n'exige jamais un asset).
        public void PreviewAccessory(string accessoryId)
        {
            if (db == null || string.IsNullOrEmpty(accessoryId)) return;

            var data = System.Array.Find(db.accessories, a => a != null && a.id == accessoryId);
            if (data == null) return; // id inconnu au catalogue : ignoré proprement

            var renderer = EnsureAccessoryPreviewRenderer(data.accessoryType);
            if (data.accessoryType == AccessoryType.Helmet)
            {
                previewHelmetId = accessoryId; // remplace le masque équipé pendant l'essai (« Aucun » compris)
                RefreshHelmet();
                if (helmetVisual != null) { renderer.enabled = false; return; }
            }
            else if (data.accessoryType == AccessoryType.Costume)
            {
                previewCostumeId = accessoryId;
                RefreshCostume();
                if (wornCostume == data && data.modelPrefab != null) { renderer.enabled = false; return; }
            }
            if (data.image == null) { renderer.enabled = false; return; } // ex. "Aucun" (helm:none/cost:none)

            renderer.sprite = data.image;
            renderer.enabled = true;

            // Taille cible en mètres (approximative, pas de mesure réelle du perso) normalisée sur la
            // plus grande dimension du sprite — reste correcte quelle que soit la résolution du PNG
            // source (les 5 PNG copiés en Task 1 ne sont pas tous à la même échelle de pixels).
            float targetSize = data.accessoryType == AccessoryType.Helmet ? 0.3f : 0.6f;
            float height = data.accessoryType == AccessoryType.Helmet ? 1.65f : 1.1f;
            Vector2 boundsSize = data.image.bounds.size;
            float maxDim = Mathf.Max(boundsSize.x, boundsSize.y, 0.0001f);
            renderer.transform.localScale = Vector3.one * (targetSize / maxDim);
            renderer.transform.localPosition = new Vector3(0f, height, 0.16f);
        }

        /// Annule tout essai en cours sur les deux slots (masque + costume) — appelé à chaque
        /// changement d'onglet ET à la fermeture de la boutique (parité web : `clearAccessoryPreview`
        /// appelée par `setShopTab`, main.js:1423, et `closeShop`, main.js:1408), puis remet le
        /// masque réellement équipé (web : `applyAccessories`).
        public void ClearAccessoryPreview()
        {
            if (previewPaint != null) PreviewPaint(null);
            foreach (var renderer in accessoryPreviewRenderers.Values)
                if (renderer != null) renderer.enabled = false;
            if (previewCostumeId != null) { previewCostumeId = null; RefreshCostume(); }
            if (previewHelmetId == null) return;
            previewHelmetId = null;
            RefreshHelmet();
        }

        SpriteRenderer EnsureAccessoryPreviewRenderer(AccessoryType type)
        {
            if (accessoryPreviewRenderers.TryGetValue(type, out var existing) && existing != null) return existing;

            var go = new GameObject($"AccessoryPreview_{type}");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 10; // devant le perso, jamais un souci de tri avec le décor lobby
            renderer.enabled = false;
            accessoryPreviewRenderers[type] = renderer;
            return renderer;
        }

        /// Task 13 : joue une danse une seule fois, même non possédée (parité web `previewDance`,
        /// main.js:3727-3736 : toujours jouable en aperçu boutique, indépendant de `ownedDances`).
        /// `danceId` (pas le nom brut du clip Unity) : même convention que ShowCharacter(characterId) —
        /// LobbyCharacterStage résout lui-même l'entrée du catalogue et gère proprement l'absence
        /// d'asset, au lieu de faire porter cette résolution à l'appelant boutique.
        public void PlayDance(string danceId)
        {
            if (db == null || driver == null || string.IsNullOrEmpty(danceId)) return;

            var dance = System.Array.Find(db.dances, d => d != null && d.id == danceId);
            // Pas de clip assigné (aucune danse n'en a au moment de cette tâche, voir rapport de tâche) :
            // no-op propre, jamais de plantage — règle "la logique n'exige jamais un asset".
            if (dance == null || dance.animationClip == null) return;

            driver.PlayOneShot(dance.animationClip, FadeSeconds, ReturnToLocomotion);
            StowWeapon();
        }

        /// Pose du héros quand il apparaît, puis retour à la marche du lobby. Rien sans clip.
        void PlayPose(string characterId)
        {
            var pose = driver != null && db.animationLibrary != null ? db.animationLibrary.Motion(PoseFor(characterId)) : null;
            if (pose != null) driver.PlayOneShot(pose.clip, FadeSeconds, ReturnToLocomotion);
        }

        public static string PoseFor(string characterId) =>
            characterId == "perso:titane" ? "pose_guard" : characterId == "perso:robot" ? "pose_robot"
            : characterId == "perso:blue-soldier" || characterId == "perso:croa" ? "pose_blue" : null;

        /// Interruption explicite d'une danse en cours (choix documenté, voir rapport de tâche) :
        /// appelée à la fermeture de la boutique (ShopScreenController.Close). Le changement de
        /// personnage (ShowCharacter) et le déclenchement d'une AUTRE danse (PlayOneShot) n'ont pas
        /// besoin de cet appel : ShowCharacter détruit tout le GameObject+driver (rien à laisser
        /// propre), et PlayOneShot remplace déjà proprement le one-shot précédent sur retrigger.
        public void StopDance()
        {
            if (driver == null || !driver.IsPlayingOneShot) return;
            driver.CancelOneShot();
            ReturnToLocomotion();
        }

        // web: playLobbyIdle (implicite via previewDance/ShowCharacter) — même repli walk-sinon-idle
        // que ShowCharacter ci-dessus, factorisé ici pour servir à la fois de callback de fin naturelle
        // (PlayOneShot) et d'action d'interruption explicite (StopDance).
        void ReturnToLocomotion()
        {
            PlayLobbyLocomotion();
            StowWeapon();
        }

        bool HoldsWeapon => holder != null && framing == Framing.Lobby;

        /// Boucle du lobby, dans l'ordre du web : Casual_Walk (AnimRole.Lobby) d'abord — les replis
        /// Walk (walking_man, marche rapide) puis Idle (Alert, posture de combat) lisaient comme un
        /// perso "déformé" (retour Nathan 2026-07-10).
        void PlayLobbyLocomotion()
        {
            if (driver == null) return;
            // Arme en main : appuis de combat, les bras sont guidés par WeaponHolder.
            if (HoldsWeapon && driver.HasClip(AnimRole.Idle)) driver.Play(AnimRole.Idle, FadeSeconds);
            else if (driver.HasClip(AnimRole.Lobby)) driver.Play(AnimRole.Lobby, FadeSeconds);
            else if (driver.HasClip(AnimRole.Walk)) driver.Play(AnimRole.Walk, FadeSeconds);
            else if (driver.HasClip(AnimRole.Idle)) driver.Play(AnimRole.Idle, FadeSeconds);
        }
    }
}
