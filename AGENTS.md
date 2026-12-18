# LOOMA : consignes pour les agents (Codex et autres)

Travaille et réponds **en français**. Avant toute tâche, lis `docs/REPRENDRE_LE_PROJET.md` (carte du code, build, tests).
Si le skill `looma-studio` est installé, utilise-le : il détaille les règles ci-dessous et indique quel skill prendre
(`using-unity`, `blender-core`, `game-designer`, `svg-*`, `pdf`, `dataviz`).

## Projet

- LOOMA, jeu mobile familial de Stony AI, conçu par Elie Stone et DK Dimercia. Unity **6000.3.30f1** (6.3 LTS), C#, URP,
  nouveau Input System uniquement (jamais `UnityEngine.Input`). Cibles : Android, iPhone (build en ligne, pas de Mac), version web.
- Jeu en français, anglais et espagnol : tout texte visible passe par `LoomaLoc` dans les trois langues.
- 11 univers × 6 niveaux ; les deux premiers s'appellent **Stony** et **Dimerss**. 23 personnages CHR_01 à CHR_23.
- Jeu **100 % gratuit** : aucune publicité, aucun achat réel. La monnaie du jeu se gagne uniquement en jouant.
- Musique et sons fournis par l'équipe : on les intègre, on n'en compose pas.

## Git

- Branche de travail : **`dev`** (main est en retard). Une branche par tâche, puis une PR vers `dev`.
- Branche `webgl-test` = site de test : ne jamais effacer ses dossiers `admin/` et `content/` (mises à jour en direct).

## Règles de production

- Ne jamais écraser un asset approuvé. Les images de concept ne sont pas des modèles 3D.
- Style verrouillé par l'Art Bible (`docs/LOOMA_ART_BIBLE.md`) ; interface : `docs/LOOMA_UI_DESIGN_SYSTEM.md` ; jeu en portrait.
- Avant tout changement important : dire quoi, pourquoi, quels fichiers, comment garder la cohérence, et attendre l'accord d'Elie.
- Documenter chaque changement visuel dans `docs/LOOMA_VISUAL_CHANGELOG.md` (entrée datée : Quoi / Pourquoi / Statut / Fichiers).

## Vérifier

- Progression : `-executeMethod Looma.EditorTools.LoomaSelfTest.Run`.
- Niveaux jouables : `-executeMethod Looma.EditorTools.LoomaLevelAudit.Run -auditSeeds 20 -auditOut audit.txt` (sans `-quit`).
- Une compilation WebGL prend ~35–40 min sur le PC d'Elie (Intel HD 520, 8 Go) : prévenir avant d'en lancer une.
