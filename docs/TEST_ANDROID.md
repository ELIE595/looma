# Tester LOOMA sur un téléphone Android

## Le plus simple : installer l'APK de test (sans câble, sans Unity)

Une version test toute prête, `LOOMA_test_v0.x.apk`, est publiée dans les pré-versions (Releases) du dépôt GitHub.
Elle contient l'écran **Test**, qui permet d'ouvrir n'importe quel niveau, de voir les images par seconde et de remettre la progression à zéro.

1. **Sur le téléphone**, ouvrir le lien de l'APK (fourni par Claude) et toucher **Télécharger**.
2. Ouvrir le fichier téléchargé (notification « Téléchargement terminé », ou appli **Fichiers → Téléchargements**).
3. Si Android affiche « Pour votre sécurité, l'installation d'applis inconnues est bloquée » : toucher **Paramètres**,
   activer **Autoriser depuis cette source**, puis revenir en arrière.
4. Toucher **Installer**. Si Google Play Protect prévient que l'app est inconnue, toucher **Installer quand même** :
   c'est normal pour une version test qui ne vient pas du Play Store.
5. Ouvrir **LOOMA**, tenir le téléphone à la verticale (le jeu se joue en portrait) et choisir un niveau dans l'écran Test.

Pour une nouvelle version, installer le nouvel APK par-dessus : la progression est gardée.
Téléphone requis : Android 7.1 ou plus récent, processeur 64 bits (tous les téléphones récents).

---

## Pour les développeurs : compiler et lancer depuis Unity (câble USB)

Prérequis : Unity 6.3 LTS avec le module **Android Build Support** (OpenJDK + Android SDK & NDK), voir [INSTALLATION.md](INSTALLATION.md).
Téléphone : Android 7.1 ou plus récent, processeur 64 bits (tous les téléphones récents).

## 1. Préparer le téléphone (une seule fois)

1. **Paramètres → À propos du téléphone** → toucher **7 fois** « Numéro de build » (ou « Version MIUI » / « Version du logiciel »).
   Le message « Vous êtes développeur » apparaît.
2. **Paramètres → Options pour les développeurs** → activer **Débogage USB**.
3. Brancher le téléphone au PC avec un câble USB **qui transfère des données** (certains câbles ne font que charger).
4. Sur le téléphone, accepter « Autoriser le débogage USB ? » (cocher « Toujours autoriser »).

## 2. Préparer Unity (une seule fois)

1. Menu **LOOMA → Appliquer les réglages mobiles (Android et iPhone)**
   (nom LOOMA, identifiant `com.stonyai.looma`, portrait, IL2CPP ARM64).
2. Menu **File → Build Profiles** → choisir **Android** → **Switch Platform** (quelques minutes la première fois).
3. Vérifier que la scène `Stony_01_TheGreenEntrance` est cochée dans la liste des scènes.

## 3. Lancer sur le téléphone

1. Dans **Build Profiles → Android**, champ **Run Device** : choisir le téléphone (bouton **Refresh** s'il n'apparaît pas).
2. Cliquer **Build And Run**, choisir un dossier `Builds` et un nom (`looma.apk`).
3. Attendre : la première compilation IL2CPP prend **15 à 30 minutes** sur le PC d'Elie, ensuite c'est plus rapide.
4. Le jeu s'ouvre tout seul sur le téléphone.

Pour réinstaller plus tard sans recompiler : copier le fichier `.apk` sur le téléphone et l'ouvrir
(autoriser « Installer des applis inconnues » si demandé).

## 4. Que tester ?

- Toucher bref, appui long, glisser : l'eau réagit-elle bien sous le doigt ? Assez vite ? Assez fort ?
- Les animaux sont-ils faciles à toucher ? La fiche de découverte est-elle lisible ?
- Le compteur **fps** en bas à gauche : viser **50-60**. En dessous de 30, le noter avec le modèle du téléphone.
- Le téléphone chauffe-t-il après 5 minutes ?

## Problèmes fréquents

| Problème | Solution |
|---|---|
| Le téléphone n'apparaît pas dans Run Device | Autre câble, autre port USB, ré-accepter le débogage USB, débrancher/rebrancher. |
| « Android SDK not found » | Unity Hub → Installs → roue dentée → Add modules → Android SDK & NDK Tools. |
| Écran rose dans le jeu | Le projet n'est pas en URP : recréer avec le modèle Universal 3D. |
| Build très lent / mémoire saturée | Fermer Chrome et Blender pendant la compilation. |
