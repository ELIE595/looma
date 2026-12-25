# Reprendre LOOMA (pour une autre personne ou une autre IA)

Ce dossier contient tout le projet LOOMA : le code, les scènes, les données des niveaux, les sons et la documentation.
Il est mis à jour dans chaque archive `LOOMA_vX.Y.Z_code.zip` (une archive par version du jeu).

## L'essentiel en 1 minute

- **Jeu** : LOOMA, jeu mobile familial (fr / en / es) de Stony AI. On explore de petits mondes autour de l'eau, on fait des ondulations
  et des courants avec le doigt, et on découvre les animaux de chaque niveau.
- **Moteur** : Unity **6000.3.30f1**, pipeline **URP**, nouveau **Input System** (ne pas utiliser `UnityEngine.Input`).
- **Dépôt** : GitHub `ELIE595/looma`. Branche de travail : `dev`. La branche `webgl-test` est le site de test
  (https://elie595.github.io/looma/) : jeu web, espace admin `admin/`, contenu en direct `content/` (ne jamais effacer ces deux dossiers).
- **Statut artistique** : tout est provisoire (`concept_review`). Les décisions de style sont dans `docs/LOOMA_ART_BIBLE.md` ;
  chaque changement est noté dans `docs/LOOMA_VISUAL_CHANGELOG.md` (à tenir à jour).

## Où est quoi

| Dossier | Contenu |
|---|---|
| `Assets/LOOMA/Scripts/Core` | Construction d'un niveau (`LoomaLevel`), données de niveau (`LoomaLayout`), terrain, profil web, mises à jour en direct (`LoomaContentSync`) |
| `Assets/LOOMA/Scripts/Input` | Gestes à un doigt (`LoomaGestures`) : glisser = carte, toucher = ondes / animal, appui long = vague |
| `Assets/LOOMA/Scripts/Camera` | Caméra des niveaux (`LoomaCameraRig`) |
| `Assets/LOOMA/Scripts/Water` | Eau interactive (`LoomaWater`, `LoomaFlow`), cascades |
| `Assets/LOOMA/Scripts/Creatures` | Animaux (un script par espèce) et faune d'ambiance (`LoomaAmbientFauna`). Formes, matières et mouvements : `Creatures/Animals` (`LoomaAnimals`), portraits de contrôle avec `LoomaAnimalCapture` |
| `Assets/LOOMA/Scripts/Gameplay` | Découvertes (`LoomaDiscovery`), progression et sauvegarde (`LoomaProgress`), pouvoirs, missions, traductions (`LoomaLoc`) |
| `Assets/LOOMA/Scripts/UI` | Menus et carte du monde (`LoomaApp`, `LoomaAppUI`), écran de jeu (`LoomaHud`, `LoomaHudUI`), design system (`UI/Theme`) |
| `Assets/LOOMA/Resources/LoomaLevels` | Les 66 niveaux en JSON (11 univers × 6 niveaux) ; format décrit dans `docs/LOOMA_LEVEL_DATA.md` |
| `Assets/LOOMA/Scenes` | Une scène par niveau + `LOOMA_App` (première scène) |
| `Assets/LOOMA/Editor` | Outils : build (`LoomaBuild`), vérifications (`LoomaSelfTest`, `LoomaLevelAudit`) |
| `Assets/WebGLTemplates/LOOMA` | Page web du jeu (chargement, son sur iPhone) |
| `tools/content-server` | Espace admin (publie niveaux et musiques sur GitHub sans republier le jeu) |

## Ouvrir et compiler

1. Installer Unity Hub, puis Unity **6000.3.30f1** avec les modules **WebGL**, **Android** (et **iOS** si besoin).
2. Ouvrir ce dossier dans Unity Hub (« Add project from disk »). Première ouverture : 10 à 20 minutes.
3. Jouer : ouvrir `Assets/LOOMA/Scenes/App/LOOMA_App.unity` puis Play.
4. Version web (ligne de commande) :
   `Unity.exe -batchmode -quit -nographics -buildTarget WebGL -projectPath <dossier> -executeMethod Looma.EditorTools.LoomaBuild.WebGL -loomaVersion X.Y.Z -loomaOut <dossier de sortie> -logFile build.log`
   Puis copier les musiques `Assets/LOOMA/Resources/LoomaAudio/Music/*.mp3` dans `<sortie>/music/` (la version web les lit depuis le site).
5. iPhone sans Mac : voir `docs/IPHONE_SANS_MAC.md`. Android : `docs/TEST_ANDROID.md`.

## Vérifier que rien n'est cassé

- Progression : `-executeMethod Looma.EditorTools.LoomaSelfTest.Run`
- Tous les niveaux jouables jusqu'au bout (mode Play, quelques minutes) :
  `Unity.exe -batchmode -projectPath <dossier> -executeMethod Looma.EditorTools.LoomaLevelAudit.Run -auditSeeds 20 -auditOut audit.txt -logFile audit.log`
  (sans `-quit` ; ou menu LOOMA > Vérifier les niveaux). Le rapport liste, pour chaque niveau, le nombre d'animaux par espèce obligatoire,
  si le niveau se termine et si le suivant se débloque.

## Règles du projet

- Langue de travail : français. Textes du jeu en français, anglais et espagnol.
- Ne jamais écraser un asset approuvé ; documenter chaque changement ; validation humaine (Elie) avant tout changement important.
- La musique et les sons sont fournis par l'équipe : on les intègre, on n'en compose pas.
- Public familial, lisibilité sur téléphone tenu à la verticale.
