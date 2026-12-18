# LOOMA — reliefs, villes et parcours des univers

**Statut** `concept_review` — études à valider avant intégration dans Unity.

Cette proposition conserve les 11 univers, leurs six niveaux, leurs missions et leurs espèces. Elle donne à chaque univers une silhouette, un type de lieu et une progression visuelle reconnaissables. Les études Blender illustrent deux directions. Elles ne représentent pas des captures du jeu.

## Ce que montre l’audit

Les 66 fichiers de niveaux déclarent cinq signatures distinctes pour l’ensemble `streamPath`, `poolCenter`, `poolRadii` et `waterRect`. La signature la plus fréquente apparaît dans 30 niveaux. Les paramètres de caméra se répètent également. Le relevé complet se trouve dans `docs/audits/world_shapes_v1.json` et se vérifie avec `python Tools/Design/audit_world_shapes_v1.py --check`.

Ce comptage porte sur les données déclarées. Les palettes, les espèces, les missions et certains décors changent déjà. `LoomaEnvironmentBuilder` propose notamment des ruines, des racines, des îlots et des conifères. La carte possède aussi des villages. En revanche, `LoomaTerrainShape` construit les niveaux sur une même emprise carrée de 26 unités de côté, avec un relief de base commun. Ajouter uniquement des objets sur ce sol laisserait beaucoup de silhouettes et de parcours semblables.

Le relief, la forme de l’eau et les repères doivent donc évoluer ensemble. La caméra, les surfaces sur lesquelles on touche et la simulation d’eau devront suivre la même géométrie. Les niveaux actuels restent la référence tant que les vitrines ne sont pas validées.

## Deux études à valider

### Frozen Highlands 01 — Highland Spring

![Étude de la source alpine](design/expansion_v1/frozen_highlands_01_etude_v1.png)

Une chaîne de sommets enneigés encadre une source turquoise. Les crêtes, les parois rocheuses et les groupes de conifères donnent une silhouette alpine. Une rivière descend vers une mare visible au premier plan. Le sentier de rive et les touches de neige servent de repères.

La mission existante consiste à faire couler l’eau de la source glacée pour observer l’omble et le cincle. La vitrine proposée garde cette mission. L’eau et les animaux doivent rester visibles depuis la caméra de jeu en portrait, même quand le joueur touche une zone située au pied de la montagne. Les sommets éloignés peuvent rester hors de la zone interactive.

### The Forgotten Waters 02 — Water Wheels

![Étude de la cité des canaux](design/expansion_v1/forgotten_waters_02_etude_v1.png)

Une petite cité ancienne de pierre et de cuivre domine trois canaux. Trois roues, deux ponts et une galerie d’arcades organisent la lecture du lieu. Le pavillon central sert de repère à distance. La végétation et les traces d’usure pourront renforcer l’ancienneté lors de l’intégration.

La mission existante consiste à guider l’eau vers les roues pour faire apparaître la bergeronnette. La proposition garde les trois roues du document de conception. L’étude montre leur disposition à l’arrêt. La première pourrait s’animer lorsque l’eau l’atteint. Les deux autres resteraient lisibles et accessibles. L’animation et la répartition réelle de l’eau demandent une vérification dans Unity.

## Identité proposée des 11 univers

Les séquences ci-dessous suivent les titres existants. Les formes de terrain, lieux et interactions visuelles sont des propositions. Les objectifs et les espèces de chaque fichier de niveau restent la référence.

| Univers | Silhouette et lieux proposés | Parcours visuel des niveaux 01 à 06 |
| --- | --- | --- |
| Stony | Vallée émeraude, berges rocheuses et terrasses de mousse. Une grande cascade et une grotte cristalline marquent le fond de vallée. | Portail végétal → rivière sinueuse → mare encaissée → racines en arche → falaise et cascade → grotte lumineuse. |
| Dimerss | Jardin de sakuras en terrasses, ponts laqués et pavillons de thé. Des lignes de rive courbes cadrent les pétales et les koïs. | Portail de pétales → pont rouge → marais de lotus → quartier de thé → chutes de lucioles → sommet fleuri. |
| Amberfen | Tourbière dorée, souches monumentales et passerelles sur pilotis. Les chenaux et la tourbe dessinent un réseau de passages. | Porte d’ambre → mare à souche → labyrinthe de roseaux → canaux dégagés → bog à fossiles → cœur d’ambre. |
| Coral Kingdom | Barrières de corail en arc, lagons ouverts et prairies sous-marines. Les massifs gardent des passages lumineux pour la faune. | Entrée du lagon → jardin de corail → baie des tortues → prairie d’hippocampes → chenal des raies → récif couronné. |
| Deep Blue | Relief sous-marin vertical, grandes masses d’eau et gradation du bleu solaire vers l’indigo. Les silhouettes restent lisibles dans la profondeur. | Large → ballet du couchant → mur bleu → zone crépusculaire → abîme nocturne → amphithéâtre du chant des baleines. |
| Forgotten Waters | Cité antique en ruines, ponts et canaux, puis temples et salles creusés dans la pierre. Cuivre patiné, mousse et eau turquoise relient les lieux. | Porte silencieuse → roues à eau → temple englouti → bibliothèque inondée → grotte sombre → salle du Gardien. |
| Frozen Highlands | Sommets crénelés, moraines, lacs glaciaires et corniches de neige. Les routes restent sur des rives dégagées. | Source alpine → lac des ombles → seuil des saumons → cascade gelée → prairie des rennes → lac sous les aurores. |
| Mangrove World | Racines sur pilotis, vasières en îlots et canaux de marée. Des trouées dans la canopée indiquent les zones d’observation. | Porte de racines → tambours de vase → lagon rose → prairie de marée → voûte de racines → marée lunaire. |
| Moonlit Lake | Lac nocturne en cuvette, saules retombants, berges de galets et barrages de bois. Les reflets dessinent les repères du crépuscule. | Rive argentée → crique aux lucioles → barrage de castors → bosquet de saules → profondeurs lanternes → miroir de minuit. |
| Skyfall Springs | Falaises suspendues, îlots à différentes altitudes et cascades aériennes. Des arches minérales séparent les espaces accessibles du lointain. | Prairie de nuages → sources montantes → falaises des bouquetins → îles flottantes → brume arc-en-ciel → source céleste. |
| Wild Jungle | Vallée tropicale étagée, arbres à contreforts et rivière couleur thé. Les trouées de lumière révèlent les passages sous la canopée. | Porte de jungle → rivière de thé → lagon de nénuphars → chutes aux broméliacées → ruisseau de canopée → forêt inondée. |

## Parcours de production

1. Faire valider les deux études. Confirmer la silhouette, les repères et la place de la mission avant de construire les scènes.
2. Après validation, produire deux scènes de prévisualisation Unity indépendantes. Comparer chacune à son niveau actuel en portrait, avec les mêmes gestes et la même mission.
3. Faire valider les scènes jouables et mesurer les performances sur appareil. Corriger la caméra, l’eau, les collisions et la lisibilité avant toute diffusion.
4. Soumettre ensuite un lot de mondes à la fois. Adapter les six niveaux de chaque univers autour de repères différents, en conservant les identifiants, déblocages et espèces. Chaque lot demande sa propre validation.

## Fichiers prévus pour les deux scènes Unity

Cette liste décrit le périmètre proposé. Aucun de ces fichiers de production n’a été modifié dans cette étude.

| Fichiers | Rôle prévu |
| --- | --- |
| `Assets/LOOMA/Scripts/Core/LoomaTerrainShape.cs` et nouveau `LoomaLandformProfile.cs` | Ajouter un profil de relief optionnel et versionné. Garder le calcul actuel pour les niveaux sans profil. Partager la hauteur entre rendu et interactions. |
| `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs`, nouveaux `LoomaMountainKit.cs` et `LoomaCanalCityKit.cs` | Charger les repères propres aux vitrines. Réutiliser les matières, silhouettes et palettes de l’Art Bible. |
| `Assets/LOOMA/Scripts/Core/LoomaLevel.cs`, `LoomaLayout.cs`, `Assets/LOOMA/Scripts/Water/LoomaFlow.cs` | Relier les profils aux scènes pilotes et vérifier que les zones d’eau, les gestes et les espèces restent cohérents avec le relief. |
| `Assets/LOOMA/Scripts/Camera/LoomaCameraRig.cs` | Ajuster la vue des vitrines en portrait si les tests montrent une occultation. Conserver le comportement actuel ailleurs. |
| `Assets/LOOMA/Editor/LoomaWorldExpansionV1.cs`, nouvelles scènes `FrozenHighlands_01_HighlandSpring_Relief_v1.unity` et `ForgottenWaters_02_WaterWheels_City_v1.unity` | Générer et ouvrir les vitrines séparément. Les scènes approuvées et les assets existants restent intacts. |
| Nouveaux assets versionnés dans `Assets/LOOMA/Visuals/WorldExpansion_v1/`, manifeste et `docs/LOOMA_VISUAL_CHANGELOG.md` | Ajouter les sources et références des nouveaux éléments, puis consigner les changements. |

Les fichiers Blender de cette étude restent dans `Tools/Blender/looma_world_studies_v1.py` et les images dans `docs/design/expansion_v1/`. Pour les reproduire avec Blender 5.3, lancer `blender -b -t 4 --python-exit-code 1 -P Tools/Blender/looma_world_studies_v1.py -- --root .` depuis le projet.

## Vérifications prévues

- À 390 × 844, conserver une zone de toucher visible pour la mission et les espèces. Vérifier les gestes, le panoramique et les zones sûres de l’interface.
- Comparer les silhouettes des deux scènes sans couleur. Le sommet et la cité doivent rester identifiables à la taille de jeu.
- Vérifier les hauteurs de toucher, les bords d’eau, les collisions et l’absence de blocage de caméra. Tester la progression et les sauvegardes existantes.
- Mesurer le temps CPU et GPU sur Android et iPhone de référence. La cible de 60 images par seconde correspond à environ 16,7 ms par image. Prévoir des niveaux de détail, l’instanciation et des réglages adaptés aux appareils. Les études Blender ne permettent pas de conclure sur les performances mobiles.
- Conserver la gratuité, les textes localisés et la musique fournie par l’équipe. Si une nouvelle consigne apparaît, prévoir sa traduction en français, anglais et espagnol.
