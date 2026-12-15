# Données des niveaux LOOMA

Chaque niveau est décrit par un fichier JSON : `Assets/LOOMA/Resources/LoomaLevels/<univers>_<nn>.json`
(ex. `stony_03.json`). Le jeu ne lit plus de valeurs de niveau écrites dans le code : il charge ce fichier au
lancement de la scène (`LoomaLevel.universe` + `LoomaLevel.levelNumber`).

**Mise à jour à distance (espace admin, plus tard) :** un fichier du même nom déposé dans
`<persistentDataPath>/LoomaContent/levels/` remplace celui livré avec le jeu, sans republier sur les stores.

## Contenu d'une définition

| Champ | Rôle |
|---|---|
| `id`, `universe`, `number` | identité du niveau (`stony_03`, `stony`, 3) |
| `universeName`, `title`, `completeText`, `mainDiscovery` | textes FR / EN / ES (`fr`, `en`, `es`) |
| `nextScene` | scène ouverte par « Niveau suivant » (vide = dernier niveau prêt) |
| `streamPath`, `widthStart`, `widthEnd`, `bedDepth`, `streamSpeed`, `rapids`, `fordSegment`, `fordStones` | cours d'eau |
| `poolCenter`, `poolRadii`, `poolDepth`, `waterRect`, `fallHeight`, `waterDamping` | bassin, cascade, comportement de l'eau |
| `logA`, `logB` | tronc mort (habitat de l'escargot) |
| `camTarget`, `camYaw`, `camDistance`, `panMin`, `panMax` | caméra rapprochée de départ |
| `species` | espèces à découvrir (noms : Frog, Minnow, Trout, Dragonfly, Butterfly, Snail, Kingfisher, Turtle, Salamander, Heron…) |
| `minnows`, `trout`, `dragonflies`, `butterflies`, `kingfishers`, `turtles`, `herons`, `salamanders`, `lilyPads`, `reeds`, `frog`, `baskingRocks` | population et décor animé |
| `shadedGlade` | sous-bois : canopée dense et rayons de soleil |
| `palette` | soleil, lumière ambiante, brume, fond, teinte de l'herbe, couleurs de l'eau |
| `music` | facultatif : morceau propre au niveau (nom du fichier de `Resources/LoomaAudio/Music`, sans extension, ex. `music_chemin_de_la_repentance`). Vide = thème de l'univers |

## Pour l'équipe

Les graines C# sont dans `Assets/LOOMA/Editor/LoomaLevelSeeds.cs`. Menu « LOOMA > Données > Exporter les niveaux
manquants en JSON » : écrit seulement les fichiers absents (ne remplace jamais un JSON déjà modifié).
