# Tester LOOMA sur iPhone gratuitement (navigateur Safari)

Sans Mac et sans payer, on peut jouer à une **version navigateur** de LOOMA (Unity WebGL) sur l'iPhone.
Ce n'est pas encore l'app de l'App Store : c'est le même jeu, ouvert dans Safari.
Elle sert à vérifier les niveaux, les animaux et les sensations au toucher.

## Ce qu'il faut

- Un iPhone avec iOS 15 ou plus récent (Safari gère WebGL 2).
- Le Wi-Fi : la première ouverture télécharge environ 40 à 60 Mo.
- Le lien de la version test. Claude le fournit : la version est publiée en pré-version sur GitHub, puis mise en ligne en privé.

## Jouer en 5 étapes

1. Ouvrir le lien dans **Safari** (pas dans l'aperçu d'une autre app).
2. Attendre la barre de chargement LOOMA, environ 20 s à 1 min la première fois.
3. **Tenir le téléphone à la verticale** (le jeu se joue en portrait).
4. L'écran **Test** s'affiche. Toucher un niveau (Stony 01 à 04) : ils sont tous ouverts dans la version test.
   - « Mode 30 i/s » : à garder sur OUI pour un iPhone ancien.
   - « Réinitialiser la progression » : repartir de zéro.
5. Pour revenir à la liste des niveaux, toucher le petit bouton **Test** en haut à droite.

Astuce plein écran : dans Safari, bouton Partager → **Sur l'écran d'accueil**.
LOOMA s'ouvre alors comme une app, sans la barre d'adresse.

## Limites connues de la version navigateur

- **Mémoire** : Safari ferme l'onglet si le jeu dépasse environ 1 Go. La version test est réglée en qualité basse,
  avec la moitié des animaux d'ambiance et 30 images par seconde.
  Si l'onglet se recharge tout seul, fermer les autres onglets et réessayer.
- **Musiques** : seuls le thème principal et celui de Stony sont inclus, pour alléger le téléchargement.
  Le son démarre au premier toucher, car l'iPhone l'impose.
- **Vibrations** : non disponibles dans Safari.
- **Sauvegarde** : la progression est gardée dans Safari. Effacer les données de Safari l'efface aussi.
- Les performances sont un peu moins bonnes que dans la future app.

Pour la vraie app iPhone (TestFlight), voir [IPHONE_SANS_MAC.md](IPHONE_SANS_MAC.md). Elle demande le compte Apple Developer à 99 $/an.

## Reconstruire la version navigateur (Claude ou Elie)

Il faut le module **WebGL Build Support** de Unity 6000.3.30f1. Ensuite :

- Menu **LOOMA → Version test → Construire pour iPhone (navigateur Safari, WebGL)** ;
- ou, en ligne de commande : `Unity.exe -batchmode -quit -projectPath LOOMA -buildTarget WebGL -executeMethod Looma.EditorTools.LoomaBuild.WebGL -loomaOut Builds/WebGL_test`.

Réglages appliqués par ce menu :
- compression Gzip avec « Decompression Fallback » ;
- pas de cache de données ;
- textures ASTC, lisibles par l'iPhone ;
- mémoire maximale de 1 Go ;
- modèle de page `Assets/WebGLTemplates/LOOMA` : plein écran, jeu en portrait, message « tiens ton téléphone à la verticale » si le téléphone est couché.

Pour l'essayer sur le PC : servir le dossier avec un petit serveur web, par exemple `python -m http.server` lancé dans le dossier, puis ouvrir http://localhost:8000. Un double-clic sur index.html ne suffit pas.
