# Musiques LOOMA (Resources/LoomaAudio/Music)

**Depuis le 15/12/2026 (choix d'Elie) : « Le chemin de la repentance » est la seule musique du jeu**, dès le lancement, sur l'accueil et dans tous les niveaux (`LoomaMusic.SingleSong = true`). Les autres morceaux restent dans le projet, inutilisés, pour pouvoir revenir en arrière.

| Fichier | Rôle | Titre | Statut |
|---|---|---|---|
| music_chemin_de_la_repentance.mp3 | Accueil (menu, carte) + niveaux Stony 01 et Dimerss 01 | Le chemin de la repentance (Esaï Smiss feat. Elie Stone) | Retenu par Elie (15/12) |
| music_main_theme.mp3 | Thème principal (écran d'ouverture Stony AI, repli si un morceau manque) | The Family Game | Retenu par Elie |
| music_stony.mp3 | Univers Stony (niveaux 02 à 06) | The Family Game 2 | Retenu par Elie |
| music_dimerss.mp3 | Univers Dimerss (niveaux 02 à 06) | Fields of Morning Mist | Retenu par Elie |
| music_wild_jungle.mp3 | Univers Wild Jungle | Jungle Quest | Retenu par Elie |
| music_coral_kingdom.mp3 | Univers Coral Kingdom | Coral Reef Groove | Retenu par Elie |
| music_moonlit_lake.mp3 | Univers Moonlit Lake | L'Écho de l'Âme | Retenu par Elie |
| music_forgotten_waters.mp3 | Univers The Forgotten Waters | L'Écho du Silence | Retenu par Elie |
| music_frozen_highlands.mp3 | Univers Frozen Highlands | Blue Emotional Piano Ballad (type beat) | PROVISOIRE, à remplacer |
| music_mangrove_world.mp3 | Univers Mangrove World | If It's Over (type beat) | PROVISOIRE, à remplacer |
| music_amberfen.mp3 | Univers Amberfen | last embrace (type beat) | PROVISOIRE, à remplacer |
| music_deep_blue.mp3 | Univers Deep Blue | what we could've been (type beat) | PROVISOIRE, à remplacer |
| music_skyfall_springs.mp3 | Univers Skyfall Springs | Love (type beat, prod. DIXI) | PROVISOIRE, à remplacer |
| music_extra_provisoire_1.mp3 | Réserve (moments forts) | Fire And Desire (type beat) | PROVISOIRE, à remplacer |
| music_extra_provisoire_2.mp3 | Réserve (moments forts) | over now (type beat, converti de m4a) | PROVISOIRE, à remplacer |

Jingles (jingle_discovery, jingle_level_complete, jingle_universe_complete) : vides pour l'instant.

Attention licence : les morceaux « type beat » marqués FREE sont en général gratuits seulement pour un usage non commercial, avec crédit au producteur. À remplacer ou à licencier avant toute publication sur les stores.

Un niveau peut avoir son propre morceau : champ `music` de son JSON (Resources/LoomaLevels). Sans ce champ, il joue le thème de son univers.
