# LOOMA — journal des changements visuels

## 25/12/2026 — Des animaux sculptés, beaux de près (concept_review, à valider)

- **Quoi :** chaque animal a sa propre forme. 281 espèces sont sculptées à l'ouverture du niveau (corps d'un seul tenant, pattes, plumes, nageoires,
  yeux avec iris, pupille et reflet). Poil, plumes, écailles, peau humide, rosettes et rayures sont dessinés par le shader, nets de tout près.
  Les pattes avancent au rythme du sol, les queues et nageoires ondulent, les ailes s'ouvrent en vol et battent selon la taille de l'oiseau,
  les longs cous descendent pêcher ou picorer. Ailes d'insectes et méduses sont translucides.
  En vue immersive, un animal ne disparaît plus à moins de 3,6 m et n'est presque plus rapetissé au premier plan.
- **Pourquoi :** Elie veut des animaux plus beaux depuis qu'on peut s'en approcher. Environ 230 apparences partageaient une douzaine de formes
  recolorées (le jaguar était une loutre peinte). Aucun fichier à télécharger en plus : le jeu doit rester rapide à charger sur téléphone.
- **Statut :** à valider par Elie. Les anciennes formes, provisoires, sont retirées du code ; aucun asset approuvé n'est touché.
- **Inchangé :** comportements, découvertes, nombre d'animaux, points lumineux (lucioles, pollen, krill).
- **Allègement :** vu de loin, un animal d'ambiance utilise une version légère (environ 2,6 fois moins de triangles) ; la version détaillée
  est sculptée une par une, seulement quand un animal s'approche. Les moucherons ont enfin un corps et des ailes.
- **Ouverture du niveau :** les formes des animaux d'ambiance arrivent juste après l'ouverture, quelques millisecondes par image ; calcul des formes
  deux fois plus rapide et shader raccourci.
- **Fichiers :** `Scripts/Creatures/Animals/` (sculpteur, catalogue, matières, mouvement), `Resources/Shaders/LoomaCreature.shader`,
  `Resources/Shaders/LoomaCreatureLook.hlsl`, `Resources/Shaders/LoomaAnimals.mat`, `Creatures/LoomaAmbientFauna.cs`, `Core/LoomaLevel.cs`,
  `Underwater/LoomaUnderwaterLife.cs`, `Underwater/LoomaAquaticCritter.cs`, `Editor/LoomaAnimalCapture.cs`.

## v1.4.1 — 25/12/2026 — Sens du regard

- Elie : « quand je glisse vers le bas il va au-dessus ». Glisser vers le haut fait maintenant regarder en haut, vers le bas en bas (un ou deux doigts,
  souris, sur terre et sous l'eau). Le sens gauche et droite ne change pas.

## v1.4.0 — 24/12/2026 — Aller partout, tout regarder, et des fonds de l'eau recréés (concept_review, à valider)

Elie : « je veux aller où je veux, que les mouvements soient fluides en fonction des dispositions, avoir toutes les vues, voir du dessus,
du dessous et au plus profond de l'eau car tu dois recréer le fond de l'eau et le diversifier, faire des rotations avec mes doigts ».
- **Déplacement libre** en vue immersive : joystick en bas à gauche, monter et descendre à droite, pincer pour avancer, double-toucher pour
  aller à un endroit. On suit le relief, on contourne arbres, maisons et rochers, on monte jusqu'à 26 m, on va jusque dans la vallée (60 m).
- **Tous les angles** : un doigt tourne la vue à 360° et de la verticale vers le ciel à la verticale vers le sol, avec élan.
- **L'eau sans coupure** : on y entre en marchant, en descendant ou avec « Plonger » ; on nage là où l'on regarde. La lumière baisse avec la
  profondeur. Vue d'en dessous, la surface a une fenêtre claire où entre le ciel (`LoomaWater.shader`).
  Une bulle libre entoure l'œil : on longe les parois au lieu de les traverser, et le regard tourne doucement vers l'eau libre.
  Vu de près, le sol du fond a du grain et des galets semés, et roches et bois ont leur matière (`LoomaStylizedLit.shader`, `_Detail`, `_Pebbles`).
  Sous l'eau, les plantes s'écartent au passage et les gros rochers se contournent de plus loin. Le retour de loin passe par un voile clair.
- **Bassins plus profonds** : une fosse de 1,5 à 2,7 m s'ajoute au milieu ; rives et eau peu profonde inchangées.
- **Un fond par univers** : Stony, arche et rochers moussus, troncs ; Dimerss, torii et lanternes engloutis, pétales ; Wild Jungle, tête de
  pierre et racines géantes ; Coral Kingdom, jardins de corail, aussi dans le lagon ; Frozen Highlands, cristaux de glace ; Mangrove World,
  racines et bancs d'huîtres ; Amberfen, souches noires, ambre et feuilles d'or ; Moonlit Lake, barque et plantes lumineuses ; Deep Blue,
  épave, cheminées et varech ; Forgotten Waters, portique, colonnes et glyphes ; Skyfall Springs, arches, cristaux et sources à bulles.
- La vue de jeu (d'en haut) garde ses commandes. Seule différence : le centre des bassins y paraît plus profond.
- **Fichiers :** `Camera/LoomaFreeMove.cs`, `Camera/LoomaCameraRig.cs`, `UI/LoomaMoveControls.cs`, `UI/LoomaCameraControls.cs`,
  `Input/LoomaGestures.cs`, `Underwater/LoomaDive.cs`, `Underwater/LoomaWaterBed.cs`, `Core/LoomaTerrainShape.cs`, `World/LoomaImmersion.cs`,
  `Shaders/LoomaWater.shader`.

## v1.3.8 — 24/12/2026 — Paysages et vue immersive sur la page principale (concept_review, à valider)

Elie : « les maisons, les montagnes, l'immersion, je voulais que ça commence à partir du premier niveau… republie ça ».
- La page principale passe de 1.3.4 à 1.3.8 : aucun nouveau décor, ceux des versions 1.3.5 à 1.3.7 y arrivent, dès Stony 01.
- Pendant une plongée, le tutoriel et les conseils de surface s'effacent (ils couvraient l'aide de plongée).
- L'écran de chargement affiche l'étape, la durée et la version, avec un lien vers la 1.3.4 si le démarrage dure ou échoue.
- **Fichiers :** `UI/LoomaHudUI.cs`, `UI/LoomaTestScreen.cs`, `WebGLTemplates/LOOMA/index.html`, `Editor/LoomaBuild.cs`.

## v1.3.7 — 24/12/2026 — Textes et villages entiers à l'écran (concept_review, à valider)

Elie : « règle tout puis poste ».
- Les conseils et le tutoriel s'arrêtent avant les portraits des personnages et passent sur deux lignes si besoin ; le tutoriel est au-dessus du bouton « Plonger ».
- En portrait, la vue immersive s'ouvre tournée de quelques degrés (12 au plus) quand une maison du village serait coupée par le bord.
- Si un feuillage gêne partout devant la caméra, elle peut aussi reculer un peu.
- **Fichiers :** `UI/LoomaHudUI.cs`, `Camera/LoomaCameraRig.cs`, `World/LoomaImmersion.cs`, `World/LoomaEnvironmentBuilder.Landscape.cs`, `Core/LoomaLevel.cs`.

## v1.3.6 — 24/12/2026 — Montagnes et vue immersive dans tous les niveaux, paysages variés (concept_review, à valider)

Elie : « ce que je t'ai demandé d'ajouter comme montagnes et les autres, ça doit être dans tous les niveaux, mais juste diversifié ».
- **Quoi :** la vue immersive de Dimerss 01 (inchangé) s'ouvre maintenant dans les 11 univers, zones cachées et grottes comprises.
  - Par univers : Stony, grandes montagnes boisées ; Dimerss, pics et cerisiers du rose vif au blanc ; Wild Jungle, pitons calcaires
    et forêt dense ; Coral Kingdom, lagon, cocotiers et îles volcaniques ; Frozen Highlands, pics enneigés, sapins, flocons, aurore ;
    Mangrove World, palétuviers dans l'eau ; Amberfen, collines d'automne et arbres d'or ; Moonlit Lake, nuit étoilée et lucioles ;
    Deep Blue, îlots au large ; Forgotten Waters, plateaux de grès et colonnes perdues ; Skyfall Springs, mer de nuages et îles flottantes.
  - Par niveau : ligne des sommets, hauteur, heure du jour, ciel, brume et lumière différents (matin doré, plein jour, brume,
    après-midi, coucher de soleil, aube, crépuscule, nuit). Les niveaux sombres de l'Art Bible restent sombres.
  - Dimerss 02 à 06 et zone cachée : vrais cerisiers à la place des boules roses, comme dans Dimerss 01.
  - En vue immersive, dans tous les niveaux (Dimerss 01 compris) : les animaux, agrandis pour être vus de loin, reprennent presque
    leur vraie taille ; la caméra évite aussi les sapins, palétuviers et bambous.
  - Formes refaites, aussi en vue de jeu : sapins aux branches retombantes, cocotiers à vraies palmes, bambous à feuilles fines (au lieu de
    boules à facettes), îles flottantes à roche ravinée.
  - Village cherché plus loin dans le champ de la caméra quand la rive n'a pas de place (il finissait hors de l'écran).
  - Montagnes et village aussi dans les 11 niveaux à cristaux, grottes et grands fonds qui n'en avaient pas (Stony 06, Deep Blue 04 et 05…).
- **Pourquoi :** les niveaux autres que Dimerss 01 n'avaient que les montagnes miniatures du diorama.
- **Cohérence :** couleurs et reliefs repris de `LoomaLandscapeKit` (montagnes et villages validés le 24/12) et des palettes de niveau. La vue de jeu ne change que pour les arbres, bambous et villages cités ci-dessus.
- **Statut :** à valider par Elie.
- **Fichiers :** `World/LoomaImmersiveStyle.cs` (nouveau), `World/LoomaImmersion.cs`, `World/LoomaEnvironmentBuilder.cs`, `Core/LoomaLevel.cs`,
  `Resources/Shaders/LoomaSky.shader`, `Resources/Shaders/LoomaVista.shader`, `Editor/LoomaImmersionCapture.cs` (`BatchAll`).

## v1.3.5 — 24/12/2026 — Couleurs des animaux et netteté dans tous les univers (concept_review, à valider)

Elie, capture de Wild Jungle 01 sur iPhone (site 1.3.4) : animaux beiges ou blancs, taches blanches sur l'eau, feuilles pixelisées ; « occupe-toi de ça ».
- **Quoi :**
  - Animaux déclinés d'un autre par une teinte (coati, capybara, tatou, tortues, grenouilles, écureuils…) : la teinte prévue est
    enfin respectée, dans tous les univers. Les pelages clairs (hermine) restent clairs, les ventres, taches et yeux restent visibles.
  - Navigateur : si réduire la résolution ne rend pas le jeu plus fluide (iPhone en économie d'énergie, bloqué à 30 i/s),
    l'image reprend sa netteté au lieu de rester à 60 %. Cela doit réduire l'effet pixelisé des feuilles.
  - Vue immersive dans le navigateur : le reflet du paysage n'est plus recopié d'une image à l'autre (il n'apparaissait pas).
  - Taches blanches sur l'eau : l'étape A les avait réduites, il restait des traînées floues dans tous les niveaux. Le reflet
    large du soleil est presque éteint, seules les petites étincelles restent.
  - Dos des grenouilles, des poissons et du martin-pêcheur : le dos prend enfin sa couleur (vert, bleu…). Le dégradé entre ventre
    et dos était mal calculé et restait presque partout à la couleur du ventre, d'où la grenouille crème de Stony 01.
  - Teintes : coati plus roux (il se confondait avec le capybara), tortue de rivière éclaircie, grenouilles d'un vert moins vif.
- **Pourquoi :** teinte et couleurs du maillage étaient mélangées dans deux espaces de couleur différents, ce qui délavait les animaux.
- **Statut :** à valider par Elie. Les formes des animaux restent provisoires.
- **Fichiers :** `Creatures/AmbientMeshes.cs` (Recolor), `Core/LoomaWebProfile.cs`, `World/LoomaImmersion.cs`, `Shaders/LoomaWater.shader`,
  `Creatures/LoomaAmbientFauna.cs`. Captures de contrôle : `docs/captures/v135/` (avant ce dernier réglage de l'eau et des teintes).

## v1.4 — 21/12/2026 — Vue diorama et couronne d'arbres, univers Stony (concept_review, à valider)

Elie : « commence par le visuel » (améliorations n° 11 et 21 de l'analyse du 21/12).
- **Quoi :**
  - Vue diorama : en dézoomant au-delà de la vue de jeu, la caméra glisse vers le centre, plonge moins (33°) et recule
    jusqu'à montrer le niveau entier avec sa tranche de terre et de pierre, comme sur les planches. Le cadrage projette les
    coins du bloc pour le faire tenir entier à l'écran (portrait ou paysage, quelle que soit la rotation). Le brouillard et la
    distance des ombres suivent le recul. La tranche a son propre matériau (plus de teinte bleue ni de caustiques d'eau). Double-toucher ou « recentrer » ramène à la vue de jeu. Vaut pour tous les univers.
  - Tranche du socle refaite (2e version, demandée par Elie : « corrige et ameliore ») : liseré d'herbe qui déborde,
    terre sombre avec racines claires, puis terre brune où s'enchâssent de grosses pierres arrondies en relief (deux tailles,
    rangées irrégulières), de plus en plus serrées vers le bas, comme sur la planche. Un maillage par côté (les côtés hors champ ne sont pas dessinés).
  - Fond crème chaud (#FAEBCC) derrière les niveaux Stony 01 à 05, comme sur les planches (au lieu du gris-vert).
    Le 06 (Crystal Cave, ambiance sombre) et la zone cachée 07 gardent leur fond.
  - Couronne d'arbres (Stony 01 à 06 et zone 07) : une rangée continue de grands arbres au fond, une seconde rangée plus
    basse, et des arbres sur les deux côtés jusqu'aux coins avant. Le devant reste dégagé. Rangée du fond resserrée et
    emplacements de secours autour de chaque place prise, pour boucher les trous. Elle remplace les 10 « arbres
    de lisière » ; couronne plafonnée à 30 arbres, sans débord du socle ; les arbres intérieurs passent de 20 à 10 (de 30 à 20 en sous-bois) pour garder le budget mobile.
- **Pourquoi :** captures « avant » (`docs/captures/visuel_avant/`) : la tranche du diorama n'était jamais visible et les
  arbres, épars, n'encadraient pas le niveau, loin de la planche `design/stony/LOOMA_stony_6_niveaux_planche.png`.
- **Statut :** validé par Elie le 21/12/2026 (« vas-y », après la 4e passe de captures), fusionné dans dev (PR 25).
  Restes notés : sur Stony 06, des arbres cachent un peu la cascade en vue diorama ; pierres un peu floues de près. Mêmes assets d'arbres qu'avant, rien de nouveau ni d'écrasé.
- **Fichiers :** `Camera/LoomaCameraRig.cs`, `World/LoomaEnvironmentBuilder.cs` (BuildTreeCrown), `Editor/LoomaCapture.cs`
  (`-loomaDiorama`), `Resources/LoomaLevels/stony_01.json` à `stony_05.json` (couleur de fond).

## v1.4 — 21/12/2026 — Récompenses et zones cachées (concept_review, provisoire)

Elie : « vasy en ordre » (améliorations n° 51 à 54 et 48 de l'analyse du 21/12).
- **Quoi :**
  - Médailles : une par niveau réussi, selon les étoiles (1 = bronze, 2 = argent, 3 = or). Vendables contre des Éclats
    (20 / 40 / 80) ; les étoiles et le niveau restent acquis. Trophées par univers (Explorateur, Maître) et « Gardien de LOOMA ».
    13 badges de collection. Nouvel écran « Récompenses » depuis le Profil (onglets Médailles / Trophées / Badges, pastille « Nouveau »).
  - Zones cachées : une par univers (niveau 07), achetable 250 Éclats quand le niveau 06 est réussi. Elle reprend la scène
    et le décor du niveau 03 de l'univers à « l'heure dorée » (lumière et brume plus chaudes). Nœud doré à côté du niveau 06.
- **Pourquoi :** promesses validées le 9/12 (médailles, trophées, badges, vente de médaille, zones cachées), absentes du code.
- **Statut :** règles et palette provisoires, à valider par Elie. Les zones cachées n'ont pas encore de décor propre :
  ce sont des variantes du niveau 03, en attendant des niveaux conçus pour elles.
- **Fichiers :** `Gameplay/LoomaRewards.cs` (nouveau), `Gameplay/LoomaProgress.cs`, `Core/LoomaLayout.cs` (decorFrom),
  `Core/LoomaLevel.cs`, `World/LoomaEnvironmentBuilder.cs`, `UI/LoomaAppUI.cs`, `UI/LoomaHudUI.cs`, `Audio/LoomaAudio.cs`,
  `Resources/LoomaLevels/*_07.json` (11 fichiers), `Editor/LoomaSelfTest.cs`.

## 18/12/2026 — Reliefs et cité des univers (concept_review)

- **Quoi** — Audit des formes de niveaux et études Blender de Frozen Highlands 01 et Forgotten Waters 02. Proposition d’une identité et d’un parcours visuel pour chacun des 11 univers.
- **Pourquoi** — Les données de relief et d’eau se répètent entre de nombreux niveaux. Les études explorent une source alpine et une cité de canaux.
- **Statut** — Études à valider. Les scènes et les assets de jeu existants restent inchangés. Les performances et les interactions restent à vérifier dans Unity.
- **Fichiers** — `docs/LOOMA_PROPOSITION_EXPANSION_UNIVERS_v1.md`, `docs/design/expansion_v1/`, `docs/audits/world_shapes_v1.json`, `Tools/Blender/looma_world_studies_v1.py`, `Tools/Design/audit_world_shapes_v1.py`.

## v1.3 web — 15/12/2026 — Personnages 3D corrigés dans le navigateur (concept_review)

Elie : « Corriger le rose puis publier ».
- **Quoi :** dans l'écran « Choisis ton personnage », Stony s'affichait en silhouette rose fluo, immobile.
  - Stony (CHR_11) n'avait plus de matériau dans son FBX : sa texture existante est rebranchée au chargement
    (`Resources/Characters/Textures/CHR_11.png`, la même image qu'avant, rien de redessiné). Vaut pour toutes les plateformes.
  - Version navigateur : les personnages sont animés par le processeur (le mode « GPU (Batched) » du projet n'existe pas en WebGL ;
    le réglage du projet reste inchangé pour Android et iPhone) et rendus avec un shader simple `LOOMA/CharacterLit`
    (texture, lumière chaude douce, léger contre-jour turquoise), toujours présent dans le build.
  - Écran de choix : une clé de texte en double (« to_find ») empêchait toute l'interface de s'ouvrir ; elle devient « choose_to_find ».
- **Fichiers :** `Characters/LoomaCharacterView.cs`, `Resources/Shaders/LoomaCharacterLit.shader`, `Resources/Characters/Textures/CHR_11.png`,
  `Editor/LoomaBuild.cs`, `UI/LoomaAppUI.cs`.
- **Cohérence :** mêmes modèles, mêmes textures, même éclairage de la petite scène. Statut concept_review.

## 2026-12-15 — Un personnage débloqué par niveau réussi

- **Quoi :** demande d'Elie : chaque niveau réussi débloque un personnage jouable dans « Choisis ton personnage ».
  Stony et Dimerss sont jouables dès le départ ; puis, dans l'ordre de la planche : Inova (1er niveau), Annette (2e)…
  Kira (21e) : après 21 niveaux, on joue avec qui on veut. Calcul depuis la sauvegarde : un joueur qui a déjà réussi
  6 niveaux a tout de suite 6 avatars en plus. Un personnage retrouvé par sa mission reste débloqué aussi.
  Les verrouillés affichent « Se débloque au niveau réussi n° X ».
- **Fichiers :** `Gameplay/LoomaPlayerChoice.cs`, `Gameplay/LoomaProgress.cs` (CompletedLevels), `UI/LoomaAppUI.cs` (textes FR / EN / ES).

## 2026-12-15 — Les 21 autres personnages en 3D (tous les joueurs)

- **Quoi :** demande d'Elie « Fais le pour tout les joueurs aussi » et « Trouve d'autres moyens pour finir les personnages ».
  Les services gratuits en ligne ne donnaient qu'un personnage par jour : Hunyuan3D-2mini (turbo, open source, gratuit)
  tourne maintenant sur notre serveur de travail, environ 3 min par personnage. Les 21 personnages restants sont faits :
  Annette, Nora, Leya, Kassy, Keys, Hadassa, Tegra, Kelly, Nima (CHR_02 à CHR_10) et Dimerss, Van, Berry, Denver,
  Kenan, Emogie, Emile, Alea, Kevin, Benji, Franck, Kira (CHR_12 à CHR_23). Même chaîne qu'Inova : texture peinte
  depuis la planche (face + dos), 15 000 triangles, 1,75 m, squelette 19 os aux noms Unity.
- **Animations :** les bras de ces modèles sont collés au corps ; quand ils bougeaient, les manches se déchiraient.
  Idle / Wave / Cheer animent maintenant la tête, le bassin (tout le corps se balance d'un bloc) et de petits sauts.
  Bras immobiles : aucune déchirure. Les vrais gestes de bras viendront avec les modèles de l'artiste 3D.
- **Limites connues :** côtés du corps un peu étirés (projection de face) ; petites taches sombres sur Kelly et Nima ;
  filles et garçons à la même taille (1,75 m).
- **Fichiers :** `Resources/Characters/Models/CHR_02…CHR_10.fbx`, `CHR_12…CHR_23.fbx` (nouveaux), `LOOMA_ASSET_MANIFEST.json`,
  `Tools/Blender/looma_character_rig.py` (couture bras / corps lissée, animations sans bras), `looma_render_anim.py`,
  `docs/PERSONNAGES_3D.md`. Inova et Stony inchangés.
- **Cohérence :** tenues, couleurs et coiffures de la planche CHR_01 à CHR_23. Statut concept_review, à valider par Elie.

## v1.2 — 15/12/2026 — « Va chercher ! » : les personnages courent montrer l'animal introuvable (concept_review)

Demande d'Elie : « tu peux demander aux personnages d'aller chercher l'objet que tu trouves pas, de petits avatars qui courent et qui iront chercher et montrer ».

- Nouveau bouton rond en bas à droite (portrait du personnage, badge boussole), au-dessus des pouvoirs s'il y en a. Un toucher ouvre la liste des animaux encore à trouver (les rares ont une étoile) ; on en choisit un.
- Un petit avatar du personnage apparaît devant la caméra, court jusqu'à l'animal (bonds avec ploufs au-dessus de l'eau), s'arrête à côté, saute et le montre du bras. Bulle « Ici ! » (ou « Là, dans l'eau ! ») avec son portrait, étoile dorée au-dessus de l'animal. S'il bouge, l'avatar le suit. Quand le joueur le touche : « Bravo ! », petite danse, puis l'avatar disparaît.
- La caméra suit doucement le coureur ; elle s'arrête dès que le joueur reprend la carte au doigt. Hors de l'écran, le portrait du coureur reste collé au bord.
- Équipe : les personnages gagnés (mission terminée), à tour de rôle ; tant qu'aucun n'est gagné, Stony et Dimerss servent de guides. Recharge de 12 s entre deux appels. Caché pendant la plongée.
- Figurines provisoires (tenue à la couleur du personnage, peau, cheveux, chignon pour les filles), en attendant les modèles 3D animés de l'artiste. Ne remplacent aucun asset approuvé.
- Fichiers : Gameplay/LoomaHelpers.cs (nouveau), Core/LoomaLevel.cs, UI/LoomaHud.cs, Gameplay/LoomaPowers.cs, Creatures/LoomaAmbientFauna.cs.
## v1.1 — 15/12/2026 — Plateforme à 360°, exploration libre sous l'eau, navigation fluide (concept_review)

Demande d'Elie : « je veux être capable de tourner la plateforme à 360°, je veux qu'elle soit exploitable en mouvement à 100 %, et aussi développe l'exploration de l'intérieur de l'eau et la navigation fluide ».

- Rotation à 360° dans les niveaux : tourner deux doigts fait pivoter la plateforme autour du point pincé (zone morte de 5° pour qu'un simple pincement ne tourne pas), en même temps que le zoom et le déplacement. L'élan continue au lâcher puis s'arrête en douceur. Ordinateur : clic droit glissé, ou flèches gauche / droite (Q / E en QWERTY).
- Le jeu reste entièrement jouable pendant que la vue tourne : toucher, vagues, courants et découvertes marchent à tout angle.
- Nouveaux boutons à droite, sous la pause : tourner de 45° à gauche ou à droite (rotation lissée), et une boussole qui montre l'orientation ; la toucher ramène la vue de départ (par le chemin le plus court, en même temps que le recentrage). Une bulle d'aide explique le geste tant que le joueur n'a jamais tourné la vue.
- Sous l'eau : garder le doigt posé fait nager vers ce point (la caméra vire doucement vers le doigt) ; deux doigts tournent la vue à 360° et la déplacent ; toucher un animal aquatique le fait suivre par la caméra pendant 6 s ; une flèche au bord de l'écran montre l'animal caché le plus proche, la toucher y emmène. Ordinateur : flèche haut / bas (W / S) pour nager. On glisse le long des berges sans jamais sortir de l'eau, et les rayons de soleil suivent le nageur.
- Fichiers : `Scripts/Camera/LoomaCameraRig.cs` (RotateBy, EndRotate, RotateStep, Heading, recentrage de l'orientation), `Scripts/Input/LoomaGestures.cs` (rotation à deux doigts, souris, clavier ; DoTap inchangé), `Scripts/Underwater/LoomaDive.cs`, nouveau `Scripts/UI/LoomaCameraControls.cs`, une ligne de `Scripts/UI/LoomaHud.cs` (IsOverUI), README.
- Ajouts d'Elie (15/12/2026) : « les animaux sont trop petits et pas visibles », « la plateforme où on cherche les animaux en plein écran », « des zooms précis et beaux ».
  - Tous les animaux des niveaux 1,45 fois plus gros (`LoomaLevel.CreatureVisualScale`, appliqué aussi à la petite faune d'ambiance).
  - En portrait, la plateforme remplit l'écran en hauteur (moins de recul, on coupe un peu les côtés au lieu de laisser du vide), et le niveau démarre 12 % plus près.
  - Zoom bien plus proche (distance minimale 3,2 m au lieu de 6,5 m) ; la molette zoome vers le point sous le curseur, en douceur (`LoomaCameraRig.ZoomAt`) ; le pincement reste ancré entre les deux doigts.
  - Fichiers en plus : `Scripts/Core/LoomaLevel.cs`, `Scripts/Creatures/LoomaAmbientFauna.cs`.
- Vérification (15/12/2026, Unity en mode Play, stony_01 et coral_kingdom_01) : test de plongée OK ; nouveau test `Editor/LoomaRotateTest.cs` : rotation 4 × 90° revenue à 0°, aucun vide visible derrière la plateforme à 0°, 90°, 180° et 270° (mesure sur fond magenta), plateforme plein écran en portrait 1080×1920, 3 à 17 animaux en vue (taille médiane 80 à 150 px sur 1920, 290 à 335 px au zoom 3,2), plongée + rotation 90° + nage sans sortir de l'eau, aucune erreur dans le log. Captures `docs/captures/v11_*.png`, rapport `docs/captures/v11_rapport.txt`. Build web testé dans WebKit (profil iPhone).
- Correctif trouvé par le test : sous l'eau, en nageant vers une berge, la caméra pouvait remonter à 6 cm sous la surface ; le plan proche de la caméra coupait alors la surface (bande floue en haut de l'écran). Elle reste maintenant à 16 cm sous la surface au minimum (`LoomaDive.UnderPose`).
- Visuels inchangés (placeholders procéduraux). Aucun asset approuvé touché.

## v1.0 — 15/12/2026 — Les 66 niveaux se finissent tous (concept_review)

Suite de « les animaux faciles à trouver, les gens sont trop bloqués » : examen des 21 niveaux signalés par la vérification automatique de la v0.9.3 (168 parties réussies sur 217).

- **Cause principale** : les animaux perchés (chouettes, engoulevent, ibijau, tichodrome, paresseux, nasique, iguane, loir) et les oiseaux en vol ne se découvraient pas au toucher. Le jeu comparait la distance au point touché *au sol*, qui tombe loin derrière un animal à 1,5 m de haut vu en plongée ; et un oiseau qui s'envolait ne pouvait plus être découvert.
- **Correctif** : toucher l'animal à l'écran suffit. Le jeu regarde le long de la ligne de visée du doigt (0,55 m + taille de l'animal), pour les animaux d'ambiance comme pour les animaux principaux (`LoomaAmbientFauna.DiscoverAlongRay`, `LoomaGestures.DiscoverAlongRay`). Un oiseau parti hors de l'écran n'est pas compté.
- **Animaux de tronc dans la zone visible** : ils choisissent un arbre où la caméra peut aller ; s'il n'y en a pas, un rocher ou un talus de la rive dans la zone de défilement.
- **Étoile d'aide** : elle montre l'animal le plus visible, dans la zone visible, jamais un oiseau en train de partir (elle vise alors son perchoir).
- **Grotte de cristal (Stony 06)** : la crevette n'avait aucun creux de racines où apparaître (le jeu la retirait de la liste). Elle a maintenant un creux de secours dans l'eau de la zone visible.
- **Vérification** : 217 parties sur 217 réussies, 66 niveaux, niveau suivant débloqué à chaque fois, aucun animal hors de vue (`docs/audits/audit_v10_tous_niveaux.txt`). Le test accepte 7 m hors cadre pour les animaux qui volent (au lieu de 4 m), car ils reviennent.
- Fichiers : Creatures/LoomaAmbientFauna.cs, Input/LoomaGestures.cs, Core/LoomaLevel.cs, Editor/LoomaLevelAudit.cs.

## v0.9.10 — 15/12/2026 — « Le chemin de la repentance » devient la seule musique du jeu

Demande d'Elie : « je veux que Chemin de la repentance soit le son par défaut du jeu, qu'il remplace toutes les chansons et qu'il joue dès le lancement du jeu ».

- Audio/LoomaMusic.cs : `SingleSong = true` ; toute musique demandée (thème principal, accueil, thèmes d'univers, champ `music` d'un niveau) joue `music_chemin_de_la_repentance`. Le morceau continue sans recommencer d'une scène à l'autre. Les jingles et bruitages ne changent pas.
- UI/LoomaApp.cs : la musique démarre en tout premier, pendant l'écran d'ouverture Stony AI, au lieu d'après la construction de la carte.
- Musique continue sur tous les écrans (accueil, carte, page d'un univers, niveaux) : si le morceau n'a pas pu se charger ou s'est arrêté, il est relancé toutes les 3 s (LoomaMusic.Update).
- Navigateur : le son ne peut démarrer qu'au premier toucher (règle des navigateurs, surtout sur iPhone).
- Les autres musiques restent dans le projet, inutilisées (retour possible avec `SingleSong = false`). Pendant ce réglage, un remplacement de thème d'univers poussé par l'espace admin n'est pas joué ; un remplacement de `music_chemin_de_la_repentance` l'est.

## v0.9.9 — 15/12/2026 — Plongée : étiquette « Sous l'eau » sous le compteur, finition bleu marine de l'interface (concept_review)

- Sous l'eau, l'étiquette « Sous l'eau n/4 » est descendue sous le compteur du haut (feuilles et cristaux) et sous la fiche de découverte : plus de chevauchement (`Scripts/Underwater/LoomaDive.cs`).
- Même publication que la finition bleu marine de l'interface (PR 11, LoomaAppUI et LoomaUIKit).

## v0.9.8 — 15/12/2026 — Plongée : animaux plus gros, bulles discrètes (concept_review)

Retour d'Elie sur la v0.9.7 : « oui corrige » (animaux trop petits à l'écran, grosses bulles floues devant la caméra).

- Animaux sous l'eau 1,8 fois plus gros (`LoomaUnderwaterLife.VisualScale`), zone de toucher agrandie d'autant.
- En plongeant, la caméra arrive plus près (1,05 m au lieu de 1,5 m) et le point d'intérêt avance jusqu'à l'animal le plus proche.
- Bulles 2 à 3 fois plus petites ; celles de l'entrée dans l'eau partent 1,3 m devant la caméra, plus bas, et ne sont plus que 6 ; les bulles s'effacent dès 0,85 m de l'objectif.
- Taille minimale à l'écran de 0,3 m pour les plus petites espèces (larves, crevettes, tétras) : `LoomaUnderwaterLife.MinVisualSize`.
- Plan de coupe proche de la caméra sous l'eau porté à 0,25 m : une tige collée à l'objectif ne masque plus la moitié de l'écran.
- Test en mode Play (Direct3D 11) sur stony_01, coral_kingdom_01, forgotten_waters_01 : tout est bon, captures `docs/captures/plongee_*.png`.
- Fichiers : `Scripts/Underwater/LoomaUnderwaterLife.cs`, `Scripts/Underwater/LoomaDive.cs`.

## v0.9.7 — 15/12/2026 — Plongée sous l'eau — Zoomer dans l'eau pour voir l'écosystème (concept_review)

Demande d'Elie : « Développe aussi l'eau, il faut que les gens zooment dedans et voient l'écosystème à l'intérieur. »

- **Entrer dans l'eau** : zoomer encore quand la caméra est déjà au plus près, au-dessus de l'eau (pincer ou molette), ou toucher le bouton « Plonger » (en bas à gauche, visible quand on est assez près de l'eau). La caméra pique, traverse la surface (éclaboussure, ondes, gerbe de bulles) et se redresse sous l'eau.
- **Sous l'eau** : brume turquoise d'après la palette du niveau, étalonnage et vignette (pas de vignette dans le navigateur), rayons de soleil réfractés, particules en suspension, son étouffé (applis seulement). Glisser = regarder autour ; toucher le fond = nager jusque-là ; toucher un animal = le découvrir ; pincer / molette = s'approcher ; écarter encore ou « Remonter » = retour à la surface, au-dessus de l'endroit exploré.
- **Herbiers** (toujours présents, visibles aussi de la surface à travers l'eau) : vallisnérie en rubans, potamots, myriophylles, tiges des nénuphars jusqu'au fond, moules et branches immergées en eau douce ; anémones, éventails de mer et zostères au lagon ; varech au large ; concrétions et algues lumineuses dans la grotte. Deux maillages fusionnés (deux appels de rendu) ; 70 touffes au plus dans le navigateur, 120 dans les applis.
- **Faune cachée du fond** : 3 à 4 espèces par univers (40 en tout, toutes déjà dans le catalogue et traduites), par exemple Stony : épinoche, dytique, écrevisse, chabot. Découvertes bonus : fiche, carnet et +5 Éclats la première fois, +20 Éclats quand toute la vie sous l'eau du niveau est trouvée. Elles ne changent ni les étoiles ni la réussite du niveau ; si l'espèce fait partie du niveau, elle compte normalement.
- **Écosystème réactif** : chaque animal montre un trait réel. Les poissons viennent voir quand on touche le fond et filent si on touche trop près ; l'écrevisse recule d'un coup de queue ; le dytique, les tritons et l'axolotl remontent respirer (petite onde visible depuis la surface) ; le bénitier se ferme ; les méduses pulsent. Les herbiers lâchent des bulles d'oxygène, chaque bulle fait une petite onde en crevant la surface. Les vagues lancées depuis la surface effraient la faune du fond.
- **Statut** : formes **provisoires** générées par le code, comme les autres animaux du prototype. Aucun asset approuvé n'est remplacé.
- **Fichiers** : nouveaux `Scripts/Underwater/` (LoomaDive, LoomaUnderwaterFlora, LoomaUnderwaterLife, LoomaAquaticCritter, LoomaUnderwaterMeshes) ; petites retouches : Camera/LoomaCameraRig.cs (pause pendant la plongée, zoom au-delà du minimum), Input/LoomaGestures.cs (les gestes passent à la plongée), Core/LoomaLevel.cs (1 ligne), Gameplay/LoomaDiscovery.cs (DiscoverBonus), Gameplay/LoomaProgress.cs (AddShards), UI/LoomaHud.cs (zones des boutons).
## v0.9.6 — 15/12/2026 — Musique « Le chemin de la repentance » sur l'accueil, Stony 01 et Dimerss 01

Demande d'Elie : « mets du son sur la page accueil et aussi dans le premier jeu de Stony et celui de Dimerss », avec le morceau « Le chemin de la repentance » (Esaï Smiss feat. Elie Stone).

- **Morceau** : m4a converti en mp3 (192 kb/s, 44,1 kHz) dans Resources/LoomaAudio/Music/music_chemin_de_la_repentance.mp3. Volume baissé de 4,3 dB (−9,8 → −14,3 LUFS) pour être au même niveau que les autres musiques, fondu de 0,8 s au début et 2,4 s à la fin pour une boucle douce.
- **Accueil** (menu et carte du monde) : joue ce morceau au lieu de « The Family Game ». Celui-ci reste pour l'écran d'ouverture Stony AI et sert de repli si le morceau manque.
- **Stony 01 et Dimerss 01** : nouveau champ facultatif `music` dans le JSON d'un niveau (LoomaLayout.music, LoomaMusic.PlayLevel). Les niveaux 02 à 06 gardent le thème de leur univers.
- **Espace admin** : nouvel emplacement `music_chemin_de_la_repentance`, remplaçable en direct comme les autres musiques.
- Fichiers : Audio/LoomaMusic.cs, Audio/LoomaAudio.cs, UI/LoomaApp.cs, UI/LoomaSplash.cs, Core/LoomaLayout.cs, Editor/LoomaLevelSeeds.cs, LoomaLevels/stony_01.json et dimerss_01.json, tools/content-server, MUSIQUES.md, LOOMA_ASSET_MANIFEST.json, LOOMA_LEVEL_DATA.md.

## v0.9.3 — 15/12/2026 — Niveau 3 débloqué, animaux faciles à trouver, nouvel accueil (concept_review)

Demandes d'Elie : bloqué au niveau 3 de Stony ; « les animaux faciles à trouver, les gens sont trop bloqués ».

- **Cause réelle du blocage au niveau 3** : la salamandre n'apparaissait jamais. Test en mode Play avec le code d'origine : 0 salamandre sur 22 parties sur 22 (20 graines, profils web et appli). Les règles de placement (bande étroite de rive côté joueur, 0,7 m libres) ne trouvaient aucune place. Correctif : placement par paliers puis le long de la rive, et garde-fou dans LoomaLevel.Start (une espèce obligatoire sans animal est retirée de la liste et signalée). Après correctif : 22 parties sur 22 réussies, le niveau 4 se débloque.
- **Animaux faciles à trouver (tous les niveaux)** :
  - un toucher à moins de 0,8 m d'un animal obligatoire pas encore trouvé le découvre (animaux scriptés et faune d'ambiance) ;
  - la salamandre et le gammare sortent d'eux-mêmes toutes les 20 à 30 s et restent dehors plus longtemps ; toucher à moins de 3 m du tas de feuilles fait sortir la salamandre ;
  - les petits animaux obligatoires (escargot, gammare, papillon, libellule, petites espèces d'ambiance) sont 30 % plus gros ;
  - repère d'aide : après 20 s sans découverte, une petite étoile dorée scintille dans le décor au-dessus d'un animal à trouver ; elle s'efface quand il est trouvé (Gameplay/LoomaFindHelper.cs) ;
  - astuce « Touche le tas de feuilles qui bouge » (fr / en / es) tant que la salamandre n'est pas trouvée.
- **skyfall_springs_02** : le cincle utilisait une apparence inconnue et n'apparaissait pas (corrigé : « dipper »).
- **Nouvel accueil bleu ciel (îles flottantes, nuages), écran Test, plein écran, police Plus Jakarta Sans** : PR 5 et PR 8 du fil de l'interface, réunies dans cette version.
- **Test rejouable des 66 niveaux** (Editor/LoomaLevelAudit.cs, menu LOOMA > Vérifier les niveaux) : compte les animaux de chaque espèce obligatoire, vérifie qu'ils sont à portée de la caméra, joue la partie et vérifie que le niveau suivant se débloque. Premier passage : 168 parties réussies sur 217 ; les échecs restants (21 niveaux, surtout oiseaux nocturnes et espèces cachées) sont à examiner en v0.9.4. Rapports : docs/audits/.
## v0.9.4 — 15/12/2026 — Accueil « Bleu ciel (île flottante) » (concept_review)

Choix d'Elie du 15/12 sur la carte de décision (« Bleu ciel (île flottante) »), à partir de ses 4 images de référence (« Inspire toi de plusieurs choses ») : île flottante dans un ciel bleu avec cascade, cristaux et oiseaux, villages, logo blanc avec anneau cyan et pousse verte, bouton JOUER vert lumineux.

- **Carte (3D, par le code)** : la mer turquoise est retirée, le fond est un ciel bleu (#5CB3F5). Chaque île flotte au-dessus d'une mer de nuages : dessous rocheux irrégulier qui pend en pointe, rochers suspendus sur les côtés. Le lac de chaque île ouverte déborde en cascade (ruisseau, rideau d'eau, écume, brume). Le phare devient une tour de pierre aux runes bleues, le ponton et les barques sont retirés. Les îles sont reliées par des ponts suspendus de planches et de cordes qui fléchissent au milieu. Des nuages dérivent entre les îles et des oiseaux tournent au-dessus des îles ouvertes en battant des ailes. Lumière ambiante plus claire et bleutée.
- **Caméra d'accueil** : elle reste sur la dernière île ouverte et se balance doucement, au lieu de parcourir toute la chaîne.
- **Thème (toute l'interface)** : fond bleu nuit #0E2A5C → #1A4C9C, verre bleu marine translucide, texte blanc et bleu clair #B9D3F0, secondaire cyan #3FD0FF / #A6E9FF, vert principal #2BD46A (profond #138A43, lumineux #6CFF9A). Bouton JOUER vert #3BE36B → #14B84A, bordure #B6FFC9, lueur verte. L'or reste pour les étoiles et les Éclats.
- **Logo** : LOOMA en blanc avec ombre bleu nuit, anneau cyan incliné autour du second O avec une étincelle qui fait le tour, pousse verte lumineuse qui se balance, slogan encadré de deux traits.
- Aucune fonction retirée : équipe, onglets, écran Test, niveaux et progression inchangés. Pas de boutique (jeu gratuit).
- **Finition (15/12)** : barre d'onglets, pastilles des personnages à retrouver et cartes bloquées passent du vert sombre au bleu marine, pour que tout l'écran suive le thème bleu ciel.
- Fichiers : UI/LoomaApp.cs, UI/LoomaMapProps.cs, UI/LoomaAppUI.cs, UI/Theme/LoomaTheme.cs, UI/Theme/LoomaUIKit.cs.
- Visuels provisoires, à valider par Elie sur téléphone. Aucune référence de l'Art Bible modifiée.

## v0.9.2 — 10/12/2026 — Carte au doigt et écran de jeu épuré réunis (concept_review)

- Version web qui réunit la v0.9.1 (carte à un doigt, monde réactif, 60 i/s adaptatif, son sur iPhone) et le HUD épuré de la PR 3 (une seule pastille découvertes + cristaux, messages courts).
- Astuces mises à jour pour les nouveaux gestes (Gameplay/LoomaLoc.cs) : « Fais glisser un doigt : la carte bouge et l'eau suit ton doigt » et « Touche deux fois pour recentrer, pince pour zoomer » (fr, en, es). L'ancienne astuce « Deux doigts : zoomer et déplacer la vue » est retirée.
- Test WebKit profil iPhone 13 (390×844), niveau Stony 01 : HUD épuré affiché, aucune erreur dans la console, glisser 12,5 i/s (80 ms par image, 95 % des images sous 89 ms), même vitesse qu'au repos (11,8 i/s). Rendu logiciel sans carte graphique : chiffres à comparer entre eux seulement.

## v0.9.1 — 10/12/2026 — Carte au doigt, monde réactif, 60 i/s, son sur iPhone (concept_review)

Demande d'Elie après essai sur iPhone : « je veux que tout bouge comme sur une vraie map », un seul doigt, que chaque mouvement fasse réagir le monde, plus fluide, et la musique ne sortait pas.

- **Carte au doigt (niveaux)** : glisser un doigt déplace la vue, et le point touché reste sous le doigt (aucun lissage pendant le geste). Élan au lâcher, bords souples avec léger rebond, double-toucher pour recentrer, pincer à deux doigts pour zoomer (facultatif, plus aucun geste obligatoire à deux doigts).
- **Le monde réagit au doigt** : en glissant, une traînée d'ondulations suit le doigt sur l'eau, le courant dévie un peu, les roseaux et l'herbe se couchent puis se redressent, les animaux proches s'écartent puis reviennent (nouvel événement `LoomaEvents.Brushed`). Toucher l'eau : éclaboussure et ondes. Toucher un animal : il réagit (inchangé).
- **Fluidité web** : 60 i/s visés au lieu de 30, avec qualité adaptative : si la moyenne passe sous 50 i/s pendant 2 s, la 3D est rendue à 85 %, puis 70 %, puis 60 % de l'écran ; elle remonte quand il y a de la marge. L'interface reste nette.
- **Mesure (WebKit profil iPhone 13, 390×844, rendu logiciel sans carte graphique, donc à comparer entre eux seulement)** : v0.9 au repos 11,4 i/s (87,6 ms par image), en glissant 4,8 i/s (209 ms, pire 969 ms). v0.9.1 au repos 12,1 i/s (82,7 ms), en glissant 12,5 i/s (80,3 ms, pire 91 ms) : le glisser ne fait plus chuter l'image.
- **Son sur iPhone** : la page se déclare lecteur de musique (`navigator.audioSession.type = "playback"`, iOS 17+), donc le son sort même avec le bouton silencieux ; en secours, un son HTML silencieux en boucle démarre au premier toucher ; le contexte audio de Unity est relancé au premier toucher et au retour sur la page. Vérifié dans Chrome : musiques téléchargées (200), contexte audio « running » après un toucher, aucune erreur de décodage. Le WebKit de test sous Windows n'a pas de Web Audio : l'essai final doit se faire sur le vrai iPhone.
- Pouvoirs : déclenchés par boutons, aucun ne dépendait du glisser, rien à déplacer. Aucun fichier HUD ni notification modifié.
- Fichiers : Input/LoomaGestures.cs, Camera/LoomaCameraRig.cs, Core/LoomaWebProfile.cs (LoomaAdaptiveQuality), Core/LoomaEvents.cs, Creatures/LoomaAmbientFauna.cs, World/LoomaReed.cs, WebGLTemplates/LOOMA/index.html.

## 2026-12-09 — Prototype jouable Stony 01 « The Green Entrance » (v0.1.0)

- **Quoi :** premier niveau jouable, entièrement construit par le code (aucun modèle 3D importé).
- **Pourquoi :** tester les gestes sur l'eau (ondulation, vague, courant) et la boucle de découverte des espèces sur téléphone.
- **Statut :** visuels **provisoires**, non soumis à validation. Ils ne remplacent ni ne modifient aucune référence de l'Art Bible.
- **Cohérence avec la direction artistique v1.0 :** palette Stony (émeraude, turquoise, mousse, pierre, soleil chaud),
  diorama miniature à falaises, eau turquoise transparente, végétation variée, éclairage doux à contre-jour, caméra rapprochée.
- **Fichiers :** `Assets/LOOMA/Scripts/Core/LoomaPalette.cs` (couleurs), `Assets/LOOMA/Shaders/*` (eau, végétation),
  `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs` (décor), `Assets/LOOMA/Scripts/Creatures/LoomaCreatureMeshes.cs` (animaux).
- **Espèces présentes :** grenouille verte, vairon, truite fario, libellule, papillon citron, escargot.
- **À faire avant validation :** recaler la palette et les proportions sur les planches approuvées ; remplacer les placeholders par les modèles Blender / artiste 3D.

## 2026-12-09 — Décor réaliste Stony 01 (branche `decor-realiste`, phases 1 à 3)

- **Quoi :** le décor du niveau passe de formes procédurales à des éléments scannés et texturés.
  - *Phase 1 :* 31 variantes Poly Haven (CC0) allégées dans Blender pour mobile : 13 rochers moussus, 2 souches,
    un tronc mort, 4 fougères, 9 arbustes, mousse (et un bloc de racines non placé). LOD1 ≈ 25 % des triangles.
  - *Phase 2 :* 5 arbres de l'Art Bible fabriqués dans Blender (`tools/make_trees.py`) : chêne, saule pleureur,
    bouleau, aulne, jeune arbre. Branches scriptées, écorces scannées CC0, feuilles recomposées à partir de feuilles
    scannées (alpha découpé), saule en brins pendants. LOD0 1 500 à 6 300 triangles, LOD1 400 à 1 900.
  - *Phase 3 :* sol texturé (shader `LOOMA/Terrain`) : herbe, terre forestière, mousse, galets du lit de la rivière,
    vase de berge, mélangés par hauteur en projection monde ; caustiques gardées sous l'eau. Herbe procédurale réduite.
- **Pourquoi :** demande d'Elie (« écosystème beaucoup plus réaliste, arbres beaux et bien réels »), option choisie
  « Blender + vraies textures », puis « arbres + sol texturé » après validation de la phase 1.
- **Placement écologique :** rochers moussus et souches près de l'eau, fougères à l'ombre, saules et aulnes au bord
  de l'eau, chênes sur les hauteurs, bouleaux en lisière, terre sous les houppiers, galets au fond, vase sur la berge.
  Le premier plan de la caméra reste dégagé. Le décor procédural reste en secours si un asset manque.
- **Budget mobile :** 176 objets nature ; scène ≈ 321 000 triangles dans le pire cas (tout en LOD0), moins en jeu
  car les arbres éloignés passent en LOD1. Mesure de rendu indicative sur le PC d'Elie (Intel HD 520, réglages
  « Mobile », 1280 × 720, rendu seul) : décor d'origine 14,7 ms (≈ 68 img/s), décor réaliste 18,8 ms (≈ 53 img/s).
- **Statut :** **provisoire — non approuvé.** Les phases 1 et 2 ont été montrées à Elie (phase 1 validée pour continuer).
  Aucune référence de l'Art Bible n'est remplacée. Les animaux et nénuphars restent les placeholders procéduraux.
- **Fichiers :** `Assets/LOOMA/Art/Nature/*`, `Assets/LOOMA/Art/Trees/*`, `Assets/LOOMA/Art/Ground/*`,
  `Assets/LOOMA/Art/Materials/*`, `Assets/LOOMA/Art/LOOMA_ASSET_MANIFEST.json`, `Assets/LOOMA/Shaders/LoomaTerrain.shader`,
  `Assets/LOOMA/Shaders/LoomaStylizedLit.shader` (texture + découpe alpha + instancing), `Assets/LOOMA/Scripts/World/LoomaNatureAssets.cs`,
  `Assets/LOOMA/Scripts/World/LoomaEnvironmentBuilder.cs`, `Assets/LOOMA/Editor/LoomaNatureImporter.cs`, `Assets/LOOMA/Editor/LoomaCapture.cs`.
- **Captures :** `docs/captures/phase1_decor_stony01.png`, `phase2_arbres_planche.png`, `phase2_arbres_ensemble.png`,
  `phase3_sol_jeu.png`, `phase3_sol_ensemble.png`.
- **À revoir :** contraste entre décor réaliste et animaux/nénuphars stylisés ; feuilles de chêne non lobées (feuilles
  scannées génériques) ; mesure des fps sur un vrai téléphone Android et iPhone.

## 2026-12-09 — Petite cascade et décor enrichi, Stony 01 (branche `decor-realiste`)

- **Demande d'Elie :** « il manque la petite chute d'eau, et ajoute du décor ».
- **Cascade à la source du ruisseau :** paroi raide d'environ 1,3 m derrière la source (terrain), encadrée par
  13 rochers moussus scannés ; la paroi prend la texture galets/mousse au lieu de l'herbe. Nappe d'eau courbée
  (profil de chute) avec le nouveau shader `LOOMA/Waterfall` : turquoise transparent, bandes d'écume qui défilent
  vers le bas. Disque d'écume animé au pied, éclaboussures (40 particules max) et brume légère (16 max) avec le
  shader `LOOMA/SoftParticle`. Ondulations continues dans l'eau au point d'impact (remplacent le bouillonnement
  de la source) et courant du ruisseau ~1,9 fois plus fort au pied de la chute. Toucher la cascade : grosse
  éclaboussure, vague, son « splash ». Son en boucle « waterfall_loop » (fourni par l'équipe, silence s'il manque,
  nom ajouté dans `Resources/LoomaAudio/LISEZMOI.txt`).
- **Décor enrichi :** 10 arbres de plus au fond et sur les côtés (30 au total, mêmes 5 essences, tailles et rotations
  variées) ; sous-bois au pied des arbres (fougères, petits arbustes, mousse) ; sous-bois général 70 → 90 ;
  12 touffes de fleurs sauvages en lisière ; 9 touffes d'iris d'eau (jaunes et violets) au bord calme du bassin,
  pas sur le bord avant ; roseaux 16 → 24 ; second tronc mort couché (Poly Haven `dead_tree_trunk_02`, 3 143 tris) ;
  12 branches mortes au sol (Poly Haven `dry_branches_medium_01`, ~1 450 tris, LOD1 ~300) ; 26 pierres scannées le
  long des berges du ruisseau ; colonies de champignons au pied des souches et du second tronc. La ligne de vue
  caméra → cascade et le premier plan devant le bassin restent dégagés.
- **Budget :** 282 objets nature (176 avant) ; scène ≈ 394 000 triangles dans le pire cas (tout en LOD0), au-dessus
  de la cible de 300 000 : en jeu, les arbres éloignés et les petits objets sont en LOD1. Mesure de rendu indicative
  sur le PC d'Elie (réglages « Mobile », 1280 × 720) : 18,3 à 18,9 ms par image au mieux (≈ 53 à 55 img/s, objectif
  ≥ 45 tenu), soit autant qu'avant ces ajouts. Les mesures variaient beaucoup car d'autres programmes chargeaient
  le processeur (jusqu'à ≈ 19 img/s dans les pires essais). À confirmer sur un vrai téléphone.
- **Statut :** **provisoire — non approuvé.**
- **Fichiers :** `Assets/LOOMA/Shaders/LoomaWaterfall.shader`, `Assets/LOOMA/Shaders/LoomaSoftParticle.shader`,
  `Assets/LOOMA/Scripts/Water/LoomaWaterfall.cs`, `LoomaWater.cs`, `LoomaFlow.cs`, `Scripts/Audio/LoomaAudio.cs`,
  `Scripts/Core/LoomaTerrainShape.cs`, `Scripts/Core/LoomaLevel.cs`, `Scripts/World/LoomaEnvironmentBuilder.cs`,
  `Scripts/World/LoomaNatureAssets.cs`, `Editor/LoomaNatureImporter.cs`, `Editor/LoomaSetup.cs`, `Editor/LoomaCapture.cs`,
  `Art/Nature/Dead_Trunk_02/*`, `Art/Nature/Branches/*`, `Art/LOOMA_ASSET_MANIFEST.json` (46 assets).
- **Captures :** `docs/captures/cascade_proche.png`, `cascade_jeu.png`, `cascade_ensemble.png`.

## 2026-12-10 — Niveau Stony 02 « Little River » (branche `niveau-02-little-river`)

- **Demande d'Elie :** continuer la suite du jeu dans l'ordre (univers Stony, niveau 02).
- **Géographie :** une petite rivière qui serpente sur tout le diorama (12 points de tracé), plus large que le
  ruisseau du 01 (1,25 → 1,7 m contre 0,7 → 1,1 m) et plus profonde (0,6 m). Elle part d'une cascade de 1 m au
  nord-ouest et se termine dans un bassin calme au sud-est. Deux petits rapides : lit relevé, pierres scannées qui
  affleurent, courant ×1,7 et surface qui frémit sans arrêt. Gué de 4 pierres plates. Courant naturel 0,95 m/s
  (0,55 dans le 01). Mêmes assets nature, même style verrouillé, même eau interactive : aucun asset remplacé.
- **Espèces à découvrir (5) :** truite fario et vairon dans le courant, martin-pêcheur (nouveau : perché au bout
  d'une branche au-dessus de l'eau, il plonge quand on touche l'eau près de lui, ou tout seul de temps en temps),
  libellule, escargot sur le tronc mort. Papillons présents pour l'ambiance, pas à découvrir. Pas de grenouille ni de
  nénuphars dans ce niveau. Le martin-pêcheur est une forme provisoire en attendant le modèle de l'artiste 3D.
- **Progression :** à la fin du 01, l'écran « Bravo » propose « Niveau suivant » (FR « Niveau suivant », EN « Next
  level », ES « Siguiente nivel ») qui ouvre le 02. Les deux scènes sont dans les Build Settings, 01 en premier.
- **Code :** la géographie de chaque niveau vit dans `Scripts/Core/LoomaLayout.cs` ; `LoomaTerrainShape` lit le
  niveau courant (le 01 garde exactement ses valeurs). Liste d'espèces par niveau dans `LoomaDiscovery`.
  Nouveau menu « LOOMA > Créer ou recréer le niveau 02 Little River » et « Ouvrir le niveau 02 Little River ».
- **Budget :** 311 objets nature, ≈ 438 000 triangles dans le pire cas (tout en LOD0), moins en jeu grâce aux LOD.
  Mesure indicative sur le PC d'Elie (réglages « Mobile », 1280 × 720, rendu seul) : 21,2 ms par image
  (≈ 47 img/s), PC partiellement occupé par d'autres programmes. À confirmer sur téléphone.
- **Son :** `kingfisher_call` ajouté dans `Resources/LoomaAudio/LISEZMOI.txt` (fourni par l'équipe).
- **Statut :** **provisoire — non approuvé.**
- **Captures :** `docs/captures/niveau02_jeu.png`, `niveau02_ensemble.png`, `niveau02_cascade.png`.

## 2026-12-10 — Niveau Stony 03 « The Hidden Pond » (branche `niveau-03-hidden-pond`)

- **Demande d'Elie :** continuer la suite du jeu dans l'ordre.
- **Géographie :** un grand étang caché, profond (1,6 m) et calme, au centre du diorama, alimenté par un mince filet
  d'eau qui tombe d'un petit rebord (0,7 m). Courant presque nul (0,25 m/s) et eau qui amortit moins les vagues :
  les ondulations portent loin sur toute la surface. 18 nénuphars (certains en fleurs), 36 roseaux, souches et
  rochers moussus, tronc mort. Mêmes assets nature, même style verrouillé : aucun asset remplacé.
- **Ambiance « sous-bois » :** canopée plus dense autour de l'étang (30 arbres + 16 en lisière au lieu de 20 + 10),
  plus de buissons et de fougères, soleil plus doux et plus chaud, lumière ambiante verte et feutrée, brume plus
  proche, et 6 rayons de soleil doux qui traversent les feuillages jusqu'à l'eau.
- **Espèces à découvrir (5) :**
  - **cistude** (nouvelle) : elle se dore sur un rocher de l'étang ; si on touche l'eau près d'elle ou qu'une vague
    arrive, elle glisse dans l'eau, nage, montre la tête pour respirer puis regrimpe ;
  - **héron cendré** (nouveau) : il marche lentement dans l'eau peu profonde du bord, guette et pêche d'un coup de
    bec ; si on touche trop près, il s'envole un peu plus loin ;
  - **salamandre tachetée** (nouvelle) : cachée sous un tas de feuilles au bord de l'eau (les feuilles frémissent de
    temps en temps) ; elle sort quand on touche ou qu'on écarte la végétation près du tas, puis retourne se cacher ;
  - grenouille sur les nénuphars, papillons citron.
  Vairons et libellules sont présents pour l'ambiance. Les trois nouveaux animaux sont des formes provisoires en
  attendant les modèles de l'artiste 3D.
- **Progression :** l'écran de fin du 02 propose maintenant « Niveau suivant » vers le 03 (FR/EN/ES). Les trois
  scènes sont dans les Build Settings. Menu « LOOMA > Ouvrir le niveau 03 The Hidden Pond ».
- **Non-régression :** les niveaux 01 et 02 donnent exactement les mêmes objets et triangles qu'avant (vérifié).
- **Budget :** 325 objets nature, ≈ 463 000 triangles dans le pire cas. Mesure indicative sur le PC d'Elie
  (réglages « Mobile », rendu seul) : 23,1 ms par image (≈ 43 img/s), PC occupé par d'autres programmes. Un peu
  sous l'objectif de 45 : si le téléphone le confirme, on réduira les fougères et buissons du sous-bois.
- **Sons :** `heron_call` et `leaves_rustle` ajoutés à `Resources/LoomaAudio/LISEZMOI.txt` (fournis par l'équipe).
- **Statut :** **provisoire — non approuvé.**
- **Captures :** `docs/captures/niveau03_jeu.png`, `niveau03_ensemble.png`.

## 2026-12-10 — Niveaux pilotés par des données (branche `niveaux-donnees`)

- **Demande d'Elie (via le plan) :** préparer l'espace admin en rendant chaque niveau modifiable à distance.
- Chaque niveau est maintenant un fichier JSON (`Resources/LoomaLevels/stony_01..03.json`) : univers, noms FR/EN/ES,
  terrain, eau, espèces, population, palette et lumière, découverte principale. Format décrit dans
  `docs/LOOMA_LEVEL_DATA.md`.
- **Aucun changement visuel :** 01, 02 et 03 donnent exactement les mêmes objets et triangles qu'avant (vérifié).
- **Statut :** provisoire — non approuvé.

## 2026-12-10 — Niveau Stony 04 « Living Roots » (branche `niveau-04-living-roots`)

- **Géographie :** un grand bassin peu profond (1 m) alimenté par un ruisseau, traversé par 5 murs de racines
  immergées qui partent tour à tour des deux rives. Chaque mur est une suite d'arcs de racines moussues qui sortent de
  l'eau et replongent, avec des radicelles ; un faisceau de grosses racines sort de la rive à son départ.
- **Mécanique signature : les courants guidés.** Les racines sont des obstacles pour les courants : quand on glisse
  le doigt, le courant suit les chenaux et contourne les murs. Les gammares cachés dans les creux entre les racines
  sortent quand on leur amène un courant (ou si on touche juste au-dessus) ; un petit frémissement trahit leur cachette.
- **Espèces à découvrir (4) :** loutre (nage dans les chenaux, se laisse porter par les courants, flotte sur le dos,
  plonge si on touche près d'elle), écureuil roux (trotte sur la rive, grignote, grimpe à un arbre si on le dérange),
  gammare (crevette d'eau douce), vairon. Formes provisoires en attendant l'artiste 3D.
- **Outils :** fenêtre « LOOMA > Niveaux… » pour ouvrir ou créer n'importe quel niveau à partir de ses données ;
  les Build Settings se remplissent automatiquement d'après les fichiers de niveaux.
- **Progression :** « Niveau suivant » du 03 vers le 04 (FR/EN/ES).
- **Budget :** 281 objets nature, ≈ 410 000 triangles dans le pire cas. Mesure indicative (réglages « Mobile », PC
  d'Elie occupé) : 21,6 ms par image (≈ 46 img/s).
- **Sons :** `otter_squeak`, `squirrel_chatter` ajoutés à la liste des sons à fournir.
- **Statut :** **provisoire — non approuvé.** Captures : `docs/captures/niveau04_jeu.png`, `niveau04_ensemble.png`.

## 2026-12-10 — Musiques et petits sons (branche `musique-integration`)

- **14 musiques d'Elie** (Resources/LoomaAudio/Music, tableau MUSIQUES.md) : thème principal + un thème par univers
  (les 11 univers en ont un) + 2 en réserve. 7 sont **provisoires** (Frozen Highlands, Mangrove World, Amberfen,
  Deep Blue, Skyfall Springs, réserves 1 et 2) : marqués `audio_provisoire` dans le manifeste et dans `LoomaMusic.Provisional`.
  Licence des morceaux provisoires à vérifier avant toute publication sur les stores.
- **Lecteur de musique `LoomaMusic`** : un seul lecteur commun à toutes les scènes, fondu enchaîné doux (2,5 s) d'un
  morceau à l'autre, boucle, volume = réglage Musique (sauvegardé). Chaque niveau joue le thème de son univers.
  Un fichier du même nom dans `LoomaContent/audio/` (déposé plus tard par l'espace admin) remplace celui du jeu.
  Morceau absent = silence, sans erreur.
- **Import mobile automatique** : Streaming, Vorbis 70 %, sans préchargement (jingles : en mémoire).
- **18 sons provisoires synthétisés** (SONS_PROVISOIRES.md, générateur dans tools/audio) : clic sur tous les boutons,
  eau, découverte, récompense, jingles (découverte, niveau réussi, personnage retrouvé, médaille, univers terminé)
  avec effacement léger de la musique pendant le jingle.
- **Statut :** **provisoire — non approuvé.**

## 2026-12-10 — Faune d'ambiance, progression et version test téléphone (branche `dev`)

- **Quoi :** beaucoup plus d'animaux dans Stony 01 à 04, tous **provisoires** (formes simples à remplacer par les modèles de l'artiste 3D).
  - Animaux à l'écran par niveau : 01 = 142, 02 = 94, 03 = 147, 04 = 79. De 10 à 12 sortes d'ambiance par niveau.
  - Chaque animal fait moins de 500 triangles. Ils sont dessinés par lots (instanciation GPU), sans collider.
  - Les animaux loin de la caméra sont mis à jour une image sur quatre. Leur nombre est divisé par deux en mode 30 images/s.
  - Espèces rares à découvrir (conditions entre parenthèses) :
    - 01 : rouge-gorge (le laisser approcher), hérisson (toucher le tas de feuilles) ;
    - 02 : bergeronnette des ruisseaux (se pose sur les pierres du gué), écrevisse à pattes blanches (sort quand l'eau est calme) ;
    - 04 : pic épeiche (suivre le tambourinage), lucane cerf-volant (se pose sur une racine).
  - Réactions :
    - les bancs de vairons fuient le doigt et suivent un courant doux ;
    - les oiseaux s'envolent quand on touche fort ;
    - les grenouilles plongent, le mulot se cache, le hérisson se met en boule.
  - Lisibilité sur téléphone : les petits animaux sont agrandis (×1,2 à ×2,6), dans le style diorama, et les vairons nagent juste sous la surface.
- **Mesures** (rendu seul, PC d'Elie, décor réaliste, sans → avec faune) :
  - 01 : 18,0 → 20,1 ms
  - 02 : 19,0 → 18,6 ms
  - 03 : 17,1 → 18,7 ms
  - 04 : 16,9 → 19,6 ms
  - Soit 50 images/s ou plus partout, au-dessus de l'objectif de 45.
  - Captures avant / après : `docs/captures/faune_stony_0N_avant.jpg` et `_apres.jpg`.
- **Progression :**
  - un niveau s'ouvre quand le précédent est réussi ;
  - sauvegarde locale des niveaux réussis, des étoiles, des espèces et des Éclats ;
  - de 1 à 3 étoiles (1 = réussi, 2 = une espèce rare, 3 = tout trouvé) ;
  - compteur « Découvertes x/y », liste de tâches à cocher, écran de fin avec étoiles et Éclats gagnés ;
  - menu « LOOMA → Réinitialiser la progression ».
- **Version test téléphone :**
  - écran « Test », présent seulement dans les versions de test (symbole `LOOMA_TEST`) : tous les niveaux ouverts, images/s, remise à zéro, mode 30 i/s ;
  - menus « LOOMA → Version test » (WebGL pour l'iPhone dans Safari, APK Android) ;
  - modèle de page web `Assets/WebGLTemplates/LOOMA`.
- **Fichiers :**
  - `Scripts/Creatures/LoomaAmbientFauna.cs`, `AmbientMeshes.cs`, `Scripts/Gameplay/LoomaProgress.cs`, `Scripts/UI/LoomaTestScreen.cs` ;
  - `Editor/LoomaBuild.cs`, `Editor/LoomaSelfTest.cs` ;
  - `Resources/LoomaLevels/stony_0N.json` (liste « ambient »).
- **Vérifications :** 0 erreur de compilation ; 18 vérifications automatiques de progression OK.

## 2026-12-10 — Stony 05 « The Great Waterfall », Stony 06 « Crystal Cave », Dimerss 01 à 06 (branche `dev`)

- **Statut :** tout est **provisoire, non approuvé**. Aucune référence de l'Art Bible n'est modifiée ni remplacée.
- **Stony 05 :** grande cascade (2,6 m), bassin profond. Mécanique nouvelle : une vague près du pied de la chute fait
  **sauter la truite** vers le haut de la cascade, ce qui la découvre. Nouvelles espèces d'ambiance : couleuvre helvétique,
  lézard des murailles (à découvrir), martinet noir, hirondelle de rochers.
- **Stony 06 :** grotte aux cristaux, ambiance bleue sombre. Mécanique nouvelle : toucher **8 grappes de cristaux**
  (hexagonales, certaines sous l'eau) les allume ; à 3 cristaux allumés, le **poisson-cristal** (espèce imaginaire,
  clairement signalée comme telle) apparaît.
- **Dimerss 01 à 06 :** Petal Gate, Red Bridge Pond, Lotus Marsh, Tea House Stream, Firefly Falls (crépuscule),
  Blossom Summit. 23 espèces japonaises ajoutées (noms et faits en FR/EN/ES), 4 à découvrir par niveau.
  **Pétales de cerisier** sur l'eau, qui suivent le courant et les vagues : ils rendent les courants visibles.
  Houppiers fleuris roses ajoutés sur les arbres (formes simples, à remplacer par de vrais cerisiers Blender).
- **Mesures (PC d'Elie, rendu seul, décor réaliste + faune) :** Stony 05 20,6 ms, 06 20,4 ms ; Dimerss 01 20,4,
  02 18,9, 03 18,7, 04 19,5, 05 19,0, 06 21,6 ms. Tous ≥ 46 images/s.
- **Limites connues :** pont rouge, salon de thé, lotus et lanternes pas encore modélisés (les niveaux portent leurs noms
  mais le décor reste celui de Stony teinté) ; houppiers fleuris trop ronds ; animaux en formes simples provisoires.
- **Captures :** `docs/captures/Stony_05_*.jpg`, `Stony_06_*.jpg`, `Dimerss_0N_*.jpg`.

## 2026-12-10 — Décor Dimerss (provisoire) et correctif de l'écran Test

- **Décor Dimerss :** pont rouge en arc avec rambardes (niveaux 02 et 04), lanternes de pierre au bord de l'eau
  (tous les niveaux), lotus dressés avec fleurs roses (niveau 03), houppiers fleuris plus fins. Formes simples par le code,
  à remplacer par des modèles Blender. Mesures : Dimerss 02 19,0 ms, 03 18,9 ms. Captures `docs/captures/*_decor.jpg`.
- **Correctif :** l'écran Test promettait d'ouvrir les niveaux bloqués mais le jeu renvoyait au dernier niveau débloqué.
  Les versions téléphone v0.1 / v0.2 avaient ce défaut ; corrigé à partir de la v0.3.

## 2026-12-10 — Wild Jungle 01 à 06 (branche `dev`, statut concept_review)

- **Sources :** index de concepts d'Elie (`docs/design/wild_jungle_concepts_index.json`, branche `design-refs`).
  01 Jungle Gate, 02 Tea River, 03 Lily Lagoon suivent ces concepts. **04 Bromeliad Falls, 05 Canopy Stream,
  06 Flooded Forest sont inventés : provisoire — à valider.**
- **27 espèces ajoutées** (noms et faits FR/EN/ES) : toucan, coati, héliconius, rainette aux yeux rouges, tatou,
  paresseux, capybara, dendrobates (azuré, fraise), tortue de l'Amazone, colibri, néon, dauphin rose, hoazin,
  loutre géante, jacana, caïman (toujours calme et au loin), ibis rouge, martin-pêcheur d'Amazonie, papillon de verre,
  ara rouge, morpho bleu, basilic, discus, arowana, jaguar (discret, au loin), ibijau ; crevettes de verre en ambiance.
- **Décor :** lianes qui bougent au vent sous les houppiers, grandes feuilles au sol, héliconias rouge et jaune.
  Eau couleur thé pour Tea River, crépuscule pour Flooded Forest.
- **Mesures (rendu seul, PC d'Elie) :** 01 20,8 ms, 02 19,0, 03 18,5, 04 17,4, 05 19,2, 06 18,6 ms (≥ 48 images/s).
- **Limites :** nénuphars géants Victoria, courants verticaux des cascades étagées et broméliacées pas encore faits ;
  animaux en formes simples (le dauphin reprend la silhouette de la loutre, en rose).
- **Captures :** `docs/captures/WildJungle_0N_*.jpg`.

## 2026-12-10 — Coral Kingdom 01 à 06 (branche `dev`, provisoire — à valider)

- **Pas encore de fiche Coral Kingdom :** noms de niveaux et espèces provisoires, tirés du dossier (poisson-clown,
  chirurgien, tortue marine, raie, hippocampe). 01 Lagoon Gate, 02 Coral Garden, 03 Turtle Bay, 04 Seahorse Meadow,
  05 Ray Channel, 06 Crown Reef.
- **24 espèces** (FR/EN/ES) dont poisson-clown, chirurgien bleu, tortue verte, raie léopard, raie manta, hippocampe,
  dugong, napoléon, bénitier géant, nudibranche, bernard-l'ermite, gygis blanche ; poissons d'ambiance sergent-major et chromis.
- **Décor :** coraux branchus, coraux cerveaux et gorgones sous l'eau ; cocotiers penchés vers l'eau ; peu d'arbres.
  Nouvelles formes : raie, étoile de mer, hippocampe, bénitier.
- **Mesures :** 01 21,3 ms, 02 17,8, 03 17,7, 04 20,2, 05 17,9, 06 18,4 ms (≥ 47 images/s).
- **Limites :** l'île garde le sol herbeux de Stony teinté sable ; pas encore de vraie plage ni d'eau salée profonde.
- Wild Jungle 02 : le dauphin rose nage maintenant en surface (silhouette provisoire).

## 2026-12-10 — Frozen Highlands 01 à 06 (branche `dev`, provisoire — à valider)

- **Pas encore de fiche :** noms et espèces provisoires, tirés du dossier (omble chevalier, cincle plongeur, saumon…).
  01 Highland Spring, 02 Char Lake, 03 Salmon Leap, 04 Frozen Falls (cristaux de glace à allumer), 05 Reindeer Meadow,
  06 Aurora Tarn (nuit).
- **24 espèces** (FR/EN/ES) : omble chevalier, cincle plongeur, lagopède, lièvre variable, ombre, lemming, plectrophane,
  sterne arctique, saumon atlantique, ours brun (au loin), balbuzard, perle, hermine, tichodrome, arlequin plongeur,
  triton alpestre, renne, renard polaire, aigle royal, bourdon alpin, harfang, bœuf musqué (au loin), cygne chanteur, plongeon catmarin.
- **Décor :** épicéas à étages avec neige posée (à la place des feuillus), plaques de glace au bord de l'eau.
- **Mesures :** 01 19,1 ms, 02 21,4, 03 17,6, 04 19,2, 05 17,8, 06 18,3 ms (≥ 47 images/s).
- **Limites :** le sol n'est pas encore enneigé (texture d'herbe teintée) ; pas d'aurore boréale dans le ciel ;
  grands mammifères (renne, bœuf musqué, ours) en silhouettes très simples, à remplacer en priorité.

## 2026-12-10 — Écran Test tactile + Mangrove World 01 à 06 (branche `dev`, concept_review)

- **Écran Test (versions de test) :** il n'y a plus de défilement. Une rangée d'onglets d'univers, puis les 6 niveaux de l'univers
  choisi en 2 rangées de 3 gros boutons (≥ 44 points). Tout tient sur un écran paysage de 844×390 (iPhone). Version web v0.4.1 sur `webgl-test`.
- **Mangrove World, d'après la fiche** `docs/design/mangrove_world_niveaux_prompts_v1.md` (noms, espèces et quêtes tels quels) :
  01 Root Gate, 02 Mudflat Drums, 03 Pink Lagoon, 04 High Tide Meadow, 05 Canopy Roots, 06 Moon Tide (nuit).
- **20 nouvelles espèces** (FR/EN/ES) : crabe violoniste, périophtalme, crabe rouge des palétuviers, chevalier gambette,
  littorine, spatule rosée, flamant rose, raie pastenague, poisson-archer, lamantin, bébé requin citron, méduse à l'envers,
  nasique, martin-chasseur à collier, roussette, iguane vert, crabe-lanterne (imaginaire), crocodile marin (au loin, calme),
  loutre cendrée, kétoupa brun. Reprises : bernard-l'ermite, aigrette garzette, ibis rouge, tortue verte.
- **Décor :** palétuviers sur racines échasses en arceaux, plantés au bord de l'eau, avec un houppier dense et bas.
- **Mesures :** 01 16,1 ms, 02 15,2, 03 16,4, 04 15,6, 05 16,3, 06 14,9 ms (≥ 61 images/s).
- **Limites :** la marée (basse ou haute toutes les 2 min, pouvoir de Tegra) n'est pas encore jouable ; pas encore de vasière
  ni de plage de sable ; pas encore de plancton lumineux la nuit ; nasique, lamantin et crocodile en formes très simples.

## 2026-12-10 — Amberfen 01 à 06 (branche `dev`, concept_review)

- **D'après la fiche** `docs/design/amberfen_niveaux_prompts_v1.md` : 01 Amber Gate, 02 Sun Stump Pond (nénuphars),
  03 Reed Maze (45 roseaux), 04 Clear Canals (eau claire turquoise), 05 Fossil Bog, 06 Amber Heart (pierres d'ambre à allumer).
- **Eau couleur thé** dans les niveaux 01-03, 05 et 06 ; eau claire au 04 (comme si le Filtre d'ambre de Berry était passé).
- **22 nouvelles espèces** (FR/EN/ES) : agrion jouvencelle, grenouille rousse, courlis cendré, lézard vivipare, dytique,
  rousserolle effarvatte, butor étoilé, busard des roseaux, panure à moustaches, campagnol amphibie, axolotl, triton crêté,
  épinoche, gerris, grue cendrée, bécassine des marais, azuré des mouillères, sympétrum strié, scarabée d'ambre (imaginaire),
  hibou des marais, vison d'Europe, cigogne noire.
- **Reprises :** la cistude et la couleuvre à collier existaient déjà (un seul modèle, une seule fiche, comme le demande la fiche).
  Le sympétrum de la fiche est le **sympétrum strié** (Sympetrum striolatum), distinct de la libellule rouge de Dimerss.
- **Cristaux :** couleur ambre dans Amberfen, bleu glace dans Frozen Highlands.
- **Mesures :** de 16,7 à 17,8 ms par image (≥ 56 images/s).
- **Limites :** l'eau qui s'éclaircit (Filtre d'ambre), les fossiles (Mémoire d'ambre) et la danse des grues ne sont pas encore
  jouables ; pas encore de chemin de planches, de bouleaux, de bruyère ni de droséras ; les pierres d'ambre restent grises tant
  qu'on ne les touche pas.

## 2026-12-10 — Moonlit Lake 01 à 06 (branche `dev`, concept_review)

- **D'après la fiche** `docs/design/moonlit_lake_niveaux_prompts_v1.md` : 01 Silver Shore, 02 Firefly Cove, 03 Beaver Dam
  (petite chute du barrage), 04 Owl Willows, 05 Lantern Depths (lueurs à allumer), 06 Midnight Mirror (nénuphars).
- **Le cycle de la nuit :** la lumière descend progressivement du crépuscule (01) à minuit (06), sans jamais aller au noir
  complet, pour que les animaux restent lisibles sur téléphone.
- **22 nouvelles espèces** (FR/EN/ES) : bihoreau gris, crapaud commun, rat musqué, grèbe huppé, luciole, ver luisant,
  sphinx du liseron, rainette verte, castor, brochet, raton laveur, musaraigne aquatique, chouette effraie, pipistrelle,
  blaireau, méduse lanterne (méduse d'eau douce réelle), silure, anguille, cerf de lune (imaginaire), grand-duc d'Europe,
  engoulevent, carpe miroir.
- **Reprises :** le hérisson et l'écrevisse à pattes blanches existaient déjà (un seul modèle). Le castor n'existait pas encore :
  il est créé ici, et Frozen Highlands pourra le reprendre.
- **Mesures :** de 16,0 à 17,9 ms par image (≥ 56 images/s).
- **Limites :** Vision de lune (Kira) et Reflet de lune (Nima) ne sont pas encore jouables, donc le cerf de lune est visible
  directement ; pas encore de lune dans le ciel, de ponton, de barrage modélisé, de hutte ni de saules creux ;
  castor, blaireau, raton laveur et cerf en formes très simples.

## 2026-12-10 — Deep Blue 01 à 06 (branche `dev`, concept_review)

- **D'après la fiche** `docs/design/deep_blue_niveaux_prompts_v1.md` : 01 Open Sea, 02 Sunset Ballet, 03 Blue Wall (tombant,
  grande chute), 04 Twilight Zone, 05 Midnight Abyss, 06 Whale Song.
- **La descente :** la lumière passe du plein soleil (01) au coucher du soleil (02), puis du bleu du tombant aux profondeurs
  sombres (04-05), avec des lueurs à allumer, et revient au grand bleu (06).
- **23 nouvelles espèces** (FR/EN/ES) : grand dauphin, poisson volant, tortue luth, fou de Bassan, poisson-lune, requin-baleine,
  méduse dorée, requin de récif, nautile, barracuda, espadon voilier, calmar, poisson-hachette, méduse couronne, pieuvre dumbo,
  baudroie abyssale, calmar vampire, poisson-vipère, crevette lumineuse, baleine à bosse, cachalot, globicéphale,
  méduse chanteuse (imaginaire). La raie manta est reprise de Coral Kingdom (un seul modèle).
- **Taille des géants :** baleines, cachalot et requin-baleine sont réduits pour tenir dans le bassin ; ils restent les plus grands.
- **Décor :** îlot du large, presque sans arbres, avec coraux et gorgones sous l'eau.
- **Mesures :** de 15,5 à 17,0 ms par image (≥ 59 images/s).
- **Limites importantes :** la fiche demande un **bloc d'océan flottant** (surface en haut, grande coupe d'eau qui s'assombrit
  vers le fond). Le décor reste pour l'instant une île avec un bassin : c'est le plus gros chantier de cet univers. Carte lumineuse
  (Keys) et Sonar (Kevin) ne sont pas encore jouables. Dauphins, globicéphales et cachalot ont encore des formes provisoires
  (silhouette de loutre ou de poisson). Aux abysses, les petites lueurs sont encore peu visibles.

## 2026-12-10 — The Forgotten Waters 01 à 06 (branche `dev`, concept_review)

- **D'après la fiche** `docs/design/forgotten_waters_niveaux_prompts_v1.md` : 01 Silent Gate, 02 Water Wheels, 03 Sunken Temple
  (nénuphars), 04 Echo Library (sous-bois sombre), 05 Dark Grotto (lueurs), 06 Guardian's Hall.
- **19 nouvelles espèces** (FR/EN/ES), dont beaucoup de « fossiles vivants » : triops, crapaud accoucheur, chevêche d'Athéna,
  chabot, loir, couleuvre vipérine, limule, esturgeon, poisson-poumon, polyptère, protée anguillard, crevette des grottes,
  grand rhinolophe, cœlacanthe, chimère, isopode géant, lys de mer, méganeure (écho imaginaire), Veilleur des eaux (légendaire).
- **Reprises :** lézard des murailles, bergeronnette des ruisseaux, tichodrome échelette, hoazin et salamandre géante existaient
  déjà (un seul modèle chacun).
- **Le Veilleur des eaux** est créé dans le catalogue, mais il n'est **pas placé** dans le niveau 06 : selon la fiche, il n'apparaît
  qu'une fois les 11 lettres de Franck réunies. Le niveau 06 compte donc 3 espèces à découvrir.
- **Décor :** ruines provisoires (colonnes entières ou brisées avec mousse au pied, tambours tombés, linteaux posés sur deux colonnes).
- **Mesures :** de 16,6 à 18,5 ms par image (≥ 54 images/s).
- **Limites :** colonnes encore très simples et trop pâles ; pas de porte de pierre, de roues à eau, de temple, d'étagères ni de
  statue du Gardien ; les états avant/après, Échos du passé (Emile) et Réparation (Benji) ne sont pas encore jouables.

## 2026-12-10 — Skyfall Springs 01 à 06 (branche `dev`, concept_review) — les 11 univers sont posés

- **D'après la fiche** `docs/design/skyfall_springs_niveaux_prompts_v1.md` : 01 Cloud Meadow, 02 Rising Springs (gouttes qui montent),
  03 Ibex Cliffs, 04 Floating Isles, 05 Rainbow Mist (brume), 06 Sky Source (pollen doré). Le ciel s'éclaircit en montant.
- **20 nouvelles espèces** (FR/EN/ES) : marmotte, apollon, accenteur alpin, salamandre noire, hirondelle de rochers, bouquetin,
  gypaète barbu, chamois, martinet des nuées (imaginaire), martinet alpin, niverolle, poisson-nuage (imaginaire), merle à plastron,
  cordulégastre, vautour fauve, colibri arc-en-ciel (imaginaire), faucon pèlerin, grand tétras, chouette de Tengmalm, cerf élaphe.
- **Reprises :** cincle plongeur (fiche européenne de Frozen Highlands), triton alpestre, aigle royal, bourdon des montagnes.
- **Décor :** 9 îlots flottants provisoires (roche en cône renversé coiffée d'herbe) autour de l'île ; ils ne se voient que de loin,
  pas dans la vue rapprochée.
- **Mesures :** de 55 à 59 images/s (rendu réaliste) sur le PC d'Elie.
- **Limites :** pas de mer de nuages, de cascades vers le haut ni de ponts de lianes ; bouquetin, chamois, cerf et marmotte ont encore
  une silhouette provisoire de petit mammifère ; Courant ascendant (Van) et Pluie fine (Leya) pas encore jouables.

## 2026-12-10 — Application : menu, carte du monde, carnet, réglages, crédits (branche `dev`, concept_review)

- **Nouvelle première scène** `Assets/LOOMA/Scenes/App/LOOMA_App.unity` (script `Scripts/UI/LoomaApp.cs`) : écran d'ouverture
  « Stony AI Production », puis le menu principal (Jouer, Carnet, Réglages, Crédits, langue).
- **Carte du monde isométrique** : 11 îles provisoires (une par univers, couleurs tirées de la palette du niveau 01), reliées par des
  pierres ; les univers bloqués sont grisés. On fait glisser la carte ; toucher une île ouvre la liste de ses 6 niveaux (étoiles, cadenas).
  La carte s'ouvre sur l'univers en cours.
- **Bouton « Carte »** dans chaque niveau : retour à la carte, centrée sur l'univers du niveau.
- **Carnet** : 11 onglets, toutes les espèces de chaque univers (? tant qu'elle n'est pas découverte), fiche avec nom latin et anecdote.
- **Réglages** : langue (FR/EN/ES), volume de la musique, volume des sons (nouveau réglage enregistré), économie de batterie 30 i/s,
  effacement de la progression avec confirmation.
- **Crédits** : Elie Stone (Stony AI CEO) et DK Dimercia, Stony AI Production, musique et sons de l'équipe LOOMA.
- **Limites :** îles très simples (cône de roche, disque d'herbe, petits arbres) en attendant les vrais modèles ; pas encore de
  missions des personnages ; les symboles ★ et ‹ ne sont pas dans la police par défaut, d'où des textes simples (« 2/3 étoiles »).

## 2026-12-10 — Marée, eau qui s'éclaircit, pouvoirs, missions (branche `dev`, provisoire)

- **Marée (Mangrove World)** : l'eau monte et descend sur un cycle de 4 minutes (2 min basse, 2 min haute, comme la fiche) ;
  le HUD indique « Marée haute / basse ». Les poissons suivent la surface. Pas encore de deuxième pose des animaux (vase / eau).
- **Eau qui s'éclaircit (Amberfen)** : l'eau est trouble et ambrée au début du niveau et devient claire à chaque espèce trouvée.
- **Pouvoirs des personnages** (`Scripts/Gameplay/LoomaPowers.cs`) : un ou deux boutons en bas à droite, avec temps de recharge,
  dans les 6 univers dont la fiche nomme les pouvoirs : Tegra (Marée, force le changement de marée), Hadassa (Mémoire d'ambre),
  Kira (Vision de lune), Nima (Reflet de lune), Keys (Carte lumineuse), Kevin (Sonar), Emile (Échos du passé), Benji (Réparation),
  Van (Courant ascendant), Leya (Pluie fine). Effets provisoires : repères lumineux au-dessus des espèces à découvrir (et les
  animaux cachés sortent), grande onde depuis le centre, pluie de gouttes sur toute l'eau.
- **Missions** (`Scripts/Gameplay/LoomaMissions.cs`, écran « Missions » du menu) : lit les 23 personnages de la PR 1
  (`Resources/Characters/looma_characters.json`) **si le fichier est présent** ; la PR 1 n'est pas fusionnée, donc l'écran affiche
  pour l'instant « les personnages arrivent avec leur fiche ». Testé dans une copie avec le fichier de la PR : 41 étapes
  « Découvrir … » sur 42 sont reliées au carnet et se cochent toutes seules (manque : le poulpe, absent de Coral Kingdom).
  Les autres étapes (rythmes, mélodies, appuis longs) sont marquées « à venir ».

## 2026-12-10 — Personnages et missions actifs, poulpe (branche `dev`, concept_review)

- **Personnages de la PR 1 copiés dans `dev`** (sans fusionner la PR) : `Assets/LOOMA/Resources/Characters/` (23 portraits et
  `looma_characters.json`). L'écran « Missions » du menu affiche maintenant les personnages de chaque univers, leur pouvoir,
  leur énigme et leurs étapes. Vérification : 23 personnages, 23 portraits chargés, 42 étapes « Découvrir … » sur 42 reliées au carnet.
- **Poulpe** (Octopus vulgaris, FR/EN/ES) ajouté à Coral Kingdom 04 Seahorse Meadow comme espèce bonus, pour la quête d'Alea
  (forme provisoire). Le niveau garde ses 4 espèces principales.

## 2026-12-10 — Espace admin et serveur de contenu (préparés, pas en ligne)

- `tools/content-server/` : serveur Python sans dépendance et espace admin web (niveaux, musiques, retour en arrière,
  historique, mot de passe obligatoire pour publier, vérification des niveaux avant publication). Voir `LISEZMOI.md`.
- `Scripts/Core/LoomaContentSync.cs` : le jeu télécharge les changements publiés au lancement, désactivé tant
  qu'aucun serveur n'est en ligne. Aucun visuel modifié. Rien n'est déployé et aucun compte n'a été créé.

## 2026-12-10 — v0.8.1 : son, portrait, profil navigateur allégé (branche `dev`, concept_review)

Demandes d'Elie après l'essai sur iPhone : « pas de chanson, un bruit bizarre », « mon jeu doit se jouer en portrait »,
« pas fluide, le graphisme a baissé, les doigts répondent mal ».

- **Son** : le « bruit bizarre » venait de deux boucles provisoires que j'avais synthétisées (`water_current`, `waterfall_loop`,
  du bruit filtré). `water_current` jouait en continu dès le début de chaque niveau, et son volume était réajusté à chaque image
  (grésillement sur navigateur). Les deux fichiers sont retirés du jeu et rangés dans `docs/audio_retire_2026-12-10/`
  (récupérables). Le code ne joue une boucle de courant que si l'équipe fournit un vrai son.
  « Pas de chanson » : la version web n'embarquait que le thème principal, et les niveaux demandaient le thème de leur univers.
  Désormais, le jeu joue le thème principal quand le morceau manque, la version web inclut aussi la musique de Stony,
  et la musique se relance au premier toucher (règle des navigateurs). Les musiques sont « Compressed In Memory » sur WebGL.
- **Portrait** (Android, iPhone, web) : réglages d'orientation, page web (message « tiens ton téléphone à la verticale »
  si le téléphone est couché), caméra des niveaux (champ 58°, recul jusqu'à ×1,9, +7° de plongée), carte du monde verticale,
  menu (boutons en bas), carnet, missions, réglages, crédits, écran Test, HUD et boutons de pouvoirs. Voir `docs/LOOMA_ART_BIBLE.md`.
- **Profil navigateur allégé** (`LoomaWebProfile`) : mémoire max 512 Mo, 30 i/s, 3D à 70 %, pas de MSAA, d'anticrénelage ni de HDR,
  pas de bloom ni de vignette (tonemapping et étalonnage gardés), ombres sur 22 m (90 m sur la carte), 25 animaux d'ambiance au plus,
  herbe ÷ 2, versions allégées (LOD1) des plantes et rochers, eau à 30 Hz sur une grille de 0,3 m.
  Les applications Android / iPhone gardent la haute qualité.
- **Toucher** : un toucher court commencé et fini entre deux images (fréquent à 30 i/s) n'est plus perdu.
  La page bloque le zoom à deux doigts, le double-toucher et le rebond de Safari.

## 2026-12-10 — Interface premium v1 (design system, parcours, HUD)

- **Quoi :** nouveau design system d'interface (`Assets/LOOMA/Scripts/UI/Theme/`), toutes les pages refaites :
  accueil, mondes, niveaux, équipe (23 personnages et fiches de mission), carnet, profil, réglages, crédits ; HUD,
  pause, présentation d'un personnage retrouvé, victoire animée, boutons de pouvoirs. Police Outfit (OFL).
- **Pourquoi :** demande d'Elie (« interface premium », design n°3 + identité LOOMA, personnages visibles, parcours clair).
- **Cohérence :** couleurs reprises de `LoomaPalette` et du HUD d'origine, aucune nouvelle palette ; décor 3D et
  assets inchangés. Statut **concept_review**. Détails : `docs/LOOMA_UI_DESIGN_SYSTEM.md`.
- **Fichiers :** `UI/Theme/*`, `UI/LoomaAppUI.cs`, `UI/LoomaHudUI.cs`, `UI/LoomaApp.cs`, `UI/LoomaHud.cs`,
  `Gameplay/LoomaPowers.cs` (boutons), `Gameplay/LoomaProgress.cs` (lecture du meilleur score et des étoiles totales),
  `Resources/Fonts/*`.
- **Fusion avec la v0.8.1 :** la carte du monde garde la version portrait (axe vertical, reconstruction quand le
  téléphone tourne) et le profil navigateur allégé (`LoomaWebProfile.Apply()` au démarrage). L'interface et le HUD
  du design system remplacent les retouches portrait de l'ancien menu et de l'ancien HUD ; ils s'adaptent déjà à la verticale.

## 2026-12-10 — Interface premium : corrections après le premier test Unity (portrait 780×1688)

- **Bloquant corrigé :** `LoomaApp.cs.meta` n'était pas dans le dépôt. Une copie neuve donnait un autre identifiant
  au script, et la scène LOOMA_App restait noire après l'écran Stony AI. Le .meta est ajouté avec l'identifiant attendu
  par la scène (d972c02f…). Les .meta des nouveaux scripts d'interface, du dossier Theme et des polices Outfit sont ajoutés aussi.
- Reflet des boutons principaux : il formait un carré blanc opaque. C'est maintenant un reflet doux et transparent.
- Textes sur une ligne : la taille baisse jusqu'à 70 % si le texte dépasse, puis il est raccourci avec « … ».
  Cela corrige le titre du HUD qui passait sous le bouton pause, « 0/2 personnages » (Mondes) et « Meilleur score » (Niveaux).
- Victoire : la carte est calée sur son contenu (plus de grand vide) et se place pour que les boutons ronds tiennent à l'écran.
  L'astuce du bas et le compteur d'i/s sont masqués derrière les fenêtres.
- Accueil et profil : sans avatar choisi, une icône d'explorateur remplace la lettre « L ».

## 2026-12-10 — v0.9 web : nouvelle interface + chargement rapide (branche `dev`, concept_review)

Elie : « il traîne trop en chargement », puis l'iPhone s'arrêtait à 38 % (« both async and sync fetching of the wasm failed »).
Les fichiers en ligne étaient intacts ; la cause était le poids : 36,9 Mo à télécharger d'un coup, puis à décompresser en JavaScript dans Safari.

- Plus de compression Unity : GitHub Pages compresse lui-même à l'envoi (gzip), le navigateur décompresse nativement.
- Cache navigateur activé (2e ouverture sans retéléchargement) ; noms de fichiers uniques par version (jamais de mélange avec une ancienne copie).
- Version navigateur seulement : textures plafonnées à 512 px (portraits 256 px, logo Stony AI 1024 px), stripping High, code moteur inutilisé retiré,
  écran Unity retiré (l'ouverture Stony AI Production reste). Les applications Android / iPhone gardent la pleine qualité.
- Musiques retirées du téléchargement de départ : lues depuis le dossier `music/` du site au moment voulu (chaque univers a sa musique sur le web).
- Page de chargement : « X Mo sur Y Mo », « Préparation du jeu… », bouton « Réessayer » en cas d'échec.
- Mesures (Chrome, 4G simulée 9 Mbit/s, 170 ms) : transfert 36,9 → 20,0 Mo ; démarrage 76,5 s → 32 s (cache vide), 10,5 s à la 2e ouverture.

## 2026-12-10 — HUD épuré (retour d'Elie sur la v0.9 : « l'écran est surchargé avec plusieurs notifs »)

- **Quoi :** une seule information à la fois, des messages courts qui s'effacent vite, rien au centre de l'écran.
  - Découvertes et score réunis dans **une seule pastille compacte** en haut à gauche (avant : deux grands blocs).
  - Le **nom du niveau** s'affiche 4 s au début, puis s'efface. Restent le bouton retour et le bouton pause.
  - **Nouvelle espèce :** petit bandeau d'une ligne pendant 3,2 s (avant : grande fiche de 5,5 s avec le fait et le nom latin,
    qui restent dans le carnet).
  - **Astuces :** une seule, au début du niveau, puis seulement après 7 s sans toucher l'écran. Elle disparaît dès qu'on touche,
    avec 12 s de pause avant la suivante (avant : elles tournaient sans arrêt en bas de l'écran).
  - **Pouvoirs :** les portraits restent, les noms ne s'affichent que les 5 premières secondes.
  - **Compteur d'images/s** masqué (réactivable pour les tests avec PlayerPrefs `looma_show_fps` = 1).
- **Fichiers :** `UI/LoomaHudUI.cs`, `UI/LoomaHud.cs`, `Gameplay/LoomaPowers.cs`. La caméra et les gestes (fil des niveaux) ne sont pas touchés.
- **Cohérence :** mêmes composants et couleurs du design system. Statut concept_review.

## 2026-12-10 — Bouton « Test » retiré de l'écran de jeu

- Le petit bouton « Test » des versions de développement n'apparaît plus dans les niveaux (il restait sous le bouton pause).
  Il ne s'affiche que dans le menu, en haut au centre, en discret. Fichier : `UI/LoomaTestScreen.cs`. Les versions publiées n'ont toujours pas d'écran Test.

## 2026-12-14 — Refonte de l'accueil et de l'écran Test (maquettes et CSS de référence d'Elie)

- **Pourquoi :** demande d'Elie du 14/12 : un rendu propre, minimaliste, chaleureux et immersif, sans surcharge,
  avec le jeu en plein écran sur iPhone.
- **Palette** (`UI/Theme/LoomaTheme.cs`, `LoomaUIKit.cs`) reprise de son CSS : fond #0D2B25 → #143F36, verre blanc 6 %
  bordé de blanc 14 %, émeraude #1DB982, menthe #38EF7D, bouton principal #3DF2A7 → #18A874 bordé de #A8FFDA, or #F3C96B,
  texte #F4FBF9 et #9EC4BB. Nouvelle surface « Card » (cartes de niveaux, pastilles).
- **Police :** Plus Jakarta Sans (OFL) à la place d'Outfit (Regular, SemiBold, ExtraBold dans `Resources/Fonts`).
- **Accueil :** plus de rayons de lumière en surimpression ; logo crème liseré d'or, pousse menthe ; bouton JOUER avec
  l'icône lecture ; « Prochain niveau : STONY · … » ; encart « Ton équipe 0 / 23 » avec pastilles « ? » sur les portraits ;
  engrenage « Test » qui ouvre l'écran Test (versions de test), sinon les réglages.
- **Carte du monde** (`UI/LoomaMapProps.cs`, `UI/LoomaApp.cs`) : chaque île ouverte devient un petit village
  (2 à 3 maisons aux toits de tuiles ou de chaume, moulin aux ailes qui tournent, phare, potager clôturé, escalier et ponton
  de bois, barques qui se balancent). Mer turquoise #3A9691 → #2B7A78. Formes simples par code, concept_review.
- **Écran Test** (`UI/LoomaTestScreen.cs`, réécrit) : en-tête « LOOMA ✦ · Écran Test · FPS » et pastille dorée des Éclats ;
  barre d'actions sur une ligne (Jouer normalement, 30 FPS ON/OFF, Réinitialiser avec confirmation) ; mondes en pastilles ;
  niveaux en grille de 2 cartes avec miniature (Terminé + étoiles, Ouvert + Jouer, Bloqué avec cadenas). Les crochets
  techniques ont disparu. Miniatures peintes par code (`LoomaUITextures.LevelArt`) ; une image déposée dans
  `Resources/UI/Levels/<univers>_<numéro>` les remplace.
- **Plein écran iPhone** (`WebGLTemplates/LOOMA/index.html`, `Plugins/WebGL/LoomaSafeArea.jslib`) : manifeste « fullscreen »,
  plein écran au premier toucher sur Android, invitation discrète (une fois) à ajouter LOOMA à l'écran d'accueil sur iPhone,
  seul moyen de cacher la barre de Safari. Les zones sûres (encoche, barre du bas) sont lues en CSS et données à l'interface.
## 2026-12-14 — Personnages vivants et prêts pour la 3D (demande d'Elie : « des persos beaux, plus réalistes et présentables »)

- **Quoi :** les personnages ne sont plus des images figées.
  - Fiche de mission, écran « Nouveau personnage », collection : respiration, léger balancement, ombre au sol, halo,
    petit saut quand on les touche (les non retrouvés restent assombris).
  - Scène 3D prête : dès qu'un modèle `Resources/Characters/Models/CHR_xx` existe, il remplace le portrait (éclairage studio
    chaud + contre-jour turquoise, animations Idle / Wave / Cheer, rotation au doigt).
  - Version navigateur : portraits en 1024 px au lieu de 256 px (ils étaient flous en grand).
  - Chaîne de fabrication des modèles : `docs/PERSONNAGES_3D.md`, script Blender `Tools/Blender/looma_character_cleanup.py`,
    menu Unity **LOOMA ▸ Personnages ▸ Préparer les modèles 3D**.
- **Fichiers :** `Scripts/Characters/LoomaCharacterView.cs` (nouveau), `Editor/LoomaCharacterImport.cs` (nouveau),
  `UI/LoomaAppUI.cs`, `UI/LoomaHudUI.cs` (une ligne chacun), `Editor/LoomaBuild.cs` (plafond des portraits).
- **Cohérence :** mêmes portraits de la planche (aucun asset remplacé), couleurs du design system. Statut concept_review.

## 2026-12-15 — Premier personnage en 3D : Stony (CHR_11)

- **Quoi :** modèle 3D texturé de Stony généré depuis la planche (TRELLIS, image vers 3D), nettoyé dans Blender
  (5 422 triangles, 1,75 m, texture 1024 px intégrée). Déposé dans `Resources/Characters/Models/CHR_11.fbx` :
  la fiche de mission et l'écran « Nouveau personnage » l'affichent en 3D (éclairage studio, rotation au doigt, respiration).
  Pas encore de squelette : les animations viendront avec le rig Mixamo.
- **Fichiers :** `Resources/Characters/Models/CHR_11.fbx`, `LOOMA_ASSET_MANIFEST.json`. Portrait 2D inchangé (vignettes, collection).
- **Cohérence :** veste camel, t-shirt blanc, cargo noir, baskets moutarde, comme la planche. Statut concept_review, à valider par Elie.

## 2026-12-15 — Stony s'anime : repos, salut, joie

- **Quoi :** squelette automatique (19 os aux noms Unity) et trois animations faites dans Blender, sans Mixamo :
  Idle (respiration, léger balancement, en boucle), Wave (salut de la main droite), Cheer (bras levés, petit saut).
  En jeu : Idle en continu, un toucher = salut, le suivant = joie.
- **Fichiers :** `Resources/Characters/Models/CHR_11.fbx` (remplace la version statique du jour, non approuvée),
  `Scripts/Characters/LoomaCharacterView.cs` (lecture des animations du FBX), `Tools/Blender/looma_character_rig.py`.
- **Cohérence :** même modèle et mêmes couleurs, statut concept_review.

## 2026-12-15 — Inova (CHR_01) en 3D, avec un outil gratuit

- **Quoi :** forme 3D d'Inova générée par Hunyuan3D-2 (gratuit, sans compte) depuis la planche : tresses, veste bomber
  bleu et camel, crop top blanc, jean, baskets. Hunyuan ne colore pas : la texture est peinte depuis la planche
  (face avant = planche, dos = planche en miroir avec l'arrière de la tête en couleur des cheveux), 1024 px.
  Squelette et animations Idle / Wave / Cheer comme Stony. Le script de rig décolle maintenant les bras du corps
  (bras collés aux flancs sur les modèles IA) : plus de grande nappe étirée quand elle lève les bras.
- **Limites connues :** les côtés du corps sont un peu étirés (projection de face) ; bras levés un peu fins.
- **Fichiers :** `Resources/Characters/Models/CHR_01.fbx` (nouveau), `LOOMA_ASSET_MANIFEST.json`,
  `Tools/Blender/looma_texture_from_planche.py`, `looma_project_texture.py`, `looma_render_anim.py` (nouveaux),
  `Tools/Blender/looma_character_rig.py` (séparation bras / corps). Stony inchangé.
- **Cohérence :** couleurs et tenue de la planche CHR_01. Statut concept_review, à valider par Elie.

## 2026-12-15 — Choisis ton personnage

- **Quoi :** nouvel écran « Choisis ton personnage » (demande d'Elie : choisir avec qui on joue). Grand aperçu
  (3D animée quand le modèle existe, comme Stony et Inova ; sinon portrait vivant), nom, puis les 23 personnages.
  Jouables tout de suite : Stony et Dimerss (les guides). Chaque personnage retrouvé devient jouable ; les autres
  restent visibles, assombris, avec un cadenas et l'univers où les retrouver.
  - Accueil : pastille « Avec Stony · Changer » au-dessus de JOUER. À la toute première partie, JOUER ouvre d'abord le choix.
  - Profil : l'avatar se choisit parmi les personnages jouables, lien « Changer » vers l'écran complet.
  - En jeu : le personnage choisi part en premier quand on demande « Va le chercher ! ».
- **Fichiers :** `Scripts/Gameplay/LoomaPlayerChoice.cs` (nouveau), `UI/LoomaAppUI.cs`, `Gameplay/LoomaHelpers.cs`.
- **Cohérence :** composants du design system (verre, bouton principal, pastilles), textes FR / EN / ES. Même clé de
  sauvegarde que l'ancien avatar : aucun choix perdu. Gratuit, rien à acheter.

## 2026-12-15 — Étape A « effet waouh » : eau, sol, socle du diorama (demande d'Elie après l'analyse globale)

- **Quoi, pourquoi :** l'analyse a montré de grosses plaques blanches au fond de l'eau, un sol vert citron uniforme et des
  nénuphars vert pomme, loin des planches de l'Art Bible.
  - **Caustiques** (`Shaders/LoomaTerrain.shader`) : l'ancien motif en sinus, très large, faisait les plaques blanches.
    Remplacé par un réseau fin de lignes lumineuses animées (deux couches), absent des tout petits fonds (gués, rapides).
  - **Eau** (`Shaders/LoomaWater.shader`) : reflet du soleil deux fois plus doux et qui ne rend plus l'eau opaque,
    petites étincelles sur les rides, écume en dentelle fine contre la rive au lieu d'un voile, crêtes moins blanches.
  - **Sol** (`Shaders/LoomaTerrain.shader`) : herbe un peu moins saturée, zones dorées (herbe sèche) et zones émeraude
    profond à grande échelle, berge mouillée plus sombre juste au-dessus de l'eau.
  - **Sentier de terre** (`World/LoomaEnvironmentBuilder.cs`, Stony et Dimerss seulement) : un chemin de terre battue longe
    le ruisseau d'un côté et contourne le bassin ; rien n'y pousse.
  - **Tranche du diorama** (`World/LoomaEnvironmentBuilder.cs`) : liseré d'herbe, terre sombre avec racines, terre claire et
    cailloux, strates de pierre alternées avec des pierres qui dépassent (3 fois plus de bandes qu'avant).
  - **Nénuphars** (`Creatures/LoomaCreatureMeshes.cs`) : vert olive varié, nervures, bord relevé, certains bordés de bronze.
- **Cohérence :** palette de l'Art Bible (émeraude, turquoise, mousse, pierre, soleil chaud). Aucun asset approuvé touché
  (aucun ne l'est encore). Coût mobile : caustiques limitées aux pixels sous l'eau ; maillages construits une fois au chargement.
- **À valider par Elie** sur Stony 01 (captures avant / après). Statut concept_review.

### 2026-12-16 — Étape A, retouches après les premières captures

- **Sentier** : il était coupé en un tronçon isolé, comme une tranchée. C'est maintenant un seul chemin continu : il entre
  par l'avant du diorama, fait le tour du bassin du côté opposé au ruisseau et remonte le long du ruisseau jusqu'à la
  cascade. Terre battue plus claire (terre + galets) au lieu d'une terre sombre.
- **Rive naturelle** (`BuildShoreline`) : galets à moitié dans l'eau, parfois moussus, et touffes d'herbe qui penchent
  au-dessus de l'eau tout le long de la ligne d'eau ; la bordure ne fait plus « bac en plastique ».
- **Plaques blanches (vraie cause trouvée sur les captures)** : c'était le reflet du soleil sur les rides lentes, gonflé
  par la lueur (bloom), dans toute la zone de reflet du bassin. Reflet maintenant très serré, étincelles en petits points
  qui scintillent, et ni l'eau ni le fond éclairé ne dépassent le seuil de lueur.
- **Ligne d'eau fondue** : l'eau devient transparente juste contre la rive. **Sentier** en gravier clair et terre battue,
  plus lisible. **Rive** : deux fois plus de galets et d'herbes.

## 2026-12-23 — Vue immersive, essai sur Dimerss 01 (demande d'Elie : « une vraie immersion »)

- **Quoi :** un nouveau bouton (soleil et montagnes, sous les boutons de rotation) fait descendre la caméra vers l'horizon.
  Le diorama s'ouvre alors sur un monde : vallée qui prolonge le sol, bois de cerisiers, quatre couches de montagnes dans
  la brume, ciel avec nuages, soleil bas, hautes herbes et plumeaux où l'on voit passer les rafales, pétales portés par le
  vent. Un doigt qui glisse tourne la tête ; toucher l'eau et les animaux marche comme avant. Textes en FR / EN / ES.
- **Pourquoi :** Elie veut se rapprocher de l'immersion de Where Winds Meet (paysage, lumière, fluidité). On s'inspire de
  l'ambiance (horizon, brume, vent, lumière basse), sans reprendre ses contenus.
- **Cohérence :** la vue de jeu et la vue diorama de l'Art Bible ne changent pas ; ce décor n'est affiché que pendant la vue
  immersive. Palette de Dimerss (rose, vert, lumière chaude). La plongée revient d'abord à la vue de jeu.
- **Fichiers :** `World/LoomaImmersion.cs`, `Resources/Shaders/LoomaSky|LoomaVista|LoomaWindGrass.shader`,
  `Editor/LoomaImmersionCapture.cs` (nouveaux) ; `Camera/LoomaCameraRig.cs`, `Input/LoomaGestures.cs`,
  `UI/LoomaCameraControls.cs`, `UI/Theme/LoomaUITextures.cs`, `Core/LoomaLevel.cs`, `Underwater/LoomaDive.cs`.
- **Statut :** concept_review, un seul niveau, à valider par Elie avant les autres univers.
- **Passe 2 (après les premières captures) :** sur Dimerss 01, les boules roses posées sur les arbres sont remplacées par de
  vrais cerisiers (mêmes modèles réalistes, feuillage rose, `Resources/Shaders/LoomaBlossom.shader`), aussi en vue de jeu ;
  les mêmes arbres forment les bosquets de la vallée. Montagnes plus basses, avec contreforts, qui bleuissent au loin.
  Herbes plus fines et plus denses. L'eau reflète le ciel en caméra basse (`Shaders/LoomaWater.shader`, réglage `_Mirror`,
  nul ailleurs). La caméra s'avance quand un arbre boucherait la vue.
- **Passe 3 (24/12/2026, choix d'Elie : « B et C », immersive dès l'ouverture et peaufiner Dimerss 01 d'abord) :**
  Dimerss 01 s'ouvre en vue immersive ; le bouton mène à la « Vue d'en haut » et le dernier choix est retenu. Un double-toucher
  fait avancer vers l'endroit touché. La plongée part de la vue immersive sans coupure, et la remontée y ramène. Astuces de
  gestes adaptées (FR / EN / ES). Le repère d'aide préfère un animal devant soi. Cascade en filets d'eau clairs et bancs de
  poissons plus bas sous la surface, seulement en vue immersive. Art Bible complétée (section caméra).
  Fichiers en plus : `Shaders/LoomaWaterfall.shader`, `Creatures/LoomaAmbientFauna.cs`, `Gameplay/LoomaFindHelper.cs`,
  `Gameplay/LoomaLoc.cs`, `UI/LoomaHudUI.cs`, `Editor/LoomaImmersionPlayTest.cs` (nouveau, vérification en mode Play).
- **Passe 4 (24/12/2026, après les captures de la passe 3) :** montagnes avec arêtes et ravines (relief de roche calculé au
  chargement) et moins de brume ; l'eau reflète les montagnes, les cerisiers et la berge ; ciel plus bleu ; moucherons plus petits de près. Couleurs des animaux recolorés corrigées
  (`AmbientMeshes.Recolor` mélangeait deux espaces de couleur et les délavait), sur Dimerss 01 seulement : à étendre aux autres
  univers après l'accord d'Elie. L'élan de rotation ne s'emballe plus après une image lente.
- **Passe 5 (24/12/2026) :** le reflet vient d'une photo du paysage prise une seule fois du milieu du bassin
  (`PhotographSurroundings`), au lieu d'une silhouette approchée qui donnait des taches mauves. Halo du soleil sans disque
  blanc, relief des montagnes lisible à contre-jour.
- **Préparation de la version téléphone (24/12/2026) :** dans une version compilée, Unity retirait la brume (aucune scène ne l'active :
  elle l'est par le code) et la découpe des feuilles de cerisier. `ProjectSettings/GraphicsSettings.asset` garde maintenant la
  brume linéaire (vaut pour tous les niveaux : le rendu compilé rejoint celui de l'éditeur) et `LoomaBlossom.shader` découpe toujours.
- **Avec les villages (24/12/2026) :** en vue immersive seulement, les montagnes miniatures du diorama (faites pour la vue d'en
  haut) laissent la place aux grandes montagnes de l'horizon et à des cerisiers derrière le village. Les animaux à moins de
  3,6 m de la caméra ne sont pas dessinés. La bande claire dans les reflets (plans de brume) est supprimée.

## 2026-12-21 — Paysages : montagnes et villages dans les 11 univers (demande d'Elie)

- **Quoi :** chaque niveau reçoit un paysage autour de la zone de jeu (`World/LoomaLandscapeKit.cs`,
  `World/LoomaEnvironmentBuilder.Landscape.cs`).
  - **Montagnes** au fond et sur le côté droit du diorama, « coupées » par le bord du socle comme sur les études de
    relief (paroi en strates). Une famille de relief par univers : Stony montagnes vertes boisées (un peu de neige au
    plus haut), Dimerss collines de cerisiers et grand cône enneigé, Wild Jungle pitons calcaires couverts de jungle,
    Coral Kingdom île volcanique, Frozen Highlands sommets enneigés, Mangrove et Amberfen collines basses (dorées à
    Amberfen), Moonlit Lake montagnes bleu nuit, Deep Blue îlots rocheux, Forgotten Waters plateaux de grès en strates,
    Skyfall Springs aiguilles rocheuses. Petite forêt sur les pentes (conifères dans les univers froids).
  - **Village ou petite ville** sur un côté (celui qui a le plus de place) : un bâtiment repère (église, pagode à cinq
    étages, phare, temple à coupole de cuivre, moulin, chapelle de montagne, tour de guet, maison commune sur pilotis),
    8 à 11 maisons propres à l'univers, champs ou terrasses de thé, arbres de village.
  - **Carte du monde :** une petite montagne du même relief sur chaque île ouverte.
- **Pourquoi :** Elie veut « plus de paysages, montagnes et villes ».
- **Cohérence :** rien dans l'eau, sur le sentier, près de la cascade ni au premier plan (le relief s'efface près de
  l'eau). Les montagnes réservent leur place : arbres et rochers du niveau poussent autour. Pas de paysage dans la grotte
  de Stony 06, la grotte de Forgotten Waters 05 et les grands fonds de Deep Blue 04-05. Formes par code (concept_review),
  en attendant les modèles Blender. Coût : un seul maillage de plus par niveau (≈ 8 000 sommets).
- **Statut :** à valider par Elie (captures avant / après). Désactivable pour comparer : `LoomaEnvironmentBuilder.LandscapeDisabled`.
- **Vérifier :** `-executeMethod Looma.EditorTools.LoomaCapture.BatchScenes -loomaScenes "scène1;scène2" -loomaOutDir dossier`.
- **21/12, choix d'Elie « villages près du bassin » :** le village se place maintenant dans le champ de la caméra de jeu,
  à moins de 3,5 m de l'eau (bassin ou ruisseau), façades tournées vers la caméra, 6 à 8 maisons groupées autour du
  bâtiment repère ; jamais au premier plan ni dans l'eau. S'il n'y a pas de place, il reste sur le bord du diorama.
- **23/12, choix d'Elie « villages chinois dans tous les univers » :** toutes les maisons deviennent des maisons de
  village chinois (soubassement de pierre, bas de mur en brique grise, colonnes et porte rouges, fenêtres à croisillons,
  toit de tuiles aux coins relevés, lanternes à la porte, parfois un étage), avec un portique paifang devant une pagode à
  cinq étages. Les couleurs restent celles de l'univers (tuiles bleues et murs blancs à Coral Kingdom et Skyfall, toits
  enneigés à Frozen Highlands, murs ocre du Guangxi à Wild Jungle, tuiles vert-de-gris à Forgotten Waters, lanternes
  orangées à Moonlit Lake…). Vie du village : ruelles dallées qui relient les portes au portique, lanternes sur poteaux,
  bancs le long des ruelles, un ou deux puits, pots de fleurs aux portes, caisses, bosquets de bambous (sauf dans la
  neige), poules, et canards près de l'eau à Mangrove et Deep Blue. Les maisons réservent leur place avant les arbres
  (Dimerss et Wild Jungle n'avaient plus qu'une maison visible) et restent un peu en dedans du bord de l'écran.
  Remplace les anciens types (chalets, phare, temple, moulin…), qui restent dans le code.
- **23/12, après les captures v6 :** le côté droit du champ portrait est plus serré (8 scènes sur 9 avaient une maison
  coupée à droite) ; la façade de chaque maison reste dégagée côté caméra (un rocher la cachait à Skyfall) ; un banc
  bien en vue sur la place de chaque village ; bambous et puits plus loin des façades ; les grands sapins de Frozen
  Highlands et les palétuviers de Mangrove ne poussent plus entre la caméra de jeu et le bassin.
- **23/12, v8 (après les captures v7) :** la v7 avait vidé les villages (16 maisons au lieu de 49 sur 9 scènes, puits
  absents dans 5). Limite droite intermédiaire, 4 maisons au moins par village (plus petites et un peu plus serrées s'il
  le faut), un puits au moins, façades dégagées sur 1,8 m côté caméra (plus de sapin ni de petit arbre devant). Lanternes
  de pierre de Dimerss : le chapeau est posé sur la lampe (il paraissait flotter).
- **24/12, captures v8 :** 39 maisons sur 9 niveaux (4 ou 5 par village), un puits au moins partout, une seule maison
  légèrement coupée (Stony 01), bassins dégagés. Le chapeau des lanternes de pierre flottait encore : il est maintenant fait
  de cônes aux faces bien orientées (avec `AddTube`, seul l'intérieur était visible). Bancs souvent cachés : chaque
  village a maintenant un banc sur la place, entre la place et la caméra.
- **24/12, captures v9 :** lanternes de Dimerss réparées (chapeau posé, montants de pierre visibles), banc de place bien
  visible dans 7 villages sur 9, aucun décor devant les bassins. Wild Jungle n'avait trouvé de place ni pour son puits ni
  pour son banc : les derniers essais cherchent plus loin et un peu plus serré, et le journal Unity écrit le nombre de
  ruelles, lanternes, bancs et puits. Chapeau des lanternes un peu moins large pour laisser voir la lumière d'en haut.
- **24/12, captures v10 :** Wild Jungle a ses deux puits ; lumière des lanternes de Dimerss plus visible. Le banc de place
  de Wild Jungle était posé mais caché derrière un toit : sa place est maintenant choisie hors de l'ombre des maisons vue de
  la caméra. v11 : banc de Stony 01 bien visible ; à Wild Jungle un puits le cachait, les puits ne se posent plus devant lui.
