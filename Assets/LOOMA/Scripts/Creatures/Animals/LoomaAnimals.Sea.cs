using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>Raies, méduses, pieuvres, coquillages, étoiles et hippocampe.</summary>
    public static partial class LoomaAnimals
    {
        static void Ray(LoomaSculptor s, Color back, Color belly, float span, float len, float sweep, bool horns, Marks marks, float mark, float tail)
        {
            // disque sculpté dont les ailes battent (poids croissant vers les bords)
            const int n = 17, m = 10;
            s.skin = Skin.Wet; s.marks = marks;
            s.flap = p => Mathf.Pow(Mathf.Clamp01(Mathf.Abs(p.x) / span), 1.7f) * 0.20f;
            for (int face = 0; face < 2; face++)
            {
                bool top = face == 0;
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= m; j++)
                {
                    var row = new Vector3[n];
                    for (int i = 0; i < n; i++)
                    {
                        float x = Mathf.Lerp(-1f, 1f, i / (n - 1f)), ax = Mathf.Abs(x), v = j / (float)m;
                        float lead = len * (0.50f - 0.42f * Mathf.Pow(ax, 1.5f)) - sweep * ax * ax, trail = -len * (0.46f - 0.40f * Mathf.Pow(ax, 0.8f)) - sweep * ax * ax;
                        float thick = 0.085f * Mathf.Exp(-ax * ax * 9f) * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.75f)) + 0.018f * (1f - ax) * Mathf.Sin(Mathf.PI * v);
                        row[i] = V(x * span, top ? thick : -thick * 0.45f, Mathf.Lerp(lead, trail, v));
                    }
                    rows.Add(row);
                }
                s.paint = (p, nn, c) =>
                {
                    // manta : épaules claires en chevron et bout des ailes éclairci
                    if (horns && top) c = Mix(c, H(0xD8DCE0), 0.8f * Step(0.055f, 0.015f, Mathf.Abs(p.z - len * 0.30f + Mathf.Abs(p.x) * 0.55f)) * Step(0.09f, 0.15f, Mathf.Abs(p.x)) * Step(0.42f, 0.28f, Mathf.Abs(p.x)));
                    c.a = top ? mark : 0f; return c;
                };
                s.Grid(rows, top ? back : belly, !top);
            }
            s.paint = null; s.marks = Marks.None; s.flap = null;
            s.wave = p => 0.12f * Mathf.Pow(Mathf.Clamp01((-len * 0.4f - p.z) / tail), 2f);
            s.Loft(new[] { K(0f, 0.015f, -len * 0.36f, 0.030f, 0.022f, back), K(0f, 0.012f, -len * 0.46f - tail * 0.3f, 0.012f, back), K(0f, 0.01f, -len * 0.46f - tail, 0.002f, Color.Lerp(back, Black, 0.5f)) }, 6, 4);
            s.wave = null;
            if (horns)
                for (int sd = -1; sd <= 1; sd += 2)
                    s.Loft(new[] { K(sd * 0.085f, 0f, len * 0.40f, 0.012f, 0.030f, back), K(sd * 0.095f, -0.01f, len * 0.54f, 0.010f, 0.026f, back), K(sd * 0.075f, -0.02f, len * 0.64f, 0.003f, 0.006f, back) }, 7, 3);
            s.EyesAt(horns ? V(0.105f, 0.012f, len * 0.40f) : V(0.060f, 0.062f, len * 0.27f), 0.015f, horns ? V(1f, 0.1f, 0.3f) : V(0.6f, 0.8f, 0.3f), H(0xC8A040));
        }

        /// <summary>Méduse : ombrelle à lobes qui pulse, bras frisés au centre, tentacules au bord. flipped = posée sur le dos.</summary>
        static void Jelly(LoomaSculptor s, Color bell, Color rim, Color arm, float tall, int arms, float armLen, bool frill, bool glow, bool flipped = false)
        {
            float f = flipped ? -1f : 1f;
            const int n = 18, m = 7;
            s.skin = glow ? Skin.Glow : Skin.Wet;
            s.flap = p => p.y * f < 0.02f ? 0.10f * Mathf.Clamp01(0.3f - p.y * f) : 0f;
            for (int face = 0; face < 2; face++)
            {
                float q = face == 0 ? 1f : 0.86f; Color c0 = face == 0 ? bell : Color.Lerp(bell, Black, 0.3f);
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= m; j++)
                {
                    float a = Mathf.Lerp(0.02f, 1f, j / (float)m) * Mathf.PI * 0.56f; var row = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float b = i % n / (float)n * Mathf.PI * 2f, r = Mathf.Sin(a) * 0.40f * q * (j == m ? 1f + 0.055f * Mathf.Cos(b * 9f) : 1f);
                        row[i] = V(Mathf.Cos(b) * r, f * Mathf.Cos(a) * tall * q, Mathf.Sin(b) * r);
                    }
                    rows.Add(row);
                }
                s.paint = (p, nn, c) => Mix(c0, rim, Mathf.Clamp01(Step(0.30f, 0.41f, Mathf.Sqrt(p.x * p.x + p.z * p.z)) + 0.35f * Step(0.7f, 1f, Mathf.Cos(Mathf.Atan2(p.z, p.x) * 9f))));
                s.Grid(rows, c0, (face == 0) == flipped);
            }
            s.paint = null; s.flap = null;
            s.skin = glow ? Skin.Glow : Skin.Smooth;
            s.wave = p => 0.16f * Mathf.Clamp01(-p.y * f / Mathf.Max(0.1f, armLen));
            for (int i = 0; i < arms; i++)
            {
                bool inner = frill && i % 2 == 0;
                float a = i / (float)arms * Mathf.PI * 2f, r = inner ? 0.10f : 0.34f, w = inner ? 0.034f : 0.009f, L = armLen * (inner ? 0.85f : 1f) * (0.85f + 0.3f * Mathf.Repeat(i * 0.618f, 1f));
                Vector3 d = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), down = V(0f, -f, 0f);
                s.Loft(new[] {
                    new LoomaSculptor.Knot(d * r + down * 0.01f, w, w * 0.7f, arm), new LoomaSculptor.Knot(d * (r * 0.95f + 0.02f * Mathf.Sin(i * 2f)) + down * (L * 0.35f), w * 1.2f, w * 0.6f, arm),
                    new LoomaSculptor.Knot(d * (r * 0.8f) + down * (L * 0.7f), w * 0.8f, w * 0.5f, arm), new LoomaSculptor.Knot(d * (r * 0.7f) + down * L, w * 0.15f, w * 0.15f, Color.Lerp(arm, White, 0.4f)) }, 5, 2);
            }
            s.wave = null;
        }

        static void Cephalopod(LoomaSculptor s, string look)
        {
            switch (look)
            {
                case "squid":
                {
                    Color c = H(0xE8A498), d = H(0xC86A5E);
                    s.skin = Skin.Wet; s.marks = Marks.Spots; s.paint = (p, n, k) => { k.a = 0.35f * Step(-0.4f, 0.2f, n.y); return k; };
                    s.Loft(new[] { K(0f, 0f, 0.08f, 0.085f, 0.080f, c), K(0f, 0f, 0.0f, 0.100f, 0.095f, c), K(0f, 0f, -0.20f, 0.090f, 0.085f, c), K(0f, 0f, -0.40f, 0.050f, 0.048f, d), K(0f, 0f, -0.52f, 0.006f, d) }, 12, 3);
                    s.Loft(new[] { K(0f, 0f, 0.05f, 0.060f, c), K(0f, 0f, 0.14f, 0.072f, 0.062f, c), K(0f, -0.004f, 0.22f, 0.050f, 0.046f, d) }, 11, 3);
                    s.marks = Marks.None; s.paint = null; s.skin = Skin.Fin;
                    for (int sd = -1; sd <= 1; sd += 2)
                        s.Sheet(new[] { V(sd * 0.05f, 0f, -0.24f), V(sd * 0.04f, 0f, -0.34f), V(sd * 0.02f, 0f, -0.44f), V(0f, 0f, -0.51f) },
                            new[] { V(sd * 0.10f, 0.01f, -0.24f), V(sd * 0.23f, 0.02f, -0.33f), V(sd * 0.19f, 0.01f, -0.43f), V(0f, 0f, -0.53f) }, c, H(0xF4C8BE), 5f, 2);
                    s.EyesAt(V(0.056f, 0.010f, 0.145f), 0.030f, V(1f, 0.1f, 0.15f), H(0xD8E8F0));
                    Arms(s, V(0f, -0.004f, 0.20f), 8, 0.030f, 0.30f, 0.013f, c, d, 0.10f); Arms(s, V(0f, -0.01f, 0.20f), 2, 0.02f, 0.50f, 0.008f, c, d, 0.05f);
                    break;
                }
                case "octopus":
                {
                    Color c = H(0xC0603A), d = H(0xE8A888); Vector3 o = V(0f, 0f, 0.03f);
                    s.skin = Skin.Wet; s.marks = Marks.Mottle; s.paint = (p, n, k) => { k = Color.Lerp(d, k, Step(-0.4f, 0.1f, n.y)); k.a = 0.45f; return k; };
                    s.Ball(V(0f, 0.27f, -0.13f), V(0.120f, 0.125f, 0.165f), 0.06f, c, 24f); s.Ball(V(0f, 0.16f, 0.03f), V(0.092f, 0.085f, 0.090f), 0.06f, c);
                    s.Ball(V(0.052f, 0.215f, 0.06f), Vector3.one * 0.040f, 0.03f, c); s.Ball(V(0f, 0.08f, 0.03f), V(0.13f, 0.06f, 0.13f), 0.07f, c);
                    s.Flesh(0.030f); s.paint = null; s.marks = Marks.None;
                    s.EyesAt(V(0.068f, 0.225f, 0.082f), 0.026f, V(0.75f, 0.25f, 0.6f), H(0xF0C84A), 0.8f);
                    s.wave = p => 0.05f * Mathf.Clamp01((p - o).magnitude - 0.15f) / 0.4f;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (i + 0.5f) / 8f * Mathf.PI * 2f; Vector3 e = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), t = V(-e.z, 0f, e.x) * (i % 2 == 0 ? 1f : -1f);
                        s.Loft(new[] {
                            new LoomaSculptor.Knot(o + e * 0.06f + V(0f, 0.085f, 0f), 0.044f, 0.040f, c), new LoomaSculptor.Knot(o + e * 0.20f + V(0f, 0.035f, 0f), 0.034f, 0.030f, c), new LoomaSculptor.Knot(o + e * 0.36f + t * 0.05f + V(0f, 0.022f, 0f), 0.023f, 0.020f, c),
                            new LoomaSculptor.Knot(o + e * 0.47f + t * 0.14f + V(0f, 0.016f, 0f), 0.014f, 0.013f, d), new LoomaSculptor.Knot(o + e * 0.44f + t * 0.22f + V(0f, 0.022f, 0f), 0.004f, 0.004f, d) }, 7, 3);
                    }
                    s.wave = null;
                    break;
                }
                case "dumbo_octopus": case "vampire_squid":
                {
                    bool v = look == "vampire_squid"; Color c = v ? H(0x8A2430) : H(0xF2B8B4), d = v ? H(0x4A141E) : H(0xE88A94);
                    s.skin = Skin.Smooth;
                    s.Ball(V(0f, 0.06f, 0f), V(0.20f, 0.19f, 0.21f), 0.06f, c); s.Ball(V(0f, -0.08f, 0.02f), V(0.17f, 0.11f, 0.17f), 0.08f, c); s.Ball(V(0.10f, 0.02f, 0.14f), Vector3.one * 0.065f, 0.05f, c);
                    s.Flesh(0.036f);
                    s.EyesAt(V(0.125f, 0.025f, 0.170f), 0.044f, V(0.6f, 0.1f, 0.8f), v ? H(0x5AC8F0) : H(0x3A2430));
                    s.skin = Skin.Smooth; s.flap = p => 0.22f * Mathf.Clamp01((Mathf.Abs(p.x) - 0.15f) / 0.2f);
                    for (int sd = -1; sd <= 1; sd += 2) // oreilles-nageoires
                        s.Loft(new[] { K(sd * 0.14f, 0.13f, -0.02f, 0.050f, 0.016f, c), K(sd * 0.25f, 0.18f, -0.03f, 0.085f, 0.014f, c), K(sd * 0.35f, 0.21f, -0.05f, 0.060f, 0.009f, d), K(sd * 0.39f, 0.21f, -0.06f, 0.010f, 0.004f, d) }, 8, 3, Vector3.up);
                    const int n = 24; var rows = new List<Vector3[]>(); // jupe tendue entre les bras
                    for (int j = 0; j <= 4; j++)
                    {
                        var row = new Vector3[n + 1]; float u = j / 4f;
                        for (int i = 0; i <= n; i++) { float a = i % n / (float)n * Mathf.PI * 2f, r = Mathf.Lerp(0.155f, 0.30f, Mathf.Pow(u, 0.8f)) * (1f - 0.16f * u * (0.5f - 0.5f * Mathf.Cos(a * 8f))); row[i] = V(Mathf.Cos(a) * r, -0.10f - 0.24f * u, 0.02f + Mathf.Sin(a) * r); }
                        rows.Add(row);
                    }
                    s.flap = p => 0.12f * Mathf.Clamp01(-p.y - 0.12f);
                    s.Grid(rows, c, false); s.Grid(rows, d, true); s.flap = null;
                    if (v) { s.skin = Skin.Glow; for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; s.Blob(V(Mathf.Cos(a) * 0.30f, -0.345f, 0.02f + Mathf.Sin(a) * 0.30f), Vector3.one * 0.018f, H(0x6AD8FF)); } }
                    break;
                }
                case "nautilus":
                {
                    Color shell = H(0xF6EAD8), skin = H(0xE8C8A8);
                    s.skin = Skin.Chitin;
                    s.paint = (p, n, k) => { float y = p.y - 0.02f, z = p.z + 0.04f, r = Mathf.Sqrt(y * y + z * z); return p.y > -0.02f || p.z < -0.10f ? Mix(k, H(0xA8482A), Step(0.15f, 0.5f, Mathf.Sin(Mathf.Atan2(y, -z) * 9f + r * 14f)) * Step(0.05f, 0.12f, r)) : k; };
                    s.Ball(V(0f, 0.02f, -0.04f), V(0.135f, 0.245f, 0.245f), 0.03f, shell); s.Cone(V(0f, 0.02f, 0f), V(0f, -0.03f, 0.17f), 0.16f, 0.150f, 0.06f, shell, 0.9f);
                    s.Flesh(0.036f); s.paint = null; s.skin = Skin.Smooth;
                    s.Blob(V(0f, 0.095f, 0.215f), V(0.115f, 0.050f, 0.120f), H(0xB05A3A), Quaternion.Euler(24f, 0f, 0f), 2); s.Blob(V(0f, -0.03f, 0.24f), V(0.115f, 0.115f, 0.095f), skin, null, 2);
                    s.EyesAt(V(0.105f, 0.0f, 0.250f), 0.036f, V(0.95f, 0.1f, 0.3f), H(0xE8DCC0));
                    Arms(s, V(0f, -0.045f, 0.30f), 14, 0.065f, 0.20f, 0.013f, skin, H(0xC88A6A), 0.07f);
                    break;
                }
            }
        }

        static void Arms(LoomaSculptor s, Vector3 o, int n, float ring, float len, float r, Color c, Color tip, float spread)
        {
            s.skin = Skin.Wet; s.wave = p => 0.06f * Mathf.Clamp01((p.z - o.z) / len);
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) / n * Mathf.PI * 2f, L = len * (0.8f + 0.3f * Mathf.Repeat(i * 0.618f, 1f)); Vector3 e = V(Mathf.Cos(a), Mathf.Sin(a), 0f), z = Vector3.forward;
                s.Loft(new[] { new LoomaSculptor.Knot(o + e * ring - z * 0.03f, r, r, c), new LoomaSculptor.Knot(o + e * (ring + spread * 0.5f) + z * (L * 0.4f), r * 0.8f, r * 0.8f, c), new LoomaSculptor.Knot(o + e * (ring + spread) + z * (L * 0.8f), r * 0.5f, r * 0.5f, tip), new LoomaSculptor.Knot(o + e * (ring + spread * 0.7f) + z * L, r * 0.15f, r * 0.15f, tip) }, 5, 2);
            }
            s.wave = null;
        }

        /// <summary>Bénitier entrouvert : deux valves à grosses côtes, manteau charnu ondulé.</summary>
        static void Clam(LoomaSculptor s, Color shell, Color mantle)
        {
            const int n = 60, m = 10; Color groove = Color.Lerp(shell, Black, 0.45f);
            for (int v = 0; v < 2; v++)
                for (int face = 0; face < 2; face++)
                {
                    float sd = v == 0 ? 1f : -1f; var rows = new List<Vector3[]>();
                    for (int j = 0; j <= m; j++)
                    {
                        var row = new Vector3[n + 1]; float q = j / (float)m;
                        for (int i = 0; i <= n; i++)
                        {
                            float a = Mathf.Lerp(-0.12f, 1.12f, i / (float)n) * Mathf.PI, rib = Mathf.Abs(Mathf.Cos(a * 5f - Mathf.PI * 0.5f)), r = q * (0.92f + 0.13f * rib * q), side = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.Clamp(a, 0f, Mathf.PI)) + 0.12f), 0.4f);
                            row[i] = V(Mathf.Cos(a) * 0.50f * r, 0.07f + Mathf.Sin(a) * 0.36f * r, sd * side * ((0.17f + 0.045f * rib * q) * Mathf.Sin(Mathf.PI * (0.06f + 0.60f * Mathf.Pow(q, 0.8f))) * (face == 0 ? 1f : 0.86f) + 0.02f * q));
                        }
                        rows.Add(row);
                    }
                    s.skin = face == 0 ? Skin.Horn : Skin.Smooth;
                    s.paint = null;
                    if (face == 0) s.paint = (p, nn, c) => Mix(c, groove, Step(0.2f, 0.9f, Mathf.Sin(Mathf.Sqrt(p.x * p.x * 0.55f + p.y * p.y) * 95f)) * 0.5f);
                    s.Grid(rows, face == 0 ? shell : White, (face == 0) == (v == 0));
                }
            s.paint = null; s.skin = Skin.Wet; s.marks = Marks.Spots;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var k = new LoomaSculptor.Knot[13];
                for (int i = 0; i < 13; i++)
                {
                    float a = Mathf.Lerp(0.05f, 0.95f, i / 12f) * Mathf.PI, w = 0.5f + 0.5f * Mathf.Cos(a * 10f); Color c = i % 2 == 0 ? mantle : Color.Lerp(mantle, White, 0.25f); c.a = 0.7f;
                    k[i] = K(Mathf.Cos(a) * 0.46f, 0.02f + Mathf.Sin(a) * (0.31f + 0.03f * w), sd * (0.050f + 0.030f * w), 0.050f, 0.046f, c);
                }
                s.Loft(k, 8, 2, Vector3.forward);
            }
            s.marks = Marks.None;
        }

        /// <summary>Coquille en spire : tube qui s'enroule en rétrécissant vers la pointe (-Z), lèvre évasée à l'avant.</summary>
        static void Conch(LoomaSculptor s, Color shell, Color lip, bool flare)
        {
            const int turns = 72; var k = new LoomaSculptor.Knot[turns]; Color l = Color.Lerp(shell, White, 0.35f), d = Color.Lerp(shell, H(0x7A4A2A), 0.4f);
            s.skin = Skin.Horn;
            for (int i = 0; i < turns; i++)
            {
                float u = i / (turns - 1f), mouth = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, u * 16f)), a = -0.6f + u * Mathf.PI * 2f * 4.6f, r = 0.17f * Mathf.Pow(1f - u, 1.25f), t = 0.145f * Mathf.Pow(1f - u, 1.15f) + 0.005f, knob = mouth + 0.10f * Mathf.Max(0f, Mathf.Sin(a * 4f)) * (1f - u);
                k[i] = new LoomaSculptor.Knot(V(Mathf.Cos(a) * r, 0.22f + Mathf.Sin(a) * r, 0.16f - 0.62f * Mathf.Pow(u, 0.9f)), t * knob, t * knob, i % 5 < 2 ? l : i % 5 == 3 ? d : shell);
            }
            s.Loft(k, 14, 1);
            // ouverture : lèvre ourlée et intérieur sombre, tournés vers le bas
            Vector3 at = V(0.140f, 0.124f, 0.16f); var down = Quaternion.LookRotation(V(-0.56f, -0.83f, 0f), Vector3.forward);
            s.skin = Skin.Chitin; s.Blob(at, flare ? V(0.135f, 0.215f, 0.030f) : V(0.116f, 0.122f, 0.040f), lip, down);
            s.Blob(at + V(-0.56f, -0.83f, 0f) * (flare ? 0.022f : 0.034f), flare ? V(0.072f, 0.145f, 0.018f) : V(0.076f, 0.082f, 0.014f), Color.Lerp(lip, Black, 0.45f), down);
        }

        static void Star(LoomaSculptor s, Color c) // étoile de mer
        {
            Color l = Color.Lerp(c, White, 0.45f);
            for (int i = 0; i < 3; i++) // les deux bras de droite sont reflétés à gauche
            {
                float a = i / 5f * Mathf.PI * 2f; Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a));
                s.Cone(d * 0.02f + V(0f, 0.045f, 0f), d * 0.42f + V(0f, 0.030f, 0f), 0.092f, 0.036f, 0.07f, c);
            }
            s.skin = Skin.Smooth; s.marks = Marks.Spots | Marks.Light;
            s.paint = (p, n, k) => { k = Color.Lerp(l, Color.Lerp(k, l, Step(0.075f, 0.12f, p.y) * 0.5f), Step(-0.4f, 0f, n.y)); k.a = n.y > 0f ? 0.7f : 0f; return k; };
            s.Flesh(0.032f); s.paint = null; s.marks = Marks.None;
        }

        static void BrittleStar(LoomaSculptor s, Color c)
        {
            Color l = Color.Lerp(c, White, 0.45f); s.skin = Skin.Scale;
            s.Blob(V(0f, 0.035f, 0f), V(0.105f, 0.032f, 0.105f), c, null, 2);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f; Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), t = V(d.z, 0f, -d.x);
                s.Loft(new[] { new LoomaSculptor.Knot(d * 0.06f + V(0f, 0.03f, 0f), 0.026f, 0.020f, c), new LoomaSculptor.Knot(d * 0.24f + t * 0.05f + V(0f, 0.025f, 0f), 0.019f, 0.016f, l), new LoomaSculptor.Knot(d * 0.40f - t * 0.04f + V(0f, 0.018f, 0f), 0.013f, 0.011f, c), new LoomaSculptor.Knot(d * 0.56f + t * 0.03f + V(0f, 0.012f, 0f), 0.003f, 0.003f, l) }, 7, 4);
            }
        }

        static void SeaLily(LoomaSculptor s, Color c)
        {
            Color l = Color.Lerp(c, White, 0.45f); Vector3 up = V(0f, 0.62f, 0f);
            s.skin = Skin.Smooth; s.wave = p => 0.05f * Mathf.Clamp01(p.y);
            s.Loft(new[] { K(0f, 0f, 0f, 0.030f, c), K(0.02f, 0.25f, 0.01f, 0.018f, c), K(0f, 0.60f, 0f, 0.026f, c) }, 7, 4); s.Blob(up, V(0.055f, 0.045f, 0.055f), c, null, 2);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f; Vector3 d = V(Mathf.Sin(a), 0f, Mathf.Cos(a)), t = V(d.z, 0f, -d.x);
                Vector3[] p = { up + d * 0.04f, up + d * 0.20f + V(0f, 0.12f, 0f), up + d * 0.30f + V(0f, 0.30f, 0f), up + d * 0.24f + V(0f, 0.40f, 0f) }; float[] w = { 0.02f, 0.055f, 0.045f, 0.005f };
                s.skin = Skin.Smooth; s.Loft(new[] { new LoomaSculptor.Knot(p[0], 0.013f, 0.013f, c), new LoomaSculptor.Knot(p[1], 0.010f, 0.010f, c), new LoomaSculptor.Knot(p[2], 0.007f, 0.007f, l), new LoomaSculptor.Knot(p[3], 0.002f, 0.002f, l) }, 5, 3);
                s.skin = Skin.Fin;
                for (int sd = -1; sd <= 1; sd += 2) { var e = new Vector3[4]; for (int j = 0; j < 4; j++) e[j] = p[j] + t * (sd * w[j]); s.Sheet(p, e, c, l, 12f, 1); }
            }
            s.wave = null;
        }

        static void Seahorse(LoomaSculptor s, Color c)
        {
            Color l = Color.Lerp(c, White, 0.45f), d = Color.Lerp(c, H(0x8A4A1E), 0.5f);
            s.skin = Skin.Scale;
            s.paint = (p, n, k) => { k = Mix(k, d, Step(0.3f, 0.9f, Mathf.Sin(p.y * 120f)) * 0.45f); return n.z > 0.35f && p.y < 0.22f && p.y > -0.2f ? Mix(k, l, 0.7f) : k; };
            s.wave = p => 0.03f * Mathf.Clamp01(-p.y - 0.10f);
            s.Loft(new[] {
                K(0f, 0.36f, 0.02f, 0.045f, 0.050f, c), K(0f, 0.24f, -0.035f, 0.050f, 0.055f, c), K(0f, 0.08f, 0.0f, 0.075f, 0.095f, c), K(0f, -0.08f, 0.0f, 0.062f, 0.080f, c), K(0f, -0.23f, -0.05f, 0.036f, 0.040f, c),
                K(0f, -0.38f, -0.03f, 0.026f, 0.028f, c), K(0f, -0.48f, 0.06f, 0.021f, c), K(0f, -0.44f, 0.15f, 0.016f, c), K(0f, -0.37f, 0.11f, 0.011f, c), K(0f, -0.40f, 0.07f, 0.004f, c) }, 10, 4);
            s.wave = null; s.paint = null;
            s.Blob(V(0f, 0.40f, 0.045f), V(0.052f, 0.055f, 0.072f), c, Quaternion.Euler(12f, 0f, 0f), 2);
            s.Loft(new[] { K(0f, 0.385f, 0.08f, 0.032f, c), K(0f, 0.365f, 0.16f, 0.017f, c), K(0f, 0.350f, 0.235f, 0.016f, l), K(0f, 0.346f, 0.25f, 0.020f, l) }, 8, 2);
            s.EyesAt(V(0.043f, 0.415f, 0.070f), 0.021f, V(1f, 0.1f, 0.3f), H(0xE8D060));
            s.skin = Skin.Horn;
            for (int i = 0; i < 5; i++) s.Spike(V(0f, 0.445f, 0.03f - i * 0.012f), V(0f, 0.505f - 0.006f * Mathf.Abs(i - 1), 0.045f - i * 0.028f), 0.008f, c, l);
            for (int i = 0; i < 8; i++) { float y = 0.28f - i * 0.055f, z = -0.075f - 0.02f * Mathf.Sin(i * 0.5f); s.Spike(V(0f, y, z), V(0f, y + 0.01f, z - 0.040f), 0.010f, c, l); }
            s.skin = Skin.Fin; s.wave = p => p.z < -0.11f ? 0.05f : 0f;
            s.Sheet(new[] { V(0f, 0.13f, -0.085f), V(0f, 0.06f, -0.095f), V(0f, -0.02f, -0.085f) }, new[] { V(0f, 0.15f, -0.16f), V(0f, 0.06f, -0.19f), V(0f, -0.03f, -0.15f) }, c, l, 6f, 2); s.wave = null;
        }

        static void SeaSlug(LoomaSculptor s) // nudibranche
        {
            Color c = H(0x5A3AD0), y = H(0xF6D23A);
            s.skin = Skin.Wet; s.wave = p => 0.03f * Mathf.Clamp01(0.2f - p.z);
            s.paint = (p, n, k) => Mix(Mix(k, y, Step(0.105f, 0.125f, Mathf.Abs(p.x))), H(0xE8F0FF), n.y > 0.4f ? Step(0.5f, 0.9f, Mathf.Sin(p.x * 60f)) * 0.7f : 0f);
            s.Ball(V(0f, 0.035f, 0f), V(0.145f, 0.024f, 0.44f), 0.03f, c); s.Ball(V(0f, 0.065f, 0.01f), V(0.095f, 0.062f, 0.38f), 0.03f, c); s.Flesh(0.034f); s.paint = null;
            for (int sd = -1; sd <= 1; sd += 2) s.Loft(new[] { K(sd * 0.045f, 0.10f, 0.29f, 0.017f, c), K(sd * 0.060f, 0.19f, 0.32f, 0.020f, y), K(sd * 0.062f, 0.225f, 0.33f, 0.006f, y) }, 6, 3);
            for (int i = 0; i < 9; i++) // branchies en fleur
            {
                float a = i / 9f * Mathf.PI * 2f; Vector3 o = V(0f, 0.105f, -0.22f), d = V(Mathf.Cos(a) * 0.7f, 1f, Mathf.Sin(a) * 0.7f).normalized;
                s.Loft(new[] { new LoomaSculptor.Knot(o, 0.012f, 0.012f, c), new LoomaSculptor.Knot(o + d * 0.09f, 0.022f, 0.010f, H(0xF0A03A)), new LoomaSculptor.Knot(o + d * 0.15f, 0.003f, 0.003f, y) }, 5, 2);
            }
            s.wave = null;
        }
    }
}
