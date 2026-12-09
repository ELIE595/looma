# Installer Unity et ouvrir le prototype (PC Windows)

## Le PC d'Elie peut-il faire tourner Unity ?

Oui, mais tout juste. Configuration minimale de Unity 6.3 LTS pour l'éditeur sous Windows
([source Unity](https://docs.unity.com/en-us/engine/6000.3/manual/get-started/install-and-upgrade/getting-started-installing-unity/system-requirements)) :
Windows 10 21H1 ou plus récent, processeur x64, carte graphique compatible DirectX 10/11/12, **8 Go de RAM recommandés au minimum**.

| | PC d'Elie | Verdict |
|---|---|---|
| Carte graphique | Intel HD 520 (DirectX 12) | ✅ compatible, mais l'éditeur sera lent en plein écran |
| Mémoire | 8 Go | ⚠️ c'est le minimum : fermer Chrome et Blender pendant Unity |
| Disque | à vérifier | prévoir **~15 Go libres** (Unity + module Android + projet) |

Conseils pour ce PC :
- Laisser la fenêtre **Game** en petit format (ou en « 1280x720 ») pendant les tests.
- Ne pas lancer Unity et Blender en même temps.
- La première ouverture du projet et la première compilation Android sont longues (10 à 30 minutes). Les suivantes sont beaucoup plus rapides.
- Le vrai test de fluidité se fait **sur le téléphone**, pas dans l'éditeur.

## Étape 1 — Installer Unity Hub et Unity 6.3 LTS

1. Télécharger **Unity Hub** sur https://unity.com/download et l'installer.
2. Se connecter avec un compte Unity, choisir la licence **Unity Personal** (gratuite).
3. Onglet **Installs** → **Install Editor** → **Unity 6.3 (LTS)**.
4. Cocher les modules :
   - **Android Build Support** avec **OpenJDK** et **Android SDK & NDK Tools**
   - (facultatif) **iOS Build Support**, seulement si on veut générer le projet iPhone en local
5. Lancer l'installation (plusieurs Go).

## Étape 2 — Créer le projet

1. Unity Hub → **Projects** → **New project**.
2. Choisir la version **6.3 LTS** et le modèle **Universal 3D** (important : c'est le rendu URP).
3. Nom : `LOOMA`. Emplacement : `C:\Users\STONE\Downloads\looma workspace`.
4. **Create project**, puis fermer Unity une fois le projet ouvert.

## Étape 3 — Ajouter le prototype

Copier le contenu de ce dépôt (dossiers `Assets/LOOMA`, `docs`, fichiers `README.md`, `.gitignore`, `.gitattributes`)
dans le dossier du projet `LOOMA`. Le dossier `Assets/LOOMA` doit se retrouver à côté du dossier `Assets/Scenes` du modèle.

Avec Git (recommandé, pour récupérer les mises à jour) :

```bat
cd "C:\Users\STONE\Downloads\looma workspace\LOOMA"
git init
git remote add origin https://github.com/ELIE595/looma.git
git fetch origin
git checkout -f -t origin/main
```

## Étape 4 — Ouvrir et jouer

1. Rouvrir le projet dans Unity Hub.
2. Au premier chargement, la scène `Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance.unity` est créée et ouverte toute seule
   (sinon : menu **LOOMA → Créer ou recréer la scène du prototype**).
3. Appuyer sur **Play ▶**. Clic gauche = doigt, molette = zoom.

Si l'eau ou les plantes apparaissent **roses** : le projet n'utilise pas URP. Recréer le projet avec le modèle **Universal 3D**.
