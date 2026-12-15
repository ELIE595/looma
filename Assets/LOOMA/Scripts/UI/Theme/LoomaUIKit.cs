using System.Collections.Generic;
using UnityEngine;
using Icon = Looma.LoomaUITextures.Icon;

namespace Looma
{
    /// <summary>
    /// Composants d'interface LOOMA en IMGUI, tous construits sur <see cref="LoomaTheme"/> :
    /// panneaux de verre, boutons en dégradé avec retour tactile, boutons ronds à icône, pastilles, barres et anneaux
    /// de progression animés, étoiles, textes, transitions d'écran et particules d'ambiance.
    /// Coordonnées en pixels (origine en haut à gauche) ; tailles en points via <see cref="LoomaTheme.U"/>.
    /// </summary>
    public static class LoomaUIKit
    {
        static float U(float p) => LoomaTheme.U(p);

        /// <summary>
        /// Rayon en pixels arrondi par paliers : les textures arrondies sont mises en cache par rayon, et un élément animé
        /// (bouton enfoncé, nœud qui grossit) ne doit pas en créer une nouvelle à chaque image.
        /// </summary>
        public static int Rad(float pts)
        {
            int p = LoomaTheme.Px(pts);
            return p <= 12 ? p : p <= 48 ? (p + 2) / 4 * 4 : (p + 4) / 8 * 8;
        }

        /// <summary>Bloque les commandes (une fenêtre est ouverte par-dessus) : les boutons dessous ne réagissent plus.</summary>
        public static bool Blocked;
        static float Now => Time.unscaledTime;
        static float Dt => Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        // ------------------------------------------------------------------ Dessin de base

        static readonly Dictionary<Texture2D, GUIStyle> SliceStyles = new Dictionary<Texture2D, GUIStyle>();

        /// <summary>Dessine une texture en 9 tranches (coins non déformés), teintée par GUI.color.</summary>
        public static void Slice(Rect r, Texture2D tex, int border)
        {
            if (Event.current.type != EventType.Repaint || tex == null) return;
            if (!SliceStyles.TryGetValue(tex, out var st) || st == null)
            {
                st = new GUIStyle { border = new RectOffset(border, border, border, border), normal = { background = tex } };
                SliceStyles[tex] = st;
            }
            // Un rectangle plus petit que les coins : on réduit la bordure pour éviter les artefacts.
            int maxB = Mathf.FloorToInt(Mathf.Min(r.width, r.height) * 0.5f);
            if (border > maxB && maxB > 0)
            {
                var small = new GUIStyle(st) { border = new RectOffset(maxB, maxB, maxB, maxB) };
                small.Draw(r, false, false, false, false);
                return;
            }
            st.Draw(r, false, false, false, false);
        }

        public static void Tex(Rect r, Texture tex, Color tint, ScaleMode mode = ScaleMode.StretchToFill)
        {
            if (Event.current.type != EventType.Repaint || tex == null) return;
            var c = GUI.color; GUI.color = c * tint;
            GUI.DrawTexture(r, tex, mode, true);
            GUI.color = c;
        }

        public static void IconAt(Rect r, Icon icon, Color tint) => Tex(r, LoomaUITextures.IconTex(icon), tint, ScaleMode.ScaleToFit);

        public static Rect Inset(Rect r, float pts) => new Rect(r.x + U(pts), r.y + U(pts), r.width - 2f * U(pts), r.height - 2f * U(pts));
        public static Rect Scale(Rect r, float s) { var c = r.center; r.width *= s; r.height *= s; r.center = c; return r; }
        public static Rect Grow(Rect r, float px) => new Rect(r.x - px, r.y - px, r.width + 2f * px, r.height + 2f * px);

        /// <summary>Ombre douce portée sous un élément (profondeur).</summary>
        public static void Shadow(Rect r, float radiusPts = LoomaTheme.Radius, float alpha = 0.35f, float blurPts = 14f, float dyPts = 6f)
        {
            int rad = Rad(radiusPts), blur = Rad(blurPts);
            var g = LoomaUITextures.Glow(rad, blur);
            var c = GUI.color; GUI.color = new Color(0f, 0.02f, 0.01f, alpha * c.a);
            Slice(new Rect(r.x - blur - 2, r.y - blur - 2 + U(dyPts), r.width + 2 * blur + 4, r.height + 2 * blur + 4), g, rad + blur + 2);
            GUI.color = c;
        }

        /// <summary>Halo lumineux autour d'un élément (sélection, bouton principal).</summary>
        public static void Glow(Rect r, Color color, float radiusPts = LoomaTheme.Radius, float blurPts = 16f)
        {
            int rad = Rad(radiusPts), blur = Rad(blurPts);
            var g = LoomaUITextures.Glow(rad, blur);
            var c = GUI.color; GUI.color = new Color(color.r, color.g, color.b, color.a * c.a);
            Slice(new Rect(r.x - blur - 2, r.y - blur - 2, r.width + 2 * blur + 4, r.height + 2 * blur + 4), g, rad + blur + 2);
            GUI.color = c;
        }

        // ------------------------------------------------------------------ Panneaux

        public enum Surface { Glass, GlassLite, Primary, Selected, Locked, Light, Gold, Card }

        static Texture2D SurfaceTex(Surface s, int rad)
        {
            switch (s)
            {
                case Surface.GlassLite: return LoomaUITextures.Panel(rad, LoomaTheme.SurfaceLiteTop, LoomaTheme.SurfaceLiteBottom, LoomaTheme.A(LoomaTheme.Border, 0.8f), 1.2f * LoomaTheme.K, 0.06f);
                // bouton principal vert lumineux #3BE36B → #14B84A, bordure #B6FFC9 (accueil « bleu ciel », 15/12)
                case Surface.Primary: return LoomaUITextures.Panel(rad, LoomaTheme.Hex(0x3BE36B), LoomaTheme.Hex(0x14B84A), LoomaTheme.Hex(0xB6FFC9, 0.85f), 1.6f * LoomaTheme.K, 0.14f);
                case Surface.Selected: return LoomaUITextures.Panel(rad, new Color(63f / 255f, 208f / 255f, 255f / 255f, 0.28f), new Color(63f / 255f, 160f / 255f, 255f / 255f, 0.20f), LoomaTheme.SecondaryLight, 1.4f * LoomaTheme.K, 0.06f);
                // carte « verre » très légère : blanc 6 %, bordure blanche 14 %
                case Surface.Card: return LoomaUITextures.Panel(rad, new Color(1f, 1f, 1f, 0.075f), new Color(1f, 1f, 1f, 0.05f), LoomaTheme.Border, 1f * LoomaTheme.K, 0.03f);
                case Surface.Locked: return LoomaUITextures.Panel(rad, new Color(0.24f, 0.28f, 0.36f, 0.82f), new Color(0.12f, 0.15f, 0.22f, 0.88f), new Color(1f, 1f, 1f, 0.12f), 1.2f * LoomaTheme.K, 0.04f);
                case Surface.Light: return LoomaUITextures.Panel(rad, new Color(0.97f, 1f, 0.98f, 0.96f), new Color(0.86f, 0.95f, 0.91f, 0.96f), new Color(1f, 1f, 1f, 0.9f), 1.2f * LoomaTheme.K, 0f);
                case Surface.Gold: return LoomaUITextures.Panel(rad, LoomaTheme.Sun, LoomaTheme.Accent, new Color(1f, 1f, 1f, 0.6f), 1.4f * LoomaTheme.K, 0.2f);
                default: return LoomaUITextures.Panel(rad, LoomaTheme.SurfaceTop, LoomaTheme.SurfaceBottom, LoomaTheme.Border, 1.2f * LoomaTheme.K, 0.08f);
            }
        }

        /// <summary>Panneau arrondi (verre par défaut) avec ombre douce.</summary>
        public static void Panel(Rect r, Surface s = Surface.Glass, float radiusPts = LoomaTheme.Radius, bool shadow = true)
        {
            int rad = Rad(radiusPts);
            if (shadow) Shadow(r, radiusPts, s == Surface.GlassLite ? 0.18f : 0.32f);
            Slice(r, SurfaceTex(s, rad), rad + 2);
        }

        // ------------------------------------------------------------------ Texte

        static readonly Dictionary<long, GUIStyle> TextStyles = new Dictionary<long, GUIStyle>();

        public enum Weight { Regular, SemiBold, Bold }

        public static GUIStyle Style(float sizePts, Weight w = Weight.Regular, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            int size = LoomaTheme.Px(sizePts);
            long key = size * 1000L + (int)w * 100 + (int)align * 2 + (wrap ? 1 : 0);
            if (TextStyles.TryGetValue(key, out var st) && st != null) return st;
            st = new GUIStyle(GUI.skin.label)
            {
                font = w == Weight.Bold ? LoomaTheme.FontBold : w == Weight.SemiBold ? LoomaTheme.FontSemiBold : LoomaTheme.FontRegular,
                fontSize = size,
                alignment = align,
                wordWrap = wrap,
                clipping = TextClipping.Overflow,
                richText = false,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                normal = { textColor = Color.white },
            };
            if (st.font == null) st.fontStyle = w == Weight.Regular ? FontStyle.Normal : FontStyle.Bold;
            return TextStyles[key] = st;
        }

        /// <summary>Texte teinté, avec une ombre portée légère optionnelle (lisible sur le décor 3D).</summary>
        public static void Text(Rect r, string text, GUIStyle st, Color color, bool shadow = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            var c = GUI.color;
            if (shadow)
            {
                GUI.color = new Color(0f, 0.05f, 0.03f, 0.55f * color.a * c.a);
                float o = Mathf.Max(1f, U(1.5f));
                GUI.Label(new Rect(r.x, r.y + o, r.width, r.height), text, st);
            }
            GUI.color = new Color(c.r * color.r, c.g * color.g, c.b * color.b, c.a * color.a);
            GUI.Label(r, text, st);
            GUI.color = c;
        }

        /// <summary>Texte sur une ligne : si le texte dépasse la largeur, la taille baisse (jusqu'à 70 %), puis le texte est
        /// raccourci avec « … ». Aucun texte ne déborde de sa zone (titres, tuiles, cartes).</summary>
        public static void Text(Rect r, string text, float sizePts, Weight w, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool shadow = false, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            if (!wrap && r.width > 1f)
            {
                var st0 = Style(sizePts, w, align);
                float tw = st0.CalcSize(new GUIContent(text)).x;
                if (tw > r.width)
                {
                    float fit = Mathf.Max(0.7f, r.width / tw * 0.98f);
                    sizePts = Mathf.Floor(sizePts * fit * 2f) * 0.5f; // pas de 0,5 pt : peu de styles différents en cache
                    var st1 = Style(sizePts, w, align);
                    if (st1.CalcSize(new GUIContent(text)).x > r.width) text = Ellipsize(text, st1, r.width);
                }
            }
            Text(r, text, Style(sizePts, w, align, wrap), color, shadow);
        }

        static string Ellipsize(string text, GUIStyle st, float width)
        {
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (st.CalcSize(new GUIContent(text.Substring(0, mid).TrimEnd() + "…")).x <= width) lo = mid; else hi = mid - 1;
            }
            return lo <= 0 ? "…" : text.Substring(0, lo).TrimEnd() + "…";
        }

        public static float TextWidth(string text, float sizePts, Weight w) => Style(sizePts, w).CalcSize(new GUIContent(text)).x;
        public static float TextHeight(string text, float sizePts, Weight w, float width) => Style(sizePts, w, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text), width);

        // ------------------------------------------------------------------ Animation

        static readonly Dictionary<string, float> Values = new Dictionary<string, float>();
        static readonly Dictionary<string, float> Since = new Dictionary<string, float>();

        /// <summary>Valeur qui glisse doucement vers sa cible (barres de progression, compteurs). Clé unique par élément.</summary>
        public static float Smooth(string key, float target, float speed = 6f)
        {
            if (!Values.TryGetValue(key, out var v)) v = target;
            if (Event.current == null || Event.current.type == EventType.Repaint)
                v = Mathf.Lerp(v, target, 1f - Mathf.Exp(-speed * Dt));
            if (Mathf.Abs(v - target) < 0.0005f) v = target;
            Values[key] = v;
            return v;
        }

        /// <summary>Force une valeur animée (ex. compteur qui repart de zéro à l'ouverture d'un écran).</summary>
        public static void SetValue(string key, float v) => Values[key] = v;

        /// <summary>Secondes écoulées depuis le premier affichage de cette clé (apparitions en cascade).</summary>
        public static float Age(string key)
        {
            if (!Since.TryGetValue(key, out var t)) { t = Now; Since[key] = t; }
            return Now - t;
        }

        public static void ResetAge(string key) => Since.Remove(key);
        public static void ResetAgesWithPrefix(string prefix)
        {
            var del = new List<string>();
            foreach (var k in Since.Keys) if (k.StartsWith(prefix)) del.Add(k);
            foreach (var k in del) Since.Remove(k);
        }

        public static float EaseOutBack(float t) { t = Mathf.Clamp01(t); const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f); }
        public static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }

        /// <summary>Apparition : 0 → 1 après <paramref name="delay"/> secondes, sur <paramref name="duration"/>.</summary>
        public static float Appear(string key, float delay = 0f, float duration = LoomaTheme.Screen) => Mathf.Clamp01((Age(key) - delay) / duration);

        // ------------------------------------------------------------------ Transitions d'écran

        static string _screenKey;
        static float _screenStart = -10f;
        static int _screenDir = 1;

        /// <summary>Signale l'écran affiché ; un changement relance la transition (fondu + glissement).</summary>
        public static void ScreenChanged(string key, int direction = 1)
        {
            if (key == _screenKey) return;
            _screenKey = key; _screenStart = Now; _screenDir = direction;
        }

        /// <summary>Progression de la transition de l'écran courant (0 → 1).</summary>
        public static float ScreenT => EaseOutCubic((Now - _screenStart) / LoomaTheme.Screen);

        /// <summary>Applique fondu et glissement de l'écran courant à GUI.color et renvoie le décalage horizontal (pixels).</summary>
        public static float BeginScreen()
        {
            float t = ScreenT;
            var c = GUI.color; c.a = t; GUI.color = c;
            return (1f - t) * U(36f) * _screenDir;
        }

        public static void EndScreen() { var c = GUI.color; c.a = 1f; GUI.color = c; }

        // ------------------------------------------------------------------ Bouton tactile (retour visuel + son)

        static readonly int ButtonHint = "LoomaButton".GetHashCode();
        static readonly Dictionary<string, float> Press = new Dictionary<string, float>();

        /// <summary>
        /// Logique d'un bouton : renvoie vrai au relâchement dans la zone. <paramref name="pressed"/> donne l'état animé (0..1)
        /// pour l'effet d'enfoncement. Fonctionne au doigt (IMGUI reçoit les touchers comme la souris).
        /// </summary>
        public static bool ButtonLogic(Rect r, string key, out float pressed, bool enabled = true)
        {
            int id = GUIUtility.GetControlID(ButtonHint, FocusType.Passive, r);
            var e = Event.current;
            bool clicked = false;
            if (Blocked) enabled = false;
            if (enabled)
            {
                switch (e.GetTypeForControl(id))
                {
                    case EventType.MouseDown:
                        if (r.Contains(e.mousePosition)) { GUIUtility.hotControl = id; e.Use(); }
                        break;
                    case EventType.MouseDrag:
                        if (GUIUtility.hotControl == id) e.Use();
                        break;
                    case EventType.MouseUp:
                        if (GUIUtility.hotControl == id)
                        {
                            GUIUtility.hotControl = 0;
                            e.Use();
                            if (r.Contains(e.mousePosition)) clicked = true;
                        }
                        break;
                }
            }
            bool down = enabled && GUIUtility.hotControl == id && r.Contains(e.mousePosition);
            if (!Press.TryGetValue(key, out var p)) p = 0f;
            if (e.type == EventType.Repaint) p = Mathf.MoveTowards(p, down ? 1f : 0f, Dt / LoomaTheme.Fast);
            if (clicked) p = 1f; // l'effet se voit même sur un toucher très bref
            Press[key] = p;
            pressed = p;
            if (clicked) LoomaAudio.Play("ui_click", 0.8f, 0.03f);
            return clicked;
        }

        /// <summary>Bouton principal (JOUER, Niveau suivant) : dégradé émeraude → turquoise, halo qui respire, enfoncement.</summary>
        public static bool PrimaryButton(Rect r, string label, Icon? icon = null, bool enabled = true, bool pulse = true, string key = null)
        {
            key = key ?? "pb_" + label;
            bool click = ButtonLogic(r, key, out float p, enabled);
            float s = 1f - 0.04f * p;
            var rr = Scale(r, s);
            float rad = Mathf.Min(r.height * 0.5f / LoomaTheme.K, 40f);
            var c = GUI.color;
            if (!enabled) GUI.color = new Color(c.r, c.g, c.b, c.a * 0.45f);
            if (enabled && pulse)
            {
                float breathe = 0.5f + 0.5f * Mathf.Sin(Now * 2.4f);
                Glow(rr, new Color(60f / 255f, 230f / 255f, 110f / 255f, 0.30f + 0.2f * breathe), rad, 18f + 6f * breathe);
            }
            Shadow(rr, rad, 0.4f, 12f, 6f * (1f - p));
            Panel(rr, Surface.Primary, rad, false);
            // reflet qui balaie le bouton de temps en temps
            if (enabled && pulse)
            {
                float sweep = Mathf.Repeat(Now * 0.35f, 1.6f);
                if (sweep < 1f)
                {
                    var hl = new Rect(rr.x + rr.width * (sweep * 1.2f - 0.2f), rr.y + U(3f), rr.width * 0.18f, rr.height - U(6f));
                    hl.xMin = Mathf.Max(hl.xMin, rr.x + U(6f)); hl.xMax = Mathf.Min(hl.xMax, rr.xMax - U(6f));
                    if (hl.width > 0f)
                    {
                        // reflet léger : blanc très transparent, qui s'efface aux deux bords du bouton
                        float fade = Mathf.Sin(Mathf.Clamp01(sweep) * Mathf.PI);
                        var keep = GUI.color;
                        GUI.color = new Color(1f, 1f, 1f, keep.a * 0.16f * fade);
                        GUI.DrawTexture(hl, LoomaUITextures.SoftDot(), ScaleMode.StretchToFill, true);
                        GUI.color = keep;
                    }
                }
            }
            ContentRow(rr, label, icon, rr.height > U(60f) ? LoomaTheme.SizeButton + 6f : LoomaTheme.SizeButton, Weight.Bold, Color.white);
            GUI.color = c;
            return click && enabled;
        }

        /// <summary>Bouton secondaire en verre (Rejouer, Retour…).</summary>
        public static bool GlassButton(Rect r, string label, Icon? icon = null, bool enabled = true, bool selected = false, string key = null, float sizePts = LoomaTheme.SizeBody + 1f)
        {
            key = key ?? "gb_" + label + r.y.ToString("0");
            bool click = ButtonLogic(r, key, out float p, enabled);
            var rr = Scale(r, 1f - 0.04f * p);
            float rad = Mathf.Min(r.height * 0.5f / LoomaTheme.K, LoomaTheme.Radius);
            var c = GUI.color;
            if (!enabled) GUI.color = new Color(c.r, c.g, c.b, c.a * 0.5f);
            if (selected) Glow(rr, LoomaTheme.A(LoomaTheme.Secondary, 0.35f), rad, 12f);
            Panel(rr, selected ? Surface.Selected : Surface.Glass, rad, true);
            if (p > 0f) { var c2 = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.10f * p * c2.a); Slice(rr, SurfaceTex(Surface.Light, Rad(rad)), Rad(rad) + 2); GUI.color = c2; }
            ContentRow(rr, label, icon, sizePts, Weight.SemiBold, LoomaTheme.Text);
            GUI.color = c;
            return click && enabled;
        }

        /// <summary>Bouton rond à icône (réglages, pause, accueil). Pastille de notification optionnelle.</summary>
        public static bool IconButton(Rect r, Icon icon, string key, bool badge = false, Surface surface = Surface.Glass, Color? tint = null, float radiusPts = -1f)
        {
            bool click = ButtonLogic(r, key, out float p);
            var rr = Scale(r, 1f - 0.08f * p);
            float rad = radiusPts > 0f ? radiusPts : r.height * 0.5f / LoomaTheme.K;
            Panel(rr, surface, rad, surface != Surface.GlassLite);
            IconAt(Scale(rr, 0.5f), icon, tint ?? (surface == Surface.Primary ? Color.white : LoomaTheme.Text));
            if (badge)
            {
                float d = rr.width * 0.28f;
                var br = new Rect(rr.xMax - d * 0.9f, rr.y - d * 0.1f, d, d);
                Tex(Grow(br, U(1.5f)), LoomaUITextures.Disc(), LoomaTheme.Background);
                Tex(br, LoomaUITextures.Disc(), LoomaTheme.Bloom);
            }
            return click;
        }

        /// <summary>Icône + libellé centrés sur une ligne.</summary>
        public static void ContentRow(Rect r, string label, Icon? icon, float sizePts, Weight w, Color color)
        {
            var st = Style(sizePts, w, TextAnchor.MiddleCenter);
            float tw = string.IsNullOrEmpty(label) ? 0f : st.CalcSize(new GUIContent(label)).x;
            float isz = U(sizePts * 1.15f), gap = icon.HasValue && tw > 0f ? U(8f) : 0f;
            float total = tw + (icon.HasValue ? isz + gap : 0f);
            float x = r.center.x - total * 0.5f;
            if (icon.HasValue) { IconAt(new Rect(x, r.center.y - isz * 0.5f, isz, isz), icon.Value, color); x += isz + gap; }
            if (tw > 0f) Text(new Rect(x, r.y, tw + 2f, r.height), label, st, color);
        }

        // ------------------------------------------------------------------ Défilement au doigt

        class ScrollState { public float offset, velocity, startY, startOffset, lastY, lastT; public bool down, dragging; }
        static readonly Dictionary<string, ScrollState> Scrolls = new Dictionary<string, ScrollState>();
        static readonly int ScrollHint = "LoomaScroll".GetHashCode();

        /// <summary>
        /// Zone qui défile verticalement au doigt, avec inertie. À appeler AVANT de dessiner le contenu ; renvoie le
        /// décalage (pixels) à soustraire aux positions. Un glisser annule le bouton touché au départ (pas de clic involontaire).
        /// </summary>
        public static float Scroll(string key, Rect view, float contentHeight)
        {
            if (!Scrolls.TryGetValue(key, out var s)) Scrolls[key] = s = new ScrollState();
            int id = GUIUtility.GetControlID(ScrollHint, FocusType.Passive, view);
            float max = Mathf.Max(0f, contentHeight - view.height);
            var e = Event.current;
            switch (Blocked && e.type != EventType.Repaint ? EventType.Ignore : e.type)
            {
                case EventType.MouseDown:
                    if (view.Contains(e.mousePosition)) { s.down = true; s.dragging = false; s.startY = s.lastY = e.mousePosition.y; s.startOffset = s.offset; s.velocity = 0f; s.lastT = Now; }
                    break;
                case EventType.MouseDrag:
                    if (s.down)
                    {
                        if (!s.dragging && Mathf.Abs(e.mousePosition.y - s.startY) > U(10f)) { s.dragging = true; GUIUtility.hotControl = id; }
                        if (s.dragging)
                        {
                            float dt = Mathf.Max(0.001f, Now - s.lastT);
                            s.velocity = Mathf.Lerp(s.velocity, -(e.mousePosition.y - s.lastY) / dt, 0.5f);
                            s.lastY = e.mousePosition.y; s.lastT = Now;
                            float o = s.startOffset - (e.mousePosition.y - s.startY);
                            if (o < 0f) o *= 0.4f; else if (o > max) o = max + (o - max) * 0.4f; // élastique aux bords
                            s.offset = o;
                            e.Use();
                        }
                    }
                    break;
                case EventType.MouseUp:
                    if (s.dragging && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                    s.down = false; s.dragging = false;
                    break;
                case EventType.ScrollWheel:
                    if (view.Contains(e.mousePosition)) { s.offset = Mathf.Clamp(s.offset + e.delta.y * U(18f), 0f, max); e.Use(); }
                    break;
                case EventType.Repaint:
                    if (!s.dragging)
                    {
                        s.offset += s.velocity * Dt;
                        s.velocity *= Mathf.Exp(-4f * Dt);
                        if (Mathf.Abs(s.velocity) < 5f) s.velocity = 0f;
                        if (s.offset < 0f) { s.offset = Mathf.Lerp(s.offset, 0f, 1f - Mathf.Exp(-14f * Dt)); s.velocity = 0f; }
                        else if (s.offset > max) { s.offset = Mathf.Lerp(s.offset, max, 1f - Mathf.Exp(-14f * Dt)); s.velocity = 0f; }
                    }
                    break;
            }
            return s.offset;
        }

        public static void ResetScroll(string key) { if (Scrolls.TryGetValue(key, out var s)) { s.offset = 0f; s.velocity = 0f; } }

        // ------------------------------------------------------------------ Indicateurs

        /// <summary>Pastille de verre : icône + valeur (Éclats, étoiles, espèces).</summary>
        public static void Pill(Rect r, Icon icon, Color iconColor, string value, Surface s = Surface.Glass)
        {
            float rad = r.height * 0.5f / LoomaTheme.K;
            Panel(r, s, rad, s != Surface.GlassLite);
            float isz = r.height * 0.56f;
            IconAt(new Rect(r.x + r.height * 0.28f, r.center.y - isz * 0.5f, isz, isz), icon, iconColor);
            Text(new Rect(r.x + r.height * 0.28f + isz + U(6f), r.y, r.width - isz - r.height * 0.5f - U(6f), r.height), value, r.height * 0.42f / LoomaTheme.K, Weight.Bold, LoomaTheme.Text);
        }

        /// <summary>Barre de progression arrondie et animée (dégradé émeraude → turquoise, reflet).</summary>
        public static void Progress(Rect r, float value, string key, Color? fill = null)
        {
            float v = Smooth(key, Mathf.Clamp01(value), 4f);
            float rad = r.height * 0.5f / LoomaTheme.K;
            int px = Rad(rad);
            var track = LoomaUITextures.Panel(px, new Color(0f, 0.05f, 0.04f, 0.55f), new Color(0f, 0.08f, 0.06f, 0.45f), new Color(1f, 1f, 1f, 0.10f), 1f, 0f);
            Slice(r, track, px + 2);
            if (v <= 0.001f) return;
            var fr = new Rect(r.x, r.y, Mathf.Max(r.height, r.width * v), r.height);
            Color f = fill ?? LoomaTheme.Secondary;
            var tex = LoomaUITextures.Panel(px, Color.Lerp(f, Color.white, 0.25f), Color.Lerp(f, LoomaTheme.Primary, 0.55f), new Color(1f, 1f, 1f, 0.35f), 1f, 0.2f);
            Glow(fr, LoomaTheme.A(f, 0.25f), rad, 6f);
            Slice(fr, tex, px + 2);
        }

        /// <summary>Anneau de progression (mondes) avec piste sombre.</summary>
        public static void RingProgress(Rect r, float value, Color color, string key)
        {
            float v = Smooth(key, Mathf.Clamp01(value), 4f);
            Tex(r, LoomaUITextures.Ring(1f), new Color(0f, 0f, 0f, 0.35f));
            Tex(r, LoomaUITextures.Ring(v), color);
        }

        /// <summary>Rangée d'étoiles (pleines en or, vides en contour sombre). pop = animation d'apparition 0..1 par étoile.</summary>
        public static void Stars(Rect r, int count, int max = 3, string animKey = null, float stagger = 0.18f, bool arc = false)
        {
            float sz = Mathf.Min(r.height, r.width / max), gap = (r.width - sz * max) / Mathf.Max(1, max - 1);
            if (gap > sz * 0.4f) gap = sz * 0.4f;
            float total = sz * max + gap * (max - 1), x = r.center.x - total * 0.5f;
            var star = LoomaUITextures.IconTex(Icon.Star);
            for (int i = 0; i < max; i++)
            {
                bool on = i < count;
                float s = 1f, y = r.center.y - sz * 0.5f;
                if (arc && max == 3) { if (i == 1) { s = 1.18f; y -= sz * 0.18f; } else y += sz * 0.02f; }
                if (on && animKey != null) s *= EaseOutBack(Mathf.Clamp01((Age(animKey) - i * stagger) / 0.35f));
                var sr = Scale(new Rect(x + i * (sz + gap), y, sz, sz), s);
                if (on)
                {
                    Tex(Scale(sr, 1.5f), LoomaUITextures.SoftDot(), LoomaTheme.A(LoomaTheme.Accent, 0.35f));
                    Tex(sr, star, LoomaTheme.Accent);
                    Tex(Scale(sr, 0.55f), star, LoomaTheme.A(LoomaTheme.Sun, 0.6f));
                }
                else Tex(Scale(new Rect(x + i * (sz + gap), y, sz, sz), s), star, new Color(0f, 0.06f, 0.04f, 0.45f));
            }
        }

        /// <summary>Avatar rond : portrait du personnage (s'il existe) dans un disque avec anneau turquoise.</summary>
        public static void Avatar(Rect r, Texture portrait, string fallbackLetter)
        {
            Tex(Grow(r, U(3f)), LoomaUITextures.Disc(), LoomaTheme.Secondary);
            Tex(Grow(r, U(1f)), LoomaUITextures.Disc(), LoomaTheme.Background);
            Tex(r, LoomaUITextures.Disc(), LoomaTheme.PrimaryDeep);
            if (portrait != null && Event.current.type == EventType.Repaint)
            {
                // Les portraits sont des planches en pied (fond transparent) : on cadre le visage, en haut de l'image.
                float uvW = 0.76f, uvH = uvW * portrait.width / Mathf.Max(1f, portrait.height);
                GUI.DrawTextureWithTexCoords(Scale(r, 0.86f), portrait, new Rect(0.12f, 1f - uvH - 0.004f, uvW, uvH), true);
            }
            else if (string.IsNullOrEmpty(fallbackLetter)) IconAt(Scale(r, 0.56f), LoomaUITextures.Icon.Profile, LoomaTheme.SecondaryLight); // explorateur sans avatar
            else Text(r, fallbackLetter, r.height * 0.45f / LoomaTheme.K, Weight.Bold, LoomaTheme.Text, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------ Réglages

        static readonly int SliderHint = "LoomaSlider".GetHashCode();

        /// <summary>Curseur large, facile au doigt (toute la ligne est tactile).</summary>
        public static float Slider(Rect r, float v, string key)
        {
            int id = GUIUtility.GetControlID(SliderHint, FocusType.Passive, r);
            var e = Event.current;
            float knob = r.height * 0.62f;
            var bar = new Rect(r.x + knob * 0.5f, r.center.y - U(5f), r.width - knob, U(10f));
            switch (Blocked ? EventType.Ignore : e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if (r.Contains(e.mousePosition)) { GUIUtility.hotControl = id; v = Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width); e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == id) { v = Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width); e.Use(); }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); LoomaAudio.Play("ui_click", 0.6f, 0.03f); }
                    break;
            }
            SetValue(key, v);
            Progress(bar, v, key);
            var kr = new Rect(bar.x + bar.width * v - knob * 0.5f, r.center.y - knob * 0.5f, knob, knob);
            Shadow(kr, knob * 0.5f / LoomaTheme.K, 0.35f, 6f, 2f);
            Tex(kr, LoomaUITextures.Disc(), Color.white);
            Tex(Scale(kr, 0.42f), LoomaUITextures.Disc(), LoomaTheme.Secondary);
            return v;
        }

        /// <summary>Interrupteur oui/non animé.</summary>
        public static bool Switch(Rect r, bool on, string key)
        {
            bool click = ButtonLogic(r, key, out _);
            if (click) on = !on;
            float t = Smooth(key + "_t", on ? 1f : 0f, 12f);
            var track = new Rect(r.xMax - U(56f), r.center.y - U(16f), U(56f), U(32f));
            int px = Rad(16f);
            Slice(track, LoomaUITextures.Panel(px, new Color(0f, 0.06f, 0.05f, 0.6f), new Color(0f, 0.1f, 0.08f, 0.5f), new Color(1f, 1f, 1f, 0.12f), 1f, 0f), px + 2);
            var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, t * c.a);
            Slice(track, SurfaceTex(Surface.Primary, px), px + 2);
            GUI.color = c;
            var kr = new Rect(track.x + U(3f) + t * (track.width - track.height), track.y + U(3f), track.height - U(6f), track.height - U(6f));
            Tex(kr, LoomaUITextures.Disc(), Color.white);
            return on;
        }

        /// <summary>Puce de texte (difficulté, univers, état), couleur de fond libre.</summary>
        public static void Chip(Rect r, string text, Color bg, Color fg, Icon? icon = null)
        {
            float rad = r.height * 0.5f / LoomaTheme.K;
            int px = Rad(rad);
            Slice(r, LoomaUITextures.Panel(px, Color.Lerp(bg, Color.white, 0.12f), bg, new Color(1f, 1f, 1f, 0.18f), 1f, 0f), px + 2);
            ContentRow(r, text, icon, r.height * 0.5f / LoomaTheme.K, Weight.SemiBold, fg);
        }

        public static float ChipWidth(string text, float heightPx, bool icon = false)
            => TextWidth(text, heightPx * 0.5f / LoomaTheme.K, Weight.SemiBold) + heightPx * (icon ? 1.5f : 0.9f);

        // ------------------------------------------------------------------ Ambiance

        /// <summary>Lucioles / poussières de lumière qui flottent lentement (mouvement d'arrière-plan léger : 18 points).</summary>
        public static void Motes(Rect area, int count = 18, float alpha = 0.55f, Color? color = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            var dot = LoomaUITextures.SoftDot();
            Color col = color ?? LoomaTheme.SecondaryLight;
            for (int i = 0; i < count; i++)
            {
                float seed = i * 12.9898f;
                float fx = Mathf.Repeat(Mathf.Sin(seed) * 43758.5453f, 1f), fy = Mathf.Repeat(Mathf.Sin(seed * 1.7f) * 24634.6345f, 1f);
                float sp = 0.012f + 0.02f * Mathf.Repeat(fx * 7.3f, 1f);
                float y = Mathf.Repeat(fy - Now * sp, 1f);
                float x = fx + Mathf.Sin(Now * 0.4f + seed) * 0.03f;
                float tw = 0.5f + 0.5f * Mathf.Sin(Now * (1.2f + fx) + seed);
                float sz = U(6f + 10f * Mathf.Repeat(fy * 3.1f, 1f));
                float edge = Mathf.Clamp01(Mathf.Min(y, 1f - y) * 6f);
                Tex(new Rect(area.x + x * area.width - sz * 0.5f, area.y + y * area.height - sz * 0.5f, sz, sz), dot, LoomaTheme.A(col, alpha * tw * edge));
            }
        }

        /// <summary>Vignette haut/bas pour détacher l'interface du décor 3D.</summary>
        public static void Vignette(float topAlpha = 0.65f, float bottomAlpha = 0.75f)
        {
            if (Event.current.type != EventType.Repaint) return;
            float h = UnityEngine.Screen.height, w = UnityEngine.Screen.width;
            Tex(new Rect(0, 0, w, h * 0.32f), LoomaUITextures.VerticalFade(1f, 0f), LoomaTheme.A(LoomaTheme.Background, topAlpha));
            Tex(new Rect(0, h * 0.55f, w, h * 0.45f), LoomaUITextures.VerticalFade(0f, 1f), LoomaTheme.A(LoomaTheme.Background, bottomAlpha));
        }

        /// <summary>Voile sombre plein écran (sous une fenêtre de résultat ou de pause).</summary>
        public static void Dim(float alpha)
        {
            if (Event.current.type != EventType.Repaint) return;
            Tex(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), Texture2D.whiteTexture, LoomaTheme.A(LoomaTheme.Background, alpha));
        }

        /// <summary>Gerbe de particules (victoire, récompense) : part du centre, retombe en douceur. t = secondes depuis le début.</summary>
        public static void Burst(Vector2 center, float t, int count = 28, float radiusPts = 170f)
        {
            if (Event.current.type != EventType.Repaint || t < 0f || t > 2.2f) return;
            var dot = LoomaUITextures.SoftDot();
            var leaf = LoomaUITextures.IconTex(Icon.Leaf);
            var spark = LoomaUITextures.IconTex(Icon.Sparkle);
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, sp = 0.6f + 0.4f * Mathf.Repeat(i * 0.618f, 1f);
                float k = EaseOutCubic(t / 1.1f) * sp;
                var pos = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * U(radiusPts) * k + new Vector2(0f, U(40f) * t * t);
                float alpha = Mathf.Clamp01(1f - (t - 0.9f) / 1.3f);
                float sz = U(i % 3 == 0 ? 16f : 10f);
                var rr = new Rect(pos.x - sz * 0.5f, pos.y - sz * 0.5f, sz, sz);
                Color col = i % 4 == 0 ? LoomaTheme.Accent : i % 4 == 1 ? LoomaTheme.SecondaryLight : i % 4 == 2 ? LoomaTheme.Sun : Color.Lerp(LoomaTheme.Primary, Color.white, 0.3f);
                Texture tex = i % 4 == 3 ? leaf : i % 3 == 0 ? spark : dot;
                if (tex == leaf)
                {
                    var m = GUI.matrix;
                    GUIUtility.RotateAroundPivot(a * Mathf.Rad2Deg + t * 160f, rr.center);
                    Tex(rr, tex, LoomaTheme.A(col, alpha));
                    GUI.matrix = m;
                }
                else Tex(rr, tex, LoomaTheme.A(col, alpha));
            }
        }

        /// <summary>Nombre qui défile jusqu'à sa valeur (score, Éclats gagnés).</summary>
        public static int CountUp(string key, int target, float duration = 0.9f, float delay = 0f)
        {
            float t = Mathf.Clamp01((Age(key) - delay) / duration);
            return Mathf.RoundToInt(target * EaseOutCubic(t));
        }
    }
}
