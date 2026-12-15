# LOOMA · Personnages en 3D

But : des personnages aussi présentables que dans les grands jeux mobiles (modèles 3D stylisés, bien éclairés,
animés), **fidèles à la planche CHR_01 à CHR_23** (visages, tenues). Style LOOMA original, rien n'est repris d'un jeu existant.

## Ce qui est déjà dans le jeu

`Scripts/Characters/LoomaCharacterView.cs` affiche les personnages sur la fiche de mission, l'écran « Nouveau personnage »
et la collection.

| Il existe un modèle 3D ? | Rendu |
|---|---|
| Oui (`Resources/Characters/Models/CHR_xx`) | Petite scène 3D isolée : lumière chaude, lumière de remplissage, contre-jour turquoise, ombre au sol. Animations Idle / Wave / Cheer. On le fait tourner au doigt ; il revient de trois quarts. Un toucher : il salue. |
| Non | Portrait de la planche, animé : respiration, léger balancement, ombre au sol, halo, petit saut quand on le touche. |

Le passage de l'un à l'autre est automatique : aucun écran à modifier quand un modèle arrive.
Version navigateur : les portraits passent de 256 à 1024 px (ils étaient flous en grand).

## Fabriquer un modèle (chaîne proposée, sans budget)

1. **Image de face** : `design/planche_decoupes/CHR_xx.png` (ou une vue de face propre du personnage, fond uni).
   Si une planche multi-vues existe (Keys, Nima, Kenan, Emogie, Van), l'utiliser en mode multi-vues.
2. **Image vers 3D** : TRELLIS (Hugging Face, gratuit, sans compte : `trellis-community-trellis.hf.space`), ou Tripo / Meshy
   avec un compte. Modèle texturé, export GLB. Pose en A ou en T de préférence.
   Si TRELLIS est saturé : Hunyuan3D-2 (`tencent-hunyuan3d-2.hf.space`, gratuit, sans compte, « Gen Shape »),
   environ un personnage par jour sans compte. Il donne une forme fidèle mais sans couleur : on la peint ensuite
   depuis la planche (étape 3 bis).
3. **Nettoyage Blender** (PC d'Elie, Blender 5.3) :
   `blender -b --python Tools/Blender/looma_character_cleanup.py -- CHR_11.glb CHR_11_Stony.fbx`
   15 000 triangles, 1,75 m, pieds au sol, textures 1024 px, FBX prêt pour Mixamo.
3 bis. **Texture depuis la planche** (modèles sans couleur, ex. Hunyuan3D-2) :
   `python3 Tools/Blender/looma_texture_from_planche.py CHR_01.png tex.png`
   puis `blender -b --python Tools/Blender/looma_project_texture.py -- CHR_01_propre.fbx tex.png CHR_01_tex.fbx`
4. **Squelette et animations sans Mixamo** (recommandé) :
   `blender -b --python Tools/Blender/looma_character_rig.py -- CHR_11.fbx CHR_11_rigge.fbx`
   Squelette aux noms Unity, poids automatiques, animations Idle / Wave / Cheer rangées dans le FBX.
   Déposer le résultat en `Resources/Characters/Models/CHR_11.fbx` : le jeu joue Idle en boucle et Wave / Cheer au toucher.

   **Ou Mixamo** (gratuit, animations plus riches) : envoyer le FBX, placer les repères, télécharger le personnage riggé (*With Skin*, FBX).
   Télécharger aussi, une seule fois pour tous, les animations *Without Skin* : `Idle`, `Wave`, `Cheer` (noms de fichiers libres
   tant qu'ils contiennent ces mots).
5. **Unity** :
   - personnage riggé → `Assets/LOOMA/Art/Characters/Source/CHR_11_Stony_rig.fbx` (« rig » dans le nom = squelette Humanoid)
   - sans squelette (sortie directe de l'IA, après Blender) → directement `Assets/LOOMA/Resources/Characters/Models/CHR_11.fbx` :
     le jeu l'affiche déjà, avec une respiration douce à la place des animations.
   - animations → `Assets/LOOMA/Art/Characters/Animations/`
   - menu **LOOMA ▸ Personnages ▸ Préparer les modèles 3D** : rig Humanoid, contrôleur d'animation commun,
     prefab `Resources/Characters/Models/CHR_11.prefab`. C'est tout : le jeu l'affiche.
6. **Validation** : capture du personnage dans la fiche de mission, comparaison avec la planche, approbation d'Elie
   (LOOMA_APPROVALS.json). Un prefab marqué de l'étiquette `approved` n'est plus jamais remplacé par le menu.

Les retouches de visage (yeux, cheveux) que l'IA rate le plus souvent peuvent être confiées à l'artiste 3D sur les
modèles retenus.

## Budget mobile

- 15 000 triangles et une texture 1024 px par personnage, un seul personnage 3D rendu à la fois.
- Texture de rendu à la taille du cadre (1024 px maximum), arrêtée dès que l'écran ne montre plus de personnage.
- Pas d'ombres calculées : ombre de contact dessinée.
