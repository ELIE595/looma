# Espace admin LOOMA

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

Le ser## En ligne sur GitHub (choix d'Elie, 10/12/2026)

L'espace admin est une page statique (`pages-admin/index.html`) servie par GitHub Pages à côté du jeu :
**https://elie595.github.io/looma/admin/**. Elle publie dans le dossier `content/` de la branche `webgl-test`
(un commit par publication). Le jeu lit `https://elie595.github.io/looma/content/manifest.json` au lancement.
Le serveur Python `server.py` reste utile pour essayer sur le PC.

### Pas à pas pour Elie

**1. Créer ton jeton GitHub (une seule fois, c'est toi qui le fais)**
1. Sur github.com, connecté : photo en haut à droite → *Settings* → *Developer settings* → *Personal access tokens* → *Fine-grained tokens* → *Generate new token*.
2. Nom : « LOOMA admin ». Expiration : 90 jours, par exemple.
3. *Repository access* : *Only select repositories* → **looma** seulement.
4. *Permissions* → *Repository permissions* → **Contents : Read and write**. Rien d'autre.
5. *Generate token*, puis copie le jeton (`github_pat_…`). Ne le donne à personne, ne le colle dans aucun fichier.

**2. Ouvrir l'admin (iPhone ou PC)**
1. Va sur https://elie595.github.io/looma/admin/
2. Colle le jeton dans la case en haut et appuie sur **OK**. Le haut de la page doit afficher « jeton valide : publication possible ».
   Le jeton reste seulement dans ce navigateur. Le bouton **Oublier** l'efface (à faire sur un appareil prêté).

**3. Remplacer une musique**
1. Onglet **Musiques** → sur la ligne voulue (par ex. `music_stony`), choisis le fichier (mp3, ogg ou wav, 25 Mo au plus).
2. Appuie sur **Envoyer**. Un message vert confirme la publication et sa version.
3. Pour revenir à la musique de l'application : bouton **Retirer**.

**4. Vérifier dans le jeu**
1. Attends environ une minute (le site GitHub se met à jour).
2. Ferme complètement le jeu, puis relance-le (dans Safari : recharge la page). La nouvelle musique joue.
3. L'onglet **Historique** liste chaque publication.

### Notes techniques
- Contrôles avant publication (dans la page) : 3 langues, scène inchangée, limite d'animaux, fichiers de 25 Mo au plus.
- `build_pages_admin.py <dossier du site>` installe la page et les niveaux d'origine (`admin/base/`). **Il ne touche jamais `content/`.**
  Avant de pousser une nouvelle version web sur `webgl-test` : `git pull` d'abord (l'admin y ajoute des commits), puis ne supprimer ni `content/` ni `admin/`.
- `test_mock_github.py` imite l'API GitHub pour tester la page sans vrai jeton (jeton de test : `test-token`).
  Testé le 10/12/2026 : refus sans jeton et avec un faux jeton, refus d'un titre sans espagnol, publication d'un niveau,
  d'une musique mp3 puis ogg (l'ancien format est retiré), retour à l'original, historique.
