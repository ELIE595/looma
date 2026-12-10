# LOOMA — Design system de l'interface (v1, premium)

Statut : **concept_review** (à valider par Elie). Aucun asset approuvé n'est modifié.
Code : `Assets/LOOMA/Scripts/UI/Theme/` (`LoomaTheme.cs`, `LoomaUIKit.cs`, `LoomaUITextures.cs`).

## 1. Audit de départ

| Élément | Constat |
|---|---|
| Moteur | Unity 6.3 LTS, C#, URP. Interface en **IMGUI** (`OnGUI`), sans prefab ni Canvas. |
| Écrans | `LoomaApp` (accueil, carte 3D des 11 îles, panneau des niveaux, carnet, missions, réglages, crédits) et `LoomaHud` (HUD des niveaux, fiche de découverte, écran de fin). |
| Identité | Logo de jeu : aucun (mot « LOOMA » en texte). Logo studio : hexagone bleu Stony AI (écran d'ouverture seulement). |
| Couleurs | `LoomaPalette` (direction artistique v1.0) : émeraude, turquoise, mousse, pierre, soleil chaud. Panneau du HUD vert nuit (0.04, 0.18, 0.14). |
| Typo | Police par défaut d'Unity, pas de police de marque. |
| Progression | Étoiles par niveau (découvertes seulement, **sans chrono ni défaite**), Éclats (monnaie gagnée en jouant), carnet, 23 personnages et leurs missions. |
| Problèmes | Boutons gris par défaut, aucune hiérarchie, personnages cachés au fond du menu « Missions », pas de pause, écran de fin sommaire. |

## 2. Couleurs (tirées de l'identité existante, pas de nouvelle palette)

| Jeton | Valeur | Origine / usage |
|---|---|---|
| `Primary` | `#298C52` émeraude | `LoomaPalette.Emerald` — boutons principaux, niveaux réussis |
| `PrimaryDeep` | `#125C38` | `LoomaPalette.EmeraldDeep` — bas des dégradés |
| `Secondary` | `#40D9CC` turquoise | `LoomaPalette.Turquoise` (l'eau LOOMA) — bordures lumineuses, sélection, barres |
| `SecondaryLight` | `#9AF5EA` | reflets, icônes actives |
| `Accent` | `#FFC93D` or solaire | étoiles du HUD d'origine — étoiles, récompenses, niveau en cours |
| `Sun` | `#FFE8C2` | `LoomaPalette.Sun` — halos, score |
| `Moss` | `#6B943D` | `LoomaPalette.Moss` |
| `Stone` | `#998F85` | `LoomaPalette.Stone` — états bloqués |
| `Bloom` | `#ED85AD` | fleur rose de la palette — pastille de notification (jamais de rouge) |
| `Background` | `#0B1F1A` nuit de forêt | prolonge le panneau du HUD d'origine |
| `Surface` | verre vert, 80 → 88 % d'opacité | panneaux |
| `Text` / `TextMuted` | `#F2FFF8` / 68 % | texte |

Le bleu Stony AI reste réservé à l'écran d'ouverture : c'est la marque du studio, pas celle du jeu.

## 3. Formes, rythme, typographie

- Rayon des cartes **20 pt**, petits éléments 12 pt, boutons en pilule. Zone tactile mini **48 pt**.
- Espacements 4 / 8 / 12 / 16 / 24 / 32 pt. Colonne de contenu max 480 pt (tablettes, paysage).
- Unité : le point d'un téléphone portrait de 390 pt de large (`LoomaTheme.K` convertit en pixels, zone sûre/encoche comprise).
- Police **Outfit** (Google Fonts, licence OFL, fichier `Resources/Fonts/Outfit_OFL.txt`) : Regular, SemiBold, ExtraBold. Accents FR/ES couverts.
- Tailles : affichage 52, titre 26, intertitre 19, corps 15, légende 12, bouton 18.

## 4. Composants (`LoomaUIKit`)

Panneau de verre (dégradé, bordure lumineuse, reflet, ombre douce) · bouton principal (dégradé émeraude → turquoise,
halo qui respire, reflet qui balaie, enfoncement au toucher) · bouton de verre · bouton rond à icône (+ pastille) ·
pastille valeur · barre et anneau de progression animés · étoiles (apparition en rebond) · avatar rond · puce ·
curseur · interrupteur · défilement au doigt avec inertie · transitions d'écran (fondu + glissement) · lucioles
d'arrière-plan · vignette · gerbe de particules · compteur qui défile.

25 icônes dessinées par le code (`LoomaUITextures.Icon`) : jouer, pause, accueil, rejouer, suivant, retour, fermer,
réglages, mondes, carnet, mission, profil, Éclat, feuille, étoile, étincelle, cadenas, coche, trophée, horloge, info,
son, musique, médaille, liste.

**Performance :** toutes les textures (panneaux, halos, icônes, illustrations) sont générées **une seule fois** puis
gardées en cache. Rien n'est recalculé par image : important pour la version web sur iPhone.

## 5. Parcours (réorganisé)

Barre d'onglets en bas, toujours visible : **Accueil · Mondes · Équipe · Carnet · Profil**. Bouton retour d'Android géré.

1. **Accueil** : avatar, niveau du joueur et barre d'XP, Éclats, réglages ; logo LOOMA ; gros bouton **JOUER** qui
   lance directement la prochaine étape (nom affiché dessous, avec la progression du monde) ; « Ton équipe » montre les
   personnages (ceux du monde en cours en premier).
2. **Mondes** : carrousel des 11 univers au-dessus de la carte 3D (glisser, flèches, ou toucher une île). Chaque carte :
   illustration, nom, anneau d'étoiles, espèces et personnages trouvés, état bloqué avec la condition d'ouverture.
3. **Niveaux** : chemin lumineux de 6 étapes ; réussi (étoiles), en cours (« Nouveau », halo doré), bloqué (cadenas).
   Fiche en bas : titre, ce qu'on y découvre, espèces, meilleur score, état, **JOUER**.
4. **Équipe** : les 23 personnages en pied, groupés par univers. Fiche de mission : portrait, code, univers, personnalité,
   animal compagnon, difficulté, points, énigme, pouvoir, étapes cochées automatiquement, bouton « Aller dans ce monde ».
5. **Carnet** : espèces par univers (‹ univers ›), fiche détaillée.
6. **Profil** : statistiques, choix de l'avatar parmi les personnages retrouvés, réglages, crédits.

**En jeu (HUD)** : retour carte, titre, découvertes (touchable → liste), score de la partie (Éclats), **pause réelle**
(le temps du jeu s'arrête : reprendre, recommencer, carte, langue, temps écoulé). Fiche de découverte sous le HUD.
**Présentation d'un personnage** quand sa mission se termine (portrait en pied, pouvoir, « il rejoint ton équipe »).
**Victoire** : rayons, étoiles une à une, score qui défile, record, récompenses, niveau suivant / rejouer / continuer
à explorer / carte. Boutons de pouvoirs : portrait du personnage + anneau de recharge.

## 6. Règles et choix

- **Pas d'écran de défaite** : LOOMA n'a ni chrono ni échec (choix de conception validé). En inventer un créerait une
  fausse mécanique. Le temps écoulé est montré en pause et à la victoire, jamais comme compte à rebours.
- **Niveau du joueur** = 1 + étoiles totales / 6 (affichage dérivé des vraies étoiles, rien de nouveau à sauvegarder).
- **Meilleur score** = Éclats de la meilleure partie du niveau (déjà sauvegardés par `LoomaProgress`).
- **Pas de classement ni de boutique** : non pris en charge (jeu gratuit, sans compte en ligne pour l'instant).
- Une vraie illustration de monde déposée dans `Resources/UI/Worlds/<univers>` remplace automatiquement l'illustration générée.

## 7. Références du design n°3 (maquettes Gemini d'Elie, 10/12/2026)

Rangées dans les fichiers du projet : `looma/design/interface/references_design3/` (accueil, niveaux, HUD, victoire,
nouveau personnage). Statut concept_review. L'interface en reprend la composition :
accueil (avatar + niveau, Éclats, réglages, logo à pousse et goutte, monde visible, JOUER doré, « Ton équipe » avec « + »,
onglets à trait lumineux), niveaux (barre de titre centrée, chemin, « Nouveau », fiche à tuiles, JOUER doré), HUD
(retour cerclé turquoise, titre, découvertes à barre, score à cristal, pouvoirs en portraits à badge, conseil en bas),
victoire (grandes étoiles sur la carte, « Bravo ! » doré, score + trophée, record, tuiles, bouton à cheval, trois ronds),
nouveau personnage (titre orné, personnage en pied sur anneaux, carte nom + pouvoir, « Génial ! »).
Adaptations : vrais personnages (planches CHR, jamais les visages inventés par Gemini), vraies valeurs du jeu,
pas d'écran de défaite. La maquette des mondes (prompt 2/6) n'a pas encore été fournie.
