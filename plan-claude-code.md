# Plan d'implémentation : masque 3D et modèles d'ennemis (projet Unity)

Ce document est une mission complète pour Claude Code. Lis-le en entier avant de commencer.

## Contexte

Le projet est **Opération Survie**, un jeu de tir par vagues pour mobile, en Unity 6 (6000.5.2f1, C#, URP). Dossier : `C:\wamp64\www\projet\FPS`. C'est **ce projet** qu'il faut améliorer.

La version web (`C:\wamp64\www\projet\games`) sert seulement de référence et de source d'images. Elle reste en **lecture seule**, comme l'exige déjà `CLAUDE.md`.

Nathan trouve le jeu trop pauvre visuellement. Deux manques précis sont à combler :

1. Les masques de la boutique n'ont qu'une image : aucun modèle 3D n'apparaît sur la tête du personnage.
2. Les 16 types d'ennemis utilisent tous le même modèle (`enemie-generic.glb`).

Nathan fait générer des images de référence par ChatGPT dans `C:\wamp64\www\projet\games\perso\`. Il ne veut pas passer par Meshy : les modèles 3D doivent être produits ici, par script.

## Règle de fonctionnement : autonomie totale

Nathan ne sera pas devant l'écran et **n'ouvrira pas Unity**. Ne pose aucune question et ne t'arrête pas pour demander une validation. Quand un choix se présente, prends l'option la plus prudente et la plus facile à annuler, note-la en une ligne dans `docs/JOURNAL-ENNEMIS.md`, puis continue. Si une étape échoue après trois tentatives sérieuses, applique le repli prévu, note-le et passe à la suite. La mission se termine par le rapport décrit à la fin, pas avant.

## Vérifier sans l'éditeur ouvert

`CLAUDE.md` dit que toute vérification passe par le pont MCP Unity, éditeur ouvert, et de demander à Nathan de l'ouvrir. **Pour cette mission, cette règle est remplacée** : utilise Unity en ligne de commande (mode batch), qui fonctionne tant que l'éditeur n'est pas ouvert sur le projet.

- Cherche `Unity.exe` pour la version 6000.5.2f1. L'emplacement habituel est `C:\Program Files\Unity\Hub\Editor\6000.5.2f1\Editor\Unity.exe` ; je ne l'ai pas vérifié.
- Compilation et import : `Unity.exe -batchmode -quit -projectPath <projet> -logFile <fichier>`, puis lis le journal.
- Tests : `-runTests -testPlatform EditMode` (puis `PlayMode`) avec `-testResults <fichier.xml>`.
- Menus du projet (`Tools/Game/...`) : `-executeMethod <Classe.Méthode>`.
- Captures d'écran : écris une méthode d'éditeur qui charge une scène, place la caméra, rend l'image dans un fichier PNG, et lance-la avec `-executeMethod` (sans `-nographics`). Regarde ensuite les PNG toi-même.

**Mets ce circuit en place en premier**, car toutes les vérifications en dépendent. S'il est impossible à faire marcher (Unity introuvable, licence, projet verrouillé), n'arrête pas la mission : écris le code et les modèles quand même, et liste tout ce qui reste à vérifier dans `.superpowers/sdd/pending-verifications.md`, selon la convention « vérification de nuit » de `CLAUDE.md`. Dis-le clairement dans le rapport.

## Limites à respecter

- Travaille sur une nouvelle branche Git créée depuis `main` (`feat/masque-et-ennemis-3d`). Ne pousse rien.
- Ne modifie rien dans `C:\wamp64\www\projet\games`. ChatGPT y écrit encore des images pendant que tu travailles.
- `git status` montre déjà des fichiers modifiés non commités (surtout des `.meta` et des `.anim`). Ce sont probablement des changements de fins de ligne : vérifie. Ne les annule pas, ne les commite pas en bloc, et fais en sorte que tes commits ne contiennent que tes vrais changements.
- Lis d'abord `CLAUDE.md` et `docs/ROADMAP.md` et suis leurs conventions : identifiants en anglais, textes affichés en français, logique pure testée en EditMode, aucune valeur d'équilibrage en dur, la logique n'exige jamais un asset, scènes régénérées par les menus `Tools/Game/Build ... Scene` et jamais modifiées à la main.
- Pour Python, utilise un environnement virtuel dans `tools/.venv` (à ignorer dans Git). Le dossier `tools/` est à la racine du dépôt, hors de `Assets/`. N'installe rien globalement.

## Étape 0 : état de départ

Crée la branche, mets en place le mode batch, lance les tests EditMode et PlayMode, et note dans le journal combien passent. C'est ta référence : à la fin, aucun test qui passait ne doit échouer.

## Étape 1 : le masque Crâne Bélier

**Le fichier.** Le modèle s'appelle `crane-belier.glb` (2,3 Mo, environ 58 000 triangles). Cherche-le à la racine du projet, puis dans `C:\Users\natou\Downloads`, puis dans `C:\wamp64\www\projet\games`. Copie-le dans `Assets/_Game/Art/Accessories/`. S'il est introuvable, saute l'étape 1, note-le et continue.

**Ce que je sais du fichier** (à revérifier après import) : unités en mètres, haut = +Y, visage vers +Z dans le fichier glTF. Largeur d'environ 0,62 m avec les cornes, crâne seul d'environ 0,28 m, hauteur d'environ 0,53 m. L'origine est à peu près au niveau de la bouche ; le centre de la tête du porteur doit se trouver environ 0,10 m au-dessus. Textures intégrées, couleurs par sommet, parties lumineuses (yeux, circuits), extension `KHR_mesh_quantization`. Vérifie que glTFast l'importe correctement (couleurs, lueur). Le modèle inclut une capuche fermée à l'arrière : la tête du personnage doit tenir dedans. Il est lourd pour du mobile : si tu peux l'alléger vers 15 000 triangles sans dégradation visible sur les captures, fais-le ; sinon garde-le et note-le.

**Ce que je sais du code** (lu, non exécuté) :

- `AccessoryData` (`Scripts/Data/AccessoryData.cs`) a déjà un champ `modelPrefab`, vide pour tous les accessoires.
- `Scripts/Editor/Scene/AssignImportedArt.cs` relie les GLB aux fiches par des tableaux `(id, chemin)`. L'identifiant du masque est `helm:skull-ram`.
- `Runtime/Home/LobbyCharacterStage.cs` : `PreviewAccessory` affiche pour l'instant une simple image près de la tête, avec le commentaire « l'accroche 3D viendra avec les modèles ».
- `Runtime/Player/PlayerAvatar.cs` : `Init` instancie le personnage et `AttachWeapon` fixe l'arme sur la main. Aucune accroche de masque n'existe en jeu.
- L'accessoire équipé est dans la sauvegarde (`save.equipped["helmet"]`).

**À faire.** Relie le modèle à sa fiche, puis fixe-le sur l'os de la tête, dans le lobby (aperçu de la boutique et accessoire équipé) et en jeu. Règle l'échelle et la position selon la taille réelle de la tête de chaque héros, pas avec une valeur fixe. Garde l'affichage par image comme repli pour les accessoires sans modèle.

**Terminé quand :** le masque apparaît sur les trois héros (blue-soldier, guard, robot), dans le lobby et en jeu, suit la tête pendant les animations, et la tête ne dépasse pas vue de face, de profil et de dos. Vérifie sur des captures enregistrées dans `docs/captures-ennemis/`, et ajoute des tests.

## Étape 2 : un modèle par type d'ennemi

**Ce que je sais du code :** `EnemyData` a déjà un champ `modelPrefab` et une méthode `ResolveModel` qui retombe sur le modèle générique. `Runtime/Enemies/EnemySpawner.cs` (vers la ligne 73) instancie ce que renvoie `context.ResolveEnemyModel(data)`. Les animations viennent d'une `AnimationLibrary` commune (rig Meshy, clips filtrés : rotations et position des hanches) jouée par `AnimationDriver`.

Le système existe donc presque : il manque surtout les modèles et leur branchement. **À faire :** étends `AssignImportedArt` pour relier `Assets/_Game/Art/Enemies/enemie-<type>.glb` à la fiche du type quand le fichier existe. Vérifie que l'échelle (`scale`), les barres de vie, les zones de touche et les animations restent corrects avec un modèle différent du générique.

**Terminé quand :** sans nouveau modèle, rien ne change et tous les tests passent ; avec un GLB de test pour un type, ce type l'utilise en jeu et s'anime. Ajoute des tests pour les deux cas.

## Étape 3 : fabriquer les modèles à partir des images

C'est la partie difficile et la moins sûre. Fais-la **d'abord sur un seul ennemi, le grenadier, de bout en bout**, avant de traiter les autres.

**Les images.** Dans `C:\wamp64\www\projet\games\perso\`, sept dossiers existent au moment où j'écris : `enemie-berserker`, `-bomber`, `-boss`, `-commander`, `-cryo`, `-grenadier`, `-juggernaut`. D'autres peuvent arriver : traite ceux qui sont présents quand tu arrives à cette étape. Chaque image fait 1536 × 1024 et montre trois vues côte à côte (face, profil, dos) sur fond gris, bras écartés du corps, avec le nom du fichier écrit en bas (à rogner) et une ombre au sol (à ignorer). Vérifie le sens du profil. Le fichier `enemie-cryo` n'a pas d'extension : c'est un PNG, détecte le format par le contenu. Lis ces images sans les modifier.

**Méthode recommandée.** Écris un outil dans `tools/` (Python avec NumPy et OpenCV, plus Blender en ligne de commande pour le squelette et l'export). Blender 5.1 semble installé dans `C:\Program Files\Blender Foundation\` ; s'il est introuvable, installe le module `bpy` dans l'environnement virtuel.

1. Découpe les trois vues et extrais la silhouette de chacune.
2. Construis le volume par tranches horizontales : la largeur vient de la vue de face, la profondeur de la vue de profil, avec des sections arrondies. Traite séparément le torse, la tête, chaque bras et chaque jambe.
3. Projette l'image de face sur l'avant du modèle et l'image de dos sur l'arrière. Soigne la jonction sur les côtés.
4. Relie le maillage au **même squelette que `enemie-generic.glb`** (mêmes noms d'os, même hiérarchie), avec des poids automatiques, pour que les clips de l'`AnimationLibrary` fonctionnent sans changement.
5. Exporte dans `Assets/_Game/Art/Enemies/enemie-<type>.glb`.

**Le point dur :** les images sont en pose « A » (bras à 45°), alors que le squelette existant est probablement en pose « T ». Le maillage doit être ramené dans la pose de repos du squelette avant d'être relié, sinon les bras se déformeront. Choisis la voie qui donne des animations propres et note-la.

**Budget par modèle (mobile, jusqu'à 7 ennemis à l'écran) :** 15 000 triangles au plus, une texture de 1024 px, fichier de moins de 3 Mo.

**Niveau de qualité exigé.** Mets le modèle en jeu, capture-le à environ 5 m de face, de profil et de dos, à l'arrêt, en marche et en course, et compare avec l'image de référence. Il doit être reconnaissable, sans trou, sans membre détaché, sans maillage qui se déchire pendant l'animation. Trois passes d'amélioration au maximum par ennemi.

**Repli.** Si un modèle n'atteint pas ce niveau, ne le branche pas : retire-le de `Assets/`, laisse ce type sur le modèle générique et note pourquoi. Un ennemi raté en jeu est pire que l'ancien modèle.

**Ordre :** grenadier, puis bomber, cryo, berserker, commander, et enfin juggernaut et boss (les plus massifs, donc les plus risqués). Si le grenadier échoue malgré les trois passes, ne lance pas les six autres : écris ce qui bloque et passe à l'étape 4.

## Étape 4 : vérification finale et rapport

Relance tous les tests et compare avec la référence de l'étape 0. Vérifie qu'aucune erreur de compilation ou d'import n'apparaît dans le journal Unity. Commite par étape, avec des messages clairs. Mets à jour `docs/ROADMAP.md` (historique des livraisons).

Termine par `docs/RAPPORT-ENNEMIS.md`, écrit en français simple pour Nathan :

- ce qui fonctionne, avec les captures ;
- pour chaque ennemi : livré ou resté sur l'ancien modèle, et pourquoi ;
- ce que tu as vérifié et ce que tu n'as pas pu vérifier ;
- les décisions prises seul, tirées du journal ;
- ce que Nathan doit tester lui-même en ouvrant Unity.
