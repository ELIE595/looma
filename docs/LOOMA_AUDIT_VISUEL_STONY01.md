# LOOMA — Audit visuel et proposition Stony 01

Date du 18 décembre 2026 · Référence `dev`, commit `b83c9de` · Unity 6000.3.30f1, URP 17.3.0

## Périmètre

La branche `dev` compte 66 commits de plus que l’archive v0.9.2-d144987 fournie. L’audit porte sur la copie locale de `dev`. Les archives et le skill `looma-studio` ont également été consultés. Le fichier `AGENTS.md` de l’archive des skills a été lu. Aucun `AGENTS.md` n’est suivi à la racine du dépôt cloné.

Les recherches dans le dépôt et aux emplacements usuels n’ont pas trouvé `LOOMA_WORLD_DATABASE.json` ni `LOOMA_APPROVALS.json`. Le skill indique que ces fichiers restent à créer avec accord. Ils n’ont pas été créés. Les données des 11 univers sont disponibles dans les fichiers de niveaux JSON. Le manifeste `Assets/LOOMA/Art/LOOMA_ASSET_MANIFEST.json` compte 145 entrées marquées provisoires, dont 23 personnages en `concept_review`. Ce statut décrit le manifeste, il ne remplace pas une validation humaine.

La planche collective « 23 African streetwear anime characters » n’a pas été identifiée dans le dépôt. Les 23 portraits et 23 FBX sont présents. Leur fidélité à la planche reste à vérifier avec la référence visuelle originale.

Un écart important concerne les identités. Les noms associés aux codes diffèrent pour **19 personnages sur 23** entre le manifeste et `Resources/Characters/looma_characters.json`. Par exemple, `CHR_02` correspond à Annette dans le manifeste et à Keys dans le jeu. `CHR_12` correspond à Dimerss dans le manifeste et à Berry dans le jeu. Il faut confronter codes, portraits, modèles et planche originale avant tout renommage. La [planche de contrôle des portraits actuels](captures/portraits_jeu_controle_audit_v2.png) reprend les noms utilisés par le jeu.

## Diagnostic du rendu

| Domaine | État observé dans le code | Priorité proposée |
|---|---|---|
| Composition | La caméra est en trois quarts. Elle adapte champ et distance au portrait et permet de tourner et zoomer. La scène Stony 01 est construite au lancement à partir du JSON. | Conserver les gestes et la vue de référence. Vérifier la lisibilité du bassin et des points interactifs en 390 × 844. |
| Lumière | Soleil chaud, lumière ambiante en trois teintes et brouillard linéaire sont déjà définis dans `LoomaLevel`. La caméra a un fond uni. Aucun système de sonde ou de ciel animé n’a été repéré dans les scripts examinés. | Donner davantage de relief aux ombres et séparer les plans. Évaluer la valeur d’un ciel visible avant d’ajouter un rendu coûteux. |
| Post-traitement | Le volume créé par code utilise Neutral, bloom 0,35, saturation +12, contraste +8 et vignette 0,22. Les valeurs sont communes aux niveaux. Le profil web désactive bloom et vignette. | Créer un profil Stony 01 réglable. Comparer Neutral et ACES sur les hautes lumières. Garder la profondeur de champ pour les vues rapprochées où elle ne masque pas les animaux. |
| Eau | Maillage simulé sur CPU, interactions au toucher, profondeur et proximité des berges encodées dans les sommets. Le shader contient réflexion approximative, écume et reflets spéculaires. Il ne prélève pas la couleur de la scène pour une réfraction. Les caustiques existent sur les surfaces sous l’eau. | Réduire les reflets brûlés, nuancer la profondeur et l’écume. Tester une réfraction limitée au niveau élevé si son coût le permet. Préserver les ondulations au toucher. |
| Végétation et sol | Bibliothèque de modèles et textures nature, LOD0/LOD1, vent global, shader compatible avec l’instanciation. Des objets et des groupes LOD sont créés pour les instances. Le terrain mélange cinq textures. | Renforcer les transitions sol/berge, diversifier les silhouettes et modérer la répétition. Mesurer la densité et le coût avant d’ajouter des objets. Examiner la lumière traversant les feuilles. |
| Faune | Animaux de découverte et faune d’ambiance existent, avec comportements propres aux espèces. Des populations sont définies dans les JSON. | Pour Stony 01, rendre la grenouille et les petites espèces lisibles. Vérifier les déplacements et les réactions au toucher, à plusieurs distances. |
| Personnages | 23 FBX et 23 portraits. `LoomaCharacterView` utilise une scène de présentation, des clips Idle/Wave/Cheer si disponibles, et un portrait de secours. Le shader actuel applique un éclairage doux et un contre-jour. | Après Stony, contrôler chaque visage, tenue, coiffure, rig et animation contre la planche. Étudier un ombrage toon plus structuré et un contour fin. |
| Interface | Interface IMGUI, thème et composants communs, parcours en portrait, portraits et transitions. La charte documente des zones tactiles et les trois langues. | Garder le HUD lisible au-dessus de l’eau. Prévoir ensuite une révision des cartes, trophées et transitions, avec contrôle FR/EN/ES et zones sûres. |
| Performance | Qualité adaptative web à 85/70/60 %, eau à pas et grille réduits en profil léger, LOD et compression ASTC 6×6 pour les textures d’art concernées. Le code vise 60 i/s. | Mesurer CPU/GPU, mémoire et images longues sur appareils réels. Une cible de 16,7 ms par image à 60 i/s reste à démontrer. |

## Lecture des captures existantes

La capture historique `docs/captures/faune_stony_01_apres.jpg` montre une eau très claire aux reflets blancs étendus, des nénuphars aux silhouettes répétées et un sol vert assez uniforme. Elle provient du dépôt et précède cet audit. Les nouvelles captures de référence sont réalisées séparément depuis la scène de `dev` sans enregistrer la scène ni les matériaux.

Deux captures de référence ont été réalisées avec Unity 6000.3.30f1, en 540 × 1168, depuis la scène existante reconstruite en mémoire. Elles montrent le monde seul, sans HUD.

- [Vue initiale avant](captures/stony01_audit_v2_avant_portrait.png)
- [Vue rapprochée avant](captures/stony01_audit_v2_avant_detail.png)

Les reflets blancs prennent une place importante dans le bassin. Les nénuphars se répètent et le sol apparaît uniforme dans la partie basse de la vue initiale. Les silhouettes de la grenouille, du petit escargot et de la libellule sont visibles en gros plan. Lors de la construction, le générateur a signalé 286 objets de nature et 276 823 triangles de nature. Ce chiffre ne représente pas le total de la scène ni un résultat de performance sur téléphone.

Les captures après seront réalisées avec les mêmes cadrages après validation. Une vérification distincte en mode Jeu contrôlera le HUD, les gestes, les animations et le cadrage à 390 × 844.

## Palettes des univers

Le tableau reprend les composantes RGB des fichiers `*_01.json` sous forme hexadécimale. Ce sont des valeurs de données, pas des couleurs mesurées à l’écran. Les accents sont des pistes à valider. Stony et Dimerss suivent les indications artistiques données.

| Univers | Sol | Eau peu profonde / profonde | Soleil | Brume | Accents proposés |
|---|---|---|---|---|---|
| Stony | #99E085 | #66EDDB / #0A7580 | #FFE8C2 | #BDDBD1 | Émeraude, turquoise, mousse, pierre, or |
| Dimerss | #9ED980 | #73EBE0 / #0D6B80 | #FFE6DB | #EDD6DB | Rose sakura, blanc nacré, rouge laqué, vert tendre |
| Wild Jungle | #6BB852 | #66D9B2 / #0A524C | #FFEDC7 | #B2CCB8 | Vert canopée, jade, terre chaude |
| Coral Kingdom | #C7D180 | #73F2E6 / #0573A6 | #FFF5DB | #CCEBF5 | Corail, sable clair, bleu lagon |
| Frozen Highlands | #D1E0D1 | #8CD9EB / #0F4C73 | #FFF5EB | #DBE6F5 | Glace bleutée, neige, roche ardoise |
| Mangrove World | #B8C780 | #59D9CC / #0D5961 | #FFE6B8 | #E6E0C7 | Racines ocre, vert olive, eau jade |
| Amberfen | #9E9E52 | #B88C4C / #4C290F | #FFCC80 | #EBCC99 | Ambre, mousse dorée, brun tourbe |
| Moonlit Lake | #738C66 | #4C8C9E / #081F3D | #FF9E73 | #8C6B8C | Bleu nuit, lavande, reflets argentés |
| Deep Blue | #B8B28C | #33B2D9 / #052673 | #FFF2D9 | #CCE6FA | Bleu profond, cyan, sable doux |
| Forgotten Waters | #809961 | #4CB8B2 / #084752 | #FFEBBF | #D1D1BD | Pierre patinée, jade, lumière dorée |
| Skyfall Springs | #7AAD5C | #59D1D9 / #0A6180 | #FFF2D1 | #DBEBFA | Ciel pâle, turquoise, vert des prairies |

Pour la suite, les profils dédiés pourront reprendre ces données avec une gestion explicite des valeurs propres à chaque niveau. Aucun fichier de palette ou de monde supplémentaire n’est créé avant validation.

## Étapes proposées

1. **Rendu global sur Stony 01 seulement.** Créer une variante optative de la scène et un profil de rendu. Régler lumière, brume, post-traitement et eau. Conserver les assets existants et leurs références. Montrer les captures comparables avant/après.
2. **Vitrine Stony 01.** Après validation de la première étape, enrichir les berges, le relief et la végétation avec des variantes versionnées. Vérifier la grenouille, les nénuphars et la réponse au toucher. Tester caméra, interface et performances sur téléphone.
3. **Personnages.** Vérifier la planche de référence et le statut de chaque modèle. Créer des versions nouvelles des modèles et matériaux à corriger. Valider un personnage témoin avant de traiter les 22 autres.
4. **Autres mondes et interface.** Valider les palettes et profils monde par monde, puis les ajustements des cartes et trophées. Préserver les textes FR/EN/ES, la gratuité et la musique fournie par l’équipe.

Chaque étape importante attend l’accord d’Elie. Aucun changement de rendu ni d’asset de jeu n’a été appliqué pendant cet audit.

## Proposition précise pour le premier accord

Créer une scène `Stony_01_TheGreenEntrance_v2.unity`, une copie des réglages sous forme de `ScriptableObject` et un profil de volume Stony 01 versionné. Un composant optatif appliquera ces réglages après la construction du niveau. La scène d’origine, les matériaux approuvés, les JSON et la liste de scènes de production restent inchangés.

Fichiers envisagés dans `Assets/LOOMA/Visuals/Stony01_v2/` pour `Stony01VisualProfile_v2.asset`, `Stony01Volume_v2.asset`, les matériaux et les éventuelles nouvelles mailles. Nouveaux scripts `Assets/LOOMA/Scripts/Visuals/LoomaStonyVisualProfileV2.cs` et `LoomaStonyVisualsV2.cs`. Les shaders `LoomaWaterStony_v2.shader` et `LoomaFoliageStony_v2.shader` seront créés dans `Assets/LOOMA/Shaders/` si les essais justifient une variante. La scène de test sera dans `Assets/LOOMA/Scenes/`. Ajouter une entrée datée à `docs/LOOMA_VISUAL_CHANGELOG.md` et conserver les captures dans `docs/captures/` avec un nom de version.

Les choix restent dans la palette émeraude, turquoise, mousse, pierre et soleil doré. La qualité basse conservera la lisibilité et les interactions. Le niveau élevé pourra activer les effets plus coûteux après mesure. Les autres univers resteront sur leur rendu actuel.

Critères de revue proposés

- Même angle, cadrage et exposition de comparaison pour les captures, en portrait et en gros plan.
- Bassin lisible, reflets sans grandes zones blanches, berges et végétaux distincts, animaux identifiables.
- Gestes et découverte des espèces conservés, HUD dégagé et boutons utilisables.
- Relever les temps CPU/GPU, appels de rendu, triangles, mémoire et stabilité des images sur un Android et un iPhone disponibles. Réviser les budgets à partir des mesures.
- Vérifier les trois niveaux de qualité et le profil web, sans promettre 60 i/s avant mesure.

## Références techniques

- `Assets/LOOMA/Scripts/Core/LoomaLevel.cs`, `LoomaLayout.cs`, `LoomaWebProfile.cs`
- `Assets/LOOMA/Scripts/Camera/LoomaCameraRig.cs`, `Scripts/Water/LoomaWater.cs`
- `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs`, `LoomaNatureAssets.cs`, `LoomaWind.cs`
- `Assets/LOOMA/Shaders/LoomaWater.shader`, `LoomaStylizedLit.shader`, `LoomaTerrain.shader`
- `Assets/LOOMA/Scripts/Characters/LoomaCharacterView.cs`, `Resources/Shaders/LoomaCharacterLit.shader`
- `docs/LOOMA_ART_BIBLE.md`, `docs/LOOMA_UI_DESIGN_SYSTEM.md`, `docs/LOOMA_VISUAL_CHANGELOG.md`
- [Documentation Unity 6.3 sur les volumes et le post-traitement](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects)
- [Documentation Unity 6.3 sur les LOD](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/lod/lod-group/class-lodgroup)
- [Documentation Unity 6.3 sur le profilage URP](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/in-urp)
