using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Icon = Looma.LoomaUITextures.Icon;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>
    /// HUD premium des niveaux (dessiné par <see cref="LoomaHud"/>), sur le design system LOOMA.
    /// Discret et repoussé sur les bords pour ne jamais cacher l'eau : titre, découvertes (avec liste dépliable),
    /// score de la partie (Éclats), pause. Fenêtres : fiche de découverte, présentation d'un personnage retrouvé,
    /// pause (le temps du jeu s'arrête), victoire animée.
    /// La logique de jeu ne change pas : découvertes (LoomaDiscovery), étoiles et Éclats (LoomaProgress).
    /// Pas d'écran d'échec : LOOMA n'a ni chrono ni défaite (choix de conception), on ne peut pas perdre un niveau.
    /// </summary>
    public class LoomaHudUI
    {
        readonly Action<Rect> _register;
        public LoomaHudUI(Action<Rect> register) { _register = register; }

        // État fourni par LoomaHud
        public SpeciesInfo Card; public float CardTimer;
        public bool CompleteShown, CompleteDismissed;
        public float Fps;
        public bool Paused { get; private set; }
        /// <summary>Une fenêtre (pause, personnage, victoire) couvre le jeu.</summary>
        public bool HasModal => Paused || _newChars.Count > 0 || (CompleteShown && !CompleteDismissed && CardTimer <= 1.5f);

        bool _tasksOpen;
        float _hintTimer; int _hintIndex;
        // Écran épuré (retour d'Elie, v0.9 : « l'écran est surchargé ») : une seule information à la fois,
        // messages courts qui s'effacent vite, rien au centre de l'écran.
        public const float CardDuration = 3.2f;   // fiche de découverte compacte
        const float HintIdle = 7f;                 // une astuce n'apparaît qu'après 7 s sans toucher l'écran
        const float HintShow = 4f;
        const float TitleShow = 4f;                // le nom du niveau s'efface après 4 s
        float _lastInput = -100f, _levelStart = -1f;
        static bool ShowFps => PlayerPrefs.GetInt("looma_show_fps", 0) == 1;
        readonly Queue<LoomaMissions.Character> _newChars = new Queue<LoomaMissions.Character>();
        readonly HashSet<string> _knownComplete = new HashSet<string>();
        bool _knownInit;
        float _victoryTime = -1f;

        static readonly Dictionary<string, string[]> Tx = new Dictionary<string, string[]>
        {
            { "pause", new[] { "Pause", "Paused", "Pausa" } },
            { "resume", new[] { "Reprendre", "Resume", "Continuar" } },
            { "restart", new[] { "Recommencer", "Restart", "Reiniciar" } },
            { "map", new[] { "Carte du monde", "World map", "Mapa del mundo" } },
            { "time", new[] { "Temps", "Time", "Tiempo" } },
            { "score", new[] { "Score", "Score", "Puntos" } },
            { "species", new[] { "Espèces", "Species", "Especies" } },
            { "new_char", new[] { "Nouveau personnage !", "New character!", "¡Nuevo personaje!" } },
            { "joins", new[] { "{0} rejoint ton équipe et t'aidera dans tes missions.", "{0} joins your team and will help you on your missions.", "{0} se une a tu equipo y te ayudará en tus misiones." } },
            { "power", new[] { "Pouvoir", "Power", "Poder" } },
            { "great", new[] { "Génial !", "Awesome!", "¡Genial!" } },
            { "record", new[] { "Nouveau record", "New record", "Nuevo récord" } },
            { "rewards", new[] { "Récompenses", "Rewards", "Recompensas" } },
            { "language", new[] { "Langue", "Language", "Idioma" } },
            { "shards", new[] { "Éclats", "Shards", "Fragmentos" } },
            { "map_short", new[] { "Carte", "Map", "Mapa" } },
        };
        static string L(string key) => Tx.TryGetValue(key, out var a) ? a[(int)LoomaLoc.Current] : LoomaLoc.Get(key);

        // ------------------------------------------------------------------ Pause (vraie pause : le temps du jeu s'arrête)

        public void SetPaused(bool p)
        {
            if (p == Paused) return;
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
            K.ResetAge("pause");
        }

        /// <summary>À appeler quand on quitte la scène (Time.timeScale doit toujours revenir à 1).</summary>
        public void Cleanup() { if (Paused) { Paused = false; Time.timeScale = 1f; } }

        static void LoadScene(string scene)
        {
            Time.timeScale = 1f;
            LoomaDiscovery.Reset();
            // rejouer une zone cachée : même scène que son niveau d'origine, mais la définition du niveau 07
            var cur = LoomaLayout.Current;
            if (cur != null && cur.IsHiddenZone && scene == SceneManager.GetActiveScene().name) LoomaLevel.NumberOverride = cur.number;
            SceneManager.LoadScene(scene);
        }

        static void GoToMap()
        {
            LoomaApp.OpenUniverse = LoomaLayout.Current.universe;
            LoomaApp.OpenOnMap = true;
            LoadScene(LoomaApp.SceneName);
        }

        static bool MapAvailable => Application.CanStreamedLevelBeLoaded(LoomaApp.SceneName);

        /// <summary>Repère les personnages dont la mission vient de se terminer (après une découverte).</summary>
        public void CheckCharacters()
        {
            foreach (var c in LoomaMissions.All)
            {
                bool done = LoomaMissions.IsComplete(c);
                if (!_knownInit) { if (done) _knownComplete.Add(c.id); continue; }
                if (done && _knownComplete.Add(c.id)) { _newChars.Enqueue(c); K.ResetAge("newchar"); LoomaAudio.CharacterFound(); }
            }
            _knownInit = true;
        }

        static int RunScore => LoomaProgress.ComputeShards(LoomaDiscovery.Count, LoomaDiscovery.RareCount, LoomaDiscovery.Stars);

        static string FormatTime(float s) { int t = Mathf.FloorToInt(s); return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }

        void Reg(Rect r) => _register?.Invoke(r);

        // ------------------------------------------------------------------ Dessin

        public void OnGUI()
        {
            T.UpdateScale();
            if (!_knownInit) CheckCharacters();
            var safe = T.Safe;
            var e = Event.current;
            if (_levelStart < 0f) { _levelStart = Time.unscaledTime; _lastInput = Time.unscaledTime; }
            if (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.TouchDown) _lastInput = Time.unscaledTime;
            bool overlay = Paused || _newChars.Count > 0 || (CompleteShown && !CompleteDismissed && CardTimer <= 1.5f);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (_newChars.Count > 0) _newChars.Dequeue();
                else if (Paused || !HasModal) SetPaused(!Paused);
                e.Use();
            }
            if (overlay) Reg(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height)); // les gestes ne traversent pas une fenêtre

            float m = T.U(12f);
            float top = safe.y + T.U(8f), left = safe.x + m, right = safe.xMax - m;
            float bh = T.U(52f);

            // --- Haut gauche : retour à la carte
            float x = left;
            if (MapAvailable)
            {
                var br = new Rect(x, top, bh, bh); Reg(br);
                K.Tex(K.Grow(br, T.U(2f)), LoomaUITextures.Ring(1f, 128, 0.05f), T.A(T.Secondary, 0.9f));
                if (!overlay && K.IconButton(br, Icon.Back, "hud_map", false, K.Surface.GlassLite)) GoToMap();
                x += bh + T.U(8f);
            }
            // --- Haut droite : pause
            var pr = new Rect(right - bh, top, bh, bh); Reg(pr);
            if (!overlay && K.IconButton(pr, Icon.Pause, "hud_pause", false, K.Surface.GlassLite)) SetPaused(true);

            // --- Titre du niveau (centre haut), très léger
            var lay = LoomaLayout.Current;
            float tw = pr.x - x - T.U(8f);
            float ta = 1f - Mathf.Clamp01((Time.unscaledTime - _levelStart - TitleShow) / 0.8f);
            if (ta > 0.01f)
            {
                K.Text(new Rect(x, top + T.U(2f), tw, T.U(18f)), lay.UniverseName.ToUpperInvariant(), T.SizeCaption + 1f, K.Weight.SemiBold, T.A(T.Text, 0.75f * ta), TextAnchor.MiddleLeft, true);
                K.Text(new Rect(x, top + T.U(20f), tw, T.U(28f)), StripNumber(lay.Title), T.SizeTitle - 2f, K.Weight.Bold, T.A(T.Text, ta), TextAnchor.MiddleLeft, true);
            }

            // --- Ligne 2 : une seule pastille compacte = découvertes (touchable → liste) + score
            float y2 = top + bh + T.U(8f), ph = T.U(44f);
            string score = RunScore.ToString("N0");
            float isz = T.U(24f), barW = T.U(84f);
            float rareW = T.U(16f) * LoomaDiscovery.RareTotal;
            float scoreW = K.TextWidth(score, 17f, K.Weight.Bold);
            float dw = T.U(10f) + isz + T.U(8f) + barW + (rareW > 0f ? T.U(6f) + rareW : 0f) + T.U(14f) + T.U(1f) + T.U(12f) + isz + T.U(6f) + scoreW + T.U(14f);
            dw = Mathf.Min(dw, right - left);
            var dr = new Rect(left, y2, dw, ph); Reg(dr);
            float dp = 0f; bool tap = !overlay && K.ButtonLogic(dr, "hud_disc", out dp);
            if (tap) _tasksOpen = !_tasksOpen;
            var drr = K.Scale(dr, 1f - 0.03f * dp);
            K.Panel(drr, K.Surface.GlassLite, 22f, false);
            float cx = drr.x + T.U(10f);
            K.IconAt(new Rect(cx, drr.center.y - isz * 0.5f, isz, isz), Icon.Leaf, Color.Lerp(T.Primary, Color.white, 0.35f));
            cx += isz + T.U(8f);
            K.Text(new Rect(cx, drr.y + T.U(4f), barW, T.U(20f)), LoomaDiscovery.Count + "/" + LoomaDiscovery.Total, 15f, K.Weight.Bold, T.Text);
            K.Progress(new Rect(cx, drr.y + T.U(27f), barW, T.U(7f)), LoomaDiscovery.Total > 0 ? LoomaDiscovery.Count / (float)LoomaDiscovery.Total : 0f, "hud_bar");
            cx += barW;
            if (rareW > 0f)
            {
                cx += T.U(6f);
                foreach (var s2 in LoomaDiscovery.Rare)
                {
                    bool f = LoomaDiscovery.IsRareFound(s2.id);
                    K.IconAt(new Rect(cx, drr.center.y - T.U(7f), T.U(14f), T.U(14f)), Icon.Sparkle, f ? T.Accent : new Color(1f, 1f, 1f, 0.3f));
                    cx += T.U(16f);
                }
            }
            cx += T.U(14f);
            K.Tex(new Rect(cx, drr.y + T.U(10f), T.U(1f), drr.height - T.U(20f)), Texture2D.whiteTexture, T.A(T.Text, 0.18f));
            cx += T.U(1f) + T.U(12f);
            var gem = new Rect(cx, drr.center.y - isz * 0.5f, isz, isz);
            K.IconAt(gem, Icon.Shard, T.SecondaryLight);
            cx = gem.xMax + T.U(6f);
            K.Text(new Rect(cx, drr.y, drr.xMax - cx - T.U(8f), drr.height), score, 17f, K.Weight.Bold, T.Text);

            // --- Marée (Mangrove World)
            float y3 = y2 + ph + T.U(8f);
            if (LoomaTide.Active)
            {
                string tide = LoomaTide.Level01 > 0.66f ? LoomaLoc.Get("tide_high") : LoomaTide.Level01 < 0.33f ? LoomaLoc.Get("tide_low") : LoomaLoc.Get("tide_mid");
                float cw = K.ChipWidth(tide, T.U(26f));
                float ty = right - cw > dr.xMax + T.U(8f) ? y2 + (ph - T.U(26f)) * 0.5f : y3; // sur la même ligne si la place le permet
                K.Chip(new Rect(right - cw, ty, cw, T.U(26f)), tide, T.A(T.Background, 0.55f), T.Text);
            }

            if (_tasksOpen && !overlay && CardTimer <= 0f) DrawTasks(new Rect(left, y3, Mathf.Min(T.U(320f), right - left), 0f));

            if (!overlay) DrawHint();
            if (CardTimer > 0f) DrawDiscoveryCard();

            // Images par seconde (tests sur téléphone) : discret, masqué derrière les fenêtres
            if (!overlay && ShowFps) K.Text(new Rect(left, safe.yMax - T.U(20f), T.U(200f), T.U(16f)), Mathf.RoundToInt(Fps) + " fps · " + LoomaLoc.Get("prototype"), T.SizeCaption - 2f, K.Weight.Regular, T.A(T.TextMuted, 0.7f), TextAnchor.MiddleLeft, true);

            // --- Fenêtres
            if (CompleteShown && !CompleteDismissed && CardTimer <= 1.5f && _newChars.Count == 0) DrawVictory();
            else _victoryTime = -1f;
            if (_newChars.Count > 0) DrawNewCharacter(_newChars.Peek());
            else if (Paused) DrawPause();
        }

        static string StripNumber(string title)
        {
            int dash = title.IndexOf('—');
            return dash >= 0 ? title.Substring(0, dash).Trim() + "  ·  " + title.Substring(dash + 1).Trim() : title;
        }

        void DrawTasks(Rect r)
        {
            int rows = LoomaDiscovery.Total + LoomaDiscovery.RareTotal;
            float rh = T.U(32f);
            r.height = T.U(16f) + rows * rh;
            float a = K.EaseOutCubic(K.Appear("tasks", 0f, 0.2f));
            Reg(r);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.Glass, 16f);
            float y = r.y + T.U(8f);
            foreach (var s in LoomaDiscovery.All)
            {
                bool f = LoomaDiscovery.IsFound(s.id);
                var cb = new Rect(r.x + T.U(12f), y + T.U(6f), T.U(20f), T.U(20f));
                K.Tex(cb, LoomaUITextures.Disc(), f ? s.color : new Color(1f, 1f, 1f, 0.14f));
                if (f) K.IconAt(K.Scale(cb, 0.6f), Icon.Check, Color.white);
                K.Text(new Rect(r.x + T.U(42f), y, r.width - T.U(50f), rh), string.Format(LoomaLoc.Get("task_find"), LoomaLoc.Get(s.key)), T.SizeCaption + 1f, f ? K.Weight.SemiBold : K.Weight.Regular, f ? T.Text : T.TextMuted);
                y += rh;
            }
            foreach (var s in LoomaDiscovery.Rare)
            {
                bool f = LoomaDiscovery.IsRareFound(s.id);
                K.IconAt(new Rect(r.x + T.U(12f), y + T.U(6f), T.U(20f), T.U(20f)), Icon.Sparkle, f ? T.Accent : new Color(1f, 1f, 1f, 0.3f));
                K.Text(new Rect(r.x + T.U(42f), y, r.width - T.U(50f), rh), f ? LoomaLoc.Get(s.key) : LoomaLoc.Get("rare_unknown"), T.SizeCaption + 1f, K.Weight.Regular, f ? T.Accent : T.TextMuted);
                y += rh;
            }
            GUI.color = c;
        }

        // ------------------------------------------------------------------ Tutoriel du premier niveau (amélioration n° 41)
        // Stony 01, première partie : trois gestes guidés dans l'ordre (toucher l'eau, appui long, toucher un animal).
        // La carte reste affichée jusqu'au geste attendu ; « Passer » l'arrête. Une seule fois par appareil.

        public const string TutorialKey = "looma_tutorial_done";
        float _tutoDoneAt = -1f;

        bool TutorialActive => LoomaLayout.Current != null && LoomaLayout.Current.id == "stony_01" && PlayerPrefs.GetInt(TutorialKey, 0) == 0;

        static void FinishTutorial() { PlayerPrefs.SetInt(TutorialKey, 1); PlayerPrefs.Save(); }

        /// <summary>Colonne sans la bande de droite, où se tiennent les portraits des personnages qui aident (ils couvraient la fin des textes).</summary>
        static Rect FreeOfHelpers(Rect col)
        {
            col.xMax = Mathf.Min(col.xMax, T.Safe.xMax - T.U(94f));
            return col;
        }

        void DrawTutorial()
        {
            if (Time.unscaledTime - _levelStart < TitleShow * 0.6f) return; // après le titre du niveau
            int step = !LoomaGestures.UsedTap ? 0 : !LoomaGestures.UsedLong ? 1 : LoomaDiscovery.Count == 0 ? 2 : 3;
            if (step == 3 && _tutoDoneAt < 0f) { _tutoDoneAt = Time.unscaledTime; LoomaHaptics.Success(); }
            if (step == 3 && Time.unscaledTime - _tutoDoneAt > 2.8f) { FinishTutorial(); return; }
            string[] keys = { "tuto_tap", "tuto_long", "tuto_animal", "tuto_done" };
            Icon[] icons = { Icon.Drop, Icon.Sparkle, Icon.Leaf, Icon.Check };
            string text = LoomaLoc.Get(keys[step]);
            var col = T.Column();
            var area = FreeOfHelpers(col);
            float w = Mathf.Min(area.width, T.U(360f)), lineW = w - T.U(80f);
            float th = Mathf.Max(T.U(40f), K.TextHeight(text, T.SizeBody, K.Weight.SemiBold, lineW)), h = th + T.U(52f);
            float a = K.EaseOutCubic(Mathf.Clamp01((Time.unscaledTime - _levelStart - TitleShow * 0.6f) * 2.5f));
            var r = new Rect(area.center.x - w * 0.5f, T.Safe.yMax - T.U(182f) - h - (LoomaMoveControls.HintLift > 0f ? T.U(14f) : 0f) + (1f - a) * T.U(14f), w, h);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.Glass, 22f);
            float pulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 5f);
            var ir = new Rect(r.x + T.U(14f), r.y + T.U(16f), T.U(40f), T.U(40f));
            K.Tex(K.Scale(ir, 1.5f * pulse), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.35f));
            K.IconAt(K.Scale(ir, 0.6f * pulse), icons[step], step == 3 ? T.Accent : T.SecondaryLight);
            float tx = ir.xMax + T.U(12f), tw = r.xMax - tx - T.U(14f);
            if (step < 3) K.Text(new Rect(tx, r.y + T.U(8f), tw, T.U(16f)), (step + 1) + " / 3", T.SizeCaption - 1f, K.Weight.Bold, T.SecondaryLight);
            K.Text(new Rect(tx, r.y + T.U(24f), tw, th), text, T.SizeBody, K.Weight.SemiBold, T.Text, TextAnchor.MiddleLeft, false, true);
            // points d'avancement
            for (int i = 0; i < 3; i++)
            {
                float d = T.U(8f);
                K.Tex(new Rect(tx + i * T.U(14f), r.yMax - T.U(18f), d, d), LoomaUITextures.Disc(), i < step ? T.Accent : i == step ? T.SecondaryLight : new Color(1f, 1f, 1f, 0.2f));
            }
            if (step < 3)
            {
                var sk = new Rect(r.xMax - T.U(84f), r.yMax - T.U(30f), T.U(76f), T.U(26f));
                _register(K.Grow(sk, T.U(6f)));
                if (K.ButtonLogic(sk, "tuto_skip", out float p)) FinishTutorial();
                K.Text(sk, LoomaLoc.Get("tuto_skip"), T.SizeCaption, K.Weight.SemiBold, T.A(T.Text, 0.7f - 0.3f * p), TextAnchor.MiddleRight);
            }
            GUI.color = c;
        }

        void DrawHint()
        {
            if (LoomaDive.Active || LoomaDive.CameraUnderwater) { _hintTimer = 0f; return; } // sous l'eau, la plongée affiche sa propre aide au même endroit
            if (TutorialActive && !Paused) { DrawTutorial(); return; }
            var hints = new List<string>();
            bool immersive = LoomaImmersion.Instance != null && LoomaImmersion.Instance.On; // les gestes n'y font pas la même chose
            if (!LoomaGestures.UsedTap) hints.Add("hint_tap");
            if (!LoomaGestures.UsedLong) hints.Add("hint_long");
            if (!LoomaGestures.UsedDrag && !(immersive && Time.timeSinceLevelLoad < 15f)) hints.Add( // au début, la bulle près de la boussole le dit déjà
                immersive ? "hint_look" : "hint_drag");
            if (immersive && !LoomaGestures.UsedWalk) hints.Add("hint_walk");
            if (LoomaDiscovery.Count == 0) hints.Add("hint_animal");
            if (LoomaDiscovery.InLevel(SpeciesId.Salamander) && !LoomaDiscovery.IsFound(SpeciesId.Salamander)) hints.Add("hint_leaves"); // Stony 03 : la salamandre se cache
            if (!immersive && !LoomaGestures.UsedCamera && LoomaGestures.UsedTap) hints.Add("hint_camera");
            // Une seule astuce, seulement quand le joueur ne touche plus l'écran depuis HintIdle secondes
            // (et une fois au début du niveau). Elle s'efface dès qu'il touche l'écran.
            if (hints.Count == 0 || CardTimer > 0f || Paused) { _hintTimer = 0f; return; }
            float idle = Time.unscaledTime - _lastInput;
            bool start = Time.unscaledTime - _levelStart < 2f && Time.unscaledTime - _levelStart > 1.5f; // première astuce au début du niveau
            if (_hintTimer <= 0f)
            {
                if (!(start || idle > HintIdle)) return;
                _hintTimer = HintShow; _hintIndex++;
            }
            if (idle < 0.2f && HintShow - _hintTimer > 0.5f) _hintTimer = Mathf.Min(_hintTimer, 0.3f); // toucher l'écran efface l'astuce
            if (Event.current.type == EventType.Repaint) _hintTimer -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_hintTimer <= 0f) { _hintTimer = 0f; if (idle > HintIdle) _lastInput = Time.unscaledTime - HintIdle + 12f; return; } // pause de 12 s avant la suivante
            string key = hints[_hintIndex % hints.Count];
            string text = LoomaLoc.Get(key);
            float a = Mathf.Clamp01(Mathf.Min(_hintTimer, HintShow - _hintTimer) * 3f);
            var col = T.Column();
            var area = FreeOfHelpers(col);
            float w = Mathf.Min(area.width, K.TextWidth(text, T.SizeBody, K.Weight.SemiBold) + T.U(70f));
            float th = K.TextHeight(text, T.SizeBody, K.Weight.SemiBold, w - T.U(60f)), h = Mathf.Max(T.U(48f), th + T.U(18f)); // deux lignes si la place manque
            var r = new Rect(area.center.x - w * 0.5f, T.Safe.yMax - T.U(48f) - LoomaMoveControls.HintLift - h + (1f - a) * T.U(10f), w, h);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.GlassLite, 24f, false);
            Icon ic = key == "hint_animal" ? Icon.Leaf : key == "hint_camera" || key == "hint_look" || key == "hint_walk" ? Icon.Compass : Icon.Drop;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            K.IconAt(K.Scale(new Rect(r.x + T.U(14f), r.center.y - T.U(11f), T.U(22f), T.U(22f)), pulse), ic, T.SecondaryLight);
            K.Text(new Rect(r.x + T.U(46f), r.y, r.width - T.U(56f), r.height), text, T.SizeBody, K.Weight.SemiBold, T.Text, TextAnchor.MiddleLeft, false, true);
            GUI.color = c;
        }

        void DrawDiscoveryCard()
        {
            // Bandeau compact (une ligne, 3 s) sous la pastille du haut : il ne cache ni l'eau ni le centre de l'écran.
            // Le détail de l'espèce (fait, nom latin) reste dans le carnet.
            float a = Mathf.Clamp01(Mathf.Min(CardTimer, CardDuration - CardTimer) * 4f);
            bool rare = LoomaDiscovery.IsRareFound(Card.id);
            string label = LoomaLoc.Get(rare ? "rare_label" : "new_species");
            string name = LoomaLoc.Get(Card.key);
            var col = T.Column();
            float h = T.U(52f), d = T.U(34f);
            float w = Mathf.Min(col.width, Mathf.Max(K.TextWidth(name, T.SizeBody + 1f, K.Weight.Bold), K.TextWidth(label, T.SizeCaption - 1f, K.Weight.Bold)) + d + T.U(40f));
            float y = T.Safe.y + T.U(8f) + T.U(52f) + T.U(8f) + T.U(44f) + T.U(10f);
            var r = new Rect(col.center.x - w * 0.5f, y - (1f - K.EaseOutCubic(a)) * T.U(16f), w, h);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.Glass, 26f, false);
            var dr = new Rect(r.x + T.U(9f), r.center.y - d * 0.5f, d, d);
            K.Tex(dr, LoomaUITextures.Disc(), Card.color);
            K.IconAt(K.Scale(dr, 0.55f), rare ? Icon.Sparkle : Icon.Leaf, Color.white);
            float x = dr.xMax + T.U(10f), tw = r.xMax - x - T.U(14f);
            K.Text(new Rect(x, r.y + T.U(7f), tw, T.U(14f)), label.ToUpperInvariant(), T.SizeCaption - 2f, K.Weight.Bold, rare ? T.Accent : T.SecondaryLight);
            K.Text(new Rect(x, r.y + T.U(21f), tw, T.U(24f)), name, T.SizeBody + 1f, K.Weight.Bold, T.Text);
            GUI.color = c;
        }

        // ---- Pause

        void DrawPause()
        {
            float a = K.EaseOutCubic(K.Appear("pause", 0f, 0.25f));
            K.Dim(0.7f * a);
            var col = T.Column();
            float h = T.U(430f);
            var r = K.Scale(new Rect(col.x + T.U(8f), col.center.y - h * 0.5f, col.width - T.U(16f), h), 0.92f + 0.08f * a);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);
            K.Text(new Rect(r.x, r.y + T.U(18f), r.width, T.U(34f)), L("pause"), T.SizeTitle, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, r.y + T.U(50f), r.width, T.U(18f)), StripNumber(LoomaLayout.Current.Title), T.SizeCaption + 1f, K.Weight.SemiBold, T.SecondaryLight, TextAnchor.MiddleCenter);

            // résumé : temps, espèces, score
            float tw = (r.width - T.U(48f)) / 3f, ty = r.y + T.U(84f);
            Tile(new Rect(r.x + T.U(16f), ty, tw, T.U(62f)), Icon.Clock, FormatTime(Time.timeSinceLevelLoad), L("time"));
            Tile(new Rect(r.x + T.U(24f) + tw, ty, tw, T.U(62f)), Icon.Leaf, LoomaDiscovery.Count + "/" + LoomaDiscovery.Total, L("species"));
            Tile(new Rect(r.x + T.U(32f) + 2f * tw, ty, tw, T.U(62f)), Icon.Shard, RunScore.ToString("N0"), L("score"));

            float bw = r.width - T.U(32f), y = ty + T.U(82f);
            if (K.PrimaryButton(new Rect(r.x + T.U(16f), y, bw, T.U(58f)), L("resume"), Icon.Play, key: "p_resume")) SetPaused(false);
            y += T.U(70f);
            float hw = (bw - T.U(10f)) / 2f;
            if (K.GlassButton(new Rect(r.x + T.U(16f), y, hw, T.U(50f)), L("restart"), Icon.Replay, key: "p_restart")) LoadScene(SceneManager.GetActiveScene().name);
            if (MapAvailable && K.GlassButton(new Rect(r.x + T.U(26f) + hw, y, hw, T.U(50f)), L("map"), Icon.Worlds, key: "p_map")) GoToMap();
            y += T.U(62f);
            if (K.GlassButton(new Rect(r.x + T.U(16f), y, bw, T.U(46f)), L("language") + " : " + LoomaLoc.LangLabel, null, key: "p_lang")) LoomaLoc.Next();
            GUI.color = c;
        }

        static void Tile(Rect r, Icon icon, string value, string label)
        {
            K.Panel(r, K.Surface.GlassLite, 14f, false);
            K.IconAt(new Rect(r.center.x - T.U(9f), r.y + T.U(8f), T.U(18f), T.U(18f)), icon, T.SecondaryLight);
            K.Text(new Rect(r.x, r.y + T.U(26f), r.width, T.U(20f)), value, T.SizeBody, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, r.y + T.U(44f), r.width, T.U(14f)), label, T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
        }

        // ---- Personnage retrouvé (présentation)

        void DrawNewCharacter(LoomaMissions.Character c)
        {
            float t = K.Age("newchar");
            float a = K.EaseOutCubic(t / 0.35f);
            K.Dim(0.88f * a);
            Color acc = T.Secondary;
            if (!string.IsNullOrEmpty(c.accent_color)) ColorUtility.TryParseHtmlString(c.accent_color, out acc);
            var col = T.Column();
            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);

            // Titre doré avec ornement (pousse et filets)
            float ty = col.y + T.U(20f);
            float orn = T.U(26f);
            K.IconAt(new Rect(col.center.x - orn * 0.5f, ty, orn, orn), Icon.Sprout, T.Accent);
            float lw = col.width * 0.3f;
            K.Tex(new Rect(col.center.x - orn - lw, ty + orn * 0.7f, lw, T.U(1.5f)), Texture2D.whiteTexture, T.A(T.Accent, 0.6f));
            K.Tex(new Rect(col.center.x + orn, ty + orn * 0.7f, lw, T.U(1.5f)), Texture2D.whiteTexture, T.A(T.Accent, 0.6f));
            ty += orn + T.U(4f);
            K.Text(new Rect(col.x, ty + T.U(2f), col.width, T.U(44f)), L("new_char"), T.SizeTitle + 6f, K.Weight.Bold, T.A(T.Accent, 0.9f), TextAnchor.MiddleCenter);
            K.Text(new Rect(col.x, ty, col.width, T.U(44f)), L("new_char"), T.SizeTitle + 6f, K.Weight.Bold, T.Sun, TextAnchor.MiddleCenter, true);

            // Le personnage en pied (planche CHR officielle), sur un halo et un anneau de lumière
            var tex = Resources.Load<Texture2D>(c.portrait ?? "");
            float cardH = T.U(250f);
            float top = ty + T.U(56f), bottom = col.yMax - cardH - T.U(20f);
            float ph = bottom - top, pw = tex != null ? ph * tex.width / (float)tex.height : ph * 0.35f;
            var center = new Vector2(col.center.x, top + ph * 0.42f);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 10f, center);
            float rs = T.U(560f) * K.EaseOutBack(Mathf.Clamp01(t / 0.6f));
            K.Tex(new Rect(center.x - rs * 0.5f, center.y - rs * 0.5f, rs, rs), LoomaUITextures.Rays(), T.A(T.Sun, 0.5f * a));
            GUI.matrix = m;
            K.Burst(center, t - 0.15f, 30, 190f);
            float rise = (1f - K.EaseOutBack(Mathf.Clamp01((t - 0.1f) / 0.55f))) * T.U(50f);
            var pr = new Rect(center.x - pw * 0.5f, top + rise, pw, ph);
            // anneaux au sol
            float feet = pr.yMax - ph * 0.02f;
            for (int i = 0; i < 3; i++)
            {
                float k2 = Mathf.Repeat(Time.unscaledTime * 0.4f + i / 3f, 1f);
                float rw = Mathf.Lerp(pw * 0.9f, pw * 1.9f, k2), rh = rw * 0.2f;
                K.Tex(new Rect(center.x - rw * 0.5f, feet - rh * 0.5f, rw, rh), LoomaUITextures.Ring(1f, 128, 0.04f), T.A(T.SecondaryLight, 0.7f * (1f - k2)));
            }
            K.Tex(new Rect(center.x - pw * 0.7f, feet - pw * 0.12f, pw * 1.4f, pw * 0.24f), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.45f));
            K.Tex(K.Scale(pr, 1.1f), LoomaUITextures.SoftDot(), T.A(acc, 0.25f));
            LoomaCharacterView.Draw(pr, c, tex, "newchar" + c.id, true);

            // Carte : nom, phrase, pouvoir ; bouton « Génial ! » à cheval sur le bord bas
            var card = new Rect(col.x, col.yMax - cardH - T.U(14f), col.width, cardH - T.U(14f));
            K.Glow(card, T.A(T.Secondary, 0.25f), T.Radius + 4f, 14f);
            K.Panel(card, K.Surface.Glass, T.Radius + 4f);
            float y = card.y + T.U(12f);
            float nsz = T.SizeDisplay - 10f;
            K.Text(new Rect(card.x, y, card.width, T.U(48f)), c.name, nsz, K.Weight.Bold, Color.Lerp(Color.white, T.Sun, 0.4f), TextAnchor.MiddleCenter, true);
            float nw = K.TextWidth(c.name, nsz, K.Weight.Bold);
            K.IconAt(new Rect(card.center.x + nw * 0.5f + T.U(2f), y + T.U(2f), T.U(20f), T.U(20f)), Icon.Sprout, T.Accent);
            y += T.U(50f);
            K.Text(new Rect(card.x + T.U(14f), y, card.width - T.U(28f), T.U(36f)), string.Format(L("joins"), c.name), T.SizeBody, K.Weight.Regular, T.A(T.Text, 0.8f), TextAnchor.UpperCenter, false, true);
            y += T.U(38f);
            if (c.helper_power != null)
            {
                var pb = new Rect(card.x + T.U(16f), y, card.width - T.U(32f), T.U(76f));
                K.Panel(pb, K.Surface.GlassLite, 14f, false);
                var sp = new Rect(pb.x + T.U(14f), pb.center.y - T.U(18f), T.U(36f), T.U(36f));
                K.Tex(K.Scale(sp, 1.6f), LoomaUITextures.SoftDot(), T.A(T.Accent, 0.35f));
                K.IconAt(sp, Icon.Sparkle, T.Accent);
                float px = sp.xMax + T.U(12f), pw2 = pb.xMax - px - T.U(10f);
                string lab = L("power") + " : ";
                float lw2 = K.TextWidth(lab, T.SizeBody, K.Weight.SemiBold);
                K.Text(new Rect(px, pb.y + T.U(8f), lw2 + T.U(2f), T.U(22f)), lab, T.SizeBody, K.Weight.SemiBold, Color.Lerp(T.Primary, Color.white, 0.4f));
                K.Text(new Rect(px + lw2, pb.y + T.U(8f), pw2 - lw2, T.U(22f)), LoomaMissions.PowerName(c), T.SizeBody, K.Weight.Bold, T.Accent);
                K.Text(new Rect(px, pb.y + T.U(30f), pw2, T.U(42f)), LoomaMissions.PowerEffect(c), T.SizeCaption + 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperLeft, false, true);
            }
            float bw = Mathf.Min(card.width * 0.6f, T.U(240f)), bh = T.U(56f);
            var br = new Rect(card.center.x - bw * 0.5f, card.yMax - bh * 0.5f, bw, bh);
            if (t > 0.6f)
            {
                int prad = K.Rad(bh * 0.5f / T.K + 3f);
                K.Slice(K.Grow(br, T.U(3f)), LoomaUITextures.Panel(prad, T.Sun, Color.Lerp(T.Accent, T.Sun, 0.3f), Color.clear, 0f, 0f), prad + 2);
                if (K.PrimaryButton(br, L("great"), null, key: "nc_ok")) { _newChars.Dequeue(); K.ResetAge("newchar"); }
            }
            GUI.color = gc;
        }

        // ---- Victoire

        void DrawVictory()
        {
            if (_victoryTime < 0f)
            {
                _victoryTime = Time.unscaledTime;
                K.ResetAgesWithPrefix("vic");
            }
            float t = Time.unscaledTime - _victoryTime;
            float a = K.EaseOutCubic(t / 0.35f);
            K.Dim(0.45f * a);
            var col = T.Column();
            string next = LoomaLayout.Current.nextScene;
            bool hasNext = !string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next);
            int stars = LoomaDiscovery.Stars;

            // Carte centrale (le bouton principal chevauche son bord bas, les boutons ronds sont dessous).
            // hauteur calée sur le contenu (étoiles, titre, score, record, tuiles, moitié du bouton) : pas de vide
            float h = T.U(392f);
            // sous la carte : moitié du bouton principal, boutons ronds et leurs libellés
            float below = T.U(31f) + T.U(26f) + T.U(60f) + T.U(44f);
            float cy = Mathf.Min(col.y + col.height * 0.22f, col.yMax - below - h);
            cy = Mathf.Max(cy, col.y + T.U(74f)); // place pour les grandes étoiles au-dessus
            var r = new Rect(col.x + T.U(4f), cy, col.width - T.U(8f), h);
            r = K.Scale(r, 0.92f + 0.08f * K.EaseOutBack(Mathf.Clamp01(t / 0.45f)));
            var center = new Vector2(r.center.x, r.y);

            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 10f, center);
            float rs = T.U(620f);
            K.Tex(new Rect(center.x - rs * 0.5f, center.y - rs * 0.5f, rs, rs), LoomaUITextures.Rays(), T.A(T.Sun, 0.45f * a));
            GUI.matrix = m;

            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);

            // trois grandes étoiles qui chevauchent le haut de la carte, une à une
            var sr = new Rect(r.center.x - T.U(160f), r.y - T.U(70f), T.U(320f), T.U(120f));
            K.Stars(sr, stars, 3, "vic_stars", 0.28f, true);
            K.Burst(center + new Vector2(0f, -T.U(10f)), t - 0.3f, 32, 210f);

            float y = sr.yMax + T.U(8f);
            // « Bravo ! » doré (dégradé simulé : ombre ambrée + texte soleil)
            K.Text(new Rect(r.x, y + T.U(2f), r.width, T.U(52f)), LoomaLoc.Get("complete_title"), T.SizeTitle + 18f, K.Weight.Bold, T.A(T.Accent, 0.9f), TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, y, r.width, T.U(52f)), LoomaLoc.Get("complete_title"), T.SizeTitle + 18f, K.Weight.Bold, T.Sun, TextAnchor.MiddleCenter, true);
            y += T.U(54f);
            K.Text(new Rect(r.x + T.U(20f), y, r.width - T.U(40f), T.U(40f)), LoomaLayout.Current.CompleteText, T.SizeBody, K.Weight.Regular, T.A(T.Text, 0.8f), TextAnchor.UpperCenter, false, true);
            y += T.U(44f);

            // SCORE avec filets décoratifs
            float lw = r.width * 0.26f;
            K.Text(new Rect(r.x, y, r.width, T.U(18f)), L("score").ToUpperInvariant(), T.SizeBody - 1f, K.Weight.SemiBold, T.TextMuted, TextAnchor.MiddleCenter);
            for (int side = -1; side <= 1; side += 2)
            {
                float lx = side < 0 ? r.center.x - T.U(40f) - lw : r.center.x + T.U(40f);
                var lr = new Rect(lx, y + T.U(8f), lw, T.U(2f));
                K.Tex(lr, Texture2D.whiteTexture, T.A(T.Secondary, 0.35f));
                float dd = T.U(7f);
                K.Tex(new Rect(side < 0 ? lr.xMax - dd * 0.5f : lr.x - dd * 0.5f, lr.center.y - dd * 0.5f, dd, dd), LoomaUITextures.Disc(), T.Secondary);
            }
            y += T.U(20f);
            int score = RunScore;
            int best = LoomaProgress.BestShards(LoomaLayout.Current.universe, LoomaLayout.Current.number);
            int shown = K.CountUp("vic_score", score, 1.0f, 0.5f);
            string ss = shown.ToString("N0");
            float scoreSize = T.SizeDisplay;
            float sw = K.TextWidth(ss, scoreSize, K.Weight.Bold), troph = T.U(40f);
            float sx = r.center.x - (sw + troph + T.U(10f)) * 0.5f;
            K.Text(new Rect(sx, y, sw + T.U(4f), T.U(60f)), ss, scoreSize, K.Weight.Bold, T.Sun, TextAnchor.MiddleLeft, true);
            K.IconAt(new Rect(sx + sw + T.U(10f), y + T.U(10f), troph, troph), Icon.Trophy, T.Accent);
            y += T.U(64f);
            if (LoomaLevel.ShardsGainedThisRun > 0 && score >= best && K.Age("vic_score") > 1.5f)
            {
                float cw = K.ChipWidth(L("record"), T.U(28f), true) + T.U(10f);
                float pop = K.EaseOutBack(Mathf.Clamp01((K.Age("vic_score") - 1.5f) / 0.3f));
                var cr = K.Scale(new Rect(r.center.x - cw * 0.5f, y, cw, T.U(28f)), pop);
                K.Glow(cr, T.A(T.Accent, 0.3f), 14f, 8f);
                K.Chip(cr, L("record"), new Color(0.45f, 0.36f, 0.12f, 0.9f), T.Sun, Icon.Trophy);
            }
            y += T.U(42f);

            // récompenses : icône à gauche, valeur et libellé à droite
            float tw = (r.width - T.U(44f)) / 3f;
            float tA = K.EaseOutBack(Mathf.Clamp01((t - 1.2f) / 0.35f));
            RewardTile(K.Scale(new Rect(r.x + T.U(14f), y, tw, T.U(60f)), tA), Icon.Shard, "+" + K.CountUp("vic_gain", LoomaLevel.ShardsGainedThisRun, 0.8f, 1.2f), L("shards"));
            RewardTile(K.Scale(new Rect(r.x + T.U(22f) + tw, y, tw, T.U(60f)), tA), Icon.Leaf, LoomaDiscovery.Count + "/" + LoomaDiscovery.Total, L("species").ToLowerInvariant());
            RewardTile(K.Scale(new Rect(r.x + T.U(30f) + 2f * tw, y, tw, T.U(60f)), tA), Icon.Clock, FormatTime(Time.timeSinceLevelLoad), L("time").ToLowerInvariant());

            // bouton principal à cheval sur le bas de la carte
            float bw = Mathf.Min(r.width * 0.72f, T.U(280f)), bh = T.U(62f);
            var nb = new Rect(r.center.x - bw * 0.5f, r.yMax - bh * 0.5f, bw, bh);
            int prad = K.Rad(bh * 0.5f / T.K + 3f);
            K.Slice(K.Grow(nb, T.U(3f)), LoomaUITextures.Panel(prad, T.Sun, Color.Lerp(T.Accent, T.Sun, 0.3f), Color.clear, 0f, 0f), prad + 2);
            if (hasNext) { if (K.PrimaryButton(nb, LoomaLoc.Get("next_level"), Icon.Next, key: "v_next")) LoadScene(next); }
            else if (MapAvailable) { if (K.PrimaryButton(nb, L("map"), Icon.Worlds, key: "v_next")) GoToMap(); }

            // trois boutons ronds sous la carte
            float rd = T.U(60f), rg = T.U(26f), rx = r.center.x - (3f * rd + 2f * rg) * 0.5f, ry = nb.yMax + T.U(26f);
            if (K.IconButton(new Rect(rx, ry, rd, rd), Icon.Replay, "v_replay")) LoadScene(SceneManager.GetActiveScene().name);
            if (K.IconButton(new Rect(rx + rd + rg, ry, rd, rd), Icon.Leaf, "v_explore")) CompleteDismissed = true;
            bool map = MapAvailable;
            if (map && K.IconButton(new Rect(rx + 2f * (rd + rg), ry, rd, rd), Icon.Worlds, "v_map")) GoToMap();
            float lyy = ry + rd + T.U(4f);
            K.Text(new Rect(rx - T.U(10f), lyy, rd + T.U(20f), T.U(36f)), LoomaLoc.Get("replay"), T.SizeCaption + 1f, K.Weight.Regular, T.Text, TextAnchor.UpperCenter, true, true);
            K.Text(new Rect(rx + rd + rg - T.U(16f), lyy, rd + T.U(32f), T.U(36f)), LoomaLoc.Get("continue"), T.SizeCaption + 1f, K.Weight.Regular, T.Text, TextAnchor.UpperCenter, true, true);
            if (map) K.Text(new Rect(rx + 2f * (rd + rg) - T.U(10f), lyy, rd + T.U(20f), T.U(36f)), L("map_short"), T.SizeCaption + 1f, K.Weight.Regular, T.Text, TextAnchor.UpperCenter, true, true);
            GUI.color = gc;
        }

        static void RewardTile(Rect r, Icon icon, string value, string label)
        {
            if (r.width < 4f) return;
            K.Panel(r, K.Surface.GlassLite, 14f, false);
            float isz = T.U(28f);
            var ir = new Rect(r.x + T.U(10f), r.center.y - isz * 0.5f, isz, isz);
            if (icon == Icon.Shard) K.Tex(K.Scale(ir, 1.5f), LoomaUITextures.SoftDot(), T.A(T.Secondary, 0.35f));
            K.IconAt(ir, icon, icon == Icon.Shard ? T.SecondaryLight : icon == Icon.Leaf ? Color.Lerp(T.Primary, Color.white, 0.4f) : T.Sun);
            float tx = ir.xMax + T.U(6f), tw = r.xMax - tx - T.U(4f);
            K.Text(new Rect(tx, r.y + T.U(9f), tw, T.U(22f)), value, T.SizeBody + 1f, K.Weight.Bold, T.Text);
            K.Text(new Rect(tx, r.y + T.U(31f), tw, T.U(16f)), label, T.SizeCaption, K.Weight.Regular, T.TextMuted);
        }
    }
}
