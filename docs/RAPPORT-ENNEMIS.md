# Rapport — masques, ennemis et objets en 3D

Branche `feat/masque-et-ennemis-3d`, rien n'est poussé. Captures dans `docs/captures-ennemis/`.

## Ce qui marche

| Quoi | Résultat | Captures |
|---|---|---|
| Masque Crâne Bélier | Sur la tête : accueil, boutique, partie. Allégé de 58 000 à 15 000 triangles | `masque-skull-ram.jpg` |
| Casque Crâne Soldat | Pareil, sur les 3 héros | `masque-skull-soldier.jpg` |
| Ennemis | **14 types sur 16** ont leur modèle, animé | `ennemi-<type>.jpg` |
| Armes | 7 nouvelles armes en main, en plus de l'AR-15 | `arme-<id>.jpg` |
| Bonus de loadout | Chien de guerre animé (il était **invisible** en jeu), tourelle, mine, colis de ravitaillement | `bonus-loadout.jpg` |
| Boosts, grenades, power-ups | 6 boosts, 6 grenades, 15 power-ups | `objets-1.jpg` à `objets-4.jpg` |

**Bug corrigé au passage :** en vue 1re personne, l'arme était placée derrière la caméra, donc invisible.

## Ennemis, un par un

- **Livrés (14) :** grenadier, bomber, cryo, berserker, commander, juggernaut, boss, medic, rusher, shielder, shooter, sniper, stunner, toxic. 13 500 triangles et moins de 1 Mo chacun.
- **Tank : non livré.** Après 3 essais, ses grosses épaulières se tordent encore quand il bouge (`echec-tank-passe3.jpg`). Il garde le modèle générique.
- **Ghost : pas d'image.** Il garde le modèle générique.

Défaut visible : la jupe du boss et le manteau du commander s'étirent un peu quand les jambes s'écartent.

## Modèles créés mais pas utilisés dans le jeu

- **7 armes dont l'image ne montre pas une arme** (trophée à cristal, manette, socle) : Raptor X5, Phantom L115, Specter-P, Storm-9, Thunderer LMG, Lame franche, Hornet PDW. **Images à refaire.**
- Même problème et pas de fiche : Astra-Pulse, Helix-9, Nova-Arc.
- Deux vraies armes sans nom ni fiche : `canon-violet` et `aeterna-c1`.
- **Masque Insectoïde :** la tête dépasse à l'arrière sur deux héros.
- **Costume Skeleton-Soldier :** modèle réussi et animé (`costume-skeleton-soldier.jpg`), mais il n'a pas de fiche, et porter un costume en 3D n'est pas encore codé.
- Rien ne les utilise dans le jeu : ammo-pack, barrel, health-pack, money-orb.

## Pas fait

- **Costumes Carapace Insecte et Armure Ossuaire :** une seule vue de face, il manque le profil et le dos. Affichage actuel gardé.
- **Power-ups sans image :** berserk, instant_heal, kevlar, loot_master, money_magnet, nova_blast, radar_boost, ricochet_boost, second_wind_refill. Ils gardent la sphère colorée. Le medkit n'a pas d'image non plus.
- **Gadgets (energy-cell, repair-drone, scanner, teleport-beacon) :** images de trophées, pas de fiche, et le volume est mauvais de trois-quarts (`echec-gadgets.jpg`). Un seul essai, non livrés.
- **Chien robot :** l'image `chien2.png` montre un chien robot, mais le modèle du jeu web (`chien-rigged.glb`) est une bête violette. C'est elle qui est dans le jeu ; le chien robot n'est pas modélisé.

## Vérifié / pas vérifié

- Tests : EditMode **356/356** (339 au départ) ; PlayMode **9 réussis, 0 échec, 2 ignorés** (Utopia, déjà ignorés avant). Aucun test qui passait ne casse. Aucune erreur de compilation ni d'import.
- Vérifié par captures Unity : ennemis à 5 m (face, profil, dos ; arrêt, marche, course), masques sur les 3 héros, armes en main et en 1re personne, objets sous 4 angles.
- Vérifié aussi par captures Unity : attaque et mort des 14 ennemis (`ennemis-attaque-mort.jpg`), bonus de loadout.
- Vérifié hors Unity seulement (Blender) : armes non utilisées.
- **Pas vérifié :** une vraie partie jouée, la fluidité sur téléphone, les icônes dans la boutique, les grenades en vol et les power-ups au sol.

## Décisions prises seul

Toutes dans `docs/JOURNAL-ENNEMIS.md`. Les principales :
- L'AR-15 de départ garde ton modèle, malgré la nouvelle image.
- Plus de 3 essais pour le casque Crâne Soldat, le masque Insectoïde et quelques objets, à cause d'erreurs de mon script.
- Deux modèles d'IA (relief, détourage) téléchargés et utilisés sur ton PC. Aucune image envoyée sur Internet.

## À faire par toi

1. **Accueil** (`Home.unity`, Play) : équiper le Crâne Bélier puis le Crâne Soldat, regarder le perso.
2. **Boutique** : vérifier les icônes des boosts et consommables, et les armes en vitrine.
3. **Partie** : jouer jusqu'à la vague 5, regarder les ennemis marcher, attaquer et mourir.
4. **Touche V** : vérifier l'arme en 1re et 3e personne. Lancer une grenade, ramasser un power-up, invoquer le chien et la tourelle.
5. **Téléphone** : vérifier la fluidité avec beaucoup d'ennemis.
6. **Images à demander à ChatGPT** : ghost, le tank, les 7 armes ci-dessus, le masque Insectoïde, le profil et le dos des 2 costumes, les power-ups manquants.
7. **Supprimer `C:\tools\`** : 8 petites images de contrôle que j'y ai écrites par erreur.
8. `Assets/_Game/Art/mask/` (ton masque d'origine) n'est pas dans Git : garde-le ou supprime-le, le jeu utilise la version allégée.
