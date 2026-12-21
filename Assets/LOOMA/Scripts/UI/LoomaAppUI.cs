using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Icon = Looma.LoomaUITextures.Icon;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>Ce que l'interface demande à la carte 3D (implémenté par <see cref="LoomaApp"/>).</summary>
    public interface ILoomaMapHost
    {
        /// <summary>Centre la caméra de la carte sur l'île d'un univers (null = promenade lente de l'accueil).</summary>
        void FocusUniverse(string universe, float screenOffset01 = 0f);
        /// <summary>Position de l'île à l'écran, en coordonnées IMGUI.</summary>
        bool IslandScreenPos(string universe, out Vector2 guiPos);
        /// <summary>Reconstruit la carte (après effacement de la progression).</summary>
        void RebuildMap();
    }

    /// <summary>
    /// Interface premium de l'application LOOMA (scène LOOMA_App), construite sur le design system (LoomaTheme, LoomaUIKit).
    ///
    /// Parcours (pensé pour être compris en quelques secondes) :
    ///   Accueil  → JOUER lance directement le prochain niveau à faire.
    ///   Mondes   → carrousel des 11 univers au-dessus de la carte 3D → Niveaux (chemin de 6 étapes) → JOUER.
    ///   Équipe   → les 23 personnages, leur fiche de mission (énigme, étapes, pouvoir, difficulté, points).
    ///   Carnet   → les espèces découvertes, par univers.
    ///   Profil   → niveau du joueur, statistiques, choix de l'avatar, réglages et crédits.
    /// Une barre d'onglets en bas donne accès à tout, en un geste. Le bouton retour d'Android ramène en arrière.
    ///
    /// Aucune logique de jeu ici : progression (LoomaProgress), niveaux (LoomaLayout), personnages (LoomaMissions)
    /// et carnet (LoomaDiscovery) restent la seule source de vérité.
    /// </summary>
    public class LoomaAppUI
    {
        public enum Page { Home, Worlds, Levels, Team, Notebook, Profile, Settings, Credits, Choose, Rewards }

        readonly ILoomaMapHost _map;
        Page _page = Page.Home;
        readonly Stack<Page> _history = new Stack<Page>();

        string _universe;          // univers ouvert (niveaux)
        int _worldIndex;           // carte centrée dans le carrousel des mondes
        float _carousel;           // position animée du carrousel (en cartes)
        int _selectedLevel = 1;
        string _noteUniverse;
        SpeciesInfo? _speciesCard;
        LoomaMissions.Character _charSheet;
        LoomaMissions.Character _choosePreview; // écran « Choisis ton personnage »
        bool _chooseThenPlay;                    // choix fait avant la première partie
        bool _confirmReset;
        int _rewardsTab;                         // 0 médailles, 1 trophées, 2 badges
        LoomaRewards.Medal? _sellMedal;          // médaille choisie pour la vente (confirmation)
        readonly HashSet<string> _freshRewards = new HashSet<string>(); // « Nouveau » pendant la visite de la vitrine

        public Page Current => _page;

        public LoomaAppUI(ILoomaMapHost map) { _map = map; }

        // ------------------------------------------------------------------ Textes (FR / EN / ES)

        static readonly Dictionary<string, string[]> Tx = new Dictionary<string, string[]>
        {
            { "play", new[] { "JOUER", "PLAY", "JUGAR" } },
            { "home", new[] { "Accueil", "Home", "Inicio" } },
            { "worlds", new[] { "Mondes", "Worlds", "Mundos" } },
            { "team", new[] { "Équipe", "Team", "Equipo" } },
            { "notebook", new[] { "Carnet", "Notebook", "Cuaderno" } },
            { "profile", new[] { "Profil", "Profile", "Perfil" } },
            { "settings", new[] { "Réglages", "Settings", "Ajustes" } },
            { "credits", new[] { "Crédits", "Credits", "Créditos" } },
            { "tagline", new[] { "Un monde plein de vie", "A world full of life", "Un mundo lleno de vida" } },
            { "level_short", new[] { "Niv.", "Lv.", "Niv." } },
            { "explorer", new[] { "Explorateur", "Explorer", "Explorador" } },
            { "next_up", new[] { "Prochain niveau", "Next level", "Siguiente nivel" } },
            { "test", new[] { "Test", "Test", "Test" } },
            { "your_team", new[] { "Ton équipe", "Your team", "Tu equipo" } },
            { "world_map", new[] { "Carte des mondes", "World map", "Mapa de mundos" } },
            { "discoveries", new[] { "Découvertes", "Discoveries", "Descubrimientos" } },
            { "see_all", new[] { "Tout voir", "See all", "Ver todo" } },
            { "choose_world", new[] { "Choisis ton monde", "Choose your world", "Elige tu mundo" } },
            { "choose_level", new[] { "Choisis une étape", "Choose a stage", "Elige una etapa" } },
            { "stars", new[] { "étoiles", "stars", "estrellas" } },
            { "species", new[] { "espèces", "species", "especies" } },
            { "characters", new[] { "personnages", "characters", "personajes" } },
            { "locked", new[] { "Bloqué", "Locked", "Bloqueado" } },
            { "unlock_after", new[] { "Termine {0} pour l'ouvrir", "Finish {0} to open it", "Termina {0} para abrirlo" } },
            { "soon", new[] { "Bientôt", "Coming soon", "Pronto" } },
            { "explore", new[] { "Explorer", "Explore", "Explorar" } },
            { "best", new[] { "Meilleur score", "Best score", "Mejor puntuación" } },
            { "to_discover", new[] { "À découvrir", "To discover", "Por descubrir" } },
            { "done", new[] { "Réussi", "Completed", "Completado" } },
            { "new_level", new[] { "Nouveau", "New", "Nuevo" } },
            { "in_team", new[] { "Dans ton équipe", "In your team", "En tu equipo" } },
            { "to_find", new[] { "À retrouver", "To find", "Por encontrar" } },
            { "mission", new[] { "Mission", "Mission", "Misión" } },
            { "riddle", new[] { "Énigme", "Riddle", "Acertijo" } },
            { "steps", new[] { "Étapes", "Steps", "Pasos" } },
            { "power", new[] { "Pouvoir", "Power", "Poder" } },
            { "companion", new[] { "Animal compagnon", "Animal companion", "Animal compañero" } },
            { "difficulty", new[] { "Difficulté", "Difficulty", "Dificultad" } },
            { "points", new[] { "points", "points", "puntos" } },
            { "go_world", new[] { "Aller dans ce monde", "Go to this world", "Ir a este mundo" } },
            { "step_soon", new[] { "bientôt jouable", "playable soon", "pronto jugable" } },
            { "everywhere", new[] { "Tous les mondes", "All worlds", "Todos los mundos" } },
            { "no_chars", new[] { "Les personnages arrivent bientôt.", "Characters are coming soon.", "Los personajes llegan pronto." } },
            { "unknown", new[] { "Pas encore découverte", "Not discovered yet", "Aún no descubierta" } },
            { "discovered", new[] { "découvertes", "discovered", "descubiertas" } },
            { "shards", new[] { "Éclats", "Shards", "Fragmentos" } },
            { "levels_done", new[] { "Étapes réussies", "Stages completed", "Etapas completadas" } },
            { "avatar", new[] { "Ton avatar", "Your avatar", "Tu avatar" } },
            { "avatar_hint", new[] { "Retrouve des personnages pour les choisir comme avatar.", "Find characters to pick them as your avatar.", "Encuentra personajes para elegirlos como avatar." } },
            { "language", new[] { "Langue", "Language", "Idioma" } },
            { "music", new[] { "Musique", "Music", "Música" } },
            { "sounds", new[] { "Sons", "Sounds", "Sonidos" } },
            { "fps30", new[] { "Économie de batterie", "Battery saver", "Ahorro de batería" } },
            { "haptics", new[] { "Vibrations", "Vibrations", "Vibraciones" } },
            { "reset", new[] { "Effacer la progression", "Erase progress", "Borrar el progreso" } },
            { "reset_q", new[] { "Tout effacer ? Étoiles, Éclats et carnet repartent de zéro.", "Erase everything? Stars, Shards and notebook restart from zero.", "¿Borrar todo? Estrellas, Fragmentos y cuaderno vuelven a cero." } },
            { "yes", new[] { "Oui, effacer", "Yes, erase", "Sí, borrar" } },
            { "cancel", new[] { "Annuler", "Cancel", "Cancelar" } },
            { "designed", new[] { "Un jeu imaginé par", "A game created by", "Un juego creado por" } },
            { "music_by", new[] { "Musique et sons : l'équipe LOOMA", "Music and sounds: the LOOMA team", "Música y sonidos: el equipo LOOMA" } },
            { "made_with", new[] { "Réalisé avec Unity", "Made with Unity", "Hecho con Unity" } },
            { "provisional", new[] { "Version de travail : décors, animaux et textes provisoires.", "Work in progress: scenery, animals and texts are provisional.", "Versión de trabajo: decorados, animales y textos provisionales." } },
            { "free", new[] { "Entièrement gratuit, sans publicité.", "Completely free, no ads.", "Totalmente gratis, sin anuncios." } },
            { "choose_title", new[] { "Choisis ton personnage", "Choose your character", "Elige tu personaje" } },
            { "choose_sub", new[] { "Avec qui veux-tu jouer ?", "Who do you want to play with?", "¿Con quién quieres jugar?" } },
            { "play_with", new[] { "Jouer avec {0}", "Play with {0}", "Jugar con {0}" } },
            { "with", new[] { "Avec", "With", "Con" } },
            { "change", new[] { "Changer", "Change", "Cambiar" } },
            { "starter", new[] { "Guide de départ, jouable tout de suite", "Starting guide, ready to play", "Guía inicial, listo para jugar" } },
            { "choose_to_find", new[] { "Se débloque au niveau réussi n° {0}", "Unlocks when you clear level {0}", "Se desbloquea al superar el nivel {0}" } },
            { "playable", new[] { "Débloqué, jouable", "Unlocked, ready to play", "Desbloqueado, listo para jugar" } },
            { "all_done", new[] { "Tout est réussi !", "Everything completed!", "¡Todo completado!" } },
            { "rewards", new[] { "Récompenses", "Rewards", "Recompensas" } },
            { "medals", new[] { "Médailles", "Medals", "Medallas" } },
            { "trophies", new[] { "Trophées", "Trophies", "Trofeos" } },
            { "badges", new[] { "Badges", "Badges", "Insignias" } },
            { "medal", new[] { "Médaille", "Medal", "Medalla" } },
            { "sold", new[] { "Vendue", "Sold", "Vendida" } },
            { "sell", new[] { "Vendre", "Sell", "Vender" } },
            { "sell_q", new[] { "Vendre la médaille {0} de {1} contre {2} Éclats ? Tes étoiles restent acquises.", "Sell the {0} medal of {1} for {2} Shards? You keep your stars.", "¿Vender la medalla de {0} de {1} por {2} Fragmentos? Conservas tus estrellas." } },
            { "tap_to_sell", new[] { "Touche une médaille pour la vendre contre des Éclats.", "Tap a medal to sell it for Shards.", "Toca una medalla para venderla por Fragmentos." } },
            { "no_medal", new[] { "Réussis un niveau pour gagner ta première médaille : 1 étoile = bronze, 2 = argent, 3 = or.", "Clear a level to win your first medal: 1 star = bronze, 2 = silver, 3 = gold.", "Supera un nivel para ganar tu primera medalla: 1 estrella = bronce, 2 = plata, 3 = oro." } },
            { "fresh", new[] { "Nouveau", "New", "Nuevo" } },
            { "zone", new[] { "Zone cachée", "Hidden area", "Zona oculta" } },
            { "zone_open", new[] { "OUVRIR · {0}", "OPEN · {0}", "ABRIR · {0}" } },
            { "zone_need6", new[] { "Réussis le niveau 06 pour trouver le passage.", "Clear level 06 to find the passage.", "Supera el nivel 06 para encontrar el pasaje." } },
            { "zone_need_shards", new[] { "Il te faut {0} Éclats. Rejoue des niveaux pour en gagner.", "You need {0} Shards. Replay levels to earn more.", "Necesitas {0} Fragmentos. Vuelve a jugar niveles para ganar más." } },
        };

        static string L(string key) => Tx.TryGetValue(key, out var a) ? a[(int)LoomaLoc.Current] : key;

        // ------------------------------------------------------------------ Données utiles

        static readonly Dictionary<string, LoomaLayout> LayCache = new Dictionary<string, LoomaLayout>();
        static LoomaLayout Lay(string u, int n)
        {
            string key = u + n;
            if (LayCache.TryGetValue(key, out var l)) return l;
            l = LoomaLayout.Exists(u, n) ? LoomaLayout.Load(u, n) : null;
            return LayCache[key] = l;
        }

        static string UniverseName(string u) { var l = Lay(u, 1); return l != null ? l.UniverseName : u; }
        static int UniverseStars(string u) { int s = 0; for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) s += LoomaProgress.Stars(u, n); return s; }

        static readonly Dictionary<string, List<SpeciesId>> SpeciesByUniverse = new Dictionary<string, List<SpeciesId>>();
        static List<SpeciesId> SpeciesOf(string u)
        {
            if (SpeciesByUniverse.TryGetValue(u, out var list)) return list;
            list = new List<SpeciesId>();
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                var l = Lay(u, n);
                if (l == null) continue;
                foreach (var id in l.SpeciesIds) if (!list.Contains(id)) list.Add(id);
                foreach (var id in l.RareIds) if (!list.Contains(id)) list.Add(id);
            }
            return SpeciesByUniverse[u] = list;
        }

        static int FoundIn(string u) { int f = 0; foreach (var id in SpeciesOf(u)) if (LoomaProgress.HasSpecies(id)) f++; return f; }

        /// <summary>Niveau du joueur : un niveau toutes les 6 étoiles (affichage seulement, dérivé des vraies étoiles).</summary>
        public const int StarsPerPlayerLevel = 6;
        static int PlayerLevel => 1 + LoomaProgress.TotalStars / StarsPerPlayerLevel;
        static float PlayerXp => (LoomaProgress.TotalStars % StarsPerPlayerLevel) / (float)StarsPerPlayerLevel;

        static readonly Dictionary<string, Texture2D> Portraits = new Dictionary<string, Texture2D>();
        static Texture2D Portrait(LoomaMissions.Character c)
        {
            if (c == null || string.IsNullOrEmpty(c.portrait)) return null;
            if (!Portraits.TryGetValue(c.portrait, out var t)) Portraits[c.portrait] = t = Resources.Load<Texture2D>(c.portrait);
            return t;
        }

        static Color Accent(LoomaMissions.Character c)
        {
            if (c != null && !string.IsNullOrEmpty(c.accent_color) && ColorUtility.TryParseHtmlString(c.accent_color, out var col)) return col;
            return T.Secondary;
        }

        static int TeamCount { get { int n = 0; foreach (var c in LoomaMissions.All) if (LoomaMissions.IsComplete(c)) n++; return n; } }

        const string AvatarKey = LoomaPlayerChoice.Key;
        static LoomaMissions.Character AvatarCharacter => LoomaPlayerChoice.Current;

        /// <summary>Le prochain niveau à jouer : le premier niveau débloqué pas encore réussi (ou le dernier débloqué).</summary>
        static LoomaLayout NextLevel()
        {
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    if (!LoomaProgress.IsUnlocked(u, n)) return LoomaProgress.LastUnlocked();
                    if (!LoomaProgress.IsComplete(u, n)) return Lay(u, n);
                }
            return LoomaProgress.LastUnlocked();
        }

        static void StartLevel(LoomaLayout l)
        {
            if (l == null) return;
            LoomaDiscovery.Reset();
            if (l.IsHiddenZone) LoomaLevel.NumberOverride = l.number; // la zone cachée reprend la scène d'un autre niveau
            SceneManager.LoadScene(l.scene);
        }

        static int UniverseIndex(string u) => System.Array.IndexOf(LoomaLayout.UniverseOrder, u);

        // ------------------------------------------------------------------ Navigation

        public void Open(Page p, bool push = true)
        {
            if (p == _page) return;
            if (push) _history.Push(_page);
            int dir = Depth(p) >= Depth(_page) ? 1 : -1;
            _page = p;
            _confirmReset = false;
            K.ScreenChanged(p.ToString(), dir);
            K.ResetAgesWithPrefix("in_");
            OnEnterPage();
        }

        /// <summary>Ouvre directement la page des niveaux d'un univers (retour depuis un niveau).</summary>
        public void OpenUniverse(string universe)
        {
            if (string.IsNullOrEmpty(universe)) { Open(Page.Worlds, false); return; }
            _history.Clear(); _history.Push(Page.Home); _history.Push(Page.Worlds);
            _worldIndex = Mathf.Max(0, UniverseIndex(universe)); _carousel = _worldIndex;
            _universe = universe;
            _selectedLevel = DefaultLevel(universe);
            Open(Page.Levels, false);
        }

        static int Depth(Page p) => p == Page.Home ? 0 : p == Page.Levels || p == Page.Settings || p == Page.Credits || p == Page.Rewards ? 2 : 1;

        void Back()
        {
            if (_charSheet != null) { _charSheet = null; LoomaAudio.UiBack(); return; }
            if (_speciesCard.HasValue) { _speciesCard = null; LoomaAudio.UiBack(); return; }
            if (_page == Page.Home) return;
            LoomaAudio.UiBack();
            var p = _history.Count > 0 ? _history.Pop() : Page.Home;
            int dir = -1;
            _page = p;
            K.ScreenChanged(p.ToString(), dir);
            K.ResetAgesWithPrefix("in_");
            OnEnterPage();
        }

        void OnEnterPage()
        {
            if (_page != Page.Choose) _chooseThenPlay = false;
            switch (_page)
            {
                case Page.Choose: _choosePreview = LoomaPlayerChoice.Current; break;
                case Page.Home: _map.FocusUniverse(null); break;
                case Page.Worlds:
                    if (_universe != null) _worldIndex = Mathf.Max(0, UniverseIndex(_universe));
                    else _worldIndex = Mathf.Max(0, UniverseIndex(NextLevel()?.universe ?? "stony"));
                    _carousel = _worldIndex;
                    _map.FocusUniverse(LoomaLayout.UniverseOrder[_worldIndex], 0f);
                    break;
                case Page.Levels: _map.FocusUniverse(_universe, 0f); break;
                case Page.Rewards:
                    // ce qui est nouveau reste marqué pendant la visite, puis est considéré comme vu
                    _freshRewards.Clear();
                    foreach (var m in LoomaRewards.AllMedals()) if (LoomaRewards.IsNew(LoomaRewards.MedalKey(m))) _freshRewards.Add(LoomaRewards.MedalKey(m));
                    foreach (var r in LoomaRewards.Trophies()) if (r.Earned && LoomaRewards.IsNew(r.id)) _freshRewards.Add(r.id);
                    foreach (var r in LoomaRewards.Badges()) if (r.Earned && LoomaRewards.IsNew(r.id)) _freshRewards.Add(r.id);
                    LoomaRewards.MarkAllSeen();
                    _sellMedal = null;
                    break;
            }
        }

        static int DefaultLevel(string u)
        {
            int best = 1;
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                if (!LoomaLayout.Exists(u, n) || !LoomaProgress.IsUnlocked(u, n)) break;
                best = n;
                if (!LoomaProgress.IsComplete(u, n)) break;
            }
            return best;
        }

        // ------------------------------------------------------------------ Dessin

        public void OnGUI()
        {
            T.UpdateScale();
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { Back(); e.Use(); }

            // Décor : la carte 3D vit derrière ; vignette pour la lisibilité, voile plus fort sur les pages de contenu.
            bool content = _page == Page.Choose || _page == Page.Team || _page == Page.Notebook || _page == Page.Profile || _page == Page.Settings || _page == Page.Credits || _page == Page.Rewards;
            K.Vignette(_page == Page.Home ? 0.55f : 0.7f, _page == Page.Levels ? 0.55f : _page == Page.Home ? 0.5f : 0.8f);
            if (content) K.Dim(K.Smooth("dim", 0.72f, 6f)); else K.Smooth("dim", 0f, 6f);
            K.Motes(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), _page == Page.Home ? 18 : 10, 0.5f);

            bool modal = _charSheet != null || _speciesCard.HasValue;
            K.Blocked = modal;
            float dx = K.BeginScreen();
            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.Translate(new Vector3(dx, 0f, 0f)) * m;
            switch (_page)
            {
                case Page.Home: DrawHome(); break;
                case Page.Worlds: DrawWorlds(); break;
                case Page.Levels: DrawLevels(); break;
                case Page.Team: DrawTeam(); break;
                case Page.Notebook: DrawNotebook(); break;
                case Page.Profile: DrawProfile(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Credits: DrawCredits(); break;
                case Page.Choose: DrawChoose(); break;
                case Page.Rewards: DrawRewards(); break;
            }
            GUI.matrix = m;
            K.EndScreen();

            if (ShowsTabBar(_page)) DrawTabBar();
            K.Blocked = false;
            if (_charSheet != null) DrawCharacterSheet(_charSheet);
            if (_speciesCard.HasValue) DrawSpeciesCard(_speciesCard.Value);
        }

        static bool ShowsTabBar(Page p) => p == Page.Home || p == Page.Worlds || p == Page.Team || p == Page.Notebook || p == Page.Profile;

        float TabBarHeight => T.U(70f);

        Rect ContentArea()
        {
            var c = T.Column();
            if (ShowsTabBar(_page)) c.height -= TabBarHeight + T.U(T.Space2);
            return c;
        }

        // ---- Barre d'onglets

        void DrawTabBar()
        {
            var safe = T.Safe;
            var bar = new Rect(safe.x, safe.yMax - TabBarHeight, safe.width, TabBarHeight + (UnityEngine.Screen.height - safe.yMax));
            int rad = K.Rad(26f);
            K.Shadow(bar, 26f, 0.3f);
            K.Slice(bar, LoomaUITextures.Panel(rad, new Color(0.09f, 0.22f, 0.46f, 0.92f), new Color(0.04f, 0.11f, 0.27f, 0.96f), LoomaTheme.Border, 1.2f * T.K, 0.06f), rad + 2);
            var tabs = new[] { (Page.Home, Icon.Home, "home"), (Page.Worlds, Icon.Compass, "worlds"), (Page.Team, Icon.People, "team"), (Page.Notebook, Icon.Book, "notebook"), (Page.Profile, Icon.ProfileCircle, "profile") };
            float w = Mathf.Min(bar.width, T.U(T.MaxColumn)), x0 = bar.center.x - w * 0.5f, tw = w / tabs.Length;
            int active = 0;
            for (int i = 0; i < tabs.Length; i++) if (tabs[i].Item1 == _page) active = i;
            // trait lumineux au-dessus de l'onglet actif, qui glisse
            float ax = K.Smooth("tab_ind", active, 12f);
            var line = new Rect(x0 + ax * tw + tw * 0.2f, bar.y, tw * 0.6f, T.U(3f));
            K.Glow(line, T.A(T.Secondary, 0.6f), 2f, 8f);
            K.Slice(line, LoomaUITextures.Panel(K.Rad(1.5f), T.SecondaryLight, T.Secondary, Color.clear, 0f, 0f), K.Rad(1.5f) + 2);
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = new Rect(x0 + i * tw, bar.y, tw, TabBarHeight);
                bool sel = i == active;
                if (K.ButtonLogic(r, "tab" + i, out float p) && !sel) { _history.Clear(); Open(tabs[i].Item1, false); }
                float isz = T.U(28f) * (1f - 0.1f * p);
                Color col = sel ? T.Secondary : T.TextMuted;
                var ir = new Rect(r.center.x - isz * 0.5f, r.y + T.U(12f), isz, isz);
                if (sel) K.Tex(K.Scale(ir, 2f), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.18f));
                K.IconAt(ir, tabs[i].Item2, col);
                K.Text(new Rect(r.x, r.y + T.U(44f), r.width, T.U(18f)), L(tabs[i].Item3), T.SizeCaption + 1f, sel ? K.Weight.SemiBold : K.Weight.Regular, col, TextAnchor.MiddleCenter);
                if (tabs[i].Item1 == Page.Team && HasUnseenTeam()) { float d = T.U(9f); K.Tex(new Rect(r.center.x + T.U(10f), r.y + T.U(10f), d, d), LoomaUITextures.Disc(), T.Bloom); }
            }
        }

        static bool HasUnseenTeam() => TeamCount > PlayerPrefs.GetInt("looma_team_seen", 0);

        // ---- En-tête commun : titre, retour, Éclats

        void Header(Rect col, string title, bool back, string subtitle = null)
        {
            float h = T.U(T.Touch);
            float x = col.x;
            if (back)
            {
                if (K.IconButton(new Rect(x, col.y, h, h), Icon.Back, "hdr_back")) Back();
                x += h + T.U(12f);
            }
            K.Text(new Rect(x, col.y - T.U(2f), col.width - (x - col.x) - T.U(110f), T.U(30f)), title, T.SizeTitle, K.Weight.Bold, T.Text, TextAnchor.MiddleLeft, true);
            if (subtitle != null) K.Text(new Rect(x, col.y + T.U(28f), col.width - (x - col.x) - T.U(110f), T.U(18f)), subtitle, T.SizeCaption + 1f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleLeft, true);
            string shards = LoomaProgress.Shards.ToString("N0");
            float pw = Mathf.Max(T.U(84f), K.TextWidth(shards, 16f, K.Weight.Bold) + T.U(52f));
            K.Pill(new Rect(col.xMax - pw, col.y + T.U(6f), pw, T.U(36f)), Icon.Shard, T.SecondaryLight, shards);
        }

        // ================================================================== ACCUEIL
        // Composition d'après la maquette d'accueil du design n°3 choisie par Elie : avatar + niveau, Éclats, réglages ;
        // logo LOOMA (pousse et goutte dans le second O, ondes) ; monde 3D visible ; JOUER ; « Ton équipe » ; onglets.

        void DrawHome()
        {
            var col = ContentArea();
            float W = col.width;

            // --- Barre du haut
            float y = col.y;
            var av = AvatarCharacter;
            float ad = T.U(64f);
            var avr = new Rect(col.x + T.U(3f), y + T.U(3f), ad, ad);
            var levelPill = new Rect(avr.center.x, y + T.U(14f), Mathf.Min(T.U(170f), W * 0.46f), T.U(44f));
            bool profClick = K.ButtonLogic(new Rect(avr.x, avr.y, levelPill.xMax - avr.x, avr.height), "home_prof", out float pp);
            K.Panel(levelPill, K.Surface.Glass, 14f);
            float tx = avr.xMax + T.U(10f), tw = levelPill.xMax - tx - T.U(14f);
            K.Text(new Rect(tx, levelPill.y + T.U(4f), tw, T.U(20f)), L("level_short") + " " + PlayerLevel, 16f, K.Weight.Bold, T.Text);
            K.Progress(new Rect(tx, levelPill.y + T.U(27f), tw, T.U(9f)), PlayerXp, "home_xp");
            K.Glow(avr, T.A(T.Secondary, 0.4f), ad * 0.5f / T.K, 10f);
            K.Avatar(K.Scale(avr, 1f - 0.05f * pp), Portrait(av), null);
            if (profClick) Open(Page.Profile, false);

            float gh = T.U(48f);
            // Engrenage « Test » (versions de test) : ouvre l'écran Test ; sinon les réglages.
            var gr = new Rect(col.xMax - gh, y + T.U(8f), gh, gh + T.U(8f));
            if (K.IconButton(new Rect(gr.x, gr.y, gh, gh), Icon.Gear, "home_gear", false, K.Surface.Glass, null, 14f))
            {
                if (LoomaTestScreen.Available) LoomaTestScreen.Show(); else Open(Page.Settings);
            }
            if (LoomaTestScreen.Available)
                K.Text(new Rect(gr.x - T.U(6f), gr.y + gh - T.U(1f), gh + T.U(12f), T.U(14f)), L("test"), T.SizeCaption - 1f, K.Weight.SemiBold, T.TextMuted, TextAnchor.MiddleCenter, true);
            string shards = LoomaProgress.Shards.ToString("N0");
            float sw = Mathf.Max(T.U(110f), K.TextWidth(shards, 20f, K.Weight.Bold) + T.U(64f));
            var sp = new Rect(col.xMax - gh - T.U(10f) - sw, y + T.U(12f), sw, gh);
            K.Panel(sp, K.Surface.Glass, 14f);
            var gem = new Rect(sp.x + T.U(12f), sp.center.y - T.U(14f), T.U(28f), T.U(28f));
            K.Tex(K.Scale(gem, 1.6f), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.35f));
            K.IconAt(gem, Icon.Shard, T.SecondaryLight);
            K.Text(new Rect(gem.xMax + T.U(8f), sp.y, sp.xMax - gem.xMax - T.U(12f), sp.height), shards, 20f, K.Weight.Bold, T.Text);

            // --- Logo LOOMA (accueil « bleu ciel ») : lettres blanches ombrées de bleu nuit, anneau cyan qui tourne
            //     autour du second O et pousse verte qui en sort ; slogan encadré de deux traits.
            float logoY = col.y + col.height * 0.15f;
            float a = K.Appear("in_logo", 0f, 0.7f);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            float size = Mathf.Min(T.SizeDisplay + 22f, W / T.K * 0.21f);
            float wordH = T.U(size * 1.1f);
            var wr = new Rect(col.x, logoY - T.U(8f) * (1f - a), W, wordH);
            float full = K.TextWidth("LOOMA", size, K.Weight.Bold), x0 = wr.center.x - full * 0.5f;
            float oW = K.TextWidth("O", size, K.Weight.Bold);
            float oCenter = x0 + K.TextWidth("LOO", size, K.Weight.Bold) - oW * 0.5f;
            float oy = wr.center.y + wordH * 0.04f;
            // halo clair derrière le mot (lisible sur le ciel et les nuages)
            K.Tex(new Rect(wr.center.x - full * 0.75f, wr.y - wordH * 0.25f, full * 1.5f, wordH * 1.5f), LoomaUITextures.SoftDot(), T.A(T.Background, 0.35f));
            // anneau cyan : moitié arrière (derrière les lettres)
            float ringW = oW * 1.9f, ringH = oW * 0.62f;
            var m0 = GUI.matrix;
            GUIUtility.RotateAroundPivot(-18f, new Vector2(oCenter, oy));
            var ringR = new Rect(oCenter - ringW * 0.5f, oy - ringH * 0.5f, ringW, ringH);
            K.Tex(K.Grow(ringR, T.U(3f)), LoomaUITextures.Ring(1f, 128, 0.09f), T.A(T.Secondary, 0.25f));
            K.Tex(ringR, LoomaUITextures.Ring(1f, 128, 0.06f), T.SecondaryLight);
            GUI.matrix = m0;
            // lettres : ombre bleu nuit décalée puis blanc
            K.Text(new Rect(wr.x, wr.y + T.U(4f), wr.width, wr.height), "LOOMA", size, K.Weight.Bold, T.Hex(0x0B2350, 0.85f), TextAnchor.MiddleCenter);
            K.Text(wr, "LOOMA", size, K.Weight.Bold, Color.white, TextAnchor.MiddleCenter, true);
            // étincelle qui fait le tour de l'anneau (devant les lettres sur la moitié basse)
            GUIUtility.RotateAroundPivot(-18f, new Vector2(oCenter, oy));
            float sa = Time.unscaledTime * 1.4f;
            var spark = new Vector2(oCenter + Mathf.Cos(sa) * ringW * 0.48f, oy + Mathf.Sin(sa) * ringH * 0.48f);
            float sd = T.U(10f) * (Mathf.Sin(sa) > 0f ? 1f : 0.6f);
            K.Tex(new Rect(spark.x - sd, spark.y - sd, sd * 2f, sd * 2f), LoomaUITextures.SoftDot(), T.A(Color.white, Mathf.Sin(sa) > 0f ? 0.95f : 0.4f));
            GUI.matrix = m0;
            // pousse verte qui sort du haut du O, balancée par le vent
            float spr = wordH * 0.5f;
            var sprR = new Rect(oCenter - spr * 0.42f, wr.y - spr * 0.62f, spr, spr);
            GUIUtility.RotateAroundPivot(Mathf.Sin(Time.unscaledTime * 1.6f) * 5f, new Vector2(oCenter, sprR.yMax));
            K.Tex(K.Scale(sprR, 1.5f), LoomaUITextures.SoftDot(), T.A(T.PrimaryLight, 0.25f));
            K.IconAt(sprR, Icon.Sprout, T.PrimaryLight);
            GUI.matrix = m0;
            // slogan encadré de deux traits fins
            string tag = L("tagline").ToUpperInvariant();
            float tagW = Mathf.Min(K.TextWidth(tag, T.SizeBody + 2f, K.Weight.SemiBold), W * 0.7f);
            var tagR = new Rect(col.x, wr.yMax + T.U(14f), W, T.U(22f));
            float lineW = Mathf.Min(T.U(46f), (W - tagW) * 0.5f - T.U(16f));
            if (lineW > T.U(8f))
            {
                K.Tex(new Rect(wr.center.x - tagW * 0.5f - T.U(10f) - lineW, tagR.center.y - T.U(1f), lineW, T.U(2f)), Texture2D.whiteTexture, T.A(Color.white, 0.55f));
                K.Tex(new Rect(wr.center.x + tagW * 0.5f + T.U(10f), tagR.center.y - T.U(1f), lineW, T.U(2f)), Texture2D.whiteTexture, T.A(Color.white, 0.55f));
            }
            K.Text(tagR, tag, T.SizeBody + 2f, K.Weight.SemiBold, T.A(Color.white, 0.92f), TextAnchor.MiddleCenter, true);
            GUI.color = c;

            // --- Ton équipe (en bas, au-dessus des onglets)
            float teamH = T.U(126f);
            var teamR = new Rect(col.x, col.yMax - teamH, W, teamH);
            DrawHomeTeam(teamR);

            // --- JOUER : lance directement la prochaine étape
            var next = NextLevel();
            float playH = T.U(76f), playW = Mathf.Min(W * 0.66f, T.U(300f));
            var pr = new Rect(col.center.x - playW * 0.5f, teamR.y - T.U(50f) - playH, playW, playH);
            float pa = K.EaseOutBack(K.Appear("in_play", 0.15f, 0.5f));
            pr = K.Scale(pr, 0.85f + 0.15f * pa);
            int prad = K.Rad(playH * 0.5f / T.K + 3f);
            K.Glow(pr, T.A(T.PrimaryLight, 0.22f), playH * 0.5f / T.K, 16f); // lueur verte (référence île flottante)
            K.Slice(K.Grow(pr, T.U(3f)), LoomaUITextures.Panel(prad, T.Hex(0xE9FFF0), T.Hex(0xB6FFC9), Color.clear, 0f, 0f), prad + 2);
            if (K.PrimaryButton(pr, L("play"), Icon.Play, key: "home_play"))
            {
                if (!LoomaPlayerChoice.HasChosen && LoomaMissions.Available) { Open(Page.Choose); _chooseThenPlay = true; }
                else StartLevel(next);
            }
            // « Avec Stony · Changer » : le personnage choisi, un toucher ouvre l'écran de choix
            if (av != null)
            {
                string wl = L("with") + " " + av.name, cl = L("change");
                float ch = T.U(42f), cw = T.U(46f) + K.TextWidth(wl, T.SizeBody, K.Weight.Bold) + K.TextWidth("  ·  " + cl, T.SizeBody, K.Weight.SemiBold) + T.U(18f);
                var cr = new Rect(col.center.x - cw * 0.5f, pr.y - T.U(16f) - ch, cw, ch);
                bool chg = K.ButtonLogic(cr, "home_choose", out float cp);
                cr = K.Scale(cr, 1f - 0.04f * cp);
                K.Panel(cr, K.Surface.Glass, 21f);
                K.Avatar(new Rect(cr.x + T.U(5f), cr.y + T.U(5f), ch - T.U(10f), ch - T.U(10f)), Portrait(av), av.name.Substring(0, 1));
                float tx2 = cr.x + ch + T.U(4f);
                K.Text(new Rect(tx2, cr.y, cr.width, ch), wl, T.SizeBody, K.Weight.Bold, T.Text, TextAnchor.MiddleLeft);
                K.Text(new Rect(tx2 + K.TextWidth(wl, T.SizeBody, K.Weight.Bold), cr.y, cr.width, ch), "  ·  " + cl, T.SizeBody, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleLeft);
                if (chg) Open(Page.Choose);
            }
            if (next != null)
                K.Text(new Rect(col.x, pr.yMax + T.U(12f), W, T.U(20f)), L("next_up") + " : " + next.UniverseName.ToUpperInvariant() + " · " + StripNum(next.Title), T.SizeBody, K.Weight.SemiBold, T.A(Color.white, 0.85f), TextAnchor.MiddleCenter, true);
        }

        static string StripNum(string title) { int d = title.IndexOf('—'); return d >= 0 ? title.Substring(d + 1).Trim() : title; }

        void DrawHomeTeam(Rect r)
        {
            K.Panel(r, K.Surface.Glass, T.Radius);
            var all = LoomaMissions.All;
            int count = TeamCount;
            float hx = r.x + T.U(16f), hy = r.y + T.U(12f);
            K.IconAt(new Rect(hx, hy + T.U(2f), T.U(20f), T.U(20f)), Icon.Leaf, Color.Lerp(T.Primary, Color.white, 0.35f));
            K.Text(new Rect(hx + T.U(28f), hy, T.U(200f), T.U(24f)), L("your_team"), T.SizeHeading, K.Weight.Bold, T.Text);
            K.Text(new Rect(hx + T.U(34f) + K.TextWidth(L("your_team"), T.SizeHeading, K.Weight.Bold), hy, T.U(80f), T.U(24f)), count + " / " + all.Length, T.SizeHeading, K.Weight.Regular, T.TextMuted);
            if (all.Length == 0) { K.Text(new Rect(r.x, r.y + T.U(40f), r.width, T.U(60f)), L("no_chars"), T.SizeBody, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter); return; }

            // Les personnages retrouvés, puis ceux à retrouver dans le monde en cours (assombris), puis « + » (toute l'équipe).
            string u = NextLevel()?.universe ?? "stony";
            var order = new List<LoomaMissions.Character>();
            foreach (var ch in all) if (LoomaMissions.IsComplete(ch)) order.Add(ch);
            foreach (var ch in LoomaMissions.ForUniverse(u)) if (!order.Contains(ch)) order.Add(ch);
            float d = T.U(58f), gap = T.U(14f);
            int slots = Mathf.Max(1, Mathf.FloorToInt((r.width - T.U(28f) + gap) / (d + gap)));
            int n = Mathf.Min(order.Count, slots - 1);
            float x0 = r.x + T.U(16f), cy = r.y + T.U(48f);
            for (int i = 0; i <= n; i++)
            {
                var cr = new Rect(x0 + i * (d + gap), cy, d, d);
                float pop = K.EaseOutBack(K.Appear("in_team" + i, 0.25f + i * 0.06f, 0.4f));
                if (i == n)
                {
                    // « + » : ouvre l'équipe complète
                    if (K.ButtonLogic(cr, "home_plus", out float pp2)) Open(Page.Team, false);
                    var pr = K.Scale(cr, pop * (1f - 0.08f * pp2));
                    K.Tex(pr, LoomaUITextures.Disc(), new Color(1f, 1f, 1f, 0.08f));
                    K.Tex(pr, LoomaUITextures.Ring(1f, 128, 0.03f), new Color(1f, 1f, 1f, 0.25f));
                    K.Text(pr, "+", 30f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
                    break;
                }
                var ch = order[i];
                bool won = LoomaMissions.IsComplete(ch);
                if (K.ButtonLogic(cr, "home_ch" + i, out float p)) { _charSheet = ch; K.ResetAge("sheet"); }
                var rr = K.Scale(cr, pop * (1f - 0.08f * p));
                var c = GUI.color;
                if (!won) GUI.color = new Color(c.r * 0.55f, c.g * 0.6f, c.b * 0.62f, c.a);
                K.Avatar(rr, Portrait(ch), ch.name.Substring(0, 1));
                GUI.color = c;
                // pastille en bas à droite : « ? » (à retrouver) ou coche (retrouvé)
                float bd = T.U(20f);
                var badge = new Rect(rr.xMax - bd * 0.85f, rr.yMax - bd * 0.85f, bd, bd);
                K.Tex(K.Grow(badge, T.U(2f)), LoomaUITextures.Disc(), T.Background);
                K.Tex(badge, LoomaUITextures.Disc(), won ? T.Primary : T.Hex(0x1E3A6B));
                if (won) K.IconAt(K.Scale(badge, 0.6f), Icon.Check, Color.white);
                else K.Text(badge, "?", T.SizeCaption, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            }
        }

        static Rect Grow(Rect r, float px) => K.Grow(r, px);

        // ================================================================== MONDES

        void DrawWorlds()
        {
            var col = ContentArea();
            Header(col, L("worlds"), false, L("choose_world"));
            var order = LoomaLayout.UniverseOrder;

            // Carrousel : glisser horizontalement, la carte se cale, la caméra suit l'île.
            float cardW = Mathf.Min(T.U(250f), col.width * 0.68f), cardH = Mathf.Min(T.U(330f), col.height * 0.56f);
            float cy = col.yMax - cardH - T.U(46f);
            var area = new Rect(T.Safe.x, cy - T.U(10f), T.Safe.width, cardH + T.U(20f));
            float spacing = cardW + T.U(16f);
            HandleCarouselDrag(area, spacing, order.Length);
            _carousel = Mathf.Lerp(_carousel, _dragging ? _carousel : _worldIndex, _dragging ? 0f : 1f - Mathf.Exp(-10f * Mathf.Min(Time.unscaledDeltaTime, 0.1f)));

            // Les cartes les plus loin d'abord, la carte centrale par-dessus.
            var idx = new List<int>();
            for (int i = 0; i < order.Length; i++) if (Mathf.Abs(i - _carousel) < 2.6f) idx.Add(i);
            idx.Sort((a, b) => Mathf.Abs(b - _carousel).CompareTo(Mathf.Abs(a - _carousel)));
            foreach (int i in idx)
            {
                float off = i - _carousel;
                float s = Mathf.Lerp(1f, 0.84f, Mathf.Clamp01(Mathf.Abs(off)));
                var r = new Rect(col.center.x - cardW * 0.5f + off * spacing, cy + (1f - s) * cardH * 0.5f, cardW, cardH);
                r = K.Scale(r, s);
                DrawWorldCard(r, order[i], i, Mathf.Abs(off) < 0.5f, Mathf.Clamp01(1f - Mathf.Abs(off) * 0.45f));
            }

            // Flèches et points de pagination
            float ab = T.U(44f);
            if (_worldIndex > 0 && K.IconButton(new Rect(col.x - T.U(4f), cy + cardH * 0.5f - ab * 0.5f, ab, ab), Icon.Back, "w_prev", false, K.Surface.GlassLite)) SetWorld(_worldIndex - 1);
            if (_worldIndex < order.Length - 1 && K.IconButton(new Rect(col.xMax - ab + T.U(4f), cy + cardH * 0.5f - ab * 0.5f, ab, ab), Icon.Next, "w_next", false, K.Surface.GlassLite)) SetWorld(_worldIndex + 1);
            float dot = T.U(7f), dg = T.U(7f), tw = order.Length * dot + (order.Length - 1) * dg + T.U(10f);
            float x = col.center.x - tw * 0.5f;
            for (int i = 0; i < order.Length; i++)
            {
                bool sel = i == _worldIndex;
                float w = sel ? dot + T.U(10f) : dot;
                K.Slice(new Rect(x, cy + cardH + T.U(22f), w, dot), LoomaUITextures.Panel(T.Px(3.5f), sel ? T.SecondaryLight : new Color(1f, 1f, 1f, 0.3f), sel ? T.Secondary : new Color(1f, 1f, 1f, 0.25f), Color.clear, 0f, 0f), T.Px(3.5f) + 2);
                x += w + dg;
            }

            // Toucher une île de la carte la sélectionne aussi.
            var e = Event.current;
            if (!K.Blocked && e.type == EventType.MouseUp && !_dragMoved && e.mousePosition.y < cy - T.U(10f) && e.mousePosition.y > col.y + T.U(56f))
            {
                float bestD = T.U(70f); int best = -1;
                for (int i = 0; i < order.Length; i++)
                    if (_map.IslandScreenPos(order[i], out var ip)) { float dd = (ip - e.mousePosition).magnitude; if (dd < bestD) { bestD = dd; best = i; } }
                if (best >= 0) { SetWorld(best); e.Use(); }
            }
        }

        bool _dragging, _dragMoved; float _dragStartX, _dragStartCarousel;

        void HandleCarouselDrag(Rect area, float spacing, int count)
        {
            var e = Event.current;
            if (K.Blocked) return;
            switch (e.type)
            {
                case EventType.MouseDown:
                    if (area.Contains(e.mousePosition)) { _dragging = true; _dragMoved = false; _dragStartX = e.mousePosition.x; _dragStartCarousel = _carousel; }
                    else _dragMoved = false;
                    break;
                case EventType.MouseDrag:
                    if (_dragging)
                    {
                        float dx = e.mousePosition.x - _dragStartX;
                        if (Mathf.Abs(dx) > T.U(10f) && !_dragMoved) { _dragMoved = true; GUIUtility.hotControl = 0; }
                        if (_dragMoved) { _carousel = Mathf.Clamp(_dragStartCarousel - dx / spacing, -0.4f, count - 0.6f); e.Use(); }
                    }
                    break;
                case EventType.MouseUp:
                    if (_dragging && _dragMoved)
                    {
                        float dx = e.mousePosition.x - _dragStartX;
                        int target = Mathf.RoundToInt(_carousel);
                        if (target == _worldIndex && Mathf.Abs(dx) > spacing * 0.18f) target += dx < 0 ? 1 : -1; // petit geste = carte suivante
                        SetWorld(Mathf.Clamp(target, 0, count - 1));
                        e.Use();
                    }
                    _dragging = false;
                    break;
            }
        }

        void SetWorld(int i)
        {
            if (i == _worldIndex) return;
            _worldIndex = i;
            LoomaAudio.Play("water_tap", 0.5f, 0.05f);
            _map.FocusUniverse(LoomaLayout.UniverseOrder[i], 0f);
        }

        void DrawWorldCard(Rect r, string u, int index, bool centered, float alpha)
        {
            var lay = Lay(u, 1);
            bool exists = lay != null;
            bool open = exists && LoomaProgress.IsUnlocked(u, 1);
            int stars = UniverseStars(u), maxStars = LoomaProgress.LevelsPerUniverse * 3;
            Color uc = T.UniverseColor(u, lay);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * alpha);

            bool click = K.ButtonLogic(r, "world" + index, out float p);
            var rr = K.Scale(r, 1f - 0.03f * p);
            if (centered) K.Glow(rr, T.A(open ? T.Secondary : T.Stone, 0.35f + 0.1f * Mathf.Sin(Time.unscaledTime * 2f)), T.Radius + 4f, 20f);
            K.Panel(rr, centered ? K.Surface.Selected : K.Surface.Glass, T.Radius + 4f);

            // Illustration (paysage de l'univers)
            var art = new Rect(rr.x + T.U(8f), rr.y + T.U(8f), rr.width - T.U(16f), rr.height * 0.52f);
            Color water = exists ? lay.palette.waterShallow : T.Secondary; water.a = 1f;
            var tex = LoomaUITextures.WorldArt(u, uc, Color.Lerp(water, T.Secondary, 0.3f), u == "moonlit_lake" || u == "deep_blue");
            var gc = GUI.color;
            if (!open) GUI.color = new Color(gc.r * 0.45f, gc.g * 0.5f, gc.b * 0.5f, gc.a);
            GUI.BeginGroup(art);
            // carte arrondie : on dessine l'image puis on masque les coins avec la couleur du panneau (léger, sans shader)
            K.Tex(new Rect(0, 0, art.width, art.height), tex, Color.white, ScaleMode.ScaleAndCrop);
            GUI.EndGroup();
            GUI.color = gc;
            K.Slice(art, LoomaUITextures.Panel(T.Px(T.Radius - 4f), Color.clear, Color.clear, T.A(T.SecondaryLight, 0.35f), 1.2f * T.K, 0f), T.Px(T.Radius - 4f) + 2);
            // numéro du monde
            K.Chip(new Rect(art.x + T.U(10f), art.y + T.U(10f), T.U(34f), T.U(24f)), (index + 1).ToString(), T.A(T.Background, 0.75f), T.Text);

            float y = art.yMax + T.U(10f);
            K.Text(new Rect(rr.x + T.U(16f), y, rr.width - T.U(80f), T.U(28f)), UniverseName(u), T.SizeHeading + 2f, K.Weight.Bold, T.Text);
            // anneau des étoiles
            var ring = new Rect(rr.xMax - T.U(62f), y - T.U(2f), T.U(48f), T.U(48f));
            K.RingProgress(ring, stars / (float)maxStars, T.Accent, "ring_" + u);
            K.Text(ring, open ? stars.ToString() : "–", 14f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(rr.x + T.U(16f), y + T.U(28f), rr.width - T.U(80f), T.U(18f)), stars + " / " + maxStars + " " + L("stars"), T.SizeCaption, K.Weight.SemiBold, T.TextMuted);

            y += T.U(56f);
            if (open)
            {
                int found = FoundIn(u), total = SpeciesOf(u).Count;
                var chars = LoomaMissions.ForUniverse(u);
                int won = 0; foreach (var ch in chars) if (LoomaMissions.IsComplete(ch)) won++;
                float cw = (rr.width - T.U(40f)) * 0.5f;
                StatLine(new Rect(rr.x + T.U(16f), y, cw, T.U(22f)), Icon.Leaf, found + "/" + total + " " + L("species"));
                StatLine(new Rect(rr.x + T.U(24f) + cw, y, cw, T.U(22f)), Icon.Profile, won + "/" + chars.Count + " " + L("characters"));
                if (centered)
                {
                    var br = new Rect(rr.x + T.U(16f), rr.yMax - T.U(56f), rr.width - T.U(32f), T.U(44f));
                    if (K.PrimaryButton(br, L("explore"), Icon.Next, true, false, "w_explore" + index) || (click && centered)) OpenLevels(u);
                }
            }
            else
            {
                var lr = new Rect(rr.x + T.U(16f), rr.yMax - T.U(84f), rr.width - T.U(32f), T.U(72f));
                K.Panel(lr, K.Surface.Locked, 14f, false);
                K.IconAt(new Rect(lr.x + T.U(14f), lr.center.y - T.U(14f), T.U(28f), T.U(28f)), Icon.Lock, T.Sun);
                string msg = !exists ? L("soon") : string.Format(L("unlock_after"), index > 0 ? UniverseName(LoomaLayout.UniverseOrder[index - 1]) : "");
                K.Text(new Rect(lr.x + T.U(52f), lr.y, lr.width - T.U(60f), lr.height), msg, T.SizeCaption + 1f, K.Weight.SemiBold, T.Text, TextAnchor.MiddleLeft, false, true);
                if (click && centered) LoomaAudio.Play("ui_back", 0.6f, 0.03f);
            }
            if (click && !centered) SetWorld(index);
            GUI.color = c;
        }

        static void StatLine(Rect r, Icon icon, string text)
        {
            float isz = r.height * 0.8f;
            K.IconAt(new Rect(r.x, r.center.y - isz * 0.5f, isz, isz), icon, T.SecondaryLight);
            K.Text(new Rect(r.x + isz + T.U(6f), r.y, r.width - isz - T.U(6f), r.height), text, T.SizeCaption, K.Weight.SemiBold, T.Text);
        }

        void OpenLevels(string u)
        {
            _universe = u;
            _selectedLevel = DefaultLevel(u);
            Open(Page.Levels);
        }

        // ================================================================== NIVEAUX

        void DrawLevels()
        {
            if (_universe == null) { Back(); return; }
            var col = ContentArea();
            string u = _universe;
            int stars = UniverseStars(u);
            // Barre de titre en verre : retour, nom du monde centré, étoiles.
            var hb = new Rect(col.x, col.y, col.width, T.U(72f));
            K.Panel(hb, K.Surface.Glass, T.Radius);
            var bb = new Rect(hb.x + T.U(12f), hb.center.y - T.U(24f), T.U(48f), T.U(48f));
            K.Glow(bb, T.A(T.Secondary, 0.35f), 24f, 8f);
            if (K.IconButton(bb, Icon.Back, "lv_back", false, K.Surface.Selected)) { Back(); return; }
            K.Text(new Rect(hb.x, hb.y + T.U(10f), hb.width, T.U(30f)), UniverseName(u), T.SizeTitle, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            string st = stars + "/" + LoomaProgress.LevelsPerUniverse * 3 + " " + L("stars");
            float stw = K.TextWidth(st, T.SizeBody - 1f, K.Weight.Regular) + T.U(20f);
            K.IconAt(new Rect(hb.center.x - stw * 0.5f, hb.y + T.U(44f), T.U(15f), T.U(15f)), Icon.Star, T.Accent);
            K.Text(new Rect(hb.center.x - stw * 0.5f + T.U(20f), hb.y + T.U(40f), stw, T.U(22f)), st, T.SizeBody - 1f, K.Weight.Regular, T.TextMuted);

            // Fiche du niveau choisi, en bas (toujours visible) ; le chemin occupe l'espace au-dessus.
            float sheetH = Mathf.Min(T.U(250f), col.height * 0.38f);
            var sheet = new Rect(col.x, col.yMax - sheetH, col.width, sheetH);
            var pathArea = new Rect(col.x, col.y + T.U(84f), col.width, sheet.y - col.y - T.U(90f));

            // Chemin sinueux : 6 étapes, de bas en haut (on « monte » dans l'univers).
            int N = LoomaProgress.LevelsPerUniverse;
            var pts = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float x = pathArea.center.x + Mathf.Sin(t * Mathf.PI * 2.1f + 0.3f) * pathArea.width * 0.3f;
                float y = pathArea.yMax - T.U(36f) - t * (pathArea.height - T.U(72f));
                pts[i] = new Vector2(x, y);
            }
            // pointillés lumineux entre les étapes (plus vifs sur la partie déjà parcourue)
            var dot = LoomaUITextures.SoftDot();
            for (int i = 0; i < N - 1; i++)
            {
                bool walked = LoomaProgress.IsComplete(u, i + 1);
                Vector2 a = pts[i], b = pts[i + 1], mid = (a + b) * 0.5f + new Vector2((i % 2 == 0 ? 1f : -1f) * T.U(30f), 0f);
                int steps = 9;
                for (int s = 1; s < steps; s++)
                {
                    float t = s / (float)steps;
                    var q = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
                    float flow = walked ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f - (i * steps + s) * 0.6f) : 0.3f;
                    float d = T.U(walked ? 9f : 7f);
                    K.Tex(new Rect(q.x - d * 0.5f, q.y - d * 0.5f, d, d), dot, T.A(walked ? T.SecondaryLight : Color.white, flow));
                }
            }
            // Zone cachée (niveau 07) : à côté du dernier niveau, reliée par des pointillés discrets
            if (LoomaRewards.ZoneExists(u))
            {
                var last = pts[N - 1];
                float side = last.x < pathArea.center.x ? 1f : -1f;
                var zp = new Vector2(Mathf.Clamp(last.x + side * pathArea.width * 0.34f, pathArea.x + T.U(40f), pathArea.xMax - T.U(40f)), last.y + T.U(18f));
                bool shown = LoomaProgress.IsComplete(u, N);
                for (int s = 1; s < 6; s++)
                {
                    var q = Vector2.Lerp(last, zp, s / 6f);
                    float d = T.U(6f);
                    K.Tex(new Rect(q.x - d * 0.5f, q.y - d * 0.5f, d, d), dot, T.A(T.Sun, shown ? 0.55f : 0.18f));
                }
                DrawLevelNode(zp, u, LoomaRewards.ZoneNumber);
                if (!LoomaRewards.IsZoneOpen(u)) K.IconAt(new Rect(zp.x - T.U(9f), zp.y + T.U(26f), T.U(18f), T.U(18f)), Icon.Sparkle, T.A(T.Sun, shown ? 0.9f : 0.35f));
            }

            DrawLevelSheet(sheet, u, _selectedLevel);
        }

        void DrawLevelNode(Vector2 c, string u, int n)
        {
            var l = Lay(u, n);
            bool exists = l != null, open = exists && LoomaProgress.IsUnlocked(u, n), done = exists && LoomaProgress.IsComplete(u, n);
            bool sel = n == _selectedLevel;
            bool current = open && !done;
            float d = T.U(sel ? 70f : 60f);
            d = K.Smooth("node_sz" + n, d, 12f);
            float pop = K.EaseOutBack(K.Appear("in_node" + n, 0.06f * n, 0.4f));
            var r = new Rect(c.x - d * 0.5f, c.y - d * 0.5f, d, d);
            r = K.Scale(r, pop);
            if (K.ButtonLogic(K.Grow(r, T.U(6f)), "node" + n, out float p) && exists)
            {
                if (_selectedLevel != n) { _selectedLevel = n; K.ResetAge("in_sheet"); }
            }
            r = K.Scale(r, 1f - 0.07f * p);
            if (sel)
            {
                float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
                K.Glow(r, T.A(current ? T.Accent : T.Secondary, 0.35f + 0.25f * breathe), 35f, 16f);
                K.Tex(K.Grow(r, T.U(5f + 2f * breathe)), LoomaUITextures.Ring(1f, 128, 0.06f), T.A(current ? T.Accent : T.SecondaryLight, 0.9f));
            }
            K.Panel(r, done ? K.Surface.Primary : open ? K.Surface.Selected : K.Surface.Locked, (sel ? 35f : 30f), true);
            if (!exists) K.Text(r, "…", 18f, K.Weight.Bold, T.TextMuted, TextAnchor.MiddleCenter);
            else if (!open)
            {
                K.IconAt(new Rect(r.center.x - r.width * 0.17f, r.y + r.height * 0.18f, r.width * 0.34f, r.width * 0.34f), Icon.Lock, T.A(T.Text, 0.75f));
                K.Text(new Rect(r.x, r.y + r.height * 0.52f, r.width, r.height * 0.3f), n.ToString("00"), 13f, K.Weight.SemiBold, T.A(T.Text, 0.7f), TextAnchor.MiddleCenter);
            }
            else K.Text(r, n.ToString("00"), sel ? 24f : 21f, K.Weight.Bold, Color.white, TextAnchor.MiddleCenter, true);
            if (done)
            {
                int st = LoomaProgress.Stars(u, n);
                K.Stars(new Rect(r.center.x - T.U(30f), r.y - T.U(16f), T.U(60f), T.U(20f)), st, 3, null, 0f, true);
            }
            else if (current)
            {
                float cw = K.ChipWidth(L("new_level"), T.U(22f));
                var chip = new Rect(r.xMax - cw * 0.55f, r.y - T.U(8f), cw, T.U(22f));
                K.Chip(chip, L("new_level"), T.Accent, T.TextDark);
            }
        }

        void DrawLevelSheet(Rect r, string u, int n)
        {
            var l = Lay(u, n);
            float a = K.EaseOutCubic(K.Appear("in_sheet", 0f, 0.3f));
            r.y += (1f - a) * T.U(24f);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);
            var inner = K.Inset(r, 18f);
            if (l == null)
            {
                K.Text(inner, L("soon"), T.SizeHeading, K.Weight.Bold, T.TextMuted, TextAnchor.MiddleCenter);
                return;
            }
            bool open = LoomaProgress.IsUnlocked(u, n), done = LoomaProgress.IsComplete(u, n);
            int st = LoomaProgress.Stars(u, n), best = LoomaProgress.BestShards(u, n);

            string title = l.Title;
            int dash = title.IndexOf('—');
            string num = n.ToString("00"), name = dash >= 0 ? title.Substring(dash + 1).Trim() : title;
            string kicker = n > LoomaProgress.LevelsPerUniverse ? UniverseName(u) + " · " + L("zone") : UniverseName(u) + " · " + num;
            K.Text(new Rect(inner.x, inner.y, inner.width * 0.65f, T.U(16f)), kicker.ToUpperInvariant(), T.SizeCaption - 1f, K.Weight.Bold, n > LoomaProgress.LevelsPerUniverse ? T.Sun : T.SecondaryLight);
            K.Text(new Rect(inner.x, inner.y + T.U(16f), inner.width * 0.68f, T.U(32f)), name, T.SizeTitle, K.Weight.Bold, T.Text);
            float nw = K.TextWidth(name, T.SizeTitle, K.Weight.Bold);
            if (nw < inner.width * 0.62f) K.IconAt(new Rect(inner.x + nw + T.U(8f), inner.y + T.U(23f), T.U(18f), T.U(18f)), Icon.Drop, T.A(T.Text, 0.7f));
            K.Stars(new Rect(inner.xMax - T.U(96f), inner.y + T.U(4f), T.U(96f), T.U(28f)), st, 3, done ? "in_sheet_stars" : null, 0.12f, true);

            float y = inner.y + T.U(54f);
            string desc = l.mainDiscovery != null && !l.mainDiscovery.IsEmpty ? l.mainDiscovery.Get() : "";
            if (!string.IsNullOrEmpty(desc))
            {
                float dh = Mathf.Min(K.TextHeight(desc, T.SizeBody - 1f, K.Weight.Regular, inner.width), T.U(40f));
                K.Text(new Rect(inner.x, y, inner.width, dh), desc, T.SizeBody - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperLeft, false, true);
                y += dh + T.U(8f);
            }
            // infos : espèces, meilleur score, état
            float iw = (inner.width - T.U(16f)) / 3f, ih = T.U(42f);
            int spTotal = l.SpeciesIds.Length, spFound = 0;
            foreach (var id in l.SpeciesIds) if (LoomaProgress.HasSpecies(id)) spFound++;
            InfoTile(new Rect(inner.x, y, iw, ih), Icon.Leaf, spFound + "/" + spTotal, L("species"));
            InfoTile(new Rect(inner.x + iw + T.U(8f), y, iw, ih), Icon.Trophy, best > 0 ? best.ToString("N0") : "–", L("best"));
            InfoTile(new Rect(inner.x + 2f * (iw + T.U(8f)), y, iw, ih), done ? Icon.Check : open ? Icon.Sparkle : Icon.Lock, done ? L("done") : open ? L("new_level") : L("locked"), "");

            var br = new Rect(inner.x, inner.yMax - T.U(56f), inner.width, T.U(56f));
            if (open)
            {
                int prad = K.Rad(31f);
                K.Slice(K.Grow(br, T.U(2.5f)), LoomaUITextures.Panel(prad, T.Sun, Color.Lerp(T.Accent, T.Sun, 0.3f), Color.clear, 0f, 0f), prad + 2);
            }
            if (n > LoomaProgress.LevelsPerUniverse && !open)
            {
                // Zone cachée fermée : on l'achète avec des Éclats (gagnés uniquement en jouant)
                bool ready = LoomaRewards.CanBuyZone(u), afford = LoomaRewards.CanAffordZone;
                if (!ready || !afford)
                {
                    string why = !ready ? L("zone_need6") : string.Format(L("zone_need_shards"), LoomaRewards.ZoneCost);
                    K.Text(new Rect(inner.x, br.y - T.U(40f), inner.width, T.U(36f)), why, T.SizeCaption + 1f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter, false, true);
                }
                if (K.PrimaryButton(br, string.Format(L("zone_open"), LoomaRewards.ZoneCost), Icon.Shard, ready && afford, ready && afford, "lv_zone") && LoomaRewards.BuyZone(u))
                    K.ResetAge("in_sheet");
                return;
            }
            if (K.PrimaryButton(br, L("play"), Icon.Compass, open, open, "lv_play")) StartLevel(l);
        }

        static void InfoTile(Rect r, Icon icon, string value, string label)
        {
            K.Panel(r, K.Surface.GlassLite, 12f, false);
            bool gold = string.IsNullOrEmpty(label) && icon == Icon.Sparkle;
            float box = Mathf.Min(r.height - T.U(10f), T.U(32f)), isz = box * 0.6f;
            var br = new Rect(r.x + T.U(6f), r.center.y - box * 0.5f, box, box);
            if (!gold) K.Panel(br, K.Surface.Glass, 8f, false);
            else K.Tex(K.Scale(br, 1.2f), LoomaUITextures.SoftDot(), T.A(T.Accent, 0.4f));
            K.IconAt(K.Scale(br, isz / box), gold ? Icon.Sparkle : icon, gold ? T.Accent : icon == Icon.Trophy ? T.Accent : Color.Lerp(T.Primary, Color.white, 0.4f));
            float tx = br.xMax + T.U(6f), tw = r.xMax - tx - T.U(4f);
            if (string.IsNullOrEmpty(label)) K.Text(new Rect(tx, r.y, tw, r.height), value, T.SizeCaption + 1f, K.Weight.Bold, gold ? T.Accent : T.Text);
            else
            {
                K.Text(new Rect(tx, r.y + T.U(4f), tw, T.U(18f)), value, T.SizeBody - 1f, K.Weight.Bold, T.Text);
                K.Text(new Rect(tx, r.y + T.U(21f), tw, T.U(15f)), label, T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted);
            }
        }

        // ================================================================== ÉQUIPE (présentation des personnages)

        // ================================================================== CHOISIS TON PERSONNAGE
        // Grand aperçu (3D animée si le modèle existe, sinon portrait vivant), nom, puis tous les personnages :
        // jouables (guides de départ et personnages retrouvés) en premier, les autres assombris avec un cadenas.

        void DrawChoose()
        {
            var col = ContentArea();
            Header(col, L("choose_title"), true, L("choose_sub"));
            var all = LoomaMissions.All;
            if (all.Length == 0) { K.Text(col, L("no_chars"), T.SizeBody, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter); return; }
            var sel = _choosePreview ?? LoomaPlayerChoice.Current ?? all[0];
            bool can = LoomaPlayerChoice.CanPlay(sel);

            // aperçu
            float top = col.y + T.U(64f);
            float ph = Mathf.Max(T.U(180f), col.height * 0.38f);
            var prv = new Rect(col.x, top, col.width, ph);
            K.Glow(prv, T.A(Accent(sel), 0.18f), T.Radius, 18f);
            K.Panel(prv, K.Surface.Glass, T.Radius);
            var tex = Portrait(sel);
            if (tex != null) LoomaCharacterView.Draw(K.Grow(prv, -T.U(6f)), sel, tex, "choose" + sel.id, true, !can);
            float ny = prv.yMax + T.U(10f);
            K.Text(new Rect(col.x, ny, col.width, T.U(30f)), sel.name, T.SizeTitle, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter, true);
            string line = !can ? string.Format(L("choose_to_find"), LoomaPlayerChoice.UnlockLevel(sel)) : LoomaPlayerChoice.IsStarter(sel) ? L("starter") : L("playable");
            K.Text(new Rect(col.x, ny + T.U(30f), col.width, T.U(20f)), line, T.SizeCaption + 1f, K.Weight.SemiBold, can ? T.SecondaryLight : T.TextMuted, TextAnchor.MiddleCenter, true);

            // bouton
            float bh = T.U(64f);
            var br = new Rect(col.x, col.yMax - bh, col.width, bh);
            if (K.PrimaryButton(br, string.Format(L("play_with"), sel.name), Icon.Play, can, key: "choose_go") && can)
            {
                // demande d'Elie : choisir son personnage, puis jouer directement avec lui
                LoomaPlayerChoice.Choose(sel);
                _chooseThenPlay = false;
                StartLevel(NextLevel());
            }

            // grille de tous les personnages
            var order = new List<LoomaMissions.Character>();
            foreach (var c in all) if (LoomaPlayerChoice.CanPlay(c)) order.Add(c);
            foreach (var c in all) if (!order.Contains(c)) order.Add(c);
            float gy = ny + T.U(60f);
            var view = new Rect(col.x - T.U(4f), gy, col.width + T.U(8f), br.y - T.U(12f) - gy);
            if (view.height < T.U(40f)) return;
            float d = T.U(60f), gap = T.U(12f);
            int cols = Mathf.Max(1, Mathf.FloorToInt((view.width - T.U(8f) + gap) / (d + gap)));
            float x0 = (view.width - (cols * d + (cols - 1) * gap)) * 0.5f;
            int rows = Mathf.CeilToInt(order.Count / (float)cols);
            float off = K.Scroll("choose", view, rows * (d + gap) + T.U(8f));
            GUI.BeginGroup(view);
            for (int i = 0; i < order.Count; i++)
            {
                var c = order[i];
                var cr = new Rect(x0 + (i % cols) * (d + gap), T.U(4f) + (i / cols) * (d + gap) - off, d, d);
                if (cr.yMax < 0f || cr.y > view.height) continue;
                bool ok = LoomaPlayerChoice.CanPlay(c), isSel = c == sel;
                if (K.ButtonLogic(cr, "chs" + c.id, out float p)) _choosePreview = c;
                var rr = K.Scale(cr, 1f - 0.08f * p);
                if (isSel) { K.Glow(rr, T.A(T.Accent, 0.55f), d * 0.5f / T.K, 10f); K.Tex(K.Grow(rr, T.U(3f)), LoomaUITextures.Ring(1f, 128, 0.05f), T.Accent); }
                var gc = GUI.color;
                if (!ok) GUI.color = new Color(gc.r * 0.45f, gc.g * 0.5f, gc.b * 0.55f, gc.a);
                K.Avatar(rr, Portrait(c), c.name.Substring(0, 1));
                GUI.color = gc;
                if (!ok)
                {
                    float bd = T.U(20f);
                    var badge = new Rect(rr.xMax - bd * 0.85f, rr.yMax - bd * 0.85f, bd, bd);
                    K.Tex(K.Grow(badge, T.U(2f)), LoomaUITextures.Disc(), T.Background);
                    K.Tex(badge, LoomaUITextures.Disc(), T.Hex(0x1E3A6B));
                    K.IconAt(K.Scale(badge, 0.6f), Icon.Lock, T.Text);
                }
            }
            GUI.EndGroup();
        }

        void DrawTeam()
        {
            var col = ContentArea();
            var all = LoomaMissions.All;
            int count = TeamCount;
            PlayerPrefs.SetInt("looma_team_seen", count);
            int playableN = 0; foreach (var c in all) if (LoomaPlayerChoice.CanPlay(c)) playableN++;
            Header(col, L("team"), false, playableN + " / " + all.Length);
            if (all.Length == 0) { K.Text(col, L("no_chars"), T.SizeBody, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter); return; }

            var view = new Rect(col.x - T.U(4f), col.y + T.U(64f), col.width + T.U(8f), col.yMax - col.y - T.U(64f));
            int cols = view.width > T.U(440f) ? 4 : 3;
            float gap = T.U(10f), cw = (view.width - T.U(8f) - (cols - 1) * gap) / cols, ch = cw * 1.62f;
            // groupes par univers, dans l'ordre du jeu
            var groups = new List<(string, List<LoomaMissions.Character>)>();
            foreach (var u in LoomaLayout.UniverseOrder) { var l = LoomaMissions.ForUniverse(u); if (l.Count > 0) groups.Add((u, l)); }
            var rest = LoomaMissions.ForUniverse("all"); if (rest.Count > 0) groups.Add(("all", rest));
            float content = 0f;
            foreach (var g in groups) content += T.U(34f) + Mathf.Ceil(g.Item2.Count / (float)cols) * (ch + gap);
            float off = K.Scroll("team", view, content + T.U(16f));

            GUI.BeginGroup(view);
            float y = -off;
            int k = 0;
            foreach (var g in groups)
            {
                string gname = g.Item1 == "all" ? L("everywhere") : UniverseName(g.Item1);
                bool open = g.Item1 == "all" || LoomaProgress.IsUnlocked(g.Item1, 1);
                if (y > -T.U(40f) && y < view.height)
                {
                    K.Text(new Rect(T.U(4f), y + T.U(6f), view.width, T.U(22f)), gname, T.SizeBody, K.Weight.Bold, T.Text);
                    if (!open) K.IconAt(new Rect(T.U(8f) + K.TextWidth(gname, T.SizeBody, K.Weight.Bold), y + T.U(9f), T.U(16f), T.U(16f)), Icon.Lock, T.TextMuted);
                }
                y += T.U(34f);
                for (int i = 0; i < g.Item2.Count; i++, k++)
                {
                    var cr = new Rect(T.U(4f) + (i % cols) * (cw + gap), y + (i / cols) * (ch + gap), cw, ch);
                    if (cr.yMax < 0f || cr.y > view.height) continue;
                    DrawCharacterCard(cr, g.Item2[i], k);
                }
                y += Mathf.Ceil(g.Item2.Count / (float)cols) * (ch + gap);
            }
            GUI.EndGroup();
        }

        void DrawCharacterCard(Rect r, LoomaMissions.Character c, int index)
        {
            bool won = LoomaMissions.IsComplete(c);
            var steps = LoomaMissions.Steps(c);
            int done = LoomaMissions.DoneCount(c);
            Color acc = Accent(c);
            float pop = K.EaseOutBack(K.Appear("in_card" + index, Mathf.Min(index, 12) * 0.03f, 0.35f));
            bool playable = LoomaPlayerChoice.CanPlay(c);
            // personnage jouable : un toucher ouvre « Jouer avec X » ; sinon, sa fiche de mission
            if (K.ButtonLogic(r, "char" + c.id, out float p))
            {
                if (playable) { Open(Page.Choose); _choosePreview = c; }
                else { _charSheet = c; K.ResetAge("sheet"); }
            }
            var rr = K.Scale(r, pop * (1f - 0.04f * p));
            if (won) K.Glow(rr, T.A(acc, 0.3f), 16f, 10f);
            K.Panel(rr, won ? K.Surface.Selected : K.Surface.Glass, 16f);
            // fond coloré de la couleur du personnage
            var top = new Rect(rr.x + T.U(5f), rr.y + T.U(5f), rr.width - T.U(10f), rr.height * 0.74f);
            int px = T.Px(12f);
            K.Slice(top, LoomaUITextures.Panel(px, T.A(acc, won ? 0.55f : 0.22f), T.A(acc, 0.05f), Color.clear, 0f, 0.1f), px + 2);
            var tex = Portrait(c);
            if (tex != null) LoomaCharacterView.Draw(new Rect(top.x, top.y + T.U(4f), top.width, top.height - T.U(8f)), c, tex, "card" + c.id, false, !won, false);
            K.Text(new Rect(rr.x + T.U(8f), top.yMax + T.U(2f), rr.width - T.U(16f), T.U(20f)), c.name, T.SizeBody, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            if (playable) K.Chip(new Rect(rr.center.x - T.U(22f), rr.yMax - T.U(24f), T.U(44f), T.U(18f)), "", T.Accent, T.TextDark, Icon.Play);
            else
            {
                var bar = new Rect(rr.x + T.U(12f), rr.yMax - T.U(16f), rr.width - T.U(24f), T.U(6f));
                K.Progress(bar, steps.Length > 0 ? done / (float)steps.Length : 0f, "cbar" + c.id, acc);
            }
            K.Text(new Rect(top.x + T.U(6f), top.y + T.U(4f), T.U(60f), T.U(14f)), c.code, T.SizeCaption - 3f, K.Weight.Bold, T.A(T.Text, 0.75f));
        }

        // ---- Fiche de mission (plein écran, par-dessus tout)

        void DrawCharacterSheet(LoomaMissions.Character c)
        {
            float a = K.EaseOutCubic(K.Appear("sheet", 0f, 0.3f));
            K.Dim(0.78f * a);
            var col = T.Column(12f);
            var r = new Rect(col.x, col.y + T.U(20f) * (1f - a), col.width, col.height);
            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
            Color acc = Accent(c);
            bool won = LoomaMissions.IsComplete(c);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);

            // Portrait en pied à gauche, sur un halo de sa couleur ; identité à droite.
            float topH = Mathf.Min(r.height * 0.42f, T.U(330f));
            var pr = new Rect(r.x + T.U(10f), r.y + T.U(10f), r.width * 0.42f, topH);
            int px = T.Px(18f);
            K.Slice(pr, LoomaUITextures.Panel(px, T.A(acc, 0.6f), T.A(acc, 0.08f), T.A(Color.white, 0.2f), 1f, 0.15f), px + 2);
            K.Tex(K.Scale(pr, 1.1f), LoomaUITextures.SoftDot(), T.A(acc, 0.35f));
            var tex = Portrait(c);
            // personnage vivant : modèle 3D s'il existe, sinon portrait animé (touche-le, il saute ; fais-le tourner au doigt en 3D)
            LoomaCharacterView.Draw(new Rect(pr.x, pr.y + T.U(6f), pr.width, pr.height - T.U(12f)), c, tex, "sheet" + c.id, true, !won);
            if (!won) K.Chip(new Rect(pr.center.x - T.U(48f), pr.yMax - T.U(30f), T.U(96f), T.U(22f)), L("to_find"), T.A(T.Background, 0.8f), T.Text);

            float x = pr.xMax + T.U(14f), w = r.xMax - x - T.U(14f), y = r.y + T.U(16f);
            if (K.IconButton(new Rect(r.xMax - T.U(50f), r.y + T.U(10f), T.U(40f), T.U(40f)), Icon.Close, "sheet_close", false, K.Surface.GlassLite)) { _charSheet = null; LoomaAudio.UiBack(); }
            K.Text(new Rect(x, y, w - T.U(40f), T.U(16f)), c.code + " · " + L("mission").ToUpperInvariant(), T.SizeCaption - 1f, K.Weight.Bold, acc);
            y += T.U(18f);
            K.Text(new Rect(x, y, w - T.U(30f), T.U(36f)), c.name, T.SizeTitle + 4f, K.Weight.Bold, T.Text, TextAnchor.MiddleLeft, true);
            y += T.U(40f);
            string uname = LoomaMissions.UniverseOf(c) == "all" ? L("everywhere") : UniverseName(LoomaMissions.UniverseOf(c));
            float chw = K.ChipWidth(uname, T.U(24f), true);
            K.Chip(new Rect(x, y, Mathf.Min(chw, w), T.U(24f)), uname, T.A(T.Primary, 0.9f), Color.white, Icon.Worlds);
            y += T.U(32f);
            if (won) { K.Chip(new Rect(x, y, Mathf.Min(K.ChipWidth(L("in_team"), T.U(24f), true), w), T.U(24f)), L("in_team"), T.Accent, T.TextDark, Icon.Check); y += T.U(32f); }
            string persona = LoomaMissions.Personality(c);
            if (!string.IsNullOrEmpty(persona))
            {
                float h = Mathf.Min(K.TextHeight(persona, T.SizeBody - 1f, K.Weight.Regular, w), T.U(60f));
                K.Text(new Rect(x, y, w, h), persona, T.SizeBody - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperLeft, false, true);
                y += h + T.U(8f);
            }
            if (!string.IsNullOrEmpty(c.companion_species))
            {
                K.Text(new Rect(x, y, w, T.U(14f)), L("companion").ToUpperInvariant(), T.SizeCaption - 2f, K.Weight.Bold, T.SecondaryLight);
                K.Text(new Rect(x, y + T.U(14f), w, T.U(20f)), LoomaMissions.Companion(c), T.SizeBody, K.Weight.SemiBold, T.Text);
            }
            // difficulté et points
            var q = c.quest;
            float dy = pr.yMax - T.U(44f);
            if (q != null)
            {
                K.Text(new Rect(x, dy, w, T.U(14f)), L("difficulty").ToUpperInvariant(), T.SizeCaption - 2f, K.Weight.Bold, T.SecondaryLight);
                for (int i = 0; i < 3; i++)
                    K.IconAt(new Rect(x + i * T.U(20f), dy + T.U(18f), T.U(16f), T.U(16f)), Icon.Leaf, i < Mathf.Clamp(q.difficulty, 1, 3) ? T.Accent : new Color(1f, 1f, 1f, 0.2f));
                K.Text(new Rect(x + T.U(66f), dy + T.U(16f), w - T.U(66f), T.U(20f)), q.base_points + " " + L("points"), T.SizeBody, K.Weight.Bold, T.Sun);
            }

            // Bas de fiche : pouvoir, énigme, étapes (défile si besoin)
            y = pr.yMax + T.U(14f);
            var view = new Rect(r.x + T.U(14f), y, r.width - T.U(28f), r.yMax - y - T.U(78f));
            float content = 0f;
            float iw = view.width;
            string rtext = LoomaMissions.Riddle(c);
            string riddle = !string.IsNullOrEmpty(rtext) ? (LoomaLoc.Current == LoomaLang.EN ? "“" + rtext + "”" : "« " + rtext + " »") : null;
            string power = c.helper_power != null ? LoomaMissions.PowerName(c) + " — " + LoomaMissions.PowerEffect(c) : null;
            var steps = LoomaMissions.Steps(c);
            float rh = riddle != null ? K.TextHeight(riddle, T.SizeBody, K.Weight.SemiBold, iw - T.U(28f)) + T.U(44f) : 0f;
            float ph = power != null ? K.TextHeight(power, T.SizeBody - 1f, K.Weight.Regular, iw - T.U(28f)) + T.U(44f) : 0f;
            content = rh + ph + T.U(32f) + steps.Length * T.U(46f) + T.U(16f);
            float off = K.Scroll("sheet_" + c.id, view, content);
            GUI.BeginGroup(view);
            float yy = -off;
            if (riddle != null)
            {
                var rb = new Rect(0, yy, iw, rh - T.U(8f));
                int rp = T.Px(14f);
                K.Slice(rb, LoomaUITextures.Panel(rp, T.A(acc, 0.22f), T.A(acc, 0.08f), T.A(acc, 0.5f), 1.2f * T.K, 0f), rp + 2);
                K.Text(new Rect(T.U(14f), yy + T.U(8f), iw, T.U(14f)), L("riddle").ToUpperInvariant(), T.SizeCaption - 2f, K.Weight.Bold, acc);
                K.Text(new Rect(T.U(14f), yy + T.U(26f), iw - T.U(28f), rh - T.U(36f)), riddle, T.SizeBody, K.Weight.SemiBold, T.Text, TextAnchor.UpperLeft, false, true);
                yy += rh;
            }
            if (power != null)
            {
                var pb = new Rect(0, yy, iw, ph - T.U(8f));
                K.Panel(pb, K.Surface.GlassLite, 14f, false);
                K.IconAt(new Rect(T.U(14f), yy + T.U(9f), T.U(14f), T.U(14f)), Icon.Sparkle, T.Accent);
                K.Text(new Rect(T.U(34f), yy + T.U(8f), iw, T.U(16f)), L("power").ToUpperInvariant(), T.SizeCaption - 2f, K.Weight.Bold, T.Accent);
                K.Text(new Rect(T.U(14f), yy + T.U(26f), iw - T.U(28f), ph - T.U(36f)), power, T.SizeBody - 1f, K.Weight.Regular, T.Text, TextAnchor.UpperLeft, false, true);
                yy += ph;
            }
            K.Text(new Rect(0, yy + T.U(4f), iw, T.U(22f)), L("steps") + "  " + LoomaMissions.DoneCount(c) + "/" + steps.Length, T.SizeBody, K.Weight.Bold, T.Text);
            yy += T.U(32f);
            foreach (var st in steps)
            {
                bool ok = LoomaMissions.IsDone(st);
                var sr = new Rect(0, yy, iw, T.U(40f));
                K.Panel(sr, ok ? K.Surface.Selected : K.Surface.GlassLite, 12f, false);
                var cb = new Rect(T.U(10f), yy + T.U(9f), T.U(22f), T.U(22f));
                K.Tex(cb, LoomaUITextures.Disc(), ok ? T.Accent : new Color(1f, 1f, 1f, 0.15f));
                if (ok) K.IconAt(K.Scale(cb, 0.62f), Icon.Check, T.TextDark);
                string text = st.text + (st.species.HasValue || ok ? "" : "  · " + L("step_soon"));
                K.Text(new Rect(T.U(42f), yy, iw - T.U(50f), T.U(40f)), text, T.SizeCaption + 1f, ok ? K.Weight.SemiBold : K.Weight.Regular, ok ? T.Text : T.TextMuted, TextAnchor.MiddleLeft, false, true);
                yy += T.U(46f);
            }
            GUI.EndGroup();

            // Action : aller dans le monde du personnage
            string cu = LoomaMissions.UniverseOf(c);
            bool canGo = cu != "all" && LoomaLayout.Exists(cu, 1) && LoomaProgress.IsUnlocked(cu, 1);
            var br = new Rect(r.x + T.U(14f), r.yMax - T.U(66f), r.width - T.U(28f), T.U(52f));
            if (cu != "all" && K.PrimaryButton(br, canGo ? L("go_world") : string.Format(L("unlock_after"), UniverseIndex(cu) > 0 ? UniverseName(LoomaLayout.UniverseOrder[UniverseIndex(cu) - 1]) : ""), canGo ? Icon.Worlds : Icon.Lock, canGo, false, "sheet_go"))
            {
                _charSheet = null;
                OpenUniverse(cu);
            }
            GUI.color = gc;
        }

        // ================================================================== CARNET

        void DrawNotebook()
        {
            var col = ContentArea();
            var unis = new List<string>();
            foreach (var u in LoomaLayout.UniverseOrder) if (Lay(u, 1) != null) unis.Add(u);
            if (unis.Count == 0) return;
            if (_noteUniverse == null || !unis.Contains(_noteUniverse)) _noteUniverse = NextLevel()?.universe ?? unis[0];
            int total = 0, found = 0;
            foreach (var u in unis) { total += SpeciesOf(u).Count; found += FoundIn(u); }
            Header(col, L("notebook"), false, found + " / " + total + " " + L("discovered"));

            // Choix de l'univers : ‹ nom ›
            int ui = unis.IndexOf(_noteUniverse);
            var sel = new Rect(col.x, col.y + T.U(62f), col.width, T.U(48f));
            K.Panel(sel, K.Surface.Glass, 24f);
            if (ui > 0 && K.IconButton(new Rect(sel.x + T.U(4f), sel.y + T.U(4f), T.U(40f), T.U(40f)), Icon.Back, "nb_prev", false, K.Surface.GlassLite)) { _noteUniverse = unis[ui - 1]; K.ResetScroll("nb"); K.ResetAgesWithPrefix("in_sp"); }
            if (ui < unis.Count - 1 && K.IconButton(new Rect(sel.xMax - T.U(44f), sel.y + T.U(4f), T.U(40f), T.U(40f)), Icon.Next, "nb_next", false, K.Surface.GlassLite)) { _noteUniverse = unis[ui + 1]; K.ResetScroll("nb"); K.ResetAgesWithPrefix("in_sp"); }
            var list = SpeciesOf(_noteUniverse);
            int f = FoundIn(_noteUniverse);
            K.Text(new Rect(sel.x, sel.y + T.U(4f), sel.width, T.U(24f)), UniverseName(_noteUniverse), T.SizeHeading - 1f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(sel.x, sel.y + T.U(25f), sel.width, T.U(18f)), f + " / " + list.Count + " " + L("species"), T.SizeCaption, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleCenter);

            var view = new Rect(col.x - T.U(4f), sel.yMax + T.U(12f), col.width + T.U(8f), col.yMax - sel.yMax - T.U(12f));
            int cols = view.width > T.U(440f) ? 4 : 3;
            float gap = T.U(10f), cw = (view.width - T.U(8f) - (cols - 1) * gap) / cols, ch = cw * 1.08f;
            float off = K.Scroll("nb", view, Mathf.Ceil(list.Count / (float)cols) * (ch + gap) + T.U(10f));
            GUI.BeginGroup(view);
            for (int i = 0; i < list.Count; i++)
            {
                var r = new Rect(T.U(4f) + (i % cols) * (cw + gap), (i / cols) * (ch + gap) - off, cw, ch);
                if (r.yMax < 0 || r.y > view.height) continue;
                var info = LoomaDiscovery.Info(list[i]);
                bool has = LoomaProgress.HasSpecies(list[i]);
                float pop = K.EaseOutBack(K.Appear("in_sp" + i, Mathf.Min(i, 12) * 0.03f, 0.35f));
                if (K.ButtonLogic(r, "sp" + i, out float p)) { _speciesCard = info; K.ResetAge("spcard"); }
                var rr = K.Scale(r, pop * (1f - 0.05f * p));
                K.Panel(rr, has ? K.Surface.Glass : K.Surface.Locked, 16f);
                float d = rr.width * 0.46f;
                var dr = new Rect(rr.center.x - d * 0.5f, rr.y + T.U(14f), d, d);
                if (has) K.Tex(K.Scale(dr, 1.5f), LoomaUITextures.SoftDot(), T.A(info.color, 0.45f));
                K.Tex(dr, LoomaUITextures.Disc(), has ? info.color : new Color(1f, 1f, 1f, 0.08f));
                K.IconAt(K.Scale(dr, 0.5f), has ? Icon.Leaf : Icon.Info, has ? T.A(Color.white, 0.9f) : T.A(T.Text, 0.35f));
                K.Text(new Rect(rr.x + T.U(6f), dr.yMax + T.U(6f), rr.width - T.U(12f), rr.yMax - dr.yMax - T.U(10f)), has ? LoomaLoc.Get(info.key) : "?", T.SizeCaption + 1f, K.Weight.SemiBold, has ? T.Text : T.TextMuted, TextAnchor.MiddleCenter, false, true);
            }
            GUI.EndGroup();
        }

        void DrawSpeciesCard(SpeciesInfo info)
        {
            float a = K.EaseOutBack(K.Appear("spcard", 0f, 0.35f));
            K.Dim(0.7f * Mathf.Clamp01(a));
            bool has = LoomaProgress.HasSpecies(info.id);
            var col = T.Column();
            float h = T.U(300f);
            var r = K.Scale(new Rect(col.x, col.center.y - h * 0.5f, col.width, h), 0.9f + 0.1f * a);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);
            if (K.IconButton(new Rect(r.xMax - T.U(50f), r.y + T.U(10f), T.U(40f), T.U(40f)), Icon.Close, "sp_close", false, K.Surface.GlassLite)) { _speciesCard = null; LoomaAudio.UiBack(); }
            float d = T.U(96f);
            var dr = new Rect(r.center.x - d * 0.5f, r.y + T.U(22f), d, d);
            if (has) K.Tex(K.Scale(dr, 1.6f), LoomaUITextures.SoftDot(), T.A(info.color, 0.5f));
            K.Tex(dr, LoomaUITextures.Disc(), has ? info.color : new Color(1f, 1f, 1f, 0.1f));
            K.IconAt(K.Scale(dr, 0.5f), has ? Icon.Leaf : Icon.Info, Color.white);
            float y = dr.yMax + T.U(12f);
            K.Text(new Rect(r.x, y, r.width, T.U(28f)), has ? LoomaLoc.Get(info.key) : "?", T.SizeTitle - 2f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, y + T.U(28f), r.width, T.U(20f)), has ? info.latin : L("unknown"), T.SizeBody - 1f, K.Weight.Regular, T.SecondaryLight, TextAnchor.MiddleCenter);
            if (has) K.Text(new Rect(r.x + T.U(20f), y + T.U(54f), r.width - T.U(40f), r.yMax - y - T.U(64f)), LoomaLoc.Get(info.key + "_fact"), T.SizeBody, K.Weight.Regular, T.Text, TextAnchor.UpperCenter, false, true);
        }

        // ================================================================== PROFIL

        void DrawProfile()
        {
            var col = ContentArea();
            Header(col, L("profile"), false);
            var av = AvatarCharacter;
            float y = col.y + T.U(64f);
            var card = new Rect(col.x, y, col.width, T.U(118f));
            K.Panel(card, K.Surface.Glass, T.Radius);
            var ar = new Rect(card.x + T.U(18f), card.y + T.U(18f), T.U(82f), T.U(82f));
            K.Avatar(ar, Portrait(av), null);
            float tx = ar.xMax + T.U(16f), tw = card.xMax - tx - T.U(16f);
            K.Text(new Rect(tx, card.y + T.U(20f), tw, T.U(28f)), av != null ? av.name : L("explorer"), T.SizeTitle - 2f, K.Weight.Bold, T.Text);
            K.Text(new Rect(tx, card.y + T.U(50f), tw, T.U(18f)), L("level_short") + " " + PlayerLevel + "  ·  " + (LoomaProgress.TotalStars % StarsPerPlayerLevel) + "/" + StarsPerPlayerLevel + " " + L("stars"), T.SizeCaption + 1f, K.Weight.SemiBold, T.SecondaryLight);
            K.Progress(new Rect(tx, card.y + T.U(76f), tw, T.U(10f)), PlayerXp, "prof_xp");

            // Statistiques
            y = card.yMax + T.U(12f);
            int levelsDone = 0, levelsTotal = 0;
            foreach (var u in LoomaLayout.UniverseOrder) for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) if (LoomaLayout.Exists(u, n)) { levelsTotal++; if (LoomaProgress.IsComplete(u, n)) levelsDone++; }
            int spTotal = 0; foreach (var u in LoomaLayout.UniverseOrder) spTotal += SpeciesOf(u).Count;
            var stats = new[]
            {
                (Icon.Star, LoomaProgress.TotalStars.ToString(), L("stars"), T.Accent),
                (Icon.Shard, LoomaProgress.Shards.ToString("N0"), L("shards"), T.SecondaryLight),
                (Icon.Leaf, LoomaProgress.SpeciesCount + "/" + spTotal, L("species"), Color.Lerp(T.Primary, Color.white, 0.4f)),
                (Icon.Profile, TeamCount + "/" + LoomaMissions.All.Length, L("characters"), T.Bloom),
                (Icon.Flag, levelsDone + "/" + levelsTotal, L("levels_done"), T.Sun),
            };
            float gw = (col.width - T.U(10f)) / 2f, gh = T.U(62f);
            for (int i = 0; i < stats.Length; i++)
            {
                var sr = new Rect(col.x + (i % 2) * (gw + T.U(10f)), y + (i / 2) * (gh + T.U(10f)), i == stats.Length - 1 && stats.Length % 2 == 1 ? col.width : gw, gh);
                float pop = K.EaseOutBack(K.Appear("in_stat" + i, i * 0.05f, 0.35f));
                sr = K.Scale(sr, pop);
                K.Panel(sr, K.Surface.Glass, 16f);
                var ir = new Rect(sr.x + T.U(12f), sr.center.y - T.U(18f), T.U(36f), T.U(36f));
                K.Tex(ir, LoomaUITextures.Disc(), T.A(stats[i].Item4, 0.18f));
                K.IconAt(K.Scale(ir, 0.56f), stats[i].Item1, stats[i].Item4);
                K.Text(new Rect(ir.xMax + T.U(10f), sr.y + T.U(10f), sr.width - T.U(70f), T.U(24f)), stats[i].Item2, T.SizeHeading, K.Weight.Bold, T.Text);
                K.Text(new Rect(ir.xMax + T.U(10f), sr.y + T.U(34f), sr.width - T.U(70f), T.U(16f)), stats[i].Item3, T.SizeCaption, K.Weight.Regular, T.TextMuted);
            }
            y += 3 * (gh + T.U(10f)) + T.U(4f);

            // Choix de l'avatar parmi les personnages retrouvés
            K.Text(new Rect(col.x, y, col.width, T.U(22f)), L("avatar"), T.SizeBody, K.Weight.Bold, T.Text);
            y += T.U(28f);
            var won = new List<LoomaMissions.Character>();
            foreach (var ch in LoomaMissions.All) if (LoomaPlayerChoice.CanPlay(ch)) won.Add(ch);
            if (K.ButtonLogic(new Rect(col.xMax - T.U(120f), y - T.U(30f), T.U(120f), T.U(26f)), "prof_choose", out _)) Open(Page.Choose);
            K.Text(new Rect(col.xMax - T.U(120f), y - T.U(30f), T.U(120f), T.U(26f)), L("change"), T.SizeBody, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleRight);
            if (won.Count == 0) K.Text(new Rect(col.x, y, col.width, T.U(40f)), L("avatar_hint"), T.SizeCaption + 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperLeft, false, true);
            else
            {
                float d = T.U(50f), g = T.U(10f);
                int per = Mathf.Max(1, Mathf.FloorToInt((col.width + g) / (d + g)));
                for (int i = 0; i < won.Count && i < per * 2; i++)
                {
                    var cr = new Rect(col.x + (i % per) * (d + g), y + (i / per) * (d + g), d, d);
                    bool isSel = av != null && av.id == won[i].id;
                    if (K.ButtonLogic(cr, "av" + won[i].id, out float p)) LoomaPlayerChoice.Choose(won[i]);
                    if (isSel) K.Glow(cr, T.A(T.Accent, 0.5f), d * 0.5f / T.K, 10f);
                    K.Avatar(K.Scale(cr, 1f - 0.08f * p), Portrait(won[i]), won[i].name.Substring(0, 1));
                }
                y += Mathf.Min(2, Mathf.CeilToInt(won.Count / (float)per)) * (d + g);
            }

            // Réglages et crédits
            float bh = T.U(50f), bw = (col.width - T.U(10f)) / 2f;
            float by = Mathf.Max(y + T.U(8f) + bh + T.U(10f), col.yMax - bh);
            var rwb = new Rect(col.x, by - bh - T.U(10f), col.width, bh);
            int unseen = LoomaRewards.UnseenCount();
            if (K.GlassButton(rwb, L("rewards") + "  ·  " + LoomaRewards.MedalCount() + " " + L("medals").ToLowerInvariant(), Icon.Medal, true, unseen > 0, "prof_rew")) Open(Page.Rewards);
            if (unseen > 0)
            {
                string nb = unseen.ToString();
                float cw = K.ChipWidth(nb, T.U(22f));
                K.Chip(new Rect(rwb.xMax - cw - T.U(10f), rwb.center.y - T.U(11f), cw, T.U(22f)), nb, T.Bloom, Color.white);
            }
            if (K.GlassButton(new Rect(col.x, by, bw, bh), L("settings"), Icon.Gear, key: "prof_set")) Open(Page.Settings);
            if (K.GlassButton(new Rect(col.x + bw + T.U(10f), by, bw, bh), L("credits"), Icon.Info, key: "prof_cred")) Open(Page.Credits);
        }

        // ================================================================== RÉCOMPENSES
        // Vitrine : médailles (une par niveau réussi, vendables contre des Éclats), trophées par univers, badges de collection.
        // Les règles sont dans LoomaRewards ; ici, seulement l'affichage.

        void DrawRewards()
        {
            var col = ContentArea();
            var medals = LoomaRewards.AllMedals();
            var trophies = LoomaRewards.Trophies();
            var badges = LoomaRewards.Badges();
            int tWon = 0, bWon = 0;
            foreach (var r in trophies) if (r.Earned) tWon++;
            foreach (var r in badges) if (r.Earned) bWon++;
            Header(col, L("rewards"), true);

            // Onglets : Médailles / Trophées / Badges
            var seg = new Rect(col.x, col.y + T.U(62f), col.width, T.U(48f));
            K.Panel(seg, K.Surface.Glass, 24f);
            string[] labels = { L("medals") + " " + LoomaRewards.MedalCount(), L("trophies") + " " + tWon + "/" + trophies.Count, L("badges") + " " + bWon + "/" + badges.Count };
            float sw = (seg.width - T.U(8f)) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var b = new Rect(seg.x + T.U(4f) + i * sw, seg.y + T.U(4f), sw, seg.height - T.U(8f));
                if (K.GlassButton(b, labels[i], null, true, _rewardsTab == i, "rw_tab" + i, T.SizeCaption + 1f) && _rewardsTab != i)
                { _rewardsTab = i; _sellMedal = null; K.ResetScroll("rw"); K.ResetAgesWithPrefix("in_rw"); }
            }

            float bottom = _sellMedal.HasValue ? T.U(150f) : 0f;
            var view = new Rect(col.x - T.U(4f), seg.yMax + T.U(12f), col.width + T.U(8f), col.yMax - seg.yMax - T.U(12f) - bottom);
            if (_rewardsTab == 0) DrawMedalGrid(view, medals);
            else DrawRewardList(view, _rewardsTab == 1 ? trophies : badges, _rewardsTab == 1 ? Icon.Trophy : Icon.Medal);

            if (_sellMedal.HasValue) DrawSellConfirm(new Rect(col.x, col.yMax - bottom + T.U(10f), col.width, bottom - T.U(10f)), _sellMedal.Value);
        }

        void DrawMedalGrid(Rect view, List<LoomaRewards.Medal> medals)
        {
            if (medals.Count == 0)
            {
                K.Text(K.Inset(view, 16f), L("no_medal"), T.SizeBody, K.Weight.Regular, T.TextMuted, TextAnchor.UpperCenter, false, true);
                return;
            }
            float hintH = T.U(30f);
            K.Text(new Rect(view.x + T.U(4f), view.y, view.width - T.U(8f), hintH), L("tap_to_sell"), T.SizeCaption + 1f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter, false, true);
            view = new Rect(view.x, view.y + hintH, view.width, view.height - hintH);
            int cols = view.width > T.U(440f) ? 4 : 3;
            float gap = T.U(10f), cw = (view.width - T.U(8f) - (cols - 1) * gap) / cols, ch = cw * 1.15f;
            float off = K.Scroll("rw", view, Mathf.Ceil(medals.Count / (float)cols) * (ch + gap) + T.U(10f));
            GUI.BeginGroup(view);
            for (int i = 0; i < medals.Count; i++)
            {
                var m = medals[i];
                var r = new Rect(T.U(4f) + (i % cols) * (cw + gap), (i / cols) * (ch + gap) - off, cw, ch);
                if (r.yMax < 0 || r.y > view.height) continue;
                float pop = K.EaseOutBack(K.Appear("in_rw" + i, Mathf.Min(i, 12) * 0.03f, 0.35f));
                bool chosen = _sellMedal.HasValue && _sellMedal.Value.levelId == m.levelId;
                if (K.ButtonLogic(r, "rwm" + i, out float p) && !m.sold) { _sellMedal = chosen ? (LoomaRewards.Medal?)null : m; K.ResetAge("in_sell"); }
                var rr = K.Scale(r, pop * (1f - 0.05f * p));
                Color tc = LoomaRewards.TierColor(m.tier);
                K.Panel(rr, m.sold ? K.Surface.Locked : chosen ? K.Surface.Selected : K.Surface.Glass, 16f);
                float d = rr.width * 0.46f;
                var dr = new Rect(rr.center.x - d * 0.5f, rr.y + T.U(12f), d, d);
                if (!m.sold) K.Tex(K.Scale(dr, 1.5f), LoomaUITextures.SoftDot(), T.A(tc, 0.45f));
                K.Tex(dr, LoomaUITextures.Disc(), m.sold ? new Color(1f, 1f, 1f, 0.1f) : tc);
                K.IconAt(K.Scale(dr, 0.55f), Icon.Medal, m.sold ? T.A(T.Text, 0.35f) : T.TextDark);
                var lay = Lay(m.universe, m.number);
                string where = (lay != null ? UniverseName(m.universe) : m.universe) + " " + m.number.ToString("00");
                K.Text(new Rect(rr.x + T.U(4f), dr.yMax + T.U(4f), rr.width - T.U(8f), T.U(20f)), where, T.SizeCaption, K.Weight.SemiBold, m.sold ? T.TextMuted : T.Text, TextAnchor.MiddleCenter, false, true);
                K.Text(new Rect(rr.x + T.U(4f), dr.yMax + T.U(22f), rr.width - T.U(8f), T.U(18f)), m.sold ? L("sold") : LoomaRewards.TierName(m.tier), T.SizeCaption - 1f, K.Weight.Regular, m.sold ? T.TextMuted : tc, TextAnchor.MiddleCenter);
                if (_freshRewards.Contains(LoomaRewards.MedalKey(m)) && !m.sold)
                {
                    float cw2 = K.ChipWidth(L("fresh"), T.U(20f));
                    K.Chip(new Rect(rr.xMax - cw2 - T.U(4f), rr.y + T.U(4f), cw2, T.U(20f)), L("fresh"), T.Bloom, Color.white);
                }
            }
            GUI.EndGroup();
        }

        void DrawSellConfirm(Rect r, LoomaRewards.Medal m)
        {
            float a = K.EaseOutCubic(K.Appear("in_sell", 0f, 0.25f));
            r.y += (1f - a) * T.U(20f);
            K.Panel(r, K.Surface.Glass, 18f);
            int price = LoomaRewards.SellPrice(m.tier);
            string where = UniverseName(m.universe) + " " + m.number.ToString("00");
            string q = string.Format(L("sell_q"), LoomaRewards.TierName(m.tier).ToLowerInvariant(), where, price);
            K.Text(new Rect(r.x + T.U(16f), r.y + T.U(10f), r.width - T.U(32f), T.U(56f)), q, T.SizeBody - 1f, K.Weight.Regular, T.Text, TextAnchor.MiddleLeft, false, true);
            float hw = (r.width - T.U(40f)) / 2f;
            if (K.GlassButton(new Rect(r.x + T.U(16f), r.yMax - T.U(62f), hw, T.U(48f)), L("cancel"), null, key: "sell_no")) _sellMedal = null;
            if (K.GlassButton(new Rect(r.x + T.U(24f) + hw, r.yMax - T.U(62f), hw, T.U(48f)), L("sell") + " · " + price, Icon.Shard, true, true, "sell_yes"))
            {
                LoomaRewards.Sell(m.universe, m.number);
                _sellMedal = null;
                LoomaRewards.MarkAllSeen(); // le badge « Marchand » éventuel est montré tout de suite, sans pastille au profil
            }
        }

        void DrawRewardList(Rect view, List<LoomaRewards.Reward> list, Icon icon)
        {
            // gagnés d'abord, puis par avancement
            var items = new List<LoomaRewards.Reward>(list);
            items.Sort((x, y) => x.Earned != y.Earned ? (x.Earned ? -1 : 1) : y.Ratio.CompareTo(x.Ratio));
            float rowH = T.U(78f), gap = T.U(8f);
            float off = K.Scroll("rw", view, items.Count * (rowH + gap) + T.U(10f));
            GUI.BeginGroup(view);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var r = new Rect(T.U(4f), i * (rowH + gap) - off, view.width - T.U(8f), rowH);
                if (r.yMax < 0 || r.y > view.height) continue;
                float pop = K.EaseOutBack(K.Appear("in_rw" + i, Mathf.Min(i, 12) * 0.03f, 0.35f));
                r = K.Scale(r, pop);
                K.Panel(r, it.Earned ? K.Surface.Selected : K.Surface.Glass, 16f);
                var ir = new Rect(r.x + T.U(12f), r.center.y - T.U(24f), T.U(48f), T.U(48f));
                if (it.Earned) K.Tex(K.Scale(ir, 1.5f), LoomaUITextures.SoftDot(), T.A(T.Sun, 0.4f));
                K.Tex(ir, LoomaUITextures.Disc(), it.Earned ? T.Sun : new Color(1f, 1f, 1f, 0.1f));
                K.IconAt(K.Scale(ir, 0.55f), it.Earned ? icon : Icon.Lock, it.Earned ? T.TextDark : T.A(T.Text, 0.45f));
                float tx = ir.xMax + T.U(12f), tw = r.xMax - tx - T.U(12f);
                K.Text(new Rect(tx, r.y + T.U(8f), tw, T.U(22f)), it.title, T.SizeBody, K.Weight.Bold, it.Earned ? T.Text : T.A(T.Text, 0.8f), TextAnchor.MiddleLeft, false, true);
                K.Text(new Rect(tx, r.y + T.U(30f), tw, T.U(18f)), it.desc, T.SizeCaption, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleLeft, false, true);
                if (it.Earned) K.IconAt(new Rect(tx, r.yMax - T.U(22f), T.U(14f), T.U(14f)), Icon.Check, T.Accent);
                else
                {
                    K.Progress(new Rect(tx, r.yMax - T.U(19f), tw - T.U(64f), T.U(8f)), it.Ratio, "rwp" + it.id);
                    K.Text(new Rect(r.xMax - T.U(72f), r.yMax - T.U(26f), T.U(60f), T.U(20f)), Mathf.Min(it.have, it.need) + "/" + it.need, T.SizeCaption, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleRight);
                }
                if (_freshRewards.Contains(it.id))
                {
                    float cw = K.ChipWidth(L("fresh"), T.U(20f));
                    K.Chip(new Rect(r.xMax - cw - T.U(8f), r.y + T.U(8f), cw, T.U(20f)), L("fresh"), T.Bloom, Color.white);
                }
            }
            GUI.EndGroup();
        }

        // ================================================================== RÉGLAGES

        void DrawSettings()
        {
            var col = ContentArea();
            Header(col, L("settings"), true);
            float y = col.y + T.U(70f), rowH = T.U(60f), gap = T.U(10f);

            // Langue : choix segmenté
            var lr = new Rect(col.x, y, col.width, rowH + T.U(40f));
            K.Panel(lr, K.Surface.Glass, 18f);
            K.Text(new Rect(lr.x + T.U(16f), lr.y + T.U(10f), lr.width, T.U(22f)), L("language"), T.SizeBody, K.Weight.Bold, T.Text);
            string[] langs = { "Français", "English", "Español" };
            float sw = (lr.width - T.U(32f) - 2f * T.U(8f)) / 3f;
            for (int i = 0; i < 3; i++)
                if (K.GlassButton(new Rect(lr.x + T.U(16f) + i * (sw + T.U(8f)), lr.y + T.U(40f), sw, T.U(46f)), langs[i], null, true, (int)LoomaLoc.Current == i, "lang" + i, T.SizeBody - 1f))
                    LoomaLoc.Current = (LoomaLang)i;
            y = lr.yMax + gap;

            // Volumes
            var vr = new Rect(col.x, y, col.width, 2f * rowH + T.U(10f));
            K.Panel(vr, K.Surface.Glass, 18f);
            K.IconAt(new Rect(vr.x + T.U(16f), vr.y + rowH * 0.5f - T.U(11f), T.U(22f), T.U(22f)), Icon.Music, T.SecondaryLight);
            K.Text(new Rect(vr.x + T.U(48f), vr.y, T.U(90f), rowH), L("music"), T.SizeBody, K.Weight.SemiBold, T.Text);
            float mv = K.Slider(new Rect(vr.x + T.U(140f), vr.y + T.U(8f), vr.width - T.U(156f), rowH - T.U(16f)), LoomaMusic.Volume, "vol_music");
            if (Mathf.Abs(mv - LoomaMusic.Volume) > 0.001f) LoomaMusic.Volume = mv;
            float ry = vr.y + rowH + T.U(4f);
            K.IconAt(new Rect(vr.x + T.U(16f), ry + rowH * 0.5f - T.U(11f), T.U(22f), T.U(22f)), Icon.Sound, T.SecondaryLight);
            K.Text(new Rect(vr.x + T.U(48f), ry, T.U(90f), rowH), L("sounds"), T.SizeBody, K.Weight.SemiBold, T.Text);
            float sfx = PlayerPrefs.GetFloat(LoomaAudio.SfxVolumeKey, 0.8f);
            float ns = K.Slider(new Rect(vr.x + T.U(140f), ry + T.U(8f), vr.width - T.U(156f), rowH - T.U(16f)), sfx, "vol_sfx");
            if (Mathf.Abs(ns - sfx) > 0.001f) LoomaAudio.SfxVolume = ns;
            y = vr.yMax + gap;

            // Économie de batterie
            var br = new Rect(col.x, y, col.width, rowH);
            K.Panel(br, K.Surface.Glass, 18f);
            K.Text(new Rect(br.x + T.U(16f), br.y, br.width - T.U(90f), rowH), L("fps30") + " (30 i/s)", T.SizeBody, K.Weight.SemiBold, T.Text);
            bool low = PlayerPrefs.GetInt("looma_quality_30fps", 0) == 1;
            bool nl = K.Switch(new Rect(br.x, br.y, br.width - T.U(16f), rowH), low, "sw_fps");
            if (nl != low) { PlayerPrefs.SetInt("looma_quality_30fps", nl ? 1 : 0); PlayerPrefs.Save(); Application.targetFrameRate = nl ? 30 : 60; }
            y = br.yMax + gap;

            // Vibrations légères (toucher l'eau, découvertes)
            var hr = new Rect(col.x, y, col.width, rowH);
            K.Panel(hr, K.Surface.Glass, 18f);
            K.Text(new Rect(hr.x + T.U(16f), hr.y, hr.width - T.U(90f), rowH), L("haptics"), T.SizeBody, K.Weight.SemiBold, T.Text);
            bool hon = LoomaHaptics.Enabled;
            bool nh = K.Switch(new Rect(hr.x, hr.y, hr.width - T.U(16f), rowH), hon, "sw_haptics");
            if (nh != hon) { LoomaHaptics.Enabled = nh; if (nh) LoomaHaptics.Medium(); }
            y = hr.yMax + gap;

            // Effacer la progression (avec confirmation)
            var rr = new Rect(col.x, y, col.width, _confirmReset ? rowH + T.U(64f) : rowH);
            if (!_confirmReset)
            {
                if (K.GlassButton(rr, L("reset"), Icon.Replay, key: "reset")) _confirmReset = true;
            }
            else
            {
                K.Panel(rr, K.Surface.Glass, 18f);
                K.Text(new Rect(rr.x + T.U(16f), rr.y + T.U(8f), rr.width - T.U(32f), T.U(44f)), L("reset_q"), T.SizeBody - 1f, K.Weight.Regular, T.Text, TextAnchor.MiddleLeft, false, true);
                float hw = (rr.width - T.U(40f)) / 2f;
                if (K.GlassButton(new Rect(rr.x + T.U(16f), rr.yMax - T.U(62f), hw, T.U(48f)), L("cancel"), null, key: "reset_no")) _confirmReset = false;
                if (K.GlassButton(new Rect(rr.x + T.U(24f) + hw, rr.yMax - T.U(62f), hw, T.U(48f)), L("yes"), Icon.Check, true, true, "reset_yes"))
                {
                    LoomaProgress.ResetAll();
                    PlayerPrefs.DeleteKey(AvatarKey); PlayerPrefs.DeleteKey("looma_team_seen"); PlayerPrefs.DeleteKey(LoomaHudUI.TutorialKey);
                    _confirmReset = false;
                    _map.RebuildMap();
                }
            }
            y = rr.yMax + gap;
            if (K.GlassButton(new Rect(col.x, y, col.width, T.U(50f)), L("credits"), Icon.Info, key: "set_cred")) Open(Page.Credits);
        }

        // ================================================================== CRÉDITS

        void DrawCredits()
        {
            var col = ContentArea();
            Header(col, L("credits"), true);
            var r = new Rect(col.x, col.y + T.U(70f), col.width, Mathf.Min(T.U(420f), col.height - T.U(80f)));
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);
            float y = r.y + T.U(26f);
            K.Tex(new Rect(r.center.x - T.U(120f), y - T.U(30f), T.U(240f), T.U(110f)), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.25f));
            K.Text(new Rect(r.x, y, r.width, T.U(50f)), "LOOMA", T.SizeDisplay - 10f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter, true);
            y += T.U(50f);
            K.Text(new Rect(r.x, y, r.width, T.U(20f)), L("tagline").ToUpperInvariant(), T.SizeCaption, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleCenter);
            y += T.U(44f);
            K.Text(new Rect(r.x, y, r.width, T.U(20f)), L("designed"), T.SizeBody - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            y += T.U(26f);
            K.Text(new Rect(r.x, y, r.width, T.U(26f)), "Elie Stone", T.SizeHeading + 3f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, y + T.U(24f), r.width, T.U(18f)), "Stony AI CEO", T.SizeCaption + 1f, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleCenter);
            y += T.U(54f);
            K.Text(new Rect(r.x, y, r.width, T.U(26f)), "DK Dimercia", T.SizeHeading + 3f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            y += T.U(46f);
            K.Text(new Rect(r.x, y, r.width, T.U(22f)), "Stony AI Production", T.SizeBody, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            y += T.U(24f);
            K.Text(new Rect(r.x, y, r.width, T.U(18f)), L("music_by") + "  ·  " + L("made_with"), T.SizeCaption, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            y += T.U(20f);
            K.Text(new Rect(r.x, y, r.width, T.U(18f)), L("free"), T.SizeCaption, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x + T.U(16f), r.yMax - T.U(40f), r.width - T.U(32f), T.U(32f)), L("provisional") + "  ·  v" + Application.version, T.SizeCaption - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter, false, true);
        }
    }
}
