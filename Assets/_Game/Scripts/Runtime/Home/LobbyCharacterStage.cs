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

        public void Init(GameDatabase database) => db = database;

        /// Masque/ré-affiche le perso courant sans le détruire (vitrine Armes de la boutique,
        /// Phase 5 bis point 8) — l'anim et l'état de sélection survivent au passage d'onglet.
        public void SetVisible(bool visible)
        {
            if (visual != null) visual.SetActive(visible);
        }

        public void ShowCharacter(string characterId)
        {
            if (db == null || string.IsNullOrEmpty(characterId) || characterId == currentCharacterId) return;

            var data = System.Array.Find(db.characters, c => c != null && c.id == characterId);
            if (data == null) return; // id de save inconnu au catalogue : on ignore proprement, jamais de crash UI

            currentCharacterId = characterId;
            Respawn(data);
        }

        void Respawn(CharacterData data)
        {
            bool hidden = visual != null && !visual.activeSelf; // vitrine Armes : le perso reste masqué
            if (visual != null) { visual.SetActive(false); Destroy(visual); }
            driver = null;

            var model = data.ResolveModel(db.placeholders);
            if (model == null) return; // pas de placeholder configuré : rien à afficher, pas de plantage

            wornCostume = FindAccessory(previewCostumeId ?? equippedCostumeId);
            visual = SpawnAnimatedVisual(data, Vector3.zero, out driver, wornCostume);
            if (visual != null) PlayLobbyLocomotion();
            RefreshHelmet();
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
            leftNeighbor = SpawnNeighbor(left, new Vector3(-1.4f, 0f, -0.3f));
            rightNeighbor = SpawnNeighbor(right, new Vector3(1.4f, 0f, -0.3f));
        }

        /// Zoom vitrine (point 2 feedback n°3) : l'ancienne translation +2,2 m en Z faisait
        /// passer les persos DEVANT la stèle (peinte sur le quad de fond à z=−3) et, la caméra
        /// plongeant (y=1.95 → lookAt y=1.46), les projetait plus bas — effet « enfoncés sous
        /// le socle ». Un scale sur place garde les pieds (pivot GLB, y=0) posés sur la stèle.
        /// 1.45 ≈ le grossissement apparent de l'ancien rapprochement (6,8 m → 4,6 m).
        const float ShowcaseScale = 1.45f;

        Vector3 restPosition;
        bool restCaptured;

        public void SetShowcaseZoom(bool on)
        {
            if (!restCaptured) { restPosition = transform.position; restCaptured = true; }
            transform.position = restPosition;
            transform.localScale = on ? Vector3.one * ShowcaseScale : Vector3.one;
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
            var costume = FindAccessory(previewCostumeId ?? equippedCostumeId);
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
            string id = previewHelmetId ?? equippedHelmetId;
            var data = System.Array.Find(db.accessories, a => a != null && a.id == id);
            if (data != null && data.modelPrefab != null)
                helmetVisual = HeadAccessory.Attach(visual.transform, data.modelPrefab, data.fitScale, data.fitOffset);
        }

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
        }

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
        void ReturnToLocomotion() => PlayLobbyLocomotion();

        /// Boucle du lobby, dans l'ordre du web : Casual_Walk (AnimRole.Lobby) d'abord — les replis
        /// Walk (walking_man, marche rapide) puis Idle (Alert, posture de combat) lisaient comme un
        /// perso "déformé" (retour Nathan 2026-07-10).
        void PlayLobbyLocomotion()
        {
            if (driver == null) return;
            if (driver.HasClip(AnimRole.Lobby)) driver.Play(AnimRole.Lobby, FadeSeconds);
            else if (driver.HasClip(AnimRole.Walk)) driver.Play(AnimRole.Walk, FadeSeconds);
            else if (driver.HasClip(AnimRole.Idle)) driver.Play(AnimRole.Idle, FadeSeconds);
        }
    }
}
