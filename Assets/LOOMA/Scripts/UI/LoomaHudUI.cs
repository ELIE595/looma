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
            float bh = T.U(44f);

            // --- Haut gauche : retour à la carte
            float x = left;
            if (MapAvailable)
            {
                var br = new Rect(x, top, bh, bh); Reg(br);
                if (!overlay && K.IconButton(br, Icon.Back, "hud_map", false, K.Surface.GlassLite)) GoToMap();
                x += bh + T.U(8f);
            }
            // --- Haut droite : pause
            var pr = new Rect(right - bh, top, bh, bh); Reg(pr);
            if (!overlay && K.IconButton(pr, Icon.Pause, "hud_pause", false, K.Surface.GlassLite)) SetPaused(true);

            // --- Titre du niveau (centre haut), très léger
            var lay = LoomaLayout.Current;
            float tw = pr.x - x - T.U(8f);
            K.Text(new Rect(x, top - T.U(1f), tw, T.U(18f)), lay.UniverseName.ToUpperInvariant(), T.SizeCaption - 1f, K.Weight.Bold, T.SecondaryLight, TextAnchor.MiddleLeft, true);
            K.Text(new Rect(x, top + T.U(15f), tw, T.U(24f)), StripNumber(lay.Title), T.SizeHeading - 1f, K.Weight.Bold, T.Text, TextAnchor.MiddleLeft, true);

            // --- Ligne 2 : découvertes (touchable → liste) + score
            float y2 = top + bh + T.U(10f);
            float dw = Mathf.Min(T.U(220f), (right - left) * 0.6f), ph = T.U(40f);
            var dr = new Rect(left, y2, dw, ph); Reg(dr);
            float dp = 0f; bool tap = !overlay && K.ButtonLogic(dr, "hud_disc", out dp);
            if (tap) _tasksOpen = !_tasksOpen;
            var drr = K.Scale(dr, 1f - 0.03f * dp);
            K.Panel(drr, K.Surface.GlassLite, ph * 0.5f / T.K, false);
            float isz = T.U(20f);
            K.IconAt(new Rect(drr.x + T.U(12f), drr.center.y - isz * 0.5f, isz, isz), Icon.Leaf, T.SecondaryLight);
            string cnt = LoomaDiscovery.Count + "/" + LoomaDiscovery.Total;
            K.Text(new Rect(drr.x + T.U(38f), drr.y, T.U(50f), drr.height), cnt, 16f, K.Weight.Bold, T.Text);
            var bar = new Rect(drr.x + T.U(88f), drr.center.y - T.U(3f), drr.width - T.U(88f) - T.U(16f) - (LoomaDiscovery.RareTotal > 0 ? T.U(20f) * LoomaDiscovery.RareTotal : 0f), T.U(6f));
            if (bar.width > T.U(20f)) K.Progress(bar, LoomaDiscovery.Total > 0 ? LoomaDiscovery.Count / (float)LoomaDiscovery.Total : 0f, "hud_bar");
            float sx = drr.xMax - T.U(12f) - T.U(20f) * LoomaDiscovery.RareTotal;
            foreach (var s in LoomaDiscovery.Rare)
            {
                bool f = LoomaDiscovery.IsRareFound(s.id);
                K.IconAt(new Rect(sx, drr.center.y - T.U(8f), T.U(16f), T.U(16f)), Icon.Sparkle, f ? T.Accent : new Color(1f, 1f, 1f, 0.3f));
                sx += T.U(20f);
            }
            string score = RunScore.ToString("N0");
            float sw = Mathf.Max(T.U(80f), K.TextWidth(score, 16f, K.Weight.Bold) + T.U(50f));
            var scr = new Rect(right - sw, y2, sw, ph); Reg(scr);
            K.Pill(scr, Icon.Shard, T.SecondaryLight, score, K.Surface.GlassLite);

            // --- Marée (Mangrove World)
            float y3 = y2 + ph + T.U(8f);
            if (LoomaTide.Active)
            {
                string tide = LoomaTide.Level01 > 0.66f ? LoomaLoc.Get("tide_high") : LoomaTide.Level01 < 0.33f ? LoomaLoc.Get("tide_low") : LoomaLoc.Get("tide_mid");
                float cw = K.ChipWidth(tide, T.U(26f));
                K.Chip(new Rect(right - cw, y3, cw, T.U(26f)), tide, T.A(T.Background, 0.55f), T.Text);
            }

            if (_tasksOpen && !overlay && CardTimer <= 0f) DrawTasks(new Rect(left, y3, Mathf.Min(T.U(320f), right - left), 0f));

            DrawHint();
            if (CardTimer > 0f) DrawDiscoveryCard();

            // Images par seconde (tests sur téléphone) : discret
            K.Text(new Rect(left, safe.yMax - T.U(20f), T.U(200f), T.U(16f)), Mathf.RoundToInt(Fps) + " fps · " + LoomaLoc.Get("prototype"), T.SizeCaption - 2f, K.Weight.Regular, T.A(T.TextMuted, 0.7f), TextAnchor.MiddleLeft, true);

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

        void DrawHint()
        {
            var hints = new List<string>();
            if (!LoomaGestures.UsedTap) hints.Add("hint_tap");
            if (!LoomaGestures.UsedLong) hints.Add("hint_long");
            if (!LoomaGestures.UsedDrag) hints.Add("hint_drag");
            if (LoomaDiscovery.Count == 0) hints.Add("hint_animal");
            if (!LoomaGestures.UsedCamera && LoomaGestures.UsedTap) hints.Add("hint_camera");
            _hintTimer -= Event.current.type == EventType.Repaint ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 0f;
            if (hints.Count == 0 || CardTimer > 0f || Paused) return;
            if (_hintTimer <= 0f) { _hintTimer = 4.5f; _hintIndex++; }
            string key = hints[_hintIndex % hints.Count];
            string text = LoomaLoc.Get(key);
            float a = Mathf.Clamp01(Mathf.Min(_hintTimer, 4.5f - _hintTimer) * 2.5f);
            var col = T.Column();
            float w = Mathf.Min(col.width, K.TextWidth(text, T.SizeBody, K.Weight.SemiBold) + T.U(70f));
            var r = new Rect(col.center.x - w * 0.5f, T.Safe.yMax - T.U(96f) + (1f - a) * T.U(10f), w, T.U(48f));
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Panel(r, K.Surface.GlassLite, 24f, false);
            Icon ic = key == "hint_animal" ? Icon.Leaf : key == "hint_camera" ? Icon.Worlds : Icon.Sparkle;
            float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            K.IconAt(K.Scale(new Rect(r.x + T.U(14f), r.center.y - T.U(11f), T.U(22f), T.U(22f)), pulse), ic, T.SecondaryLight);
            K.Text(new Rect(r.x + T.U(46f), r.y, r.width - T.U(56f), r.height), text, T.SizeBody, K.Weight.SemiBold, T.Text);
            GUI.color = c;
        }

        void DrawDiscoveryCard()
        {
            float a = Mathf.Clamp01(Mathf.Min(CardTimer, 5.5f - CardTimer) * 3f);
            var col = T.Column();
            float h = T.U(150f);
            var r = new Rect(col.x, T.Safe.y + T.U(116f) - (1f - K.EaseOutCubic(a)) * T.U(40f), col.width, h); // sous le HUD, loin des pouvoirs et de l'eau centrale
            Reg(r);
            var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, c.a * a);
            K.Glow(r, T.A(Card.color, 0.35f), T.Radius, 16f);
            K.Panel(r, K.Surface.Glass, T.Radius);
            float d = T.U(70f);
            var dr = new Rect(r.x + T.U(16f), r.y + T.U(16f), d, d);
            K.Tex(K.Scale(dr, 1.5f), LoomaUITextures.SoftDot(), T.A(Card.color, 0.5f));
            K.Tex(dr, LoomaUITextures.Disc(), Card.color);
            K.IconAt(K.Scale(dr, 0.5f), LoomaDiscovery.IsRareFound(Card.id) ? Icon.Sparkle : Icon.Leaf, Color.white);
            float x = dr.xMax + T.U(14f), w = r.xMax - x - T.U(14f);
            bool rare = LoomaDiscovery.IsRareFound(Card.id);
            K.Text(new Rect(x, r.y + T.U(14f), w, T.U(16f)), LoomaLoc.Get(rare ? "rare_label" : "new_species").ToUpperInvariant(), T.SizeCaption - 1f, K.Weight.Bold, rare ? T.Accent : T.SecondaryLight);
            K.Text(new Rect(x, r.y + T.U(30f), w, T.U(28f)), LoomaLoc.Get(Card.key), T.SizeHeading + 2f, K.Weight.Bold, T.Text);
            K.Text(new Rect(x, r.y + T.U(56f), w, T.U(18f)), Card.latin, T.SizeCaption, K.Weight.Regular, T.TextMuted);
            K.Text(new Rect(r.x + T.U(16f), dr.yMax + T.U(8f), r.width - T.U(32f), r.yMax - dr.yMax - T.U(14f)), LoomaLoc.Get(Card.key + "_fact"), T.SizeCaption + 1f, K.Weight.Regular, T.Text, TextAnchor.UpperLeft, false, true);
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
            K.Dim(0.82f * a);
            Color acc = T.Secondary;
            if (!string.IsNullOrEmpty(c.accent_color)) ColorUtility.TryParseHtmlString(c.accent_color, out acc);
            var col = T.Column();
            var center = new Vector2(col.center.x, col.y + col.height * 0.36f);
            // rayons et gerbe
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 12f, center);
            float rs = T.U(520f) * K.EaseOutBack(Mathf.Clamp01(t / 0.6f));
            K.Tex(new Rect(center.x - rs * 0.5f, center.y - rs * 0.5f, rs, rs), LoomaUITextures.Rays(), T.A(acc, 0.45f * a));
            GUI.matrix = m;
            K.Burst(center, t - 0.15f, 30, 190f);

            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
            K.Text(new Rect(col.x, col.y + T.U(16f), col.width, T.U(36f)), L("new_char"), T.SizeTitle + 2f, K.Weight.Bold, T.Sun, TextAnchor.MiddleCenter, true);
            // portrait en pied qui monte
            var tex = Resources.Load<Texture2D>(c.portrait ?? "");
            float ph = col.height * 0.5f, pw = tex != null ? ph * tex.width / (float)tex.height : ph * 0.35f;
            float rise = (1f - K.EaseOutBack(Mathf.Clamp01((t - 0.1f) / 0.55f))) * T.U(60f);
            var pr = new Rect(center.x - pw * 0.5f, center.y - ph * 0.5f + rise, pw, ph);
            K.Tex(K.Scale(pr, 1.25f), LoomaUITextures.SoftDot(), T.A(acc, 0.45f));
            if (tex != null) K.Tex(pr, tex, Color.white, ScaleMode.ScaleToFit);

            var card = new Rect(col.x, pr.yMax + T.U(10f), col.width, col.yMax - pr.yMax - T.U(10f));
            K.Panel(card, K.Surface.Glass, T.Radius + 4f);
            float y = card.y + T.U(14f);
            K.Text(new Rect(card.x, y, card.width, T.U(34f)), c.name, T.SizeTitle + 4f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            y += T.U(36f);
            K.Text(new Rect(card.x + T.U(16f), y, card.width - T.U(32f), T.U(40f)), string.Format(L("joins"), c.name), T.SizeBody - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperCenter, false, true);
            y += T.U(44f);
            if (c.helper_power != null)
            {
                var pb = new Rect(card.x + T.U(16f), y, card.width - T.U(32f), T.U(62f));
                int rp = T.Px(14f);
                K.Slice(pb, LoomaUITextures.Panel(rp, T.A(acc, 0.25f), T.A(acc, 0.08f), T.A(acc, 0.6f), 1.2f * T.K, 0f), rp + 2);
                K.IconAt(new Rect(pb.x + T.U(12f), pb.y + T.U(10f), T.U(16f), T.U(16f)), Icon.Sparkle, T.Accent);
                K.Text(new Rect(pb.x + T.U(34f), pb.y + T.U(8f), pb.width, T.U(20f)), L("power") + " : " + c.helper_power.name, T.SizeBody, K.Weight.Bold, T.Text);
                K.Text(new Rect(pb.x + T.U(12f), pb.y + T.U(30f), pb.width - T.U(24f), T.U(30f)), c.helper_power.effect, T.SizeCaption, K.Weight.Regular, T.TextMuted, TextAnchor.UpperLeft, false, true);
            }
            var br = new Rect(card.x + T.U(16f), card.yMax - T.U(66f), card.width - T.U(32f), T.U(52f));
            if (t > 0.6f && K.PrimaryButton(br, L("great"), Icon.Check, key: "nc_ok")) { _newChars.Dequeue(); K.ResetAge("newchar"); }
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
            K.Dim(0.72f * a);
            var col = T.Column();
            string next = LoomaLayout.Current.nextScene;
            bool hasNext = !string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next);
            int stars = LoomaDiscovery.Stars;
            float h = Mathf.Min(T.U(560f), col.height - T.U(20f));
            var r = new Rect(col.x + T.U(4f), col.center.y - h * 0.5f + T.U(20f), col.width - T.U(8f), h);
            r = K.Scale(r, 0.9f + 0.1f * K.EaseOutBack(Mathf.Clamp01(t / 0.45f)));

            // rayons tournants + gerbe de particules derrière les étoiles
            var center = new Vector2(r.center.x, r.y + T.U(70f));
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Time.unscaledTime * 10f, center);
            float rs = T.U(560f);
            K.Tex(new Rect(center.x - rs * 0.5f, center.y - rs * 0.5f, rs, rs), LoomaUITextures.Rays(), T.A(T.Sun, 0.35f * a));
            GUI.matrix = m;

            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
            K.Glow(r, T.A(T.Secondary, 0.3f), T.Radius + 4f, 22f);
            K.Panel(r, K.Surface.Glass, T.Radius + 4f);

            // étoiles qui éclatent une à une
            var sr = new Rect(r.center.x - T.U(130f), r.y - T.U(40f), T.U(260f), T.U(96f));
            K.Stars(sr, stars, 3, "vic_stars", 0.28f, true);
            K.Burst(center + new Vector2(0f, -T.U(30f)), t - 0.3f, 32, 200f);

            float y = sr.yMax + T.U(6f);
            K.Text(new Rect(r.x, y, r.width, T.U(38f)), LoomaLoc.Get("complete_title"), T.SizeTitle + 6f, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter, true);
            y += T.U(38f);
            K.Text(new Rect(r.x + T.U(20f), y, r.width - T.U(40f), T.U(40f)), LoomaLayout.Current.CompleteText, T.SizeBody - 1f, K.Weight.Regular, T.TextMuted, TextAnchor.UpperCenter, false, true);
            y += T.U(46f);

            // score qui défile + record
            int score = RunScore;
            int best = LoomaProgress.BestShards(LoomaLayout.Current.universe, LoomaLayout.Current.number);
            int shown = K.CountUp("vic_score", score, 1.0f, 0.5f);
            K.Text(new Rect(r.x, y, r.width, T.U(16f)), L("score").ToUpperInvariant(), T.SizeCaption - 1f, K.Weight.Bold, T.SecondaryLight, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, y + T.U(14f), r.width, T.U(48f)), shown.ToString("N0"), T.SizeDisplay - 8f, K.Weight.Bold, T.Sun, TextAnchor.MiddleCenter, true);
            y += T.U(64f);
            if (LoomaLevel.ShardsGainedThisRun > 0 && score >= best && K.Age("vic_score") > 1.5f)
            {
                float cw = K.ChipWidth(L("record"), T.U(24f), true);
                float pop = K.EaseOutBack(Mathf.Clamp01((K.Age("vic_score") - 1.5f) / 0.3f));
                K.Chip(K.Scale(new Rect(r.center.x - cw * 0.5f, y - T.U(4f), cw, T.U(24f)), pop), L("record"), T.Accent, T.TextDark, Icon.Trophy);
            }
            y += T.U(28f);

            // récompenses
            float tw = (r.width - T.U(42f)) / 3f;
            float tA = K.EaseOutBack(Mathf.Clamp01((t - 1.2f) / 0.35f));
            RewardTile(K.Scale(new Rect(r.x + T.U(16f), y, tw, T.U(64f)), tA), Icon.Shard, "+" + K.CountUp("vic_gain", LoomaLevel.ShardsGainedThisRun, 0.8f, 1.2f), L("shards"));
            RewardTile(K.Scale(new Rect(r.x + T.U(21f) + tw, y, tw, T.U(64f)), tA), Icon.Leaf, LoomaDiscovery.Count + "/" + LoomaDiscovery.Total, L("species"));
            RewardTile(K.Scale(new Rect(r.x + T.U(26f) + 2f * tw, y, tw, T.U(64f)), tA), Icon.Clock, FormatTime(Time.timeSinceLevelLoad), L("time"));
            y += T.U(74f);
            if (stars < 3) { K.Text(new Rect(r.x + T.U(16f), y, r.width - T.U(32f), T.U(32f)), LoomaLoc.Get("stars_hint"), T.SizeCaption, K.Weight.Regular, T.TextMuted, TextAnchor.UpperCenter, false, true); }

            // boutons
            float bw = r.width - T.U(32f);
            float by = r.yMax - T.U(16f) - T.U(50f);
            float hw = (bw - T.U(20f)) / 3f;
            if (K.GlassButton(new Rect(r.x + T.U(16f), by, hw, T.U(50f)), "", Icon.Replay, key: "v_replay")) LoadScene(SceneManager.GetActiveScene().name);
            if (K.GlassButton(new Rect(r.x + T.U(26f) + hw, by, hw, T.U(50f)), "", Icon.Leaf, key: "v_explore")) CompleteDismissed = true;
            if (MapAvailable && K.GlassButton(new Rect(r.x + T.U(36f) + 2f * hw, by, hw, T.U(50f)), "", Icon.Home, key: "v_map")) GoToMap();
            K.Text(new Rect(r.x + T.U(16f), by + T.U(50f), hw, T.U(14f)), LoomaLoc.Get("replay"), T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x + T.U(26f) + hw, by + T.U(50f), hw, T.U(14f)), LoomaLoc.Get("continue"), T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            if (MapAvailable) K.Text(new Rect(r.x + T.U(36f) + 2f * hw, by + T.U(50f), hw, T.U(14f)), L("map"), T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
            by -= T.U(70f);
            if (hasNext)
            {
                if (K.PrimaryButton(new Rect(r.x + T.U(16f), by, bw, T.U(58f)), LoomaLoc.Get("next_level"), Icon.Next, key: "v_next")) LoadScene(next);
            }
            else if (MapAvailable && K.PrimaryButton(new Rect(r.x + T.U(16f), by, bw, T.U(58f)), L("map"), Icon.Worlds, key: "v_next")) GoToMap();
            GUI.color = gc;
        }

        static void RewardTile(Rect r, Icon icon, string value, string label)
        {
            if (r.width < 4f) return;
            K.Panel(r, K.Surface.GlassLite, 14f, false);
            float isz = T.U(22f);
            K.IconAt(new Rect(r.center.x - isz * 0.5f, r.y + T.U(8f), isz, isz), icon, icon == Icon.Shard ? T.SecondaryLight : icon == Icon.Leaf ? Color.Lerp(T.Primary, Color.white, 0.4f) : T.Sun);
            K.Text(new Rect(r.x, r.y + T.U(30f), r.width, T.U(20f)), value, T.SizeBody, K.Weight.Bold, T.Text, TextAnchor.MiddleCenter);
            K.Text(new Rect(r.x, r.y + T.U(48f), r.width, T.U(14f)), label, T.SizeCaption - 2f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleCenter);
        }
    }
}
