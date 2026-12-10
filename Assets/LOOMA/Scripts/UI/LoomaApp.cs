using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>
    /// Application LOOMA (scène LOOMA_App, première scène du jeu) : écran d'ouverture Stony AI Production, menu principal,
    /// carte du monde isométrique (11 îles, une par univers), fiche d'univers (6 niveaux), carnet des espèces, réglages, crédits.
    /// Formes et textes provisoires (concept_review) : la carte est construite par code en attendant les vrais décors.
    /// Interface pensée pour un téléphone tenu à la verticale (référence 390 × 844, décision d'Elie du 10/12/2026),
    /// qui reste utilisable en paysage ; boutons d'au moins 44 points, zones sûres (encoche, barre du bas) respectées.
    /// </summary>
    public class LoomaApp : MonoBehaviour
    {
        public const string SceneName = "LOOMA_App";

        /// <summary>Écran à ouvrir au prochain chargement de la scène (bouton « Carte » d'un niveau).</summary>
        public static string OpenUniverse;
        public static bool OpenOnMap;

        public Shader litShader;

        enum Page { Home, Map, Notebook, Missions, Settings, Credits }
        Page _screen = Page.Home;
        string _universe;          // univers ouvert sur la carte (panneau des niveaux) ou dans le carnet
        string _noteUniverse;
        SpeciesInfo? _noteCard;
        bool _confirmReset;

        Camera _cam;
        readonly Dictionary<string, Vector3> _islands = new Dictionary<string, Vector3>();
        float _camX, _camXTarget, _minX, _maxX;
        // Axe de défilement de la carte sur le sol : vers la droite en paysage, vers le haut de l'écran en portrait.
        Vector3 _axis = Vector3.right, _side = Vector3.forward;
        bool _mapPortrait;
        const float MapPitch = 32f;
        static bool ScreenPortrait => UnityEngine.Screen.height > UnityEngine.Screen.width;
        bool P => _safe.height > _safe.width;
        Vector2 _dragStart; bool _dragging; float _dragCamX; bool _dragMoved;
        float k = 1f;
        Rect _safe;
        Texture2D _white;
        GUIStyle _btn, _big, _title, _label, _small, _tab, _card;

        // ------------------------------------------------------------------ Textes (FR / EN / ES)

        static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            { "play", new[] { "Jouer", "Play", "Jugar" } },
            { "map", new[] { "Carte du monde", "World map", "Mapa del mundo" } },
            { "notebook", new[] { "Carnet", "Notebook", "Cuaderno" } },
            { "missions", new[] { "Missions", "Missions", "Misiones" } },
            { "no_chars", new[] { "Les personnages et leurs missions arrivent avec leur fiche (PR 1, en attente de validation).", "Characters and their missions arrive with their sheet (PR 1, awaiting approval).", "Los personajes y sus misiones llegan con su ficha (PR 1, pendiente de aprobación)." } },
            { "todo_step", new[] { "à venir", "coming soon", "próximamente" } },
            { "power", new[] { "Pouvoir", "Power", "Poder" } },
            { "everywhere", new[] { "Tous les univers", "All worlds", "Todos los mundos" } },
            { "settings", new[] { "Réglages", "Settings", "Ajustes" } },
            { "credits", new[] { "Crédits", "Credits", "Créditos" } },
            { "back", new[] { "< Retour", "< Back", "< Volver" } },
            { "menu", new[] { "< Menu", "< Menu", "< Menú" } },
            { "tagline", new[] { "Fais vivre l'eau, découvre la vie", "Bring the water to life, discover life", "Da vida al agua, descubre la vida" } },
            { "locked_uni", new[] { "Termine l'univers précédent pour ouvrir celui-ci.", "Finish the previous world to open this one.", "Termina el mundo anterior para abrir este." } },
            { "stars", new[] { "étoiles", "stars", "estrellas" } },
            { "locked", new[] { "bloqué", "locked", "bloqueado" } },
            { "soon", new[] { "à venir", "coming soon", "próximamente" } },
            { "language", new[] { "Langue", "Language", "Idioma" } },
            { "music", new[] { "Musique", "Music", "Música" } },
            { "sounds", new[] { "Sons", "Sounds", "Sonidos" } },
            { "fps30", new[] { "Économie de batterie (30 i/s)", "Battery saver (30 fps)", "Ahorro de batería (30 fps)" } },
            { "yes", new[] { "Oui", "Yes", "Sí" } },
            { "no", new[] { "Non", "No", "No" } },
            { "reset", new[] { "Effacer la progression", "Erase progress", "Borrar el progreso" } },
            { "reset_q", new[] { "Tout effacer ? Les étoiles, les Éclats et le carnet seront remis à zéro.", "Erase everything? Stars, Shards and the notebook will be reset.", "¿Borrar todo? Las estrellas, los Fragmentos y el cuaderno se reiniciarán." } },
            { "species", new[] { "espèces", "species", "especies" } },
            { "unknown", new[] { "Pas encore découverte", "Not discovered yet", "Aún no descubierta" } },
            { "shards", new[] { "Éclats", "Shards", "Fragmentos" } },
            { "designed", new[] { "Un jeu imaginé par", "A game created by", "Un juego creado por" } },
            { "music_by", new[] { "Musique et sons : l'équipe LOOMA", "Music and sounds: the LOOMA team", "Música y sonidos: el equipo LOOMA" } },
            { "made_with", new[] { "Réalisé avec Unity", "Made with Unity", "Hecho con Unity" } },
            { "provisional", new[] { "Version de travail : décors, animaux et textes provisoires.", "Work in progress: scenery, animals and texts are provisional.", "Versión de trabajo: decorados, animales y textos provisionales." } },
            { "tap_island", new[] { "Touche une île pour voir ses niveaux", "Tap an island to see its levels", "Toca una isla para ver sus niveles" } },
        };

        static readonly Dictionary<string, LoomaLayout> _layCache = new Dictionary<string, LoomaLayout>();
        static LoomaLayout Lay(string u, int n)
        {
            string key = u + n;
            if (_layCache.TryGetValue(key, out var l)) return l;
            l = LoomaLayout.Exists(u, n) ? LoomaLayout.Load(u, n) : null;
            _layCache[key] = l;
            return l;
        }

        static string L(string key) => T.TryGetValue(key, out var a) ? a[(int)LoomaLoc.Current] : key;

        // ------------------------------------------------------------------ Démarrage

        void Start()
        {
            LoomaContentSync.StartOnce();  // mises à jour de l'espace admin (désactivé tant qu'aucun serveur n'est en ligne)
            Application.targetFrameRate = PlayerPrefs.GetInt("looma_quality_30fps", 0) == 1 ? 30 : 60;
            LoomaWebProfile.Apply(); // navigateur : profil allégé, 30 i/s
            LoomaWebProfile.SetShadowDistance(90f); // carte : ombres sur toute la vue
            _white = new Texture2D(1, 1); _white.SetPixel(0, 0, Color.white); _white.Apply();
            if (LoomaAudio.Instance == null) gameObject.AddComponent<LoomaAudio>().Init();
            BuildMap();
            if (OpenOnMap || !string.IsNullOrEmpty(OpenUniverse))
            {
                _screen = Page.Map;
                _universe = OpenUniverse;
                if (_universe != null && _islands.TryGetValue(_universe, out var p)) _camX = _camXTarget = FocusFor(p);
                OpenOnMap = false; OpenUniverse = null;
            }
            if (!LoomaSplash.Active) LoomaMusic.PlayMainTheme();
        }

        // ------------------------------------------------------------------ Carte isométrique (formes provisoires)

        void BuildMap()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.7f, 0.8f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.62f, 0.62f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.3f, 0.3f);
            RenderSettings.fog = false;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            _cam = new GameObject("MapCamera").AddComponent<Camera>();
            _cam.orthographic = true;
            _mapPortrait = ScreenPortrait;
            _cam.orthographicSize = _mapPortrait ? 7.5f : 6f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.55f, 0.78f, 0.88f);
            _cam.nearClipPlane = 0.1f; _cam.farClipPlane = 200f;
            _cam.transform.rotation = Quaternion.Euler(MapPitch, 45f, 0f);
            _axis = Quaternion.Euler(0f, 45f, 0f) * (_mapPortrait ? Vector3.forward : Vector3.right);
            _side = Quaternion.Euler(0f, 45f, 0f) * (_mapPortrait ? Vector3.right : Vector3.forward);

            if (litShader == null) { Debug.LogWarning("[LOOMA] Carte : shader manquant, carte non construite."); return; }
            var mat = new Material(litShader) { name = "LOOMA_Map" };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_WindStrength", 0f);
            mat.SetFloat("_CausticStrength", 0f);
            mat.SetFloat("_WaterLevel", -100f);
            mat.SetFloat("_Smoothness", 0.2f);
            mat.SetFloat("_Cull", (float)CullMode.Off); // formes simples vues de haut : deux faces

            // Mer
            var sea = new MeshBuilder();
            Color seaC = new Color(0.18f, 0.55f, 0.68f, 0f), seaE = new Color(0.25f, 0.65f, 0.75f, 0f);
            sea.AddDisc(Matrix4x4.TRS(_axis * 18f + Vector3.down * 0.6f, Quaternion.identity, Vector3.one), 70f, 48, 0f, 0f, seaC, seaE, 0f);
            AddObject("Sea", sea, mat, false);

            var b = new MeshBuilder();
            var rng = new System.Random(11);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var order = LoomaLayout.UniverseOrder;
            Vector3 prev = Vector3.zero;
            for (int i = 0; i < order.Length; i++)
            {
                string u = order[i];
                var lay = Lay(u, 1);
                // Les îles suivent un chemin en zigzag : de gauche à droite en paysage, de bas en haut en portrait.
                var p = _mapPortrait ? _axis * (i * 5.2f) + _side * ((i % 2 == 0 ? -1f : 1f) * 1.25f)
                                     : _axis * (i * 3.6f) + _side * ((i % 2 == 0 ? 1f : -1f) * 2.2f);
                _islands[u] = p;
                bool open = LoomaProgress.IsUnlocked(u, 1);
                Color grass = lay != null ? lay.palette.grassTint : new Color(0.5f, 0.7f, 0.4f);
                Color water = lay != null ? lay.palette.waterShallow : new Color(0.3f, 0.8f, 0.8f);
                if (!open) { float g = grass.grayscale; grass = Color.Lerp(grass, new Color(g, g, g), 0.65f) * 0.85f; }
                grass.a = 0f; water.a = 0f;
                Color rock = open ? new Color(0.58f, 0.52f, 0.45f, 0f) : new Color(0.45f, 0.45f, 0.45f, 0f);
                float r = 1.55f;
                b.AddTube(p + Vector3.down * 1.6f, p, r * 0.35f, r, 12, rock * 0.8f, rock, false);
                b.AddTube(p, p + Vector3.up * 0.18f, r * 1.02f, r * 0.96f, 12, grass, grass, false);
                b.AddDisc(Matrix4x4.TRS(p + Vector3.up * 0.18f, Quaternion.identity, Vector3.one), r * 0.97f, 16, 0f, 0f, grass, grass * 0.92f, 0f); // dessus herbeux
                // petit lac au centre
                b.AddDisc(Matrix4x4.TRS(p + new Vector3(0.15f, 0.21f, 0.1f), Quaternion.identity, Vector3.one), r * 0.42f, 14, 0f, 0f, water, water * 0.9f, 0f);
                if (open)
                {
                    int trees = u == "deep_blue" || u == "coral_kingdom" ? 2 : 5;
                    Color leaf = Color.Lerp(grass, new Color(0.15f, 0.4f, 0.2f, 0f), 0.45f);
                    for (int t = 0; t < trees; t++)
                    {
                        float a = R(0f, Mathf.PI * 2f), d = R(r * 0.6f, r * 0.85f);
                        var tp = p + new Vector3(Mathf.Cos(a) * d, 0.18f, Mathf.Sin(a) * d);
                        float h = R(0.5f, 0.85f);
                        b.AddTube(tp, tp + Vector3.up * h * 0.4f, 0.05f, 0.04f, 5, new Color(0.4f, 0.28f, 0.18f, 0f), new Color(0.4f, 0.28f, 0.18f, 0f));
                        b.AddTube(tp + Vector3.up * h * 0.3f, tp + Vector3.up * h * 1.2f, h * 0.32f, 0.02f, 7, leaf * 0.85f, leaf, false);
                    }
                }
                // pont de pierres vers l'île précédente
                if (i > 0)
                    for (int s = 1; s < 5; s++)
                    {
                        var sp = Vector3.Lerp(prev, p, s / 5f) + Vector3.up * -0.45f;
                        b.AddTube(sp, sp + Vector3.up * 0.1f, 0.22f, 0.2f, 7, rock * 0.9f, rock, true);
                    }
                prev = p;
            }
            AddObject("Islands", b, mat, true);

            // Limites du défilement : de la première à la dernière île, sur l'axe droite de la caméra.
            _minX = Vector3.Dot(_islands[order[0]], _axis);
            _maxX = Vector3.Dot(_islands[order[order.Length - 1]], _axis);
            if (_mapPortrait)
            {
                // Portrait : la première île s'affiche dans le bas de l'écran, la dernière dans le haut (pas de mer vide).
                float off = _cam.orthographicSize * 0.45f / Mathf.Sin(MapPitch * Mathf.Deg2Rad);
                _minX += off; _maxX = Mathf.Max(_minX, _maxX - off);
            }
            // On ouvre la carte sur l'univers le plus avancé débloqué.
            string last = order[0];
            foreach (var u in order) if (LoomaProgress.IsUnlocked(u, 1)) last = u;
            _camX = _camXTarget = Mathf.Clamp(Vector3.Dot(_islands[last], _axis), _minX, _maxX);
            PlaceCamera();
        }

        /// <summary>Centre la carte sur le premier univers débloqué qui n'est pas encore terminé.</summary>
        void FocusCurrent()
        {
            if (_cam == null) return;
            string target = LoomaLayout.UniverseOrder[0];
            foreach (var u in LoomaLayout.UniverseOrder)
            {
                if (!LoomaProgress.IsUnlocked(u, 1) || !_islands.ContainsKey(u)) break;
                target = u;
                if (!LoomaProgress.IsComplete(u, LoomaProgress.LevelsPerUniverse)) break;
            }
            _camXTarget = Mathf.Clamp(Vector3.Dot(_islands[target], _axis), _minX, _maxX);
        }

        /// <summary>Position de la caméra pour voir une île à côté du panneau des niveaux (à gauche en paysage, en haut en portrait).</summary>
        float FocusFor(Vector3 island)
        {
            float d = Vector3.Dot(island, _axis);
            if (_cam == null) return d;
            return _mapPortrait ? d - _cam.orthographicSize * 0.5f / Mathf.Sin(MapPitch * Mathf.Deg2Rad)
                                : d + _cam.orthographicSize * _cam.aspect * 0.4f;
        }

        void AddObject(string name, MeshBuilder b, Material m, bool shadows)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        void PlaceCamera()
        {
            if (_cam == null) return;
            Vector3 focus = _axis * _camX;
            _cam.transform.position = focus - _cam.transform.forward * 40f;
        }

        void Update()
        {
            if (_cam != null && ScreenPortrait != _mapPortrait) BuildMapAgain(); // le téléphone a tourné
            _camX = Mathf.Lerp(_camX, _camXTarget, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
            if (_screen == Page.Home || _screen == Page.Credits) _camXTarget = Mathf.Lerp(_minX, _maxX, Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.unscaledTime * 0.025f, 1f)));
            PlaceCamera();
        }

        // ------------------------------------------------------------------ Interface

        void Styles()
        {
            float nk = P ? Mathf.Min(_safe.width / 390f, _safe.height / 844f) : Mathf.Min(_safe.height / 390f, _safe.width / 844f);
            if (_btn != null && Mathf.Abs(nk - k) < 0.01f) return;
            k = nk;
            int F(float s) => Mathf.RoundToInt(s * k);
            var skin = GUI.skin;
            _btn = new GUIStyle(skin.button) { fontSize = F(17), fontStyle = FontStyle.Bold, wordWrap = true };
            _big = new GUIStyle(skin.button) { fontSize = F(24), fontStyle = FontStyle.Bold };
            _tab = new GUIStyle(skin.button) { fontSize = F(11), fontStyle = FontStyle.Bold, wordWrap = true };
            _title = new GUIStyle(skin.label) { fontSize = F(26), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            _label = new GUIStyle(skin.label) { fontSize = F(15), wordWrap = true, normal = { textColor = Color.white } };
            _small = new GUIStyle(skin.label) { fontSize = F(12), wordWrap = true, normal = { textColor = new Color(1f, 1f, 1f, 0.85f) } };
            _card = new GUIStyle(skin.button) { fontSize = F(12), wordWrap = true, alignment = TextAnchor.LowerCenter };
        }

        bool Btn(Rect r, string text, GUIStyle st)
        {
            if (!GUI.Button(r, text, st)) return false;
            LoomaAudio.Play("ui_click", 0.8f, 0.03f);
            return true;
        }

        void Panel(Rect r, float alpha = 0.55f)
        {
            var c = GUI.color; GUI.color = new Color(0.03f, 0.16f, 0.2f, alpha);
            GUI.DrawTexture(r, _white); GUI.color = c;
        }

        void Shadow(Rect r, string text, GUIStyle st)
        {
            var c = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.5f);
            GUI.Label(new Rect(r.x + 2 * k, r.y + 2 * k, r.width, r.height), text, st);
            st.normal.textColor = c;
            GUI.Label(r, text, st);
        }

        void OnGUI()
        {
            if (LoomaSplash.Active) return;
            var s = UnityEngine.Screen.safeArea;
            _safe = new Rect(s.xMin, UnityEngine.Screen.height - s.yMax, s.width, s.height);
            Styles();
            GUI.depth = 10;
            switch (_screen)
            {
                case Page.Home: DrawHome(); break;
                case Page.Map: DrawMap(); break;
                case Page.Notebook: DrawNotebook(); break;
                case Page.Missions: DrawMissions(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Credits: DrawCredits(); break;
            }
        }

        float Pad => 12 * k;
        float H44 => 44 * k;
        /// <summary>Haut de la zone de contenu, sous la barre (et sous le titre en portrait).</summary>
        float ContentTop => _safe.y + Pad + H44 + 8 * k + (P ? 34 * k : 0f);

        bool TopBar(string title, string backKey = "menu")
        {
            float x = _safe.x + Pad, y = _safe.y + Pad;
            bool back = Btn(new Rect(x, y, 110 * k, H44), L(backKey), _btn);
            // Portrait : le titre passe sous la barre, sur toute la largeur.
            if (P) Shadow(new Rect(x, y + H44 + 2 * k, _safe.width - 2 * Pad, 32 * k), title, new GUIStyle(_title) { fontSize = Mathf.RoundToInt(22 * k) });
            else Shadow(new Rect(x + 124 * k, y, 500 * k, H44), title, _title);
            var shards = new Rect(_safe.xMax - Pad - 150 * k, y, 150 * k, H44);
            Panel(shards, 0.45f);
            GUI.Label(shards, LoomaProgress.Shards + " " + L("shards"), new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
            if (back) LoomaAudio.UiBack();
            return back;
        }

        // ---- Menu principal

        void DrawHome()
        {
            float cx = _safe.center.x;
            var t = new GUIStyle(_title) { fontSize = Mathf.RoundToInt(64 * k), alignment = TextAnchor.MiddleCenter };
            float ty = P ? _safe.y + _safe.height * 0.1f : _safe.y + 24 * k;
            Shadow(new Rect(_safe.x, ty, _safe.width, 80 * k), "LOOMA", t);
            Shadow(new Rect(_safe.x + Pad, ty + 76 * k, _safe.width - 2 * Pad, 50 * k), L("tagline"), new GUIStyle(_label) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(17 * k) });

            // Portrait : les boutons sont en bas, à portée de pouce ; la carte reste visible au milieu.
            float bw = P ? _safe.width - 2 * Pad : 420 * k, bh = 56 * k, gap = 10 * k;
            float y = P ? _safe.yMax - 40 * k - bh - 2 * (H44 + gap) - gap : _safe.y + 146 * k;
            if (Btn(new Rect(cx - bw * 0.5f, y, bw, bh), L("play"), _big)) { _screen = Page.Map; FocusCurrent(); }
            y += bh + 12 * k;
            int cols = P ? 2 : 4;
            float sw = (bw - (cols - 1) * gap) / cols, sx = cx - bw * 0.5f;
            Rect Cell(int i) => new Rect(sx + (i % cols) * (sw + gap), y + (i / cols) * (H44 + gap), sw, H44);
            if (Btn(Cell(0), L("notebook"), _btn)) { _screen = Page.Notebook; _noteUniverse = _noteUniverse ?? FirstUniverse(); }
            if (Btn(Cell(1), L("missions"), _btn)) { _screen = Page.Missions; _noteUniverse = _noteUniverse ?? FirstUniverse(); }
            if (Btn(Cell(2), L("settings"), _btn)) { _screen = Page.Settings; _confirmReset = false; }
            if (Btn(Cell(3), L("credits"), _btn)) _screen = Page.Credits;

            if (Btn(new Rect(_safe.xMax - Pad - 70 * k, _safe.y + Pad, 70 * k, H44), LoomaLoc.LangLabel, _btn)) LoomaLoc.Next();
            Shadow(new Rect(_safe.x + Pad, _safe.yMax - (P ? 34 : 26) * k, _safe.width - 2 * Pad, (P ? 32 : 22) * k), "Stony AI Production  ·  " + L("provisional"), _small);
        }

        static string FirstUniverse()
        {
            foreach (var u in LoomaLayout.UniverseOrder) if (LoomaLayout.Exists(u, 1)) return u;
            return "stony";
        }

        // ---- Carte du monde

        void DrawMap()
        {
            if (TopBar(L("map"))) { _screen = Page.Home; _universe = null; return; }

            // Glisser pour faire défiler la carte (souris ou doigt : IMGUI reçoit les deux).
            var e = Event.current;
            Rect panelRect = _universe != null ? UniversePanelRect() : Rect.zero;
            if (e.type == EventType.MouseDown && !panelRect.Contains(e.mousePosition) && e.mousePosition.y > _safe.y + Pad + H44)
            { _dragging = true; _dragMoved = false; _dragStart = e.mousePosition; _dragCamX = _camXTarget; }
            else if (e.type == EventType.MouseDrag && _dragging)
            {
                float worldPerPixel = _cam != null ? _cam.orthographicSize * 2f / UnityEngine.Screen.height : 0.02f;
                float delta;
                if (_mapPortrait)
                {
                    // Glisser vers le bas fait descendre la carte (on remonte vers les univers suivants).
                    float dy = e.mousePosition.y - _dragStart.y;
                    if (Mathf.Abs(dy) > 8 * k) _dragMoved = true;
                    delta = dy * worldPerPixel / Mathf.Sin(MapPitch * Mathf.Deg2Rad);
                }
                else
                {
                    float dx = e.mousePosition.x - _dragStart.x;
                    if (Mathf.Abs(dx) > 8 * k) _dragMoved = true;
                    delta = -dx * worldPerPixel;
                }
                _camXTarget = Mathf.Clamp(_dragCamX + delta, _minX - 2f, _maxX + 2f);
            }
            else if (e.type == EventType.MouseUp) { _dragging = false; if (_universe == null) _camXTarget = Mathf.Clamp(_camXTarget, _minX, _maxX); }

            // Étiquettes et zones à toucher au-dessus de chaque île.
            if (_cam != null)
                foreach (var u in LoomaLayout.UniverseOrder)
                {
                    if (!_islands.TryGetValue(u, out var p)) continue;
                    Vector3 sp = _cam.WorldToScreenPoint(p + Vector3.up * 0.3f);
                    if (sp.z < 0f) continue;
                    var gp = new Vector2(sp.x, UnityEngine.Screen.height - sp.y);
                    var lay = Lay(u, 1);
                    bool open = LoomaProgress.IsUnlocked(u, 1);
                    int stars = 0; for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) stars += LoomaProgress.Stars(u, n);
                    string name = lay != null ? lay.UniverseName : u;
                    var lr = new Rect(gp.x - 85 * k, gp.y + 34 * k, 170 * k, 46 * k);
                    if (lr.xMax < 0 || lr.x > UnityEngine.Screen.width || lr.yMax < 0 || lr.y > UnityEngine.Screen.height) continue;
                    if (_universe != null && lr.Overlaps(panelRect)) continue; // pas d'étiquette sous le panneau des niveaux
                    bool sel = u == _universe;
                    if (GUI.Button(lr, name + "\n" + (open ? stars + "/" + LoomaProgress.LevelsPerUniverse * 3 + " " + L("stars") : "(" + L("locked") + ")"), sel ? _btn : _tab) && !_dragMoved)
                    {
                        LoomaAudio.Play("ui_click", 0.8f, 0.03f);
                        _universe = sel ? null : u;
                        if (_universe != null) _camXTarget = FocusFor(p); // île à côté du panneau
                    }
                }

            if (_universe != null) DrawUniversePanel();
            else Shadow(new Rect(_safe.x + Pad, _safe.yMax - 30 * k, _safe.width, 26 * k), L("tap_island"), _label);
        }

        Rect UniversePanelRect()
        {
            if (P) { float h = Mathf.Min(_safe.height * 0.52f, 440 * k); return new Rect(_safe.x + Pad, _safe.yMax - Pad - h, _safe.width - 2 * Pad, h); }
            return new Rect(_safe.xMax - Pad - 330 * k, _safe.y + Pad + H44 + 8 * k, 330 * k, _safe.height - 2 * Pad - H44 - 8 * k);
        }

        void DrawUniversePanel()
        {
            var r = UniversePanelRect();
            Panel(r, 0.96f);
            var lay0 = Lay(_universe, 1);
            GUI.Label(new Rect(r.x + 10 * k, r.y + 6 * k, r.width - 60 * k, 30 * k), lay0 != null ? lay0.UniverseName : _universe, new GUIStyle(_title) { fontSize = Mathf.RoundToInt(18 * k) });
            if (Btn(new Rect(r.xMax - 46 * k, r.y + 4 * k, 42 * k, 36 * k), "X", _btn)) { _universe = null; return; }
            if (!LoomaProgress.IsUnlocked(_universe, 1))
            {
                GUI.Label(new Rect(r.x + 12 * k, r.y + 50 * k, r.width - 24 * k, 80 * k), L("locked_uni"), _label);
                return;
            }
            float gap = 6 * k, top = r.y + 42 * k;
            float bh = (r.yMax - top - 8 * k - gap * 5) / 6f;
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                var br = new Rect(r.x + 8 * k, top + (n - 1) * (bh + gap), r.width - 16 * k, bh);
                var l = Lay(_universe, n);
                if (l == null) { GUI.enabled = false; GUI.Button(br, $"0{n} — {L("soon")}", _btn); GUI.enabled = true; continue; }
                bool open = LoomaProgress.IsUnlocked(_universe, n);
                int st = LoomaProgress.Stars(_universe, n);
                string stars = open ? $"   ({st}/3 {L("stars")})" : $"   ({L("locked")})";
                GUI.enabled = open;
                if (Btn(br, l.Title.Replace('—', '-') + stars, new GUIStyle(_btn) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(14 * k) }))
                {
                    LoomaDiscovery.Reset();
                    SceneManager.LoadScene(l.scene);
                }
                GUI.enabled = true;
            }
        }

        // ---- Carnet des espèces

        static readonly Dictionary<string, List<SpeciesId>> _speciesByUniverse = new Dictionary<string, List<SpeciesId>>();

        static List<SpeciesId> SpeciesOf(string u)
        {
            if (_speciesByUniverse.TryGetValue(u, out var list)) return list;
            list = new List<SpeciesId>();
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                var l = Lay(u, n);
                if (l == null) continue;
                foreach (var id in l.SpeciesIds) if (!list.Contains(id)) list.Add(id);
                foreach (var id in l.RareIds) if (!list.Contains(id)) list.Add(id);
            }
            return _speciesByUniverse[u] = list;
        }

        void DrawNotebook()
        {
            if (_noteUniverse == null) _noteUniverse = FirstUniverse();
            int total = 0, found = 0;
            foreach (var u in LoomaLayout.UniverseOrder) foreach (var id in SpeciesOf(u)) { total++; if (LoomaProgress.HasSpecies(id)) found++; }
            if (TopBar(L("notebook") + $"  ·  {found}/{total} {L("species")}")) { _screen = Page.Home; _noteCard = null; return; }

            float x = _safe.x + Pad, w = _safe.width - 2 * Pad, y = ContentTop, gap = 5 * k;
            var unis = new List<string>();
            foreach (var u in LoomaLayout.UniverseOrder) if (Lay(u, 1) != null) unis.Add(u);
            int perRow = Mathf.Min(P ? 3 : 6, Mathf.Max(1, unis.Count));
            float tw = (w - (perRow - 1) * gap) / perRow, th = 40 * k;
            for (int i = 0; i < unis.Count; i++)
            {
                var r = new Rect(x + (i % perRow) * (tw + gap), y + (i / perRow) * (th + gap), tw, th);
                var lay = Lay(unis[i], 1);
                int f = 0; var sp = SpeciesOf(unis[i]); foreach (var id in sp) if (LoomaProgress.HasSpecies(id)) f++;
                bool sel = unis[i] == _noteUniverse;
                if (Btn(r, (sel ? "> " : "") + lay.UniverseName + $"  {f}/{sp.Count}", _tab)) { _noteUniverse = unis[i]; _noteCard = null; }
            }
            y += ((unis.Count + perRow - 1) / perRow) * (th + gap) + 4 * k;

            var list = SpeciesOf(_noteUniverse);
            int cols = P ? 4 : 8; float cw = (w - (cols - 1) * gap) / cols;
            int rows = Mathf.Max(1, (list.Count + cols - 1) / cols);
            float ch = Mathf.Min((P ? 72 : 64) * k, (_safe.yMax - Pad - y - (rows - 1) * gap) / rows);
            for (int i = 0; i < list.Count; i++)
            {
                var info = LoomaDiscovery.Info(list[i]);
                bool has = LoomaProgress.HasSpecies(list[i]);
                var r = new Rect(x + (i % cols) * (cw + gap), y + (i / cols) * (ch + gap), cw, ch);
                if (Btn(r, has ? LoomaLoc.Get(info.key) : "?", _card)) _noteCard = info;
                var c = GUI.color; GUI.color = has ? info.color : new Color(0.5f, 0.55f, 0.55f, 0.6f);
                float d = Mathf.Min(ch * 0.42f, cw * 0.4f);
                GUI.DrawTexture(new Rect(r.center.x - d * 0.5f, r.y + 6 * k, d, d), _white);
                GUI.color = c;
            }
            if (_noteCard.HasValue) DrawSpeciesCard(_noteCard.Value);
        }

        void DrawSpeciesCard(SpeciesInfo info)
        {
            bool has = LoomaProgress.HasSpecies(info.id);
            float cwid = Mathf.Min(520 * k, _safe.width - 2 * Pad), chgt = P ? 260 * k : 180 * k;
            var r = new Rect(_safe.center.x - cwid * 0.5f, _safe.center.y - chgt * 0.5f, cwid, chgt);
            Panel(r, 0.93f);
            var c = GUI.color; GUI.color = has ? info.color : Color.gray;
            GUI.DrawTexture(new Rect(r.x + 14 * k, r.y + 14 * k, 70 * k, 70 * k), _white);
            GUI.color = c;
            GUI.Label(new Rect(r.x + 98 * k, r.y + 10 * k, r.width - 150 * k, 30 * k), has ? LoomaLoc.Get(info.key) : "?", new GUIStyle(_title) { fontSize = Mathf.RoundToInt(20 * k) });
            GUI.Label(new Rect(r.x + 98 * k, r.y + 40 * k, r.width - 110 * k, 22 * k), has ? info.latin : L("unknown"), new GUIStyle(_small) { fontStyle = FontStyle.Italic });
            if (has) GUI.Label(new Rect(r.x + 98 * k, r.y + 66 * k, r.width - 110 * k, r.height - 74 * k), LoomaLoc.Get(info.key + "_fact"), _label);
            if (Btn(new Rect(r.xMax - 50 * k, r.y + 8 * k, 44 * k, 40 * k), "X", _btn)) _noteCard = null;
        }

        // ---- Missions des personnages

        void DrawMissions()
        {
            if (TopBar(L("missions"))) { _screen = Page.Home; return; }
            float x = _safe.x + Pad, w = _safe.width - 2 * Pad, y = ContentTop, gap = 5 * k;
            if (!LoomaMissions.Available)
            {
                float w0 = Mathf.Min(560 * k, w);
                var r0 = new Rect(_safe.center.x - w0 * 0.5f, _safe.center.y - 50 * k, w0, 100 * k);
                Panel(r0, 0.7f);
                GUI.Label(new Rect(r0.x + 16 * k, r0.y, r0.width - 32 * k, r0.height), L("no_chars"), new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
                return;
            }
            var unis = new List<string>();
            foreach (var u in LoomaLayout.UniverseOrder) if (LoomaMissions.ForUniverse(u).Count > 0) unis.Add(u);
            if (LoomaMissions.ForUniverse("all").Count > 0) unis.Add("all");
            if (!unis.Contains(_noteUniverse)) _noteUniverse = unis.Count > 0 ? unis[0] : null;
            int perRow = Mathf.Min(P ? 3 : 6, Mathf.Max(1, unis.Count));
            float tw = (w - (perRow - 1) * gap) / perRow, th = 44 * k;
            for (int i = 0; i < unis.Count; i++)
            {
                var r = new Rect(x + (i % perRow) * (tw + gap), y + (i / perRow) * (th + gap), tw, th);
                var lay = Lay(unis[i], 1);
                string name = unis[i] == "all" ? L("everywhere") : lay != null ? lay.UniverseName : unis[i];
                if (Btn(r, (unis[i] == _noteUniverse ? "> " : "") + name, _tab)) _noteUniverse = unis[i];
            }
            y += ((unis.Count + perRow - 1) / perRow) * (th + gap) + 4 * k;
            if (_noteUniverse == null) return;

            var chars = LoomaMissions.ForUniverse(_noteUniverse);
            // Paysage : les fiches côte à côte ; portrait : les unes sous les autres.
            int nc = Mathf.Max(1, chars.Count);
            float cw = P ? w : (w - (nc - 1) * 8 * k) / nc;
            float ch = P ? (_safe.yMax - Pad - y - (nc - 1) * 8 * k) / nc : _safe.yMax - Pad - y;
            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                var r = P ? new Rect(x, y + i * (ch + 8 * k), cw, ch) : new Rect(x + i * (cw + 8 * k), y, cw, ch);
                Panel(r, 0.8f);
                float pw = P ? Mathf.Min(ch * 0.75f, cw * 0.3f) : Mathf.Min(ch * 0.62f, cw * 0.32f);
                var tex = string.IsNullOrEmpty(c.portrait) ? null : Resources.Load<Texture2D>(c.portrait);
                if (tex != null) GUI.DrawTexture(new Rect(r.x + 4 * k, r.y + 4 * k, pw, ch - 8 * k), tex, ScaleMode.ScaleToFit);
                float tx = r.x + pw + 10 * k, tw2 = r.xMax - tx - 8 * k, ty = r.y + 4 * k;
                bool done = LoomaMissions.IsComplete(c);
                GUI.Label(new Rect(tx, ty, tw2, 26 * k), c.name + (done ? "  (OK)" : ""), new GUIStyle(_title) { fontSize = Mathf.RoundToInt(19 * k) }); ty += 26 * k;
                if (c.helper_power != null) { GUI.Label(new Rect(tx, ty, tw2, 20 * k), L("power") + " : " + c.helper_power.name, _small); ty += 20 * k; }
                if (c.quest != null && !string.IsNullOrEmpty(c.quest.riddle_fr))
                {
                    var it = new GUIStyle(_small) { fontStyle = FontStyle.Italic };
                    float rh = it.CalcHeight(new GUIContent("« " + c.quest.riddle_fr + " »"), tw2);
                    GUI.Label(new Rect(tx, ty, tw2, rh), "« " + c.quest.riddle_fr + " »", it); ty += rh + 4 * k;
                }
                foreach (var st in LoomaMissions.Steps(c))
                {
                    bool ok = LoomaMissions.IsDone(st);
                    string mark = ok ? "[x] " : st.species.HasValue ? "[  ] " : "[..] ";
                    string text = mark + st.text + (st.species.HasValue || ok ? "" : "  (" + L("todo_step") + ")");
                    var stl = new GUIStyle(_small);
                    if (ok) stl.normal.textColor = new Color(0.6f, 1f, 0.75f);
                    float sh = stl.CalcHeight(new GUIContent(text), tw2);
                    if (ty + sh > r.yMax) break;
                    GUI.Label(new Rect(tx, ty, tw2, sh), text, stl); ty += sh + 2 * k;
                }
            }
        }

        // ---- Réglages

        void DrawSettings()
        {
            if (TopBar(L("settings"))) { _screen = Page.Home; return; }
            float w = Mathf.Min(520 * k, _safe.width - 2 * Pad - 24 * k), x = _safe.center.x - w * 0.5f, y = ContentTop + 8 * k, rowH = H44, gap = 10 * k, lw = (P ? 96 : 200) * k;
            Panel(new Rect(x - 12 * k, y - 10 * k, w + 24 * k, 5 * (rowH + gap) + 14 * k), 0.6f);

            GUI.Label(new Rect(x, y, lw, rowH), L("language"), new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft });
            string[] langs = P ? new[] { "FR", "EN", "ES" } : new[] { "Français", "English", "Español" };
            float lbw = (w - lw - 2 * gap) / 3f;
            for (int i = 0; i < 3; i++)
                if (Btn(new Rect(x + lw + i * (lbw + gap * 0.5f), y, lbw, rowH), ((int)LoomaLoc.Current == i ? "> " : "") + langs[i], _btn)) LoomaLoc.Current = (LoomaLang)i;
            y += rowH + gap;

            GUI.Label(new Rect(x, y, lw, rowH), L("music"), new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft });
            LoomaMusic.Volume = Slider(new Rect(x + lw, y, w - lw, rowH), LoomaMusic.Volume);
            y += rowH + gap;

            GUI.Label(new Rect(x, y, lw, rowH), L("sounds"), new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft });
            float sfx = PlayerPrefs.GetFloat(LoomaAudio.SfxVolumeKey, 0.8f);
            float ns = Slider(new Rect(x + lw, y, w - lw, rowH), sfx);
            if (Mathf.Abs(ns - sfx) > 0.001f) LoomaAudio.SfxVolume = ns;
            y += rowH + gap;

            bool low = PlayerPrefs.GetInt("looma_quality_30fps", 0) == 1;
            GUI.Label(new Rect(x, y, w - 130 * k, rowH), L("fps30"), new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(x + w - 120 * k, y, 120 * k, rowH), low ? L("yes") : L("no"), _btn))
            {
                low = !low;
                PlayerPrefs.SetInt("looma_quality_30fps", low ? 1 : 0); PlayerPrefs.Save();
                Application.targetFrameRate = low ? 30 : 60;
            }
            y += rowH + gap;

            if (!_confirmReset)
            {
                if (Btn(new Rect(x, y, w, rowH), L("reset"), _btn)) _confirmReset = true;
            }
            else
            {
                // Portrait : la question au-dessus, les deux boutons en dessous.
                float qy = P ? y : y - 4 * k, by = P ? y + rowH + 8 * k : y;
                GUI.Label(new Rect(x, qy, P ? w : w - 230 * k, rowH + 8 * k), L("reset_q"), _small);
                if (Btn(new Rect(x + w - 220 * k, by, 105 * k, rowH), L("yes"), _btn)) { LoomaProgress.ResetAll(); _confirmReset = false; BuildMapAgain(); }
                if (Btn(new Rect(x + w - 105 * k, by, 105 * k, rowH), L("no"), _btn)) _confirmReset = false;
            }
        }

        float Slider(Rect r, float v)
        {
            // Curseur large et facile à toucher : la barre occupe toute la ligne.
            var bar = new Rect(r.x, r.center.y - 6 * k, r.width - 60 * k, 12 * k);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.3f); GUI.DrawTexture(bar, _white);
            GUI.color = new Color(0.4f, 0.9f, 0.85f); GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * v, bar.height), _white);
            GUI.color = Color.white; GUI.DrawTexture(new Rect(bar.x + bar.width * v - 11 * k, r.center.y - 16 * k, 22 * k, 32 * k), _white);
            GUI.color = c;
            GUI.Label(new Rect(bar.xMax + 10 * k, r.y, 50 * k, r.height), Mathf.RoundToInt(v * 100) + " %", new GUIStyle(_label) { alignment = TextAnchor.MiddleLeft });
            var e = Event.current;
            var hit = new Rect(bar.x - 10 * k, r.y, bar.width + 20 * k, r.height);
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && hit.Contains(e.mousePosition))
            {
                v = Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width);
                e.Use();
            }
            return v;
        }

        void BuildMapAgain()
        {
            foreach (var n in new[] { "Sea", "Islands", "Sun", "MapCamera" }) { var go = GameObject.Find(n); if (go != null) Destroy(go); }
            _islands.Clear();
            BuildMap();
        }

        // ---- Crédits

        void DrawCredits()
        {
            if (TopBar(L("credits"))) { _screen = Page.Home; return; }
            float rw = Mathf.Min(600 * k, _safe.width - 2 * Pad), rtop = ContentTop + 6 * k;
            var r = new Rect(_safe.center.x - rw * 0.5f, rtop, rw, Mathf.Min(_safe.yMax - Pad - rtop, P ? 380 * k : 9999f));
            Panel(r, 0.65f);
            var c = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            var big = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(30 * k) };
            float y = r.y + 10 * k;
            GUI.Label(new Rect(r.x, y, r.width, 40 * k), "LOOMA", big); y += 44 * k;
            GUI.Label(new Rect(r.x, y, r.width, 24 * k), L("designed"), c); y += 26 * k;
            var names = new GUIStyle(c) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(18 * k) };
            if (P)
            {
                GUI.Label(new Rect(r.x, y, r.width, 26 * k), "Elie Stone (Stony AI CEO)", names); y += 26 * k;
                GUI.Label(new Rect(r.x, y, r.width, 26 * k), "DK Dimercia", names); y += 34 * k;
            }
            else { GUI.Label(new Rect(r.x, y, r.width, 28 * k), "Elie Stone (Stony AI CEO)  ·  DK Dimercia", names); y += 36 * k; }
            GUI.Label(new Rect(r.x, y, r.width, 26 * k), "Stony AI Production", new GUIStyle(c) { fontStyle = FontStyle.Bold }); y += 30 * k;
            GUI.Label(new Rect(r.x, y, r.width, 24 * k), L("music_by"), c); y += 26 * k;
            GUI.Label(new Rect(r.x, y, r.width, 24 * k), L("made_with"), c); y += 30 * k;
            GUI.Label(new Rect(r.x + 20 * k, y, r.width - 40 * k, 40 * k), L("provisional") + "  ·  v" + Application.version, new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter });
        }
    }
}
