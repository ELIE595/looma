# Espace admin et serveur de contenu LOOMA (préparé, pas encore en ligne)

L'espace admin envoie des changements directement dans le jeu installé, sans republier sur l'App Store ou Google Play.

## Ce qu'on peut changer depuis l'espace admin

- **Niveaux** (les 66) : titres, consignes et textes de fin en FR/EN/ES, couleurs (eau, herbe, soleil, ciel, brume, lumière), nombre d'animaux d'ambiance, et le JSON complet pour le reste.
  Avant de publier, le serveur vérifie le niveau : la scène ne doit pas changer, il faut les 3 langues, et pas plus de 160 animaux (ou le nombre d'origine s'il est plus grand) pour garder la fluidité sur téléphone.
- **Musiques et jingles** : remplacer un fichier mp3, ogg ou wav (25 Mo au plus). Les musiques sont fournies par l'équipe.
- **Retour en arrière** : un bouton remet un niveau ou une musique à la version de l'application. Chaque ancienne version est aussi gardée dans `content/_versions/`.
- **Historique** : la liste de toutes les publications, avec leur note.

Ce qu'on ne peut pas changer à distance : ajouter une nouvelle scène, un nouvel animal en 3D ou du code. Ces changements demandent une nouvelle version sur les stores.

## Essayer sur le PC (gratuit, rien n'est mis en ligne)

```powershell
$env:LOOMA_ADMIN_TOKEN = "choisis-un-mot-de-passe-long"
python tools/content-server/server.py
```

Ensuite, ouvre http://localhost:8780/admin et tape le même mot de passe en haut de la page.
Si `LOOMA_ADMIN_TOKEN` n'est pas défini, le serveur démarre en lecture seule : le jeu peut lire le contenu, mais personne ne peut publier.

## Côté jeu

`Assets/LOOMA/Scripts/Core/LoomaContentSync.cs` s'exécute au lancement de l'application :

1. Il lit `{serveur}/content/manifest.json`.
2. Il télécharge les fichiers qui ont changé (vérifiés par empreinte SHA-256) dans le dossier `LoomaContent/` de l'appareil. C'est là que le jeu lit déjà les niveaux et les musiques de remplacement.
3. Il supprime les fichiers que l'admin a remis à l'original.

Sans réseau, le jeu continue avec ce qu'il a déjà. Si un fichier n'arrive pas, la synchronisation recommence au lancement suivant.
**Tant que `DefaultServer` est vide, rien n'est téléchargé.** Il faut y mettre l'adresse du serveur une fois en ligne.

Testé le 10/12/2026 en local : publication d'un titre modifié et d'une musique, puis synchronisation depuis Unity.
Résultat : 2 fichiers reçus, le jeu affiche le nouveau titre et la musique remplacée est trouvée. Au 2e lancement, rien n'est retéléchargé.

## Mise en ligne (à décider, rien n'est fait)

Le serveur a besoin d'un hébergement Python toujours allumé, avec HTTPS. Exemples d'offres gratuites ou très peu chères : Render, Railway, Fly.io, un petit VPS.
**Aucun compte n'a été créé et rien n'a été déployé** : c'est à valider avec l'équipe. Une fois en ligne :

1. Choisir un mot de passe admin long et le mettre dans `LOOMA_ADMIN_TOKEN` sur l'hébergement. Il ne va jamais dans le code.
2. Prévoir un disque persistant pour `LOOMA_CONTENT_DIR`.
3. Mettre l'adresse HTTPS dans `LoomaContentSync.DefaultServer`, puis faire une nouvelle version du jeu. C'est la dernière fois qu'il faut passer par les stores pour ce type de changement.
