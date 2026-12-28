# Journal — masque 3D et modèles d'ennemis

Branche `feat/masque-et-ennemis-3d`. Une ligne par décision prise seul.

- Unity batch : licence locale expirée au premier essai ; Nathan s'est reconnecté dans Unity Hub, le mode batch fonctionne depuis. Script : `tools/unity.sh`.
- `git status` au départ : aucun fichier modifié (seulement `Assets/_Game/Art/mask/` et `plan-claude-code.md` non suivis) — le bruit de fins de ligne annoncé n'existe pas.
- Animations : tous les clips viennent du squelette de `guard.glb` et réécrivent les positions des os. Les nouveaux ennemis sont donc calés sur ce squelette (mêmes noms et hiérarchie que `enemie-generic.glb`), pour que les clips jouent sans déformation.
- Pose A des images : le maillage reste en pose A et l'écart avec la pose T du squelette est absorbé par les matrices de liaison (une seule déformation au lieu de deux).
- Paquet Python `fast-simplification` bloqué par la politique Windows : non contourné, décimation faite dans Blender.
- Relief : modèle de profondeur Depth-Anything-V2-Small (Apache-2.0) téléchargé dans `tools/models/` (ignoré par Git), utilisé hors ligne, seulement par l'outil.
- Compléments de Nathan pris en compte : surveiller `perso/`, `artefact/` et `pets/` ; objets rigides (masques, armes, boosts) après le grenadier, puis les autres ennemis, puis les costumes.
- Windows (contrôle des applications) bloque aussi le cache Burst JIT de Unity : sans effet constaté sur l'import, réglage Windows laissé intact.
- Tests PlayMode bloqués en mode batch : `PlayFromHome.cs` forçait la scène Home à la place de celle du lanceur de tests. Corrigé pour le mode batch seulement (éditeur ouvert inchangé).
- Référence des tests avant travaux : EditMode 339/339 ; PlayMode 9 dont 7 réussis, 0 échec, 2 ignorés (Utopia NavMesh, déjà connus).
- À supprimer par Nathan : `C:\tools\` (8 petits PNG de contrôle écrits là par erreur par un chemin relatif de Blender ; suppression refusée par la sécurité de Claude Code).
- Masque Crâne Bélier : le GLB de Nathan était dans `Assets/_Game/Art/mask/` (laissé en place, non versionné). Version livrée dans `Art/Accessories/` : 58 000 -> 15 000 triangles, 22 -> 3 matériaux, taille réduite de 12 % (trop gros sur les héros). Aucune perte visible.
- Accroche du masque : calculée depuis les os Head / head_end / headfront en pose de repos ; pas de valeur par héros. Deux champs de réglage facultatifs ajoutés à `AccessoryData` (`fitScale`, `fitOffset`).
- Boutique : un masque sans modèle 3D ne montre rien sur le perso (décision du playtest du 10/07 conservée) ; seul un masque avec modèle s'essaie en direct.
- Grenadier : réussi dès la première passe, branché.
- Vue 1re personne : l'arme était placée derrière la caméra (coordonnées Three.js reprises telles quelles), donc invisible. Corrigé dans `ViewmodelController` ; l'AR-15 pointait aussi vers l'arrière en 3e personne (`WeaponData.modelEuler` ajouté).
- Armes : Raptor-X5, Phantom-L115, Specter-P, Storm-9, Thunderer-LMG, Lame-Franche, Hornet-PDW, Astra-Pulse, Helix-9, Nova-Arc = objets d'exposition ou formes non tenables en main -> modèles créés, non reliés. Les 2 images « Gemini_Generated… » n'ont pas de nom d'arme -> `canon-violet` et `aeterna-c1`, non reliés.
- AR-15 : une nouvelle image existe, mais l'arme de départ a déjà le modèle de Nathan -> conservé.
- Masque insecte : limite de 3 passes dépassée, la tête du robot dépasse encore à l'arrière -> modèle gardé, non relié. Casque squelette : relié après 4 constructions (la 3e corrigeait un bug de grille qui tronquait le nez).
- Objets à 3 vues : quelques-uns ont demandé plus de 3 constructions, à cause d'erreurs du script et non de retouches.
- Mine, tourelle, packs de ramassage : aucune fiche ne correspond -> créés, non reliés. `health-pack` ressemble au medkit, mais l'image ne porte pas ce nom -> non relié.
- Détourage : modèle BiRefNet exécuté en local (`tools/matte.py`), aucune image envoyée sur Internet.
- 13 ennemis livrés en 2 passes (bomber, cryo, berserker, commander, juggernaut, boss, medic, rusher, shielder, shooter, sniper, stunner, toxic) : réglages du squelette déduits des silhouettes (`tools/enemy_auto.py`).
- Tank : 3 passes, échec. Ses épaulières géantes sont rigides sur l'image mais se déforment dès que le bras bouge -> modèle retiré d'Assets, le tank garde le modèle générique (`echec-tank-passe3.jpg`).
- Costume Skeleton-Soldier (3 vues) : modèle animé réussi dès la première passe, mais aucune fiche de costume ne lui correspond, et l'habiller sur un héros demande de cacher son corps en gardant sa tête (non codé) -> créé, non relié.
- Costumes Insect-Viber et Skeleton-Ram : une seule vue de face. Le dos, le plus visible en 3e personne, serait inventé -> non tentés, affichage actuel conservé.
- Chien `chien2` : un modèle animé existe déjà à côté de l'image (`chien-rigged.glb`) -> rien fabriqué, il reste à l'importer (TODO 6 de la roadmap).
- Gadgets (energy-cell, repair-drone, scanner, teleport-beacon) : images arrivées à 02:11, vues seulement au contrôle final. Trophées à cristal, aucune fiche dans le jeu, volume mauvais de trois-quarts -> 1 essai, non livrés (`echec-gadgets.jpg`).
- Correction : `chien-rigged.glb` (bête violette) ne correspond pas à l'image `chien2.png` (chien robot), contrairement à ce que j'avais noté. Le modèle du jeu web est importé avec ses textures réduites (8,8 -> 1,1 Mo) ; le chien robot n'est pas modélisé.
- Tourelle, mine et colis : ils existent dans le jeu comme bonus de loadout, sans fiche. Modèles reliés via `PlaceholderLibrary`, primitive de secours conservée. Règles de jeu inchangées.

## Suite du 2026-12-28 : « fais toutes les tâches »

- Deuxième lot d'images : ghost, tank (épaulières compactes), casque insecte et 2 costumes en 3 vues, 9 power-ups, medkit -> tous livrés et reliés, réglages du squelette automatiques, une seule passe (le medkit, blanc sur gris clair, a demandé le détourage BiRefNet).
- Costumes : ils couvrent tout le corps, donc ils remplacent le modèle du héros ; sa tête, découpée dans son GLB (`tools/hero_head.py`), est accrochée au squelette du costume (`SuitedModel`). Même code en partie et dans l'accueil.
- Mes tests PlayMode écrivaient dans la vraie sauvegarde de Nathan. Corrigé : sauvegarde jetable (`IsolatedSave`). Constaté dans le fichier : contrats du jour datés du 28/12 avec 1 headshot, temps de jeu en plus. Le reste (argent, XP) n'a pas pu être comparé à une copie d'avant. Rien n'a été modifié à la main.
- Barils explosifs : 2 par emplacement au lieu d'1 sur le web, sinon le succès « Ingénieur » (réaction en chaîne) est impossible.
- Caméra 3e personne rapprochée quand un mur la sépare du joueur (le web ne le fait pas) : sur Utopia, on voyait l'intérieur des murs.
- Arme en 1re personne : plan proche de la caméra ramené de 0,3 à 0,05 m (il coupait l'arme) et armes longues avancées.
- Urban : aucun `.blend` trouvé sur le PC -> pas faite.
- Android : le module n'est pas installé et demande d'accepter les licences Google -> laissé à Nathan. Script de build prêt (`TestBuild`).
- 7 armes : ChatGPT refuse de dessiner des armes -> modélisées en Python dans Blender (`tools/blender_weapon.py`), texture cuite 1024 (ombrage, usure) et lueur 512. Remplacent les modèles tirés des images de trophées, qui n'étaient pas branchés.
- Accueil : le fond était calculé une seule fois au démarrage et pas aligné sur la caméra inclinée (trapèze, bandes grises quand la fenêtre change). Recalculé en continu, façon « cover » ; test `LobbyBackgroundFitterTests`.
- 5 armes tirées des images (Cyclone, Breacher, Jackal, Devastator, Eclipse) refaites dans Blender, et 15 icônes de boutique rendues depuis les modèles.

## Session de jeu pilotée (2026-12-28, retours de Nathan)

- Méthode : `PlaySession` (tests PlayMode « Explicit ») clique et appuie sur les touches comme un joueur, puis photographie l'accueil, toute la boutique et une partie sur Utopia. Relance : `bash tools/session.sh x` ou `bash tools/session.sh x jeu Game` (éditeur fermé).
- Accueil : perso posé sur le socle, 2 fois plus grand, éclairé de face (il était éclairé par derrière). Masque visible partout, tête + masque réduits ensemble à 80 % (`MaskedHead`).
- Boutique : clic sur une case = essai (masque, costume, danse) ou grand aperçu 3D (boosts, consommables). Bouton d'achat qui dit combien il manque. Les flèches du carrousel étaient recouvertes par le contenu et ne recevaient pas les clics.
- Danses : `<Keyboard>/digit1` n'existe pas dans l'Input System, c'est `<Keyboard>/1` ; les touches 1, 2, 3 et 4 (chien) n'avaient jamais marché. Test `KeyboardPlayTests`.
- Ennemis : arme en main tenue à deux mains par IK (`WeaponHolder`, `TwoBoneIk`), animation choisie selon la vitesse réelle. Avant : ils glissaient en pose d'attente et jouaient un coup de poing pour tirer.
- 1re personne : arme décalée (la pose du web masquait le centre), visée alignée sur le viseur, flash en étoile, halo rouge au bord de l'écran quand on est touché.
- Utopia : tonemapping, lumière chaude, ciel et brume (`utopia-look`, `utopia-sky`) ; les sols blancs brûlaient. Anticrénelage x4. Coût sur mobile non mesuré.
- Mort : l'écran de fin gelait le joueur debout ; l'animation continue pendant la pause.
- AR-15 : version légère (196 000 -> 7 000 triangles) dans les mains des persos, l'original reste en 1re personne.
