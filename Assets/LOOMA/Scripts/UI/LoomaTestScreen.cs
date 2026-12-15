using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using T = Looma.LoomaTheme;
using K = Looma.LoomaUIKit;
using Icon = Looma.LoomaUITextures.Icon;

namespace Looma
{
    /// <summary>
    /// Écran « Test » des versions de développement (symbole LOOMA_TEST ou Development Build) : tous les niveaux,
    /// ouverts même s'ils sont bloqués, réinitialisation de la progression, mode 30 i/s, images/s.
    /// Refait le 14/12/2026 d'après la maquette d'Elie : en-tête épuré, barre d'actions sur une ligne, mondes en pastilles,
    /// niveaux en grille de 2 cartes avec miniature, sans texte technique. Il s'ouvre au lancement, puis depuis
    /// l'engrenage « Test » de l'accueil. Absent des versions publiées.
    /// </summary>
    public class LoomaTestScreen : MonoBehaviour
    {
        static bool _shownOnce;
        static LoomaTestScreen _instance;
        bool _open;
        float _fps, _acc; int _frames;
        string _universe;
        bool _confirmReset;

        /// <summary>Vrai dans les versions de test (l'accueil montre alors l'engrenage « Test »).</summary>
        public static bool Available => _instance != null;
        /// <summary>Vrai quand l'écran Test couvre le jeu (le menu ne dessine rien dessous).</summary>
        public static bool IsOpen => _instance != null && _instance._open;
        public static void Show() { if (_instance != null) { _instance._open = true; _instance._confirmReset = false; K.ResetScroll("test"); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if !(LOOMA_TEST || DEVELOPMENT_BUILD)
            return;
#else
            if (Application.isEditor) return;
            var go = new GameObject("LOOMA_TestScreen");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LoomaTestScreen>();
            _instance._open = !_shownOnce;
            _shownOnce = true;
#endif
        }

        void OnDestroy() { if (_instance == this) _instance = null; }

        void Update()
        {
            _acc += Time.unscaledDeltaTime; _frames++;
            if (_acc >= 0.5f) { _fps = _frames / _acc; _acc = 0f; _frames = 0; }
        }

        static string Tx(string fr, string en, string es) { int i = (int)LoomaLoc.Current; return i == 1 ? en : i == 2 ? es : fr; }

        void OnGUI()
        {
            if (!_open || LoomaSplash.Active) return; // l'écran d'ouverture Stony AI passe d'abord
            GUI.depth = -100;
            T.UpdateScale();
            K.Blocked = false; // une fenêtre du menu restée ouverte dessous ne bloque pas l'écran Test
            var e = Event.current;

            // Fond : dégradé émeraude profond (#143F36 → #0D2B25), plein écran
            K.Tex(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture, T.Background);
            K.Tex(new Rect(0, 0, Screen.width, Screen.height * 0.6f), LoomaUITextures.VerticalFade(1f, 0f), T.BackgroundMid);

            var col = T.Column();
            col.y = T.Safe.y + T.U(18f); col.height = T.Safe.yMax - col.y;
            float W = col.width, y = col.y;

            // --- En-tête : LOOMA ✦ · « Écran Test · 57 FPS » · pastille dorée des Éclats
            K.Text(new Rect(col.x, y, W * 0.6f, T.U(34f)), "LOOMA", 28f, K.Weight.Bold, T.Text);
            float lw = K.TextWidth("LOOMA", 28f, K.Weight.Bold);
            K.IconAt(new Rect(col.x + lw + T.U(6f), y + T.U(4f), T.U(22f), T.U(22f)), Icon.Sparkle, T.Sun);
            K.Text(new Rect(col.x, y + T.U(34f), W * 0.6f, T.U(18f)), Tx("Écran Test", "Test screen", "Pantalla de prueba") + " · " + Mathf.RoundToInt(_fps) + " FPS", 13f, K.Weight.Regular, T.TextMuted);
            string shards = LoomaProgress.Shards.ToString("N0") + " " + LoomaLoc.Get("shards");
            float sw = K.TextWidth(shards, 14f, K.Weight.Bold) + T.U(48f), sh = T.U(34f);
            var sp = new Rect(col.xMax - sw, y + T.U(2f), sw, sh);
            Pill(sp, new Color(243f / 255f, 201f / 255f, 107f / 255f, 0.14f), new Color(243f / 255f, 201f / 255f, 107f / 255f, 0.5f));
            K.Text(new Rect(sp.x + T.U(14f), sp.y, sp.width - T.U(40f), sp.height), shards, 14f, K.Weight.Bold, T.Accent);
            K.IconAt(new Rect(sp.xMax - T.U(28f), sp.center.y - T.U(8f), T.U(16f), T.U(16f)), Icon.Sparkle, T.Accent);
            y += T.U(66f);
            Line(col.x, y, W); y += T.U(16f);

            // --- Barre d'actions : Jouer normalement ▶ · 30 FPS : OFF · Réinitialiser ↻ (avec confirmation)
            bool low = LoomaAmbientFauna.QualityScale < 1f;
            string fpsLabel = "30 FPS : " + (low ? "ON" : "OFF");
            string resetLabel = _confirmReset ? Tx("Confirmer ?", "Confirm?", "¿Confirmar?") : Tx("Réinitialiser", "Reset", "Reiniciar");
            float bh = T.U(44f), gap = T.U(8f);
            float fw = K.TextWidth(fpsLabel, 12.5f, K.Weight.SemiBold) + T.U(26f);
            float rw = K.TextWidth(resetLabel, 12.5f, K.Weight.SemiBold) + T.U(44f);
            float pw = Mathf.Max(T.U(120f), W - fw - rw - 2f * gap);
            if (K.PrimaryButton(new Rect(col.x, y, pw, bh), Tx("Jouer normalement", "Play normally", "Jugar normal"), Icon.Play, true, false, "t_play")) _open = false;
            var fr = new Rect(col.x + pw + gap, y + T.U(2f), fw, bh - T.U(4f));
            if (ChipButton(fr, fpsLabel, low, "t_fps", null))
            {
                PlayerPrefs.SetInt("looma_quality_30fps", low ? 0 : 1); PlayerPrefs.Save();
                Application.targetFrameRate = low ? 60 : 30; // l'ambiance s'adapte au prochain niveau ouvert
            }
            var rr = new Rect(fr.xMax + gap, y + T.U(2f), rw, bh - T.U(4f));
            if (ChipButton(rr, resetLabel, _confirmReset, "t_reset", Icon.Replay))
            {
                if (_confirmReset) { LoomaProgress.ResetAll(); _confirmReset = false; }
                else { _confirmReset = true; K.ResetAge("t_reset_confirm"); }
            }
            if (_confirmReset && K.Age("t_reset_confirm") > 4f) _confirmReset = false; // la demande de confirmation s'efface seule
            y += bh + T.U(16f);
            Line(col.x, y, W); y += T.U(18f);

            // --- Contenu qui défile : mondes puis niveaux
            var view = new Rect(T.Safe.x, y, T.Safe.width, T.Safe.yMax - y);
            float content = ContentHeight(W);
            float off = K.Scroll("test", view, content + T.U(24f));
            GUI.BeginClip(view);
            float cx = col.x - view.x, cy = -off;
            DrawContent(cx, cy, W, view);
            GUI.EndClip();

            // Le menu et le jeu ne reçoivent rien sous l'écran Test.
            if (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag || e.type == EventType.ScrollWheel) e.Use();
        }

        // ------------------------------------------------------------------ Mondes et niveaux

        List<string> Universes()
        {
            if (_unis != null) return _unis;
            _unis = new List<string>();
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    bool ex = LoomaLayout.Exists(u, n);
                    _exists[u + n] = ex;
                    if (ex && !_unis.Contains(u)) _unis.Add(u);
                }
            return _unis;
        }

        float _lastContentH;
        float ContentHeight(float W) => _lastContentH > 0f ? _lastContentH : W * 3f;

        void DrawContent(float x, float y, float W, Rect view)
        {
            float y0 = y;
            var unis = Universes();
            if (unis.Count == 0) return;
            if (_universe == null || !unis.Contains(_universe)) _universe = unis[0];

            // MONDES : pastilles qui passent à la ligne
            SectionLabel(x, y, W, Tx("MONDES", "WORLDS", "MUNDOS")); y += T.U(24f);
            float ph = T.U(36f), gap = T.U(8f), px = x;
            foreach (var u in unis)
            {
                var l0 = FirstLevel(u);
                string name = l0 != null ? l0.UniverseName : u;
                if (u == "stony") name = name.ToUpperInvariant();
                bool sel = u == _universe;
                float w = K.TextWidth(name, 13.5f, K.Weight.SemiBold) + T.U(sel ? 44f : 30f);
                if (px + w > x + W) { px = x; y += ph + gap; }
                var r = new Rect(px, y, w, ph);
                if (Tap(r, view, "t_u_" + u, out float p)) { _universe = u; }
                var rr = K.Scale(r, 1f - 0.04f * p);
                if (sel) K.Glow(rr, new Color(56f / 255f, 239f / 255f, 125f / 255f, 0.18f), ph * 0.5f / T.K, 8f);
                K.Panel(rr, sel ? K.Surface.Selected : K.Surface.Card, ph * 0.5f / T.K, false);
                float tx = rr.x + T.U(15f);
                if (sel)
                {
                    float d = T.U(7f);
                    K.Tex(new Rect(tx, rr.center.y - d * 0.5f, d, d), LoomaUITextures.Disc(), T.PrimaryLight);
                    tx += d + T.U(7f);
                }
                K.Text(new Rect(tx, rr.y, rr.xMax - tx - T.U(8f), rr.height), name, 13.5f, K.Weight.SemiBold, sel ? Color.white : T.TextMuted);
                px += w + gap;
            }
            y += ph + T.U(24f);

            // NIVEAUX : grille de 2 cartes
            int count = 0;
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) if (_exists.TryGetValue(_universe + n, out bool ex) && ex) count++;
            SectionLabel(x, y, W, Tx("NIVEAUX", "LEVELS", "NIVELES") + " · " + count + " " + Tx("NIVEAUX", "LEVELS", "NIVELES")); y += T.U(24f);
            float cg = T.U(12f), cw = (W - cg) * 0.5f, thumbH = (cw - T.U(16f)) * 10f / 16f, ch = thumbH + T.U(72f);
            int idx = 0;
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                if (!_exists.TryGetValue(_universe + n, out bool ex) || !ex) continue;
                var r = new Rect(x + (idx % 2) * (cw + cg), y + (idx / 2) * (ch + cg), cw, ch);
                DrawLevelCard(r, view, _universe, n);
                idx++;
            }
            y += ((idx + 1) / 2) * (ch + cg);
            _lastContentH = y - y0;
        }

        void DrawLevelCard(Rect r, Rect view, string u, int n)
        {
            var l = Cached(u, n);
            int stars = LoomaProgress.Stars(u, n);
            bool unlocked = LoomaProgress.IsUnlocked(u, n);
            bool done = stars > 0;
            bool open = unlocked && !done;
            bool can = !string.IsNullOrEmpty(l.scene) && Application.CanStreamedLevelBeLoaded(l.scene);
            // Écran Test : on peut ouvrir tous les niveaux, même bloqués.
            if (Tap(r, view, "t_l_" + u + n, out float p, can)) Launch(l);
            var rr = K.Scale(r, 1f - 0.03f * p);
            if (open) K.Glow(rr, new Color(56f / 255f, 239f / 255f, 125f / 255f, 0.14f), 16f, 10f);
            K.Panel(rr, K.Surface.Card, 16f, false);
            if (open) K.Slice(rr, LoomaUITextures.Panel(K.Rad(16f), Color.clear, Color.clear, new Color(56f / 255f, 239f / 255f, 125f / 255f, 0.55f), 1.2f * T.K, 0f), K.Rad(16f) + 2);

            // miniature
            var th = new Rect(rr.x + T.U(8f), rr.y + T.U(8f), rr.width - T.U(16f), (rr.width - T.U(16f)) * 10f / 16f);
            var main = T.UniverseColor(u, l);
            var water = l.palette != null ? (Color)l.palette.waterShallow : T.Secondary;
            water.a = 1f;
            var tex = LoomaUITextures.LevelArt(u, n, l.Title, main, water);
            var c = GUI.color;
            if (!unlocked) GUI.color = new Color(c.r * 0.45f, c.g * 0.47f, c.b * 0.5f, c.a);
            GUI.DrawTexture(th, tex, ScaleMode.ScaleAndCrop, true);
            GUI.color = c;
            if (!unlocked) K.IconAt(K.Scale(new Rect(th.center.x - T.U(14f), th.center.y - T.U(14f), T.U(28f), T.U(28f)), 1f), Icon.Lock, new Color(1f, 1f, 1f, 0.85f));

            // titre et état
            float tx = rr.x + T.U(12f), tw = rr.width - T.U(24f), ty = th.yMax + T.U(10f);
            K.Text(new Rect(tx, ty, tw, T.U(20f)), n.ToString("00") + " · " + StripNum(l.Title), 13.5f, K.Weight.Bold, T.Text);
            ty += T.U(24f);
            if (done)
            {
                K.IconAt(new Rect(tx, ty + T.U(2f), T.U(15f), T.U(15f)), Icon.Star, T.Accent);
                string st = stars + " " + (stars > 1 ? Tx("étoiles", "stars", "estrellas") : Tx("étoile", "star", "estrella")) + " · " + Tx("Terminé", "Done", "Terminado");
                K.Text(new Rect(tx + T.U(20f), ty, tw - T.U(20f), T.U(20f)), st, 12f, K.Weight.Regular, T.TextMuted);
            }
            else if (open)
            {
                float d = T.U(8f);
                K.Tex(new Rect(tx, ty + T.U(6f), d, d), LoomaUITextures.Disc(), T.PrimaryLight);
                K.Text(new Rect(tx + T.U(14f), ty, tw * 0.6f, T.U(20f)), Tx("Ouvert", "Open", "Abierto"), 12f, K.Weight.SemiBold, T.TextMuted);
                K.Text(new Rect(tx, ty, tw, T.U(20f)), Tx("Jouer", "Play", "Jugar"), 13f, K.Weight.Bold, T.PrimaryLight, TextAnchor.MiddleRight);
            }
            else K.Text(new Rect(tx, ty, tw, T.U(20f)), Tx("Bloqué", "Locked", "Bloqueado"), 12f, K.Weight.Regular, T.A(T.TextMuted, 0.85f));
            if (!can) K.Text(new Rect(tx, ty, tw, T.U(20f)), Tx("à venir", "coming soon", "próximamente"), 12f, K.Weight.Regular, T.TextMuted, TextAnchor.MiddleRight);
        }

        void Launch(LoomaLayout l)
        {
            _open = false;
            LoomaDiscovery.Reset();
            LoomaLevel.BypassLockOnce = true;
            SceneManager.LoadScene(l.scene);
        }

        // ------------------------------------------------------------------ Petits composants

        /// <summary>Zone touchable dans la liste qui défile (coordonnées du clip) : ignore les touchers hors de la vue.</summary>
        static bool Tap(Rect r, Rect view, string key, out float pressed, bool enabled = true)
        {
            var e = Event.current;
            bool visible = e.mousePosition.y >= 0f && e.mousePosition.y <= view.height;
            return K.ButtonLogic(r, key, out pressed, enabled && (visible || e.type == EventType.Repaint));
        }

        static bool ChipButton(Rect r, string label, bool active, string key, Icon? icon)
        {
            bool click = K.ButtonLogic(r, key, out float p);
            var rr = K.Scale(r, 1f - 0.04f * p);
            K.Panel(rr, active ? K.Surface.Selected : K.Surface.Card, rr.height * 0.5f / T.K, false);
            float iw = icon.HasValue ? T.U(18f) : 0f;
            float tw = K.TextWidth(label, 12.5f, K.Weight.SemiBold);
            float x = rr.center.x - (tw + iw) * 0.5f;
            K.Text(new Rect(x, rr.y, tw + T.U(2f), rr.height), label, 12.5f, K.Weight.SemiBold, active ? T.Text : T.TextMuted);
            if (icon.HasValue) K.IconAt(new Rect(x + tw + T.U(5f), rr.center.y - T.U(7f), T.U(14f), T.U(14f)), icon.Value, active ? T.Text : T.TextMuted);
            return click;
        }

        static void Pill(Rect r, Color fill, Color border)
        {
            int rad = K.Rad(r.height * 0.5f / T.K);
            K.Slice(r, LoomaUITextures.Panel(rad, fill, fill, border, 1.2f * T.K, 0f), rad + 2);
        }

        static void Line(float x, float y, float w) => K.Tex(new Rect(x, y, w, Mathf.Max(1f, T.U(1f))), Texture2D.whiteTexture, T.Border);

        static void SectionLabel(float x, float y, float w, string text) => K.Text(new Rect(x, y, w, T.U(16f)), text, 11.5f, K.Weight.Bold, T.TextMuted);

        static string StripNum(string title) { int d = title.IndexOf('—'); return d >= 0 ? title.Substring(d + 1).Trim() : title; }

        static List<string> _unis;
        static readonly Dictionary<string, bool> _exists = new Dictionary<string, bool>();
        static readonly Dictionary<string, LoomaLayout> _cache = new Dictionary<string, LoomaLayout>();
        static LoomaLayout Cached(string u, int n)
        {
            string key = u + n;
            if (!_cache.TryGetValue(key, out var l)) _cache[key] = l = LoomaLayout.Load(u, n);
            return l;
        }

        static LoomaLayout FirstLevel(string u)
        {
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) if (_exists.TryGetValue(u + n, out bool e) && e) return Cached(u, n);
            return null;
        }
    }
}
