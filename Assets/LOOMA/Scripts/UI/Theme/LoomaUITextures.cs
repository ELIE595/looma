using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Textures de l'interface générées par le code (formes à champ de distance, anticrénelées), créées une seule fois
    /// puis gardées en cache : panneaux arrondis en dégradé, halos, ombres douces, anneaux de progression et icônes.
    /// Aucun calcul par image : important pour la version web sur iPhone.
    /// </summary>
    public static class LoomaUITextures
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static Texture2D NewTex(int w, int h, bool mips = false)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, mips)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
        }

        static float Sat(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        static float RoundBox(Vector2 p, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x) - half.x + r, Mathf.Abs(p.y) - half.y + r);
            var m = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return m.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 1e-5f) return new Color(0f, 0f, 0f, 0f);
            var c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }

        // ------------------------------------------------------------------ Panneau arrondi (9 tranches)

        /// <summary>
        /// Panneau arrondi en dégradé vertical, avec bordure lumineuse et reflet en haut. Rayon en pixels.
        /// Se dessine en 9 tranches (<see cref="LoomaUIKit.Slice"/>) : bordure = rayon + 2.
        /// La hauteur est grande pour que le dégradé reste doux une fois étiré.
        /// </summary>
        public static Texture2D Panel(int radius, Color top, Color bottom, Color border, float borderPx, float highlight = 0.10f)
        {
            string key = $"panel{radius}_{top}_{bottom}_{border}_{borderPx}_{highlight}";
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            int b = radius + 2, w = 2 * b + 4, h = 2 * b + 96;
            t = NewTex(w, h);
            var px = new Color[w * h];
            var half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y + 0.5f) / h; // 0 en haut, 1 en bas (y texture vers le haut)
                var fill = Color.Lerp(top, bottom, Mathf.SmoothStep(0f, 1f, v));
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = RoundBox(p, half, radius);
                    float inside = Sat(0.5f - d);
                    var c = fill;
                    if (highlight > 0f)
                    {
                        // reflet doux sur le haut (verre)
                        float hl = Sat(1f - v * 6f) * highlight;
                        c = Color.Lerp(c, new Color(1f, 1f, 1f, Mathf.Max(c.a, 0.6f)), hl);
                    }
                    if (borderPx > 0f)
                    {
                        float bw = Sat(borderPx + 0.5f + d) ; // 1 dans la bande de bordure
                        float ba = border.a * bw * (1f - v * 0.45f); // bordure plus lumineuse en haut
                        c = Over(c, new Color(border.r, border.g, border.b, ba));
                    }
                    c.a *= inside;
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px); t.Apply(false, true);
            return Cache[key] = t;
        }

        /// <summary>Halo ou ombre douce autour d'un rectangle arrondi (blanc, à teinter). marge = rayon du flou en pixels.</summary>
        public static Texture2D Glow(int radius, int blur)
        {
            string key = $"glow{radius}_{blur}";
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            int b = radius + blur + 2, w = 2 * b + 4, h = 2 * b + 4;
            t = NewTex(w, h);
            var px = new Color[w * h];
            var half = new Vector2(w * 0.5f - blur - 1f, h * 0.5f - blur - 1f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = RoundBox(p, half, radius);
                    float a = d <= 0f ? 1f : Mathf.Exp(-(d * d) / (blur * blur * 0.36f));
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px); t.Apply(false, true);
            return Cache[key] = t;
        }

        /// <summary>Disque plein anticrénelé (pastilles, avatars, particules), blanc à teinter.</summary>
        public static Texture2D Disc(int size = 128, float soft = 1f)
        {
            string key = $"disc{size}_{soft}";
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            t = NewTex(size, size, true);
            var px = new Color[size * size];
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude - r;
                    float a = soft <= 1f ? Sat(0.5f - d) : Sat(1f - (d + r) / r) ;
                    if (soft > 1f) a = a * a;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px); t.Apply(true, true);
            return Cache[key] = t;
        }

        /// <summary>Point lumineux très doux (particules, lucioles, éclats de victoire).</summary>
        public static Texture2D SoftDot() => Disc(64, 2f);

        /// <summary>Dégradé vertical plein écran (vignettes haut/bas), blanc à teinter. alpha de haut en bas.</summary>
        public static Texture2D VerticalFade(float topAlpha, float bottomAlpha)
        {
            string key = $"vfade{topAlpha}_{bottomAlpha}";
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            const int h = 128;
            t = NewTex(1, h);
            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y + 0.5f) / h;
                t.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Lerp(topAlpha, bottomAlpha, Mathf.SmoothStep(0f, 1f, v))));
            }
            t.Apply(false, true);
            return Cache[key] = t;
        }

        /// <summary>Anneau de progression (0..1, quantifié en 48 pas pour le cache), blanc à teinter.</summary>
        public static Texture2D Ring(float value, int size = 128, float thickness = 0.16f)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(value * 48f), 0, 48);
            string key = $"ring{step}_{size}_{thickness}";
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            t = NewTex(size, size, true);
            var px = new Color[size * size];
            float r = size * 0.5f - 1f, th = r * thickness, mid = r - th;
            float limit = step / 48f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f);
                    float d = Mathf.Abs(p.magnitude - mid) - th;
                    float a = Sat(0.5f - d);
                    // angle depuis midi, sens horaire
                    float ang = Mathf.Repeat(Mathf.Atan2(p.x, p.y) / (Mathf.PI * 2f), 1f);
                    float on = ang <= limit ? 1f : 0f;
                    px[y * size + x] = new Color(1f, 1f, 1f, a * on);
                }
            t.SetPixels(px); t.Apply(true, true);
            return Cache[key] = t;
        }

        /// <summary>Rayons de lumière (écran de victoire) : étoile à 12 branches très douce, à faire tourner.</summary>
        public static Texture2D Rays()
        {
            if (Cache.TryGetValue("rays", out var t) && t != null) return t;
            const int s = 256;
            t = NewTex(s, s, true);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var p = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f) / (s * 0.5f);
                    float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
                    float beam = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 6f);
                    float fade = Sat(1f - r) * Sat(1f - r);
                    px[y * s + x] = new Color(1f, 1f, 1f, beam * fade * 0.9f + Sat(1f - r * 2.2f) * 0.5f);
                }
            t.SetPixels(px); t.Apply(true, true);
            return Cache["rays"] = t;
        }

        /// <summary>
        /// Miniature d'un niveau (16:10, coins arrondis) pour l'écran Test : sous-bois peint par code, avec le motif
        /// du niveau d'après son titre (sentier, rivière, étang, racines, cascade, grotte de cristal, lac, récif…).
        /// Une vraie image déposée dans Resources/UI/Levels/&lt;univers&gt;_&lt;numéro&gt; la remplace automatiquement.
        /// </summary>
        public static Texture2D LevelArt(string universe, int number, string title, Color main, Color water)
        {
            var custom = Resources.Load<Texture2D>("UI/Levels/" + universe + "_" + number);
            if (custom != null) return custom;
            string key = "level_" + universe + number;
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            const int w = 192, h = 120;
            t = NewTex(w, h, true);
            var px = new Color[w * h];
            string tl = (title ?? "").ToLowerInvariant();
            bool cave = tl.Contains("cave") || tl.Contains("crystal") || tl.Contains("grotte");
            bool fall = tl.Contains("waterfall") || tl.Contains("falls") || tl.Contains("cascade");
            bool pond = tl.Contains("pond") || tl.Contains("lake") || tl.Contains("lagoon") || tl.Contains("pool") || tl.Contains("étang");
            bool river = !pond && (tl.Contains("river") || tl.Contains("stream") || tl.Contains("creek") || tl.Contains("rivière"));
            bool roots = tl.Contains("root") || tl.Contains("racine");
            bool reef = tl.Contains("reef") || tl.Contains("coral") || universe == "coral_kingdom" || universe == "deep_blue";
            bool path = !cave && !fall && !pond && !river && !reef;
            int seed = 7 + number * 131;
            foreach (char ch in universe) seed = seed * 31 + ch;
            var rng = new System.Random(seed);
            float Rn() => (float)rng.NextDouble();
            Color leaf = Color.Lerp(main, new Color(0.22f, 0.45f, 0.22f), 0.55f);
            Color leafDark = leaf * 0.55f; leafDark.a = 1f;
            Color grass = Color.Lerp(leaf, new Color(0.55f, 0.75f, 0.3f), 0.45f);
            Color sky = Color.Lerp(new Color(0.85f, 0.92f, 0.72f), main, 0.12f);
            Color wat = Color.Lerp(water, new Color(0.45f, 0.85f, 0.85f), 0.4f);
            if (cave) { sky = new Color(0.10f, 0.16f, 0.22f); grass = new Color(0.16f, 0.22f, 0.26f); leaf = new Color(0.20f, 0.28f, 0.34f); leafDark = new Color(0.08f, 0.12f, 0.16f); }
            if (reef) { sky = Color.Lerp(water, new Color(0.3f, 0.75f, 0.85f), 0.5f); grass = new Color(0.85f, 0.78f, 0.58f); }
            float ph1 = Rn() * 6f, ph2 = Rn() * 6f, ph3 = Rn() * 6f;
            // troncs du premier plan (gauche et droite)
            float tL = 0.06f + Rn() * 0.08f, tR = 0.86f + Rn() * 0.06f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 = bas, 1 = haut
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    // ciel / fond lumineux
                    Color c = Color.Lerp(sky * 0.92f, sky, v);
                    c.a = 1f;
                    // lumière dorée au centre
                    float glow = Mathf.Exp(-((u - 0.5f) * (u - 0.5f) * 6f + (v - 0.62f) * (v - 0.62f) * 10f));
                    if (!cave) c = Color.Lerp(c, new Color(1f, 0.97f, 0.8f), glow * 0.35f);
                    // lisières lointaines (deux rangées de feuillages)
                    float far = 0.52f + 0.06f * Mathf.Sin(u * 13f + ph1) + 0.03f * Mathf.Sin(u * 31f + ph2);
                    if (v < far) c = Color.Lerp(c, Color.Lerp(leaf, sky, 0.45f), 0.85f);
                    float mid = 0.44f + 0.07f * Mathf.Sin(u * 9f + ph2) + 0.025f * Mathf.Sin(u * 41f + ph3);
                    if (v < mid) c = Color.Lerp(leaf, sky, 0.15f);
                    // sol
                    float ground = 0.34f + 0.03f * Mathf.Sin(u * 5f + ph3);
                    if (v < ground) c = Color.Lerp(grass * 0.8f, grass, v / ground);
                    // motifs
                    if (path)
                    {
                        float cx = 0.5f + 0.08f * Mathf.Sin(v * 9f + ph1);
                        float half = Mathf.Lerp(0.16f, 0.015f, v / ground);
                        if (v < ground && Mathf.Abs(u - cx) < half) c = Color.Lerp(c, new Color(0.82f, 0.72f, 0.52f), 0.8f);
                    }
                    if (river && v < ground)
                    {
                        float cx = 0.55f + 0.16f * Mathf.Sin(v * 11f + ph2);
                        float half = Mathf.Lerp(0.14f, 0.02f, v / ground);
                        if (Mathf.Abs(u - cx) < half) c = Color.Lerp(wat, Color.white, 0.25f * Mathf.Abs(Mathf.Sin(u * 60f + v * 40f)));
                    }
                    if (pond)
                    {
                        float dx = (u - 0.5f) / 0.36f, dy = (v - 0.17f) / 0.13f;
                        float d = dx * dx + dy * dy;
                        if (d < 1f) { c = Color.Lerp(wat * 0.85f, wat, dy * 0.5f + 0.5f); c.a = 1f; if (d > 0.82f) c = Color.Lerp(c, Color.white, 0.35f); }
                    }
                    if (fall)
                    {
                        float cliff = Mathf.Abs(u - 0.5f) < 0.2f + 0.02f * Mathf.Sin(v * 30f) && v > 0.2f && v < 0.82f ? 1f : 0f;
                        if (cliff > 0f) c = Color.Lerp(new Color(0.45f, 0.47f, 0.48f), new Color(0.32f, 0.36f, 0.36f), Mathf.PerlinNoise(u * 20f, v * 20f));
                        if (Mathf.Abs(u - 0.5f) < 0.07f && v > 0.18f && v < 0.8f) c = Color.Lerp(new Color(0.85f, 0.95f, 1f), Color.white, Mathf.PerlinNoise(u * 40f, v * 6f - Time.realtimeSinceStartup * 0f));
                        float dx = (u - 0.5f) / 0.3f, dy = (v - 0.13f) / 0.09f;
                        if (dx * dx + dy * dy < 1f) c = Color.Lerp(wat, Color.white, 0.2f);
                    }
                    if (cave)
                    {
                        // ouverture plus claire au fond et cristaux
                        float dx = (u - 0.5f) / 0.32f, dy = (v - 0.5f) / 0.36f;
                        if (dx * dx + dy * dy < 1f) c = Color.Lerp(c, new Color(0.25f, 0.42f, 0.5f), 0.6f * (1f - (dx * dx + dy * dy)));
                    }
                    if (reef && v < 0.3f)
                    {
                        float bump = 0.18f + 0.08f * Mathf.Abs(Mathf.Sin(u * 17f + ph1));
                        if (v < bump) c = Color.Lerp(new Color(0.95f, 0.5f, 0.45f), new Color(0.98f, 0.7f, 0.4f), Mathf.PerlinNoise(u * 12f, v * 12f));
                    }
                    // troncs et racines
                    if (!reef && !cave)
                    {
                        float tw = 0.045f;
                        foreach (float tx in new[] { tL, tR })
                        {
                            float wob = 0.01f * Mathf.Sin(v * 20f + tx * 50f);
                            float width = tw * (1f + (roots ? 1.6f : 0.6f) * Mathf.Max(0f, 0.3f - v) / 0.3f);
                            if (Mathf.Abs(u - tx - wob) < width && v > 0.02f) c = Color.Lerp(new Color(0.30f, 0.22f, 0.15f), new Color(0.42f, 0.31f, 0.2f), Mathf.PerlinNoise(u * 60f, v * 8f));
                        }
                        // feuillage du haut
                        float can = 0.86f + 0.06f * Mathf.Sin(u * 7f + ph3) + 0.03f * Mathf.Sin(u * 23f + ph1);
                        if (v > can) c = Color.Lerp(leafDark, leaf, Mathf.PerlinNoise(u * 18f, v * 18f));
                        if (roots && v < 0.2f)
                        {
                            float rr = Mathf.Abs(Mathf.Sin(u * 14f + Mathf.Sin(v * 12f) * 1.5f));
                            if (rr < 0.12f) c = new Color(0.36f, 0.26f, 0.17f);
                        }
                    }
                    px[y * w + x] = c;
                }
            }
            // petits détails : fleurs, nénuphars, cristaux
            int dots = cave ? 7 : 22;
            for (int k = 0; k < dots; k++)
            {
                float cu = 0.1f + Rn() * 0.8f, cv = 0.04f + Rn() * (cave ? 0.4f : 0.26f);
                Color dc = cave ? new Color(0.65f, 0.92f, 1f) : pond && Rn() < 0.6f ? new Color(0.35f, 0.62f, 0.3f) : (Rn() < 0.5f ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.95f, 0.95f));
                int r0 = cave ? 4 : 2;
                int cx = Mathf.RoundToInt(cu * (w - 1)), cy = Mathf.RoundToInt(cv * (h - 1));
                for (int yy = -r0 * (cave ? 3 : 1); yy <= r0; yy++)
                    for (int xx = -r0; xx <= r0; xx++)
                    {
                        int X = cx + xx, Y = cy + yy;
                        if (X < 0 || Y < 0 || X >= w || Y >= h) continue;
                        bool inside = cave ? Mathf.Abs(xx) <= r0 * (1f - (yy + r0 * 3f) / (r0 * 4f + 1f)) : xx * xx + yy * yy <= r0 * r0;
                        if (inside) px[Y * w + X] = Color.Lerp(px[Y * w + X], dc, 0.85f);
                    }
            }
            // coins arrondis
            float rad = 12f;
            var halfBox = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = RoundBox(new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f), halfBox, rad);
                    var c = px[y * w + x]; c.a = Sat(0.5f - d); px[y * w + x] = c;
                }
            t.SetPixels(px); t.Apply(true, true);
            return Cache[key] = t;
        }

        /// <summary>
        /// Illustration d'un univers pour sa carte (paysage stylisé : ciel, collines, eau, lumière), générée d'après
        /// ses couleurs. Une vraie image déposée dans Resources/UI/Worlds/&lt;univers&gt; la remplace automatiquement.
        /// </summary>
        public static Texture2D WorldArt(string universe, Color main, Color water, bool night)
        {
            var custom = Resources.Load<Texture2D>("UI/Worlds/" + universe);
            if (custom != null) return custom;
            string key = "world_" + universe;
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            const int w = 192, h = 240;
            t = NewTex(w, h, true);
            var px = new Color[w * h];
            int seed = 17;
            foreach (char ch in universe) seed = seed * 31 + ch; // déterministe sur toutes les plateformes
            var rng = new System.Random(seed);
            bool waterfall = universe == "stony" || universe == "skyfall_springs" || universe == "wild_jungle";
            bool petals = universe == "dimerss";
            bool snow = universe == "frozen_highlands";
            bool flies = night || universe == "forgotten_waters";
            var dots = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 26; i++) dots.Add(new Vector3((float)rng.NextDouble(), 0.12f + (float)rng.NextDouble() * 0.6f, 0.006f + (float)rng.NextDouble() * 0.01f));
            float ph1 = (float)rng.NextDouble() * 6f, ph2 = (float)rng.NextDouble() * 6f, ph3 = (float)rng.NextDouble() * 6f;
            Color skyTop = night ? new Color(0.05f, 0.07f, 0.18f) : Color.Lerp(water, Color.white, 0.55f);
            Color skyBot = night ? new Color(0.18f, 0.20f, 0.40f) : Color.Lerp(LoomaTheme.Sun, water, 0.25f);
            Color far = Color.Lerp(main, skyBot, 0.55f), near = main * 0.85f, deep = Color.Lerp(main, Color.black, 0.45f);
            far.a = near.a = deep.a = 1f;
            Color waterC = water; waterC.a = 1f;
            var stars = new HashSet<int>();
            if (night) for (int i = 0; i < 40; i++) stars.Add(rng.Next(w) + rng.Next(h / 2, h) * w);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h; // 0 en bas
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    var c = Color.Lerp(skyBot, skyTop, Mathf.SmoothStep(0.45f, 1f, v));
                    // soleil / lune
                    float sd = new Vector2((u - 0.72f) * w / h, v - 0.80f).magnitude;
                    c = Color.Lerp(c, night ? new Color(0.95f, 0.95f, 1f) : LoomaTheme.Sun, Sat((0.07f - sd) * 60f) + Sat(0.25f - sd) * 0.35f);
                    if (night && stars.Contains(y * w + x)) c = Color.white;
                    float hill1 = 0.62f + Mathf.Sin(u * 5f + ph1) * 0.05f + Mathf.Sin(u * 11f + ph2) * 0.02f;
                    float hill2 = 0.48f + Mathf.Sin(u * 7f + ph2) * 0.06f + Mathf.Sin(u * 17f + ph3) * 0.015f;
                    float shore = 0.30f + Mathf.Sin(u * 4f + ph3) * 0.04f;
                    if (v < hill1) c = Color.Lerp(c, far, Sat((hill1 - v) * 200f));
                    if (snow && v < hill1 && v > hill1 - 0.05f) c = Color.Lerp(c, Color.white, 0.85f * Sat((v - hill1 + 0.05f) * 40f));
                    if (v < hill2) c = Color.Lerp(c, near, Sat((hill2 - v) * 200f));
                    // arbres en silhouette sur la colline proche
                    float tree = Mathf.Abs(Mathf.Sin(u * 38f + ph1)) * 0.05f;
                    if (v < hill2 + tree && v > hill2 - 0.02f) c = Color.Lerp(c, deep, 0.75f);
                    if (waterfall)
                    {
                        float fx = Mathf.Abs(u - 0.34f);
                        if (fx < 0.045f && v < hill1 - 0.02f && v > shore - 0.02f)
                        {
                            float streak = 0.75f + 0.25f * Mathf.Sin(u * 160f + v * 10f);
                            c = Color.Lerp(c, Color.Lerp(waterC, Color.white, 0.55f) * streak, Sat((0.045f - fx) * 120f));
                        }
                    }
                    if (v < shore)
                    {
                        float ripple = Mathf.Sin(u * 40f + v * 120f) * 0.5f + 0.5f;
                        var wc = Color.Lerp(waterC, Color.white, ripple * 0.12f + Sat((shore - v) * -8f + 1f) * 0.05f);
                        c = Color.Lerp(c, wc * Mathf.Lerp(0.75f, 1f, v / shore), Sat((shore - v) * 200f));
                    }
                    if (petals || flies)
                        foreach (var d in dots)
                        {
                            float dd = new Vector2((u - d.x) * w / h, v - d.y).magnitude;
                            if (dd < d.z * 2.5f)
                            {
                                var dc = petals ? new Color(1f, 0.78f, 0.86f) : new Color(1f, 0.95f, 0.55f);
                                c = Color.Lerp(c, dc, Sat((d.z * 2.5f - dd) / (d.z * 2.5f)) * (petals ? 1f : 0.9f));
                            }
                        }
                    // vignette douce pour la lisibilité du texte posé dessus
                    c = Color.Lerp(c, Color.black, Sat(0.35f - v) * 0.5f);
                    c.a = 1f;
                    px[y * w + x] = c;
                }
            }
            t.SetPixels(px); t.Apply(true, true);
            return Cache[key] = t;
        }

        // ------------------------------------------------------------------ Icônes

        public enum Icon { Play, Pause, Home, Replay, Next, Back, Close, Gear, Worlds, Book, Flag, Profile, Shard, Leaf, Star, Sparkle, Lock, Check, Trophy, Clock, Info, Sound, Music, Medal, List, Sprout, Drop, Compass, People, ProfileCircle, Horizon }

        /// <summary>Icône blanche (128 px, mipmaps), dessinée par champ de distance. À teinter avec GUI.color.</summary>
        public static Texture2D IconTex(Icon icon)
        {
            string key = "icon_" + icon;
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            const int s = 128;
            t = NewTex(s, s, true);
            var px = new Color[s * s];
            Func<Vector2, float> f = IconSdf(icon);
            float pxSize = 2f / s;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    var p = new Vector2((x + 0.5f) / s * 2f - 1f, (y + 0.5f) / s * 2f - 1f);
                    float d = f(p);
                    px[y * s + x] = new Color(1f, 1f, 1f, Sat(0.5f - d / pxSize));
                }
            t.SetPixels(px); t.Apply(true, true);
            return Cache[key] = t;
        }

        // Fonctions de distance (repère [-1,1], y vers le haut)
        static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
        static float Box(Vector2 p, Vector2 c, Vector2 half, float r = 0f) => RoundBox(p - c, half, r);
        static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Sat(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }
        static float Ring(Vector2 p, Vector2 c, float r, float th) => Mathf.Abs((p - c).magnitude - r) - th;
        static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Sat(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
        static float U(float a, float b) => Mathf.Min(a, b);
        static float Sub(float a, float b) => Mathf.Max(a, -b);
        static float I(float a, float b) => Mathf.Max(a, b);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Rot(Vector2 p, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }

        static Vector2[] StarPts(float outer, float inner, int n = 5, float rot = 90f)
        {
            var pts = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                float a = (rot + i * 180f / n) * Mathf.Deg2Rad, r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return pts;
        }

        static Func<Vector2, float> IconSdf(Icon icon)
        {
            switch (icon)
            {
                case Icon.Play:
                    { var tri = new[] { V(-0.42f, 0.62f), V(-0.42f, -0.62f), V(0.66f, 0f) }; return p => Poly(p, tri) - 0.08f; }
                case Icon.Pause:
                    return p => U(Box(p, V(-0.3f, 0f), V(0.14f, 0.6f), 0.1f), Box(p, V(0.3f, 0f), V(0.14f, 0.6f), 0.1f));
                case Icon.Home:
                    {
                        var roof = new[] { V(-0.82f, 0.05f), V(0f, 0.82f), V(0.82f, 0.05f) };
                        return p => Sub(U(Poly(p, roof) - 0.05f, Box(p, V(0f, -0.3f), V(0.55f, 0.42f), 0.1f)), Box(p, V(0f, -0.48f), V(0.16f, 0.26f), 0.08f));
                    }
                case Icon.Replay:
                    {
                        var head = new[] { V(0.30f, 0.86f), V(0.30f, 0.26f), V(0.82f, 0.56f) };
                        return p =>
                        {
                            float arc = Ring(p, V(0f, 0f), 0.6f, 0.12f);
                            float gap = Poly(p, new[] { V(0f, 0f), V(0.2f, 1.2f), V(1.2f, 1.2f), V(1.2f, 0.25f) });
                            return U(Sub(arc, gap), Poly(Rot(p - V(0.1f, 0f), 0f), head) - 0.04f);
                        };
                    }
                case Icon.Next:
                    return p => U(Seg(p, V(-0.2f, 0.55f), V(0.32f, 0f), 0.13f), Seg(p, V(0.32f, 0f), V(-0.2f, -0.55f), 0.13f));
                case Icon.Back:
                    return p => U(Seg(p, V(0.2f, 0.55f), V(-0.32f, 0f), 0.13f), Seg(p, V(-0.32f, 0f), V(0.2f, -0.55f), 0.13f));
                case Icon.Close:
                    return p => U(Seg(p, V(-0.5f, 0.5f), V(0.5f, -0.5f), 0.12f), Seg(p, V(-0.5f, -0.5f), V(0.5f, 0.5f), 0.12f));
                case Icon.Gear:
                    return p =>
                    {
                        float d = Circle(p, Vector2.zero, 0.56f);
                        float a = Mathf.Atan2(p.y, p.x), sector = Mathf.PI * 2f / 8f;
                        float ar = Mathf.Round(a / sector) * sector;
                        var q = Rot(p, -ar * Mathf.Rad2Deg);
                        d = U(d, Box(q, V(0.7f, 0f), V(0.18f, 0.15f), 0.05f));
                        return Sub(d, Circle(p, Vector2.zero, 0.24f));
                    };
                case Icon.Worlds:
                    return p =>
                    {
                        float outer = Ring(p, Vector2.zero, 0.72f, 0.08f);
                        float eq = I(Box(p, Vector2.zero, V(0.72f, 0.07f)), Circle(p, Vector2.zero, 0.72f));
                        var e = new Vector2(p.x / 0.42f, p.y / 0.72f);
                        float mer = Mathf.Abs(e.magnitude - 1f) * 0.42f - 0.07f;
                        return U(U(outer, eq), mer);
                    };
                case Icon.Book:
                    return p =>
                    {
                        float left = Box(Rot(p - V(-0.4f, 0f), -6f), Vector2.zero, V(0.38f, 0.58f), 0.1f);
                        float right = Box(Rot(p - V(0.4f, 0f), 6f), Vector2.zero, V(0.38f, 0.58f), 0.1f);
                        return Sub(U(left, right), Box(p, Vector2.zero, V(0.045f, 0.7f)));
                    };
                case Icon.Flag:
                    {
                        var flag = new[] { V(-0.42f, 0.78f), V(0.68f, 0.78f), V(0.42f, 0.42f), V(0.68f, 0.06f), V(-0.42f, 0.06f) };
                        return p => U(Box(p, V(-0.52f, -0.05f), V(0.09f, 0.85f), 0.08f), Poly(p, flag) - 0.04f);
                    }
                case Icon.Profile:
                    return p => U(Circle(p, V(0f, 0.38f), 0.32f), I(Circle(p, V(0f, -0.7f), 0.68f), Box(p, V(0f, -0.4f), V(0.9f, 0.4f))));
                case Icon.Shard:
                    {
                        var gem = new[] { V(0f, 0.86f), V(0.52f, 0.30f), V(0.36f, -0.62f), V(0f, -0.88f), V(-0.36f, -0.62f), V(-0.52f, 0.30f) };
                        return p => Sub(Poly(p, gem) - 0.03f, U(Seg(p, V(-0.5f, 0.3f), V(0.5f, 0.3f), 0.035f), Seg(p, V(0f, 0.3f), V(0f, -0.8f), 0.035f)));
                    }
                case Icon.Leaf:
                    return p =>
                    {
                        var q = Rot(p, -40f);
                        float leaf = I(Circle(q, V(-0.42f, 0f), 0.86f), Circle(q, V(0.42f, 0f), 0.86f));
                        float vein = Seg(q, V(0f, -0.6f), V(0f, 0.55f), 0.035f);
                        float stem = Seg(q, V(0f, -0.88f), V(0f, -0.5f), 0.06f);
                        return U(Sub(leaf, vein), stem);
                    };
                case Icon.Star:
                    { var pts = StarPts(0.92f, 0.42f); return p => Poly(p, pts) - 0.04f; }
                case Icon.Sparkle:
                    { var pts = StarPts(0.92f, 0.22f, 4, 90f); return p => Poly(p, pts) - 0.02f; }
                case Icon.Lock:
                    return p =>
                    {
                        float body = Box(p, V(0f, -0.3f), V(0.56f, 0.42f), 0.14f);
                        float shackle = I(Ring(p, V(0f, 0.2f), 0.34f, 0.1f), Box(p, V(0f, 0.5f), V(0.6f, 0.4f)));
                        shackle = U(shackle, Box(p, V(-0.34f, 0.12f), V(0.1f, 0.12f)));
                        shackle = U(shackle, Box(p, V(0.34f, 0.12f), V(0.1f, 0.12f)));
                        float hole = U(Circle(p, V(0f, -0.22f), 0.11f), Box(p, V(0f, -0.4f), V(0.05f, 0.16f)));
                        return Sub(U(body, shackle), hole);
                    };
                case Icon.Check:
                    return p => U(Seg(p, V(-0.55f, 0.02f), V(-0.15f, -0.4f), 0.14f), Seg(p, V(-0.15f, -0.4f), V(0.6f, 0.45f), 0.14f));
                case Icon.Trophy:
                    return p =>
                    {
                        float cup = I(Circle(p, V(0f, 0.38f), 0.56f), Box(p, V(0f, 0.2f), V(0.6f, 0.6f)));
                        cup = I(cup, Box(p, V(0f, 0.3f), V(0.6f, 0.48f)));
                        float handles = U(Ring(p, V(-0.5f, 0.42f), 0.2f, 0.07f), Ring(p, V(0.5f, 0.42f), 0.2f, 0.07f));
                        float stem = Box(p, V(0f, -0.35f), V(0.09f, 0.22f));
                        float foot = Box(p, V(0f, -0.66f), V(0.36f, 0.1f), 0.05f);
                        return U(U(cup, handles), U(stem, foot));
                    };
                case Icon.Clock:
                    return p => U(Ring(p, Vector2.zero, 0.7f, 0.1f), U(Seg(p, Vector2.zero, V(0f, 0.42f), 0.08f), Seg(p, Vector2.zero, V(0.3f, -0.12f), 0.08f)));
                case Icon.Info:
                    return p => Sub(Circle(p, Vector2.zero, 0.8f), U(Circle(p, V(0f, 0.38f), 0.11f), Box(p, V(0f, -0.18f), V(0.09f, 0.32f), 0.05f)));
                case Icon.Sound:
                    {
                        var cone = new[] { V(-0.7f, 0.22f), V(-0.32f, 0.22f), V(0.1f, 0.62f), V(0.1f, -0.62f), V(-0.32f, -0.22f), V(-0.7f, -0.22f) };
                        return p => U(Poly(p, cone) - 0.04f, I(Ring(p, V(0.05f, 0f), 0.5f, 0.07f), Box(p, V(0.6f, 0f), V(0.5f, 0.6f))));
                    }
                case Icon.Music:
                    return p => U(U(Circle(p, V(-0.32f, -0.5f), 0.22f), Circle(p, V(0.42f, -0.38f), 0.22f)),
                                  U(U(Box(p, V(-0.14f, 0.1f), V(0.06f, 0.6f)), Box(p, V(0.6f, 0.22f), V(0.06f, 0.6f))), Seg(p, V(-0.14f, 0.66f), V(0.6f, 0.78f), 0.1f)));
                case Icon.Medal:
                    {
                        var ribbon = new[] { V(-0.42f, 0.9f), V(-0.12f, 0.9f), V(0.1f, 0.2f), V(-0.2f, 0.2f) };
                        var ribbon2 = new[] { V(0.42f, 0.9f), V(0.12f, 0.9f), V(-0.1f, 0.2f), V(0.2f, 0.2f) };
                        var st = StarPts(0.24f, 0.11f);
                        return p => U(U(Poly(p, ribbon), Poly(p, ribbon2)), Sub(Circle(p, V(0f, -0.32f), 0.5f), Poly(p - V(0f, -0.32f), st)));
                    }
                case Icon.List:
                    return p => U(U(Seg(p, V(-0.25f, 0.45f), V(0.65f, 0.45f), 0.08f), Seg(p, V(-0.25f, 0f), V(0.65f, 0f), 0.08f)),
                                  U(Seg(p, V(-0.25f, -0.45f), V(0.65f, -0.45f), 0.08f), U(Circle(p, V(-0.6f, 0.45f), 0.1f), U(Circle(p, V(-0.6f, 0f), 0.1f), Circle(p, V(-0.6f, -0.45f), 0.1f)))));
                case Icon.Sprout:
                    return p =>
                    {
                        float stem = Seg(p, V(0f, -0.85f), V(0f, 0.05f), 0.08f);
                        var l = Rot(p - V(-0.36f, 0.32f), 35f);
                        float leftLeaf = I(Circle(l, V(0f, -0.3f), 0.45f), Circle(l, V(0f, 0.3f), 0.45f));
                        var r = Rot(p - V(0.38f, 0.42f), -35f);
                        float rightLeaf = I(Circle(r, V(0f, -0.34f), 0.5f), Circle(r, V(0f, 0.34f), 0.5f));
                        return U(stem, U(leftLeaf, rightLeaf));
                    };
                case Icon.Drop:
                    {
                        var tip = new[] { V(0f, 0.9f), V(-0.42f, 0f), V(0.42f, 0f) };
                        return p => U(Circle(p, V(0f, -0.22f), 0.5f), Poly(p, tip) - 0.02f);
                    }
                case Icon.Compass:
                    {
                        var needle = new[] { V(0.42f, 0.42f), V(0.1f, -0.1f), V(-0.42f, -0.42f), V(-0.1f, 0.1f) };
                        return p => U(Ring(p, Vector2.zero, 0.72f, 0.09f), Poly(p, needle) - 0.02f);
                    }
                case Icon.Horizon: // vue immersive : soleil au-dessus des montagnes et ligne d'horizon
                    {
                        var m1 = new[] { V(-0.86f, -0.42f), V(-0.3f, 0.3f), V(0.26f, -0.42f) };
                        var m2 = new[] { V(-0.1f, -0.42f), V(0.36f, 0.08f), V(0.86f, -0.42f) };
                        return p => U(U(Poly(p, m1) - 0.03f, Poly(p, m2) - 0.03f), U(Circle(p, V(0.42f, 0.5f), 0.24f), Seg(p, V(-0.8f, -0.7f), V(0.8f, -0.7f), 0.07f)));
                    }
                case Icon.People:
                    return p =>
                    {
                        float front = U(Circle(p, V(0.18f, 0.28f), 0.26f), I(Circle(p, V(0.18f, -0.62f), 0.56f), Box(p, V(0.18f, -0.4f), V(0.7f, 0.36f))));
                        float back = U(Circle(p, V(-0.36f, 0.4f), 0.21f), I(Circle(p, V(-0.36f, -0.36f), 0.46f), Box(p, V(-0.36f, -0.16f), V(0.6f, 0.3f))));
                        back = Sub(back, front - 0.09f);
                        return U(front, back);
                    };
                case Icon.ProfileCircle:
                    return p => U(Ring(p, Vector2.zero, 0.8f, 0.08f), I(U(Circle(p, V(0f, 0.2f), 0.26f), Circle(p, V(0f, -0.72f), 0.5f)), Circle(p, Vector2.zero, 0.74f)));
            }
            return p => 1f;
        }
    }
}
