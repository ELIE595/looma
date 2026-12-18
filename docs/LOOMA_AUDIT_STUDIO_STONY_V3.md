# LOOMA — Audit et proposition Studio Stony v3

18 décembre 2026 · Projet Unity 6000.3.30f1, URP · Statut en attente de validation

## Références examinées

La base est la vitrine `codex/stony01-vitrine-v2` au commit `c52e09a`. Le projet contient l’ouverture Stony AI Production, l’accueil LOOMA, les portraits et modèles des personnages ainsi que les comportements de la faune. La planche individuelle de Stony est disponible dans `Assets/LOOMA/Resources/Characters/Portraits/CHR_11_Stony.png`. La planche collective originale n’a pas été retrouvée dans la copie examinée.

La Bible artistique demande un diorama stylisé lisible sur téléphone. La proposition conserve ses silhouettes, ses couleurs et son identité africaine anime. Les détails, les volumes, les matières et la lumière peuvent gagner en réalisme tout en gardant cette direction.

## État actuel

| Élément | Constat | Amélioration proposée |
|---|---|---|
| Ouverture | `LoomaSplash.cs` affiche le logo existant sur un fond blanc avec un fondu. | Conserver le logo et ajouter un fond 3D de pierre et d’eau éclairé doucement, avec une animation courte et une sortie lisible. |
| Accueil | `LoomaApp.cs` construit les îles et `LoomaAppUI.cs` affiche les commandes. | Soigner les volumes et le cadrage de Stony, renforcer la séparation entre décor et commandes, préserver la navigation tactile et les langues. |
| Stony | Le personnage `CHR_11` dispose d’un portrait, d’un FBX et d’une texture. La présentation utilise `LoomaCharacterView.cs`. | Reprendre le visage, la coiffure et la tenue d’après le portrait. Travailler les volumes, les yeux, la peau et le tissu, puis vérifier les poses et les animations. |
| Faune | La grenouille de Stony possède un comportement existant. La vitrine v2 utilise aussi des maillages dans `LoomaStonyMeshesV2.cs`. | Créer une grenouille témoin avec des volumes anatomiques plus lisibles, des doigts, des yeux et une peau détaillée. Conserver ses réactions et rendre sa silhouette visible aux deux distances de jeu. |
| Mobile | La vitrine v2 a été testée dans Unity. La cible de 60 images par seconde reste à mesurer sur téléphone. | Prévoir des niveaux de détail et comparer le coût CPU/GPU, la mémoire et la lisibilité en qualité basse, moyenne et haute. |

## Lot proposé pour validation

### 1. Ouverture et accueil

Créer une scène d’aperçu `Assets/LOOMA/Scenes/App/LOOMA_App_StonyPreview_v3.unity` et des composants dédiés sous `Assets/LOOMA/Scripts/UI/`, dont `LoomaSplashV3.cs`. Les nouveaux éléments visuels iront sous `Assets/LOOMA/Visuals/StonyStudio_v3/`. Le logo Stony AI Production reste inchangé. L’ouverture conserve ses couleurs de marque et l’accueil reprend l’émeraude, la turquoise et l’or de Stony. Les boutons, textes et gestes existants restent utilisables.

### 2. Personnage témoin

Créer `Tools/Blender/Source/CHR_11_Stony_v3.blend`, un FBX et ses textures versionnés sous `Assets/LOOMA/Resources/Characters/Models/V3/` et `Assets/LOOMA/Visuals/StonyStudio_v3/`. Ajouter un affichage de prévisualisation dans `Assets/LOOMA/Scripts/Characters/`. Le portrait de Stony guide le visage, la veste, le pantalon, les chaussures et le pendentif. Le rendu garde un ombrage doux et des contours fins. Le squelette et les clips seront contrôlés sur les poses de repos, salut et victoire.

### 3. Animal témoin et niveau Stony 01

Créer `Tools/Blender/Source/Stony_Frog_v3.blend`, ses exports sous `Assets/LOOMA/Visuals/Stony01_v3/` et un composant `Assets/LOOMA/Scripts/Visuals/LoomaStonyPreviewV3.cs`. Créer une copie de la scène `Stony_01_TheGreenEntrance_v3.unity`. La grenouille gardera ses interactions. Son échelle, son contraste et son animation seront vérifiés en vue de jeu et en gros plan. La lumière et l’eau resteront cohérentes avec la vitrine v2.

## Vérification et livraison proposées

- Capturer l’ouverture, l’accueil, Stony de face et de trois quarts, puis la grenouille et le niveau avant et après à cadrage comparable.
- Vérifier les maillages, les normales, les textures, les déformations et le rendu dans Unity. Contrôler l’interface en portrait et les interactions à plusieurs niveaux de qualité.
- Consigner les changements réalisés dans `docs/LOOMA_VISUAL_CHANGELOG.md` et publier le travail sur une branche dédiée pour revue. Les assets approuvés et les scènes actuelles resteront intacts.
- Montrer ce lot avant toute extension aux autres personnages, espèces ou mondes. Les performances sur appareils physiques resteront à confirmer si aucun téléphone de test n’est disponible.

Le jeu reste gratuit, sans publicité ni achat. Aucun nouveau morceau de musique ne sera créé.
