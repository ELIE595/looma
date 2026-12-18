# Studio Stony v3

## Contenu de la vitrine

- Ouverture Stony AI Production avec un modèle 3D biseauté du logo d’origine, un fond dégradé et des anneaux animés. Le rendu 3D s’arrête après l’ouverture.
- Accueil LOOMA avec un diorama Stony créé dans Blender. Deux rendus sont utilisés selon l’orientation. La carte interactive, les commandes et les textes existants restent disponibles.
- Personnage témoin Stony, code `CHR_11`, remodelé d’après le portrait existant. Le modèle possède un squelette et les animations `Idle`, `Wave` et `Cheer`.
- Grenouille de Stony 01 avec corps, yeux, pattes et mouchetures redessinés. Le comportement de saut, de plongée et de réaction reste celui de `LoomaFrog`.

La vitrine utilise les scènes `LOOMA_App_StonyPreview_v3` et `Stony_01_TheGreenEntrance_v3`. Les scènes de production et les anciens modèles restent disponibles.

## Ouvrir la vitrine dans Unity

Dans le menu **LOOMA → Studio Stony v3 → Ouvrir l’accueil**, puis lancer **Play**. Le bouton Jouer ouvre Stony 01 v3 lorsque ce niveau est accessible. Le menu **Ouvrir Stony 01** permet aussi de tester directement le niveau dans l’éditeur.

Si les scènes ou les matériaux n’ont pas encore été créés, utiliser **Créer ou actualiser la vitrine** dans ce même menu. Cette commande crée les assets de la vitrine et ajoute ses scènes à la fin de la liste de build. L’accueil de production reste la première scène.

## Sources et exports

Les fichiers Blender modifiables se trouvent dans `Tools/Blender/Source/`. Le script `Tools/Blender/looma_studio_stony_v3.py` recrée les sources et les exports. Il accepte `--part character`, `--part frog` ou `--part home` après le séparateur `--`, ainsi que `--root` suivi du chemin du projet.

Les FBX sont simplifiés à l’export pour la vitrine mobile. Les sources gardent davantage de détails. Les matériaux utilisent de petites textures répétées et les textures Android sont configurées en ASTC 6×6.

Le script `Tools/Blender/looma_studio_logo_v3.py` crée le logo 3D à partir de `Logo_v3.png`. Le script `Tools/Blender/looma_studio_fbx_check_v3.py` réimporte les FBX pour vérifier les maillages et les poids du personnage. Les contrôles Unity sont accessibles par `Looma.EditorTools.LoomaStudioV3Checks.CheckAll` en mode batch avec rendu graphique.

## Vues de contrôle

- [Personnage dans Unity](captures/stony_v3/unity_stony_quarter_v3.png)
- [Logo 3D dans Unity](captures/stony_v3/unity_logo_v3.png)
- [Grenouille dans Unity](captures/stony_v3/unity_frog_quarter_v3.png)
- [Stony 01 dans Unity](captures/stony_v3/unity_stony01_portrait_v3.png)
- [Décor 3D de l’accueil](../Assets/LOOMA/Resources/StudioStonyV3/HomePortrait_v3.png)
- [Référence de Stony 01 avant la vitrine](captures/stony01_audit_v2_avant_portrait.png)

À la réimportation, le personnage compte 39 547 triangles, 22 maillages, un squelette et aucun sommet sans poids. La grenouille compte 11 665 triangles. Ces chiffres décrivent les FBX exportés.

## Portée et limites

La vitrine reste en revue artistique. Seuls Stony et la grenouille sont concernés par ce remodelage. Les autres personnages, espèces et mondes restent inchangés.

Le décor d’accueil est rendu depuis une scène 3D Blender et affiché comme fond dans Unity. Les animations de caméra légère et de l’ouverture sont pilotées par l’interface. La scène de niveau reste interactive en 3D.

Les 60 images par seconde et la consommation mémoire doivent encore être mesurées sur des téléphones Android et iPhone physiques. Aucune musique n’a été créée.
