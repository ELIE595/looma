# LOOMA — prototype jouable

Jeu mobile conçu par **Elie Stone** (Stony AI CEO) et **DK Dimercia**.
Moteur : **Unity 6.3 LTS** (C#, URP). Cibles : Android et iPhone. Langues : français, anglais, espagnol.

Ce dépôt contient le **premier prototype jouable** : un niveau de l'univers **Stony**,
`01 — The Green Entrance` (la source, le premier ruisseau, le petit bassin et les premières espèces).

> ⚠️ Les visuels du prototype sont **provisoires et générés par le code** (formes simples).
> Ils servent à tester le jeu, pas à valider la direction artistique. Aucun asset n'est approuvé.
> Les modèles définitifs viendront de Blender (décors) et de l'artiste 3D (animaux), d'après l'Art Bible.

## Ce qu'on peut faire dans le prototype

| Geste | Effet |
|---|---|
| Toucher bref sur l'eau | Ondulation qui se propage et rebondit sur les berges. Les poissons s'approchent, curieux. |
| Appui long puis relâcher | Vague : plus l'appui dure, plus elle est forte. Les poissons fuient, la grenouille plonge, les nénuphars s'écartent, les roseaux plient. |
| Glisser le doigt | Courant dans la direction du doigt : feuilles, nénuphars et poissons sont emportés. |
| Glisser sur l'herbe | Les plantes s'écartent sous le doigt. |
| Toucher un animal | Découverte de l'espèce (fiche en FR / EN / ES). |
| Deux doigts | Pincer pour zoomer, glisser pour déplacer la vue, tourner les doigts pour faire pivoter la plateforme à 360° (avec élan). |
| Boutons à droite (flèches et boussole) | Tourner la vue de 45° ; toucher la boussole remet l'orientation de départ. |
| Zoomer encore au-dessus de l'eau (ou bouton « Plonger ») | Plongée : on passe sous l'eau, on regarde autour en glissant, on garde le doigt posé pour nager vers ce point, on tourne deux doigts pour pivoter, on les glisse pour se déplacer. Toucher un animal le découvre et la caméra le suit quelques secondes. Une flèche au bord de l'écran montre l'animal caché le plus proche. « Remonter » ou écarter les doigts pour revenir. |

**Objectif du niveau :** découvrir les 6 espèces (grenouille verte, vairon, truite fario, libellule, papillon citron, escargot).

Sur ordinateur : clic gauche = doigt, molette = zoom, clic droit glissé ou flèches gauche / droite = tourner à 360° ; sous l'eau, flèche haut / bas (ou W / S) = nager.

## Ouvrir le projet (Windows)

Voir [docs/INSTALLATION.md](docs/INSTALLATION.md) : installation de Unity, création du projet, première ouverture.
En résumé : créer un projet **Universal 3D** avec Unity 6.3 LTS, y copier ce dépôt, ouvrir.
Au premier lancement, le menu **LOOMA** crée la scène toute seule. Appuyer sur **Play ▶**.

- Tester sur Android (câble USB) : [docs/TEST_ANDROID.md](docs/TEST_ANDROID.md)
- Tester sur iPhone sans Mac : [docs/IPHONE_SANS_MAC.md](docs/IPHONE_SANS_MAC.md)

## Organisation du code

```
Assets/LOOMA/
  Scripts/Core/       LoomaLevel (construit le niveau), forme du terrain, palette, générateur de maillages
  Scripts/Water/      LoomaWater (simulation des vagues), LoomaFlow (courants)
  Scripts/Input/      LoomaGestures (toucher, appui long, glisser, deux doigts)
  Scripts/Camera/     LoomaCameraRig (caméra rapprochée, cadrage adapté au portrait)
  Scripts/World/      décor procédural, feuilles et nénuphars flottants, roseaux, vent
  Scripts/Creatures/  poissons, grenouille, libellules, papillons, escargot
  Scripts/Underwater/ plongée : caméra sous l'eau, herbiers, faune du fond, bulles
  Scripts/Gameplay/   découverte des espèces, textes FR/EN/ES
  Scripts/Audio/      branchement des sons (fournis par l'équipe)
  Scripts/UI/         interface du prototype
  Shaders/            eau turquoise, végétation au vent, caustiques
  Editor/             menu LOOMA (création de la scène, réglages mobiles)
  Resources/LoomaAudio/  déposer les sons ici (voir LISEZMOI.txt)
```

Tout le niveau est construit au lancement par `LoomaLevel`. La scène ne contient qu'un objet.
Pour remplacer un placeholder par un vrai modèle, on changera la ligne qui fabrique son maillage
(par exemple `LoomaCreatureMeshes.BuildFrog`) par un prefab importé de Blender.

## Performances

Conçu pour les téléphones milieu de gamme : une seule lumière avec ombres, 4 matériaux,
décor fusionné en quelques maillages, simulation de l'eau sur ~8 000 cellules.
Le compteur d'images par seconde s'affiche en bas à gauche pendant les tests.

## Prochaines étapes prévues

1. Valider le ressenti des gestes sur téléphone.
2. Remplacer les placeholders par les assets approuvés (Art Bible → Blender → Unity).
3. Serveur de contenu pour l'espace admin (mises à jour en direct sans republier sur les stores).
4. Carte du monde isométrique et les 10 autres univers.

## Format

LOOMA se joue **en portrait** (téléphone à la verticale), sur Android, iPhone et dans la version web.
Les règles de caméra et d'interface sont dans `docs/LOOMA_ART_BIBLE.md`. Dans le navigateur, le jeu utilise un profil de rendu allégé
(`Scripts/Core/LoomaWebProfile.cs`) ; les applications gardent la haute qualité.

