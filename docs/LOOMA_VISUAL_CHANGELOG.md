# LOOMA — journal des changements visuels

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

## 2026-12-09 — Décor réaliste Stony 01 (branche `decor-realiste`, phases 1 à 3)

- **Quoi :** le décor du niveau passe de formes procédurales à des éléments scannés et texturés.
  - *Phase 1 :* 31 variantes Poly Haven (CC0) allégées dans Blender pour mobile : 13 rochers moussus, 2 souches,
    un tronc mort, 4 fougères, 9 arbustes, mousse (et un bloc de racines non placé). LOD1 ≈ 25 % des triangles.
  - *Phase 2 :* 5 arbres de l'Art Bible fabriqués dans Blender (`tools/make_trees.py`) : chêne, saule pleureur,
    bouleau, aulne, jeune arbre. Branches scriptées, écorces scannées CC0, feuilles recomposées à partir de feuilles
    scannées (alpha découpé), saule en brins pendants. LOD0 1 500 à 6 300 triangles, LOD1 400 à 1 900.
  - *Phase 3 :* sol texturé (shader `LOOMA/Terrain`) : herbe, terre forestière, mousse, galets du lit de la rivière,
    vase de berge, mélangés par hauteur en projection monde ; caustiques gardées sous l'eau. Herbe procédurale réduite.
- **Pourquoi :** demande d'Elie (« écosystème beaucoup plus réaliste, arbres beaux et bien réels »), option choisie
  « Blender + vraies textures », puis « arbres + sol texturé » après validation de la phase 1.
- **Placement écologique :** rochers moussus et souches près de l'eau, fougères à l'ombre, saules et aulnes au bord
  de l'eau, chênes sur les hauteurs, bouleaux en lisière, terre sous les houppiers, galets au fond, vase sur la berge.
  Le premier plan de la caméra reste dégagé. Le décor procédural reste en secours si un asset manque.
- **Budget mobile :** 176 objets nature ; scène ≈ 321 000 triangles dans le pire cas (tout en LOD0), moins en jeu
  car les arbres éloignés passent en LOD1. Mesure de rendu indicative sur le PC d'Elie (Intel HD 520, réglages
  « Mobile », 1280 × 720, rendu seul) : décor d'origine 14,7 ms (≈ 68 img/s), décor réaliste 18,8 ms (≈ 53 img/s).
- **Statut :** **provisoire — non approuvé.** Les phases 1 et 2 ont été montrées à Elie (phase 1 validée pour continuer).
  Aucune référence de l'Art Bible n'est remplacée. Les animaux et nénuphars restent les placeholders procéduraux.
- **Fichiers :** `Assets/LOOMA/Art/Nature/*`, `Assets/LOOMA/Art/Trees/*`, `Assets/LOOMA/Art/Ground/*`,
  `Assets/LOOMA/Art/Materials/*`, `Assets/LOOMA/Art/LOOMA_ASSET_MANIFEST.json`, `Assets/LOOMA/Shaders/LoomaTerrain.shader`,
  `Assets/LOOMA/Shaders/LoomaStylizedLit.shader` (texture + découpe alpha + instancing), `Assets/LOOMA/Scripts/World/LoomaNatureAssets.cs`,
  `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs`, `Assets/LOOMA/Editor/LoomaNatureImporter.cs`, `Assets/LOOMA/Editor/LoomaCapture.cs`.
- **Captures :** `docs/captures/phase1_decor_stony01.png`, `phase2_arbres_planche.png`, `phase2_arbres_ensemble.png`,
  `phase3_sol_jeu.png`, `phase3_sol_ensemble.png`.
- **À revoir :** contraste entre décor réaliste et animaux/nénuphars stylisés ; feuilles de chêne non lobées (feuilles
  scannées génériques) ; mesure des fps sur un vrai téléphone Android et iPhone.
