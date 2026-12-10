# LOOMA — Art Bible (référentiel texte)

Les planches Art Bible validées restent la référence visuelle. Ce fichier note les règles qui en découlent pour la production.
Il est commencé le 10/12/2026 et sera complété section par section.

## Format d'écran et caméra (décision d'Elie, 10/12/2026)

- **Le jeu se joue en portrait** (téléphone tenu à la verticale), sur Android, iPhone et dans la version web.
  Référence d'interface : 390 × 844 points (iPhone). Boutons d'au moins 44 points. Zones sûres (encoche, barre du bas) respectées.
- **Carte du monde** : caméra isométrique orthographique (inclinaison 32°, rotation 45°). En portrait, les îles montent du bas vers le haut
  et la carte défile verticalement. La fiche d'univers s'ouvre dans la moitié basse de l'écran.
- **Niveaux** : caméra rapprochée en trois-quarts plongeants. En portrait, le champ vertical passe de 38° à 58° et la caméra recule
  (jusqu'à 1,9 fois) pour garder le bassin entier en largeur. Elle plonge aussi de 7° de plus, pour montrer le diorama de haut en bas.
  Le premier plan reste dégagé, et les boutons de pouvoirs se partagent le bas de l'écran.
- **Écran d'ouverture** « Stony AI Production » : centré, logo à 62 % de la largeur en portrait.

## Profils de rendu

- **Applications Android / iPhone** : haute qualité (60 i/s possible, bloom, vignette, anticrénelage FXAA, herbe complète).
- **Version web (navigateur, test iPhone)** : profil allégé (`LoomaWebProfile`), qui garde l'identité visuelle : couleurs franches, brume,
  eau turquoise brillante, lumière chaude, ombres douces sous les objets. Il retire ce qui coûte le plus :
  rendu à 70 %, 30 i/s, pas de bloom ni de vignette, ombres jusqu'à 22 m, 25 animaux d'ambiance au plus, herbe divisée par deux,
  eau calculée à 30 Hz sur une grille de 0,3 m.
