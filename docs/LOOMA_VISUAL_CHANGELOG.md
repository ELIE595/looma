# LOOMA — journal des changements visuels

## 2026-12-15 — Carnet de découverte (v0.2.3)

- **Quoi :** ajout d'un carnet consultable pendant l'exploration, avec progression et fiches des espèces déjà découvertes.
- **Pourquoi :** permettre de relire les découvertes sans quitter le niveau, tout en gardant les espèces inconnues masquées.
- **Statut :** interface générée par code ; le carnet bloque les gestes du diorama tant qu'il est ouvert.
- **Fichiers :** `Assets/LOOMA/Scripts/UI/LoomaHud.cs`, `Assets/LOOMA/Scripts/Input/LoomaGestures.cs`,
  `Assets/LOOMA/Scripts/Gameplay/LoomaLoc.cs`.

## 2026-12-15 — Accueil et interface d'exploration (v0.2.0)

- **Quoi :** nouvel accueil en surimpression du diorama, hiérarchie visuelle revue, progression du carnet plus lisible,
  commandes FR/EN/ES et son, et fiche d'espèce refermable.
- **Pourquoi :** rendre l'entrée dans le niveau plus claire et soignée, tout en gardant visibles les formes procédurales
  provisoires et les gestes qui font le cœur du prototype.
- **Statut :** interface et effets construits par le code ; les modèles et visuels du monde restent des placeholders,
  sans nouvel asset d'art ajouté ni validation de l'Art Bible.
- **Fichiers :** `Assets/LOOMA/Scripts/UI/LoomaSplash.cs`, `Assets/LOOMA/Scripts/UI/LoomaHud.cs`,
  `Assets/LOOMA/Scripts/Gameplay/LoomaLoc.cs`, `Assets/LOOMA/Scripts/Audio/LoomaAudio.cs`.

## 2026-12-15 — Cohérence du diorama Stony (v0.2.1)

- **Quoi :** palette d'eau unifiée, reflets plus doux et écume de rive resserrée ; brume plus proche et étalonnage
  moins saturé pour préserver les nuances naturelles du décor.
- **Pourquoi :** mieux détacher le ruisseau de la végétation et clarifier les formes sans alourdir le rendu mobile.
- **Statut :** réglages procéduraux uniquement, toujours provisoires ; aucun nouveau modèle ou visuel d'art ajouté.
- **Fichiers :** `Assets/LOOMA/Scripts/Core/LoomaPalette.cs`, `Assets/LOOMA/Scripts/Core/LoomaLevel.cs`,
  `Assets/LOOMA/Shaders/LoomaWater.shader`.

## 2026-12-15 — Détails des espèces et des roseaux (v0.2.2)

- **Quoi :** nervures fines sur les ailes procédurales des libellules et papillons ; massettes des roseaux légèrement
  effilées et nuancées.
- **Pourquoi :** renforcer la lecture des petites silhouettes et leur contraste avec le décor sans nouveau modèle.
- **Statut :** détails de maillage générés par code, toujours provisoires ; aucune dépendance ou instance de rendu ajoutée.
- **Fichiers :** `Assets/LOOMA/Scripts/Creatures/LoomaCreatureMeshes.cs`,
  `Assets/LOOMA/Scripts/World/LoomaReed.cs`.

## 2026-12-09 — Prototype jouable Stony 01 « The Green Entrance » (v0.1.0)

- **Quoi :** premier niveau jouable, entièrement construit par le code (aucun modèle 3D importé).
- **Pourquoi :** tester les gestes sur l'eau (ondulation, vague, courant) et la boucle de découverte des espèces sur téléphone.
- **Statut :** visuels **provisoires**, non soumis à validation. Ils ne remplacent ni ne modifient aucune référence de l'Art Bible.
- **Cohérence avec la direction artistique v1.0 :** palette Stony (émeraude, turquoise, mousse, pierre, soleil chaud),
  diorama miniature à falaises, eau turquoise transparente, végétation variée, éclairage doux à contre-jour, caméra rapprochée.
- **Fichiers :** `Assets/LOOMA/Scripts/Core/LoomaPalette.cs` (couleurs), `Assets/LOOMA/Shaders/*` (eau, végétation),
  `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs` (décor), `Assets/LOOMA/Scripts/Creatures/LoomaCreatureMeshes.cs` (animaux).
- **Espèces présentes :** grenouille verte, vairon, truite fario, libellule, papillon citron, escargot.
- **À faire avant validation :** recaler la palette et les proportions sur les planches approuvées ; remplacer les placeholders par les modèles Blender / artiste 3D.
