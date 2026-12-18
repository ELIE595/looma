# Stony 01, vitrine visuelle v2

Cette vitrine présente une variante de **The Green Entrance** dans Unity 6.3 et URP. La scène d’origine, les modèles existants et la liste des scènes de production restent inchangés. La variante attend la validation d’Elie.

## Voir le résultat

Dans Unity, ouvrir **LOOMA > Stony 01 > Ouvrir la vitrine visuelle v2**, puis lancer le mode Jeu. La caméra, le zoom, les gestes et la découverte des espèces utilisent les systèmes existants. Le composant `LoomaStonyVisualsV2` porte le profil visuel et propose les qualités Auto, Bas, Moyen et Haut dans l’inspecteur.

## Comparaison

Les captures suivantes proviennent de Unity, en portrait 540 × 1168. Les deux versions utilisent la même caméra, la même graine et le même zoom. Les captures de comparaison montrent la caméra seule, sans l’interface.

| Vue | Avant | Vitrine v2 |
|---|---|---|
| Portrait | [Capture avant](captures/stony01_v2_avant_portrait.png) | [Capture après](captures/stony01_v2_apres_portrait.png) |
| Zoom | [Capture avant](captures/stony01_v2_avant_detail.png) | [Capture après](captures/stony01_v2_apres_detail.png) |

[Comparaison côte à côte](captures/stony01_v2_comparaison.png)

## Rendu et cohérence

- La lumière chaude et l’ambiance du ciel renforcent la palette émeraude, turquoise, mousse, pierre et or de Stony. Le ciel animé et la brume de hauteur restent propres à la vitrine.
- Le sol reçoit des variations de mousse et de terre humide. Des roches de rive utilisent les modèles texturés déjà présents, avec des matériaux copiés et légèrement teintés.
- L’eau conserve sa simulation interactive. Le shader ajoute une écume de rive, des rides fines et un reflet solaire plus discret. La qualité Haut active la réfraction à partir de la texture opaque URP.
- Les fougères, feuilles de rive et herbes utilisent des maillages dédiés et le vent du jeu. Le mode Jeu soumet les plantes par lots instanciés lorsque la plateforme le permet.
- Les nénuphars, la grenouille, l’escargot et la libellule reçoivent de nouveaux maillages. Leurs composants de comportement restent en place.
- Le profil URP associe tonemapping Neutral, LUT Stony, étalonnage, vignette légère et bloom. La profondeur de champ apparaît progressivement au zoom rapproché en qualité Haut.

## Qualité et limites

Le réglage Auto choisit un niveau initial selon la plateforme et la mémoire disponible. Sur mobile, il peut réduire la densité et les effets après plusieurs secondes sous 48 images/s, puis remonter après une période stable. Bas réduit les plantes et désactive le bloom, la réfraction et la profondeur de champ. Moyen ajoute des plantes et un bloom modéré. Haut ajoute la densité maximale, la réfraction et la profondeur de champ rapprochée. Le profil Web allégé conserve la réfraction désactivée.

Le test en mode Jeu couvre les trois niveaux et l’instanciation. Les 60 images/s sur Android et iPhone restent un objectif à mesurer sur appareils. Les réglages de compression ASTC des textures existantes, les profils des autres mondes, les 23 personnages et l’interface n’ont pas été modifiés pendant cette étape.

Le comptage de contrôle dans l’éditeur donne 405 835 triangles avant et 509 430 après, avec les LOD les plus détaillés et les plantes représentées par des objets. Ces valeurs sont un maximum géométrique de la scène de capture. Elles ne mesurent pas les triangles réellement visibles, les appels de rendu ou les performances mobiles. Le test en mode Jeu a relevé zéro erreur de jeu et une exception d’indexation du moteur de recherche de l’éditeur Unity.

## Fichiers et contrôle

La scène `Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance_v2.unity` référence les nouveaux assets de `Assets/LOOMA/Visuals/Stony01_v2/`. Les scripts se trouvent dans `Assets/LOOMA/Scripts/Visuals/` et les shaders versionnés dans `Assets/LOOMA/Shaders/`.

La méthode éditeur `Looma.EditorTools.LoomaStonyV2Preview.Batch` régénère les quatre captures dans le dossier temporaire du système. Elle accepte `-loomaOutDir <dossier>` pour choisir le dossier de sortie. La méthode `CaptureAndSmoke` ajoute le test en mode Jeu et s’utilise en mode batch. Le menu d’ouverture de la vitrine ne modifie aucun asset.

La prochaine étape proposée reste la validation de cette vitrine. Les personnages et les autres mondes attendent un accord distinct.
