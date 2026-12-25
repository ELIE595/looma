using System;
using UnityEngine;

namespace Looma
{
    /// <summary>Grenouilles, tortues, lézards, crocodiles, tritons et serpents.</summary>
    public static partial class LoomaAnimals
    {
        static void Frog(LoomaSculptor s, Color back, Color belly, Color leg, Color iris, Marks marks = Marks.None, float mark = 0f, bool warty = false, bool pads = false, Color? toes = null, Func<Vector3, Vector3, Color, Color> paint = null, float fat = 1f)
        {
            // corps assis, tête large, yeux saillants, pli de la bouche entre crâne et mâchoire
            float w = Mathf.Sqrt(fat);
            s.Ball(V(0f, 0.26f, -0.02f), V(0.225f * fat, 0.165f * fat, 0.300f), 0.08f, back, -24f);
            s.Ball(V(0f, 0.355f, 0.235f), V(0.185f * w, 0.100f, 0.180f), 0.09f, back, 4f);
            s.Ball(V(0f, 0.285f, 0.240f), V(0.165f * w, 0.070f, 0.150f), 0.012f, back, -4f);
            s.Ball(V(0.112f, 0.432f, 0.215f), Vector3.one * 0.066f, 0.035f, back);
            s.Ball(V(0.185f * fat, 0.150f, -0.170f), V(0.085f, 0.115f, 0.185f), 0.05f, back, 0f, -20f);
            s.skin = Skin.Wet; s.marks = marks;
            s.paint = (p, n, c) =>
            {
                c = Color.Lerp(belly, back, Step(-0.35f, 0.15f, n.y + (p.y - 0.29f) * 1.2f));
                c = Color.Lerp(c, leg, 0.8f * Step(0.13f, 0.18f, Mathf.Abs(p.x)) * Step(0.05f, -0.01f, p.z) * Step(0.29f, 0.24f, p.y));
                c.a = mark * Step(-0.1f, 0.3f, n.y);
                return paint != null ? paint(p, n, c) : c;
            };
            s.Flesh(0.034f); s.paint = null;
            s.EyesAt(V(0.140f, 0.450f, 0.240f), 0.052f, V(0.8f, 0.28f, 0.62f), iris, 0.55f);
            Color t = toes ?? Color.Lerp(leg, belly, 0.25f); leg.a = mark * 0.7f; float pad = pads ? 0.021f : 0.010f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.150f, 0.23f, 0.17f, 0.048f, leg), K(sd * 0.235f, 0.135f, 0.155f, 0.036f, leg), K(sd * 0.225f, 0.045f, 0.225f, 0.027f, leg), K(sd * 0.230f, 0.022f, 0.262f, 0.024f, leg) }, 7, 3);
                s.Loft(new[] { K(sd * 0.215f, 0.150f, -0.06f, 0.055f, leg), K(sd * 0.300f, 0.105f, -0.13f, 0.045f, leg), K(sd * 0.300f, 0.050f, -0.24f, 0.030f, leg), K(sd * 0.285f, 0.028f, -0.10f, 0.027f, leg), K(sd * 0.330f, 0.018f, 0.03f, 0.022f, leg) }, 7, 3);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i - 1.5f) * 0.42f + sd * 0.25f; Vector3 d = V(Mathf.Sin(a), -0.05f, Mathf.Cos(a));
                    Toe(s, V(sd * 0.230f, 0.018f, 0.262f), d * 0.10f, t, pad); Toe(s, V(sd * 0.325f, 0.016f, 0.03f), d * 0.15f, t, pad);
                }
            }
            s.marks = Marks.None;
            if (!warty) return;
            for (int i = 0; i < 46; i++)
            {
                // pustules posées au hasard régulier sur le dos
                float x = (Mathf.Repeat(i * 0.618f, 1f) - 0.5f) * 1.7f, v = Mathf.Repeat(i * 0.414f, 1f), z = Mathf.Lerp(0.16f, -0.27f, v), top = z > 0.05f ? 0.40f : Mathf.Lerp(0.40f, 0.24f, (0.05f - z) / 0.32f);
                float y = top - 0.035f + 0.075f * fat * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                s.Blob(V(x * 0.19f * fat, y, z), Vector3.one * (0.012f + 0.008f * v), Color.Lerp(back, i % 3 == 0 ? H(0x3A2A1E) : belly, 0.35f), null, 0);
            }
        }
        static void Toe(LoomaSculptor s, Vector3 o, Vector3 d, Color c, float pad)
        {
            s.Loft(new[] { new LoomaSculptor.Knot(o, 0.012f, 0.010f, c), new LoomaSculptor.Knot(o + d, 0.008f, 0.007f, c) }, 5, 1);
            s.Blob(o + d, V(pad, pad * 0.7f, pad), c, null, 0);
        }

        static void Turtle(LoomaSculptor s, Color shell, Color seam, Color skin, Color stripe, bool sea, bool leather, float dome, Marks marks, float mark)
        {
            Color plate = H(0xD8C07A);
            s.skin = leather ? Skin.Wet : Skin.Shell; s.marks = marks;
            s.paint = (p, n, c) =>
            {
                float low = Mathf.Max(Step(-0.1f, -0.35f, n.y), Step(0.110f, 0.098f, p.y));
                c = leather ? Mix(shell, H(0x4A4A54), Step(0.75f, 1f, Mathf.Cos(p.x * 48f))) : Mix(c, seam, Step(0.40f, 0.52f, Mathf.Sqrt(p.x * p.x * 1.55f + p.z * p.z)) * 0.7f);
                c = Color.Lerp(c, leather ? H(0x8A8A92) : plate, low); c.a = mark * (1f - low);
                return c;
            };
            s.Ball(V(0f, 0.115f, 0f), V(0.355f, 0.045f, 0.460f), 0.05f, shell);
            s.Ball(V(0f, 0.13f, sea ? 0.02f : -0.01f), V(0.315f, dome, sea ? 0.42f : 0.40f), 0.06f, shell);
            if (sea) s.Cone(V(0f, 0.115f, -0.25f), V(0f, 0.11f, -0.50f), 0.10f, 0.02f, 0.10f, shell, 1.4f);
            s.Flesh(0.040f);
            s.marks = Marks.None; s.skin = Skin.Scale;
            Func<Vector3, Vector3, Color, Color> lines = (p, n, c) => Mix(c, stripe, Step(0.35f, 0.75f, Mathf.Sin(p.y * 90f + Mathf.Abs(p.x) * 50f)) * 0.7f);
            s.paint = lines;
            s.Loft(new[] { K(0f, 0.12f, 0.33f, 0.085f, 0.065f, skin), K(0f, 0.150f, 0.46f, 0.070f, 0.062f, skin), K(0f, 0.185f, 0.565f, 0.083f, 0.072f, skin), K(0f, 0.180f, 0.655f, 0.056f, 0.052f, skin), K(0f, 0.168f, 0.690f, 0.020f, 0.024f, Color.Lerp(skin, Black, 0.3f)) }, 10, 3);
            s.EyesAt(V(0.066f, 0.212f, 0.600f), 0.020f, V(0.9f, 0.25f, 0.4f), sea ? H(0x2A2018) : H(0xE0B040));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (sea)
                {
                    s.flap = p => 0.24f * Mathf.Clamp01((Mathf.Abs(p.x) - 0.25f) / 0.5f);
                    s.Loft(new[] { K(sd * 0.22f, 0.115f, 0.28f, 0.090f, 0.040f, skin), K(sd * 0.42f, 0.105f, 0.27f, 0.105f, 0.026f, skin), K(sd * 0.62f, 0.095f, 0.10f, 0.085f, 0.016f, skin), K(sd * 0.74f, 0.09f, -0.10f, 0.018f, 0.006f, Color.Lerp(skin, stripe, 0.4f)) }, 9, 4, Vector3.forward);
                    s.flap = null;
                    s.Loft(new[] { K(sd * 0.18f, 0.105f, -0.30f, 0.060f, 0.030f, skin), K(sd * 0.29f, 0.095f, -0.42f, 0.070f, 0.018f, skin), K(sd * 0.33f, 0.09f, -0.55f, 0.016f, 0.006f, skin) }, 8, 3);
                    continue;
                }
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? 0.26f : -0.27f, f = k == 0 ? 0.10f : -0.06f, dir = Mathf.Sign(f), zf = z + f * 1.25f;
                    s.Leg(0.14f, (k == 0) == (sd < 0) ? 0f : 0.5f);
                    s.Loft(new[] { K(sd * 0.24f, 0.115f, z, 0.062f, 0.050f, skin), K(sd * 0.36f, 0.080f, z + f * 0.6f, 0.055f, 0.042f, skin), K(sd * 0.40f, 0.030f, z + f, 0.050f, 0.028f, skin) }, 8, 3, Vector3.forward);
                    s.Blob(V(sd * 0.415f, 0.020f, zf), V(0.060f, 0.018f, 0.062f), skin);
                    s.paint = null; s.skin = Skin.Horn;
                    for (int i = -1; i <= 1; i++) s.Spike(V(sd * 0.445f + i * 0.026f, 0.020f, zf + 0.040f * dir), V(sd * 0.465f + i * 0.032f, 0.006f, zf + 0.085f * dir), 0.008f, H(0x4A4234), H(0x2A2620));
                    s.skin = Skin.Scale; s.paint = lines; s.NoLeg();
                }
            }
            s.Loft(new[] { K(0f, 0.10f, -0.38f, 0.035f, 0.028f, skin), K(0f, 0.085f, -0.50f, 0.018f, skin), K(0f, 0.075f, -0.60f, 0.003f, skin) }, 7, 2);
            s.paint = null;
        }

        /// <summary>Corps allongé à quatre pattes écartées : lézard, crocodile, triton, salamandre.</summary>
        class Crawl
        {
            public float headL = 0.15f, headW = 0.052f, headH = 0.040f, snoutW = 0.4f, body = 0.36f, wide = 0.062f, tall = 0.050f, tail = 0.60f, tailFlat = 1f, tailFin, leg = 0.13f, legR = 0.016f, stand = 0.055f, crest, eye = 0.016f, eyeUp = 0.7f, sway = 0.10f, bend = 0.03f;
            public Color back, belly, legC; public Color? crestC; public Color iris = H(0xD8A83A); public Skin skin = Skin.Scale; public Marks marks; public float mark, scale = 1f; public bool swim;
            public Func<Vector3, Vector3, Color, Color> paint; public Action<LoomaSculptor, Crawl> extra;
            public float Neck => 0.44f - headL;
            public float Rump => Neck - body;
            /// <summary>Le corps ondule un peu, même au repos.</summary>
            public float X(float z) => bend * Mathf.Sin((Neck - z) * 5.2f) * Mathf.Clamp01((Neck - z) * 4f);
            public float Wave(Vector3 p) => sway * Mathf.Pow(Mathf.Clamp01((Neck - p.z) / (body + tail)), 2f);
        }

        static void Build(LoomaSculptor s, Crawl b)
        {
            const float z0 = 0.44f; float zn = b.Neck, zb = b.Rump, y = b.stand; Color c = b.back;
            float za = zn - b.body * 0.3f, zc = zn - b.body * 0.62f, zd = zb - b.tail * 0.3f, ze = zb - b.tail * 0.68f, zf = zb - b.tail;
            s.skin = b.skin; s.marks = b.marks; s.wave = b.Wave;
            s.paint = (p, n, q) => { q = Color.Lerp(b.belly, b.back, Step(-0.45f, 0f, n.y)); q.a = b.mark * Step(-0.35f, 0.1f, n.y); return b.paint != null ? b.paint(p, n, q) : q; };
            s.Loft(new[] {
                K(0f, y + 0.004f, z0, b.headW * b.snoutW * 0.45f, b.headH * 0.35f, c), K(0f, y + 0.006f, z0 - b.headL * 0.12f, b.headW * b.snoutW, b.headH * 0.55f, c),
                K(0f, y + 0.010f, z0 - b.headL * 0.52f, b.headW * Mathf.Lerp(b.snoutW, 1f, 0.72f), b.headH * 0.92f, c), K(0f, y + 0.010f, z0 - b.headL * 0.80f, b.headW, b.headH, c),
                K(0f, y + 0.004f, zn, b.headW * 0.78f, b.headH * 0.92f, c), K(b.X(za), y, za, b.wide * 0.95f, b.tall * 0.95f, c), K(b.X(zc), y, zc, b.wide, b.tall, c), K(b.X(zb), y, zb, b.wide * 0.68f, b.tall * 0.80f, c),
                K(b.X(zd), y - 0.004f, zd, b.wide * 0.42f * b.tailFlat, b.tall * 0.58f, c), K(b.X(ze), y - 0.010f, ze, b.wide * 0.22f * b.tailFlat, b.tall * 0.34f, c), K(b.X(zf), y - 0.012f, zf, 0.003f, 0.004f, c) }, 12, 3);
            s.marks = Marks.None; s.paint = null;
            if (b.crest > 0f || b.tailFin > 0f)
            {
                // crête du dos et nageoire de queue
                const int n = 22; Color cc = b.crestC ?? b.back, ce = Color.Lerp(cc, White, 0.25f);
                var root = new Vector3[n]; var edge = new Vector3[n]; var r2 = new Vector3[n]; var e2 = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float z = Mathf.Lerp(zn - 0.01f, zb - b.tail * 0.97f, i / (n - 1f)), u = Mathf.Clamp01((zb - z) / b.tail), lift = Mathf.Lerp(0f, -0.012f, u), th = b.tall * (u <= 0f ? Mathf.Lerp(1f, 0.80f, Mathf.InverseLerp(zc, zb, z)) : u < 0.3f ? Mathf.Lerp(0.80f, 0.58f, u / 0.3f) : u < 0.68f ? Mathf.Lerp(0.58f, 0.34f, (u - 0.3f) / 0.38f) : Mathf.Lerp(0.34f, 0.04f, (u - 0.68f) / 0.32f)), f = b.tailFin * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f));
                    float h = z > zb ? b.crest * Mathf.Sin(Mathf.PI * Mathf.Clamp01((zn - z) / b.body * 0.96f + 0.04f)) * (0.72f + 0.28f * (i % 2)) : f;
                    root[i] = V(b.X(z), y + lift + th * 0.7f, z); edge[i] = root[i] + V(0f, h, -0.012f); r2[i] = V(b.X(z), y + lift - th * 0.7f, z); e2[i] = r2[i] - V(0f, f * 0.7f, 0f);
                }
                s.skin = Skin.Fin; s.Sheet(root, edge, cc, ce, 14f, 1);
                if (b.tailFin > 0f) s.Sheet(r2, e2, cc, ce, 14f, 1);
            }
            s.wave = null; s.skin = b.skin;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int h = 0; h < 2; h++)
                {
                    // coude haut, pied à plat, doigts en éventail
                    float z = h == 0 ? zn - b.body * 0.14f : zb + b.body * 0.10f, f = h == 0 ? 0.045f : -0.045f, x = b.X(z), r = b.legR * (h == 0 ? 0.9f : 1.12f);
                    Vector3 foot = V(x + sd * (b.wide * 0.6f + b.leg), r * 0.6f, z + f + 0.02f);
                    s.Leg(Mathf.Max(0.03f, y), (h == 0) == (sd < 0) ? 0f : 0.5f);
                    s.Loft(new[] { K(x + sd * b.wide * 0.45f, y - 0.004f, z, r * 1.25f, b.legC), K(x + sd * (b.wide * 0.6f + b.leg * 0.55f), y * 1.02f, z - f * 0.8f, r, b.legC), new LoomaSculptor.Knot(foot + V(-sd * 0.01f, r * 0.8f, 0f), r * 0.75f, r * 0.7f, b.legC), new LoomaSculptor.Knot(foot, r * 0.7f, r * 0.5f, b.legC) }, 6, 3, Vector3.forward);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.Lerp(-0.35f, 1.55f, i / 3f); Vector3 e = foot + V(sd * Mathf.Sin(a), 0f, Mathf.Cos(a)) * (b.leg * 0.36f); e.y = r * 0.25f;
                        s.Loft(new[] { new LoomaSculptor.Knot(foot, r * 0.42f, r * 0.36f, b.legC), new LoomaSculptor.Knot(e, r * 0.18f, r * 0.18f, b.legC) }, 4, 1);
                    }
                }
            s.NoLeg();
            if (b.eye > 0f) s.EyesAt(V(b.headW * 0.80f * Mathf.Sqrt(Mathf.Max(0.1f, 1f - b.eyeUp * b.eyeUp * 0.7f)), y + 0.010f + b.headH * b.eyeUp, z0 - b.headL * 0.60f), b.eye, V(0.9f, 0.3f, 0.3f), b.iris, b.skin == Skin.Scale ? 0.6f : 0f);
            b.extra?.Invoke(s, b);
        }

        static Crawl Croc(int back, int belly) => new Crawl
        {
            back = H(back), belly = H(belly), legC = H(back), headL = 0.24f, headW = 0.080f, headH = 0.050f, snoutW = 0.52f, wide = 0.098f, tall = 0.070f, tail = 0.52f, tailFlat = 0.8f, leg = 0.10f, legR = 0.026f, stand = 0.070f,
            eye = 0.017f, eyeUp = 0.95f, iris = H(0xD8C040), marks = Marks.Stripes, mark = 0.4f, sway = 0.09f, swim = true, bend = 0.02f, scale = 1.1f, extra = CrocArmor,
        };
        static Crawl Newt(int back, int belly, int crest) => new Crawl
        {
            back = H(back), belly = H(belly), legC = H(back), crestC = H(crest), skin = Skin.Wet, headW = 0.046f, headH = 0.034f, snoutW = 0.7f, wide = 0.052f, tail = 0.47f, tailFlat = 0.5f, tailFin = 0.045f, leg = 0.10f, eye = 0.014f, marks = Marks.Spots, mark = 0.8f,
        };
        static Crawl Salamander(int back, int belly) => new Crawl
        {
            back = H(back), belly = H(belly), legC = H(back), skin = Skin.Wet, headL = 0.13f, headW = 0.064f, headH = 0.038f, snoutW = 0.72f, tall = 0.048f, tail = 0.44f, leg = 0.10f, legR = 0.021f, stand = 0.048f, eye = 0.019f, iris = H(0x14100E),
        };

        static Crawl CrawlFor(string look)
        {
            Crawl b;
            switch (look)
            {
                case "wall_lizard": return new Crawl { back = H(0x7A6A44), belly = H(0xE8DCB8), legC = H(0x7A6A48), marks = Marks.Mottle, mark = 0.8f, scale = 0.95f };
                case "viviparous_lizard":
                    return new Crawl { back = H(0x6E5534), belly = H(0xD8A05A), legC = H(0x6A5236), marks = Marks.Spots, mark = 0.6f, wide = 0.066f, scale = 0.95f, paint = (p, n, c) => n.y > 0.3f ? Mix(c, H(0xD8BC84), 0.8f * Step(0.010f, 0.005f, Mathf.Abs(Mathf.Abs(p.x) - 0.035f))) : c };
                case "basilisk":
                    return new Crawl
                    {
                        back = H(0x3E9A3E), belly = H(0xC0D880), legC = H(0x48A048), wide = 0.050f, tall = 0.066f, stand = 0.115f, leg = 0.17f, legR = 0.019f, tail = 0.72f, crest = 0.095f, tailFin = 0.045f, crestC = H(0x3AB07A), marks = Marks.Spots | Marks.Light, mark = 0.5f, iris = H(0xF0C83A), eye = 0.018f,
                        extra = (s, q) => { s.skin = Skin.Fin; s.Sheet(new[] { V(0f, 0.150f, 0.36f), V(0f, 0.155f, 0.32f), V(0f, 0.145f, 0.28f) }, new[] { V(0f, 0.170f, 0.355f), V(0f, 0.255f, 0.29f), V(0f, 0.200f, 0.23f) }, H(0x3E9A3E), H(0x5AC87A), 4f, 2); },
                    };
                case "green_iguana":
                    return new Crawl
                    {
                        back = H(0x5A9A44), belly = H(0xA8C87A), legC = H(0x5E9048), headW = 0.058f, headH = 0.060f, wide = 0.080f, tall = 0.075f, stand = 0.10f, leg = 0.15f, legR = 0.024f, tail = 0.66f, marks = Marks.Stripes, mark = 0.35f, iris = H(0xD88A2A), scale = 1.05f,
                        extra = (s, q) =>
                        {
                            s.skin = Skin.Horn; // épines du dos, fanon, écaille ronde de la joue
                            for (int i = 0; i < 20; i++) { float u = i / 19f, z = Mathf.Lerp(0.30f, -0.38f, u), y = 0.160f - 0.055f * Step(0.5f, 1f, u); s.Spike(V(q.X(z), y, z), V(q.X(z), y + 0.065f - 0.030f * u, z - 0.030f), 0.009f, H(0x7AB05A), H(0xD8D8A0)); }
                            s.skin = Skin.Scale; s.Loft(new[] { K(0f, 0.095f, 0.36f, 0.010f, 0.020f, H(0x8AB868)), K(0f, 0.045f, 0.335f, 0.008f, 0.036f, H(0x9AC078)), K(0f, 0.012f, 0.31f, 0.003f, 0.012f, H(0x9AC078)) }, 7, 2);
                            for (int sd = -1; sd <= 1; sd += 2) s.Blob(V(sd * 0.052f, 0.092f, 0.315f), V(0.008f, 0.018f, 0.018f), H(0xC8DCA0));
                        },
                    };
                case "caiman": return Croc(0x4A4E38, 0xC8C09A);
                case "saltwater_croc": b = Croc(0x4E5340, 0xD0C8A4); b.headL = 0.25f; b.scale = 1.15f; return b;
                case "salamander":
                    b = Salamander(0x17161A, 0x1E1C22); b.scale = 1.25f; // taches jaune vif de la salamandre tachetée
                    b.paint = (p, n, c) => n.y > -0.2f ? Mix(c, H(0xF6C41E), Mathf.Clamp01(Step(0.60f, 0.66f, Mathf.PerlinNoise(p.z * 13f + 3f, p.x * 16f + 7f)) + Step(0.028f, 0.020f, Mathf.Abs(Mathf.Abs(p.x) - 0.040f)) * Step(0.40f, 0.5f, Mathf.PerlinNoise(p.z * 9f, 4f)) * Step(-0.15f, -0.05f, p.z))) : c;
                    return b;
                case "alpine_salamander":
                    b = Salamander(0x1A191C, 0x26242A); b.scale = 1.05f;
                    b.extra = (s, q) => { s.skin = Skin.Wet; for (int i = 0; i < 9; i++) for (int sd = -1; sd <= 1; sd += 2) { float z = 0.26f - i * 0.040f; s.Blob(V(q.X(z) + sd * 0.050f, 0.066f, z), V(0.012f, 0.010f, 0.013f), H(0x201E22), null, 0); } };
                    return b;
                case "giant_salamander":
                    b = Salamander(0x5E4C38, 0x8E7A60); b.headL = 0.20f; b.headW = 0.120f; b.headH = 0.046f; b.snoutW = 0.86f; b.wide = 0.092f; b.tall = 0.062f; b.tail = 0.40f; b.tailFlat = 0.7f; b.tailFin = 0.045f; b.crestC = H(0x6A5842); b.legR = 0.030f; b.stand = 0.058f; b.eye = 0.008f; b.eyeUp = 0.75f; b.marks = Marks.Mottle; b.mark = 0.75f; b.scale = 1.35f; b.sway = 0.07f; return b;
                case "newt": return Newt(0x6A6A3E, 0xF0A03A, 0x8A8450);
                case "alpine_newt": b = Newt(0x3A5488, 0xF2741E, 0xE0D080); b.crest = 0.016f; b.mark = 0.5f; return b;
                case "crested_newt": b = Newt(0x34322A, 0xF08A1E, 0x4A483A); b.crest = 0.075f; b.tailFin = 0.055f; return b;
                case "axolotl":
                    b = Newt(0xF4BCC4, 0xFAE0E2, 0xF6D0D6); b.marks = Marks.None; b.mark = 0f; b.headL = 0.16f; b.headW = 0.090f; b.headH = 0.050f; b.snoutW = 0.82f; b.body = 0.34f; b.wide = 0.060f; b.tall = 0.056f; b.tail = 0.40f; b.tailFin = 0.060f; b.crest = 0.018f; b.legR = 0.018f; b.eye = 0.015f; b.eyeUp = 0.35f; b.iris = H(0x1A1012);
                    b.extra = (s, q) => Plumes(s, 0.300f, 0.075f, 0.075f, 0.13f, H(0xF07A94)); return b;
                case "olm":
                    b = Newt(0xF6D6CE, 0xFAE8E2, 0xF8DCD6); b.marks = Marks.None; b.mark = 0f; b.headW = 0.044f; b.headH = 0.030f; b.snoutW = 0.62f; b.body = 0.50f; b.wide = 0.036f; b.tall = 0.036f; b.tail = 0.30f; b.tailFin = 0.028f; b.leg = 0.06f; b.legR = 0.010f; b.stand = 0.040f; b.eye = 0f; b.bend = 0.06f;
                    b.extra = (s, q) => Plumes(s, 0.295f, 0.050f, 0.036f, 0.070f, H(0xE84A5A)); return b;
            }
            return null;
        }

        /// <summary>Écussons du dos, crête de queue, dents et bosses des yeux du crocodile.</summary>
        static void CrocArmor(LoomaSculptor s, Crawl q)
        {
            Color c = Color.Lerp(q.back, Black, 0.25f), l = Color.Lerp(q.back, White, 0.15f); float zn = q.Neck, zb = q.Rump;
            s.skin = Skin.Horn; s.wave = q.Wave;
            for (int i = 0; i < 16; i++)
                for (int k = -1; k <= 1; k++)
                {
                    float z = Mathf.Lerp(zn - 0.02f, zb - 0.06f, i / 15f), x = k * 0.036f + q.X(z), y = q.stand + q.tall * Mathf.Lerp(0.90f, 0.66f, Step(zb + 0.08f, zb - 0.06f, z)) - 0.006f * Mathf.Abs(k);
                    s.Spike(V(x, y, z), V(x, y + 0.026f, z - 0.018f), 0.014f, c, l);
                }
            for (int i = 0; i < 14; i++)
            {
                float u = i / 13f, z = zb - 0.08f - u * q.tail * 0.80f, y = q.stand + q.tall * Mathf.Lerp(0.62f, 0.10f, u);
                s.Spike(V(q.X(z), y, z), V(q.X(z), y + 0.050f - 0.025f * u, z - 0.018f), 0.013f, c, l);
            }
            s.wave = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.skin = Skin.Horn;
                for (int i = 0; i < 8; i++) { float z = 0.425f - i * 0.022f, x = sd * q.headW * (0.52f + 0.045f * i); s.Spike(V(x, q.stand + 0.004f, z), V(x, q.stand - 0.018f, z), 0.0045f, White, White); }
                s.skin = q.skin;
                s.Blob(V(sd * 0.044f, q.stand + 0.050f, 0.290f), V(0.026f, 0.018f, 0.030f), q.back); s.Blob(V(sd * 0.018f, q.stand + 0.030f, 0.428f), V(0.012f, 0.010f, 0.012f), q.back, null, 0);
            }
        }

        /// <summary>Branchies en plumeau (axolotl, protée).</summary>
        static void Plumes(LoomaSculptor s, float z, float y, float x, float len, Color c)
        {
            Color l = Color.Lerp(c, White, 0.3f); s.wave = p => 0.02f;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 o = V(sd * x * 0.8f, y, z - i * 0.018f), d = V(sd, 0.9f - i * 0.45f, -0.45f - 0.15f * i).normalized, up = Vector3.Cross(d, Vector3.forward).normalized * (len * 0.24f);
                    Vector3 a = o + d * len * 0.15f, m = o + d * len * 0.55f, e = o + d * len;
                    s.skin = Skin.Smooth; s.Loft(new[] { new LoomaSculptor.Knot(o, 0.011f, 0.011f, c), new LoomaSculptor.Knot(m, 0.007f, 0.007f, c), new LoomaSculptor.Knot(e, 0.002f, 0.002f, c) }, 5, 2);
                    s.skin = Skin.Fin; s.Sheet(new[] { a, m, e }, new[] { a + up, m + up, e }, c, l, 9f, 1); s.Sheet(new[] { a, m, e }, new[] { a - up, m - up, e }, c, l, 9f, 1);
                }
            s.wave = null;
        }

        static void Snake(LoomaSculptor s, Color c, Color belly, float r, Skin skin, Marks marks, float mark, Color? collar, float finH, Color iris, float headW = 1.35f)
        {
            const int n = 15; var k = new LoomaSculptor.Knot[n];
            float X(float z) => 0.060f * Mathf.Sin(z * 9.5f) * Mathf.Clamp01((0.46f - z) * 3f);
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), z = Mathf.Lerp(0.5f, -0.55f, u), w = i == 0 ? 0.35f : i == 1 ? headW : u < 0.6f ? 1f : Mathf.Lerp(1f, 0.10f, (u - 0.6f) / 0.4f), h = i == 0 ? 0.45f : i == 1 ? 0.85f : w;
                k[i] = K(X(z), r, z, r * w, r * h, c);
            }
            s.wave = p => 0.055f * Mathf.Clamp01((0.5f - p.z) * 1.6f); s.skin = skin; s.marks = marks;
            s.paint = (p, nn, q) => { q = Color.Lerp(belly, q, Step(-0.5f, -0.05f, nn.y)); if (collar.HasValue) q = Mix(q, collar.Value, Step(0.026f, 0.016f, Mathf.Abs(p.z - 0.385f))); q.a = mark * Step(-0.2f, 0.2f, nn.y); return q; };
            s.Loft(k, 9, 3); s.paint = null; s.marks = Marks.None;
            if (finH > 0f)
            {
                // nageoire continue de l'anguille
                const int m = 16; var a = new Vector3[m]; var b = new Vector3[m]; var a2 = new Vector3[m]; var b2 = new Vector3[m]; Color e = Color.Lerp(c, belly, 0.4f);
                for (int i = 0; i < m; i++)
                {
                    float u = i / (m - 1f), z = Mathf.Lerp(0.18f, -0.56f, u), rr = r * (z > -0.13f ? 0.92f : Mathf.Lerp(0.92f, 0.1f, (-0.13f - z) / 0.42f)), h = finH * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.03f, 0.9f, u)), 0.6f);
                    a[i] = V(X(z), r + rr, z); b[i] = a[i] + V(0f, h, -0.02f); a2[i] = V(X(z), r - rr, z); b2[i] = a2[i] - V(0f, h * Step(0.35f, 0.55f, u), 0.02f);
                }
                s.skin = Skin.Fin; s.Sheet(a, b, c, e, 16f, 1); s.Sheet(a2, b2, c, e, 16f, 1);
                for (int sd = -1; sd <= 1; sd += 2) s.Sheet(new[] { V(sd * r * 0.8f, r, 0.36f), V(sd * r * 0.85f, r * 0.9f, 0.33f) }, new[] { V(sd * r * 2.4f, r * 0.9f, 0.32f), V(sd * r * 1.9f, r * 0.7f, 0.26f) }, c, belly, 4f, 1);
            }
            s.wave = null;
            s.EyesAt(V(r * headW * 0.68f, r * 1.42f, 0.440f), r * 0.32f, V(0.9f, 0.3f, 0.35f), iris, skin == Skin.Scale ? 0.6f : 0f);
        }

        /// <summary>Le Veilleur des eaux : petit dragon d'eau à cornes et moustaches.</summary>
        static void WaterWatcher(LoomaSculptor s)
        {
            Color horn = H(0xF6E8B0), whisk = H(0xBFFFF0);
            Snake(s, H(0x4AC8BC), H(0xD8FFF4), 0.050f, Skin.Scale, Marks.Spots | Marks.Light, 0.8f, H(0xF6E890), 0.095f, H(0xF8E070), 1.45f);
            s.skin = Skin.Horn;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.wave = null; s.Loft(new[] { K(sd * 0.035f, 0.095f, 0.42f, 0.013f, horn), K(sd * 0.075f, 0.185f, 0.34f, 0.009f, horn), K(sd * 0.085f, 0.235f, 0.22f, 0.002f, White) }, 6, 4);
                s.wave = p => 0.05f * Mathf.Clamp01(Mathf.Abs(p.x) * 5f); s.Loft(new[] { K(sd * 0.035f, 0.045f, 0.49f, 0.006f, whisk), K(sd * 0.13f, 0.08f, 0.55f, 0.004f, whisk), K(sd * 0.24f, 0.05f, 0.42f, 0.001f, White) }, 4, 4);
            }
            s.wave = null;
        }

        static void Tadpole(LoomaSculptor s)
        {
            Color c = H(0x3A3226), l = H(0x6A5C44), e = H(0x9A8A68);
            s.skin = Skin.Wet; s.marks = Marks.Fine | Marks.Light; s.paint = (p, n, k) => { k = Color.Lerp(k, l, 0.6f * Step(-0.1f, -0.4f, n.y)); k.a = 0.35f; return k; };
            s.wave = p => 0.16f * Mathf.Pow(Mathf.Clamp01((0.05f - p.z) / 0.75f), 1.4f);
            s.Loft(new[] { K(0f, 0f, 0.46f, 0.05f, c), K(0f, 0.01f, 0.40f, 0.13f, 0.11f, c), K(0f, 0f, 0.22f, 0.185f, 0.165f, c), K(0f, 0f, 0.04f, 0.115f, c), K(0f, 0.01f, -0.10f, 0.045f, 0.065f, c), K(0f, 0.01f, -0.45f, 0.022f, 0.035f, c), K(0f, 0.01f, -0.76f, 0.003f, l) }, 11, 3); s.marks = Marks.None; s.paint = null;
            var a = new Vector3[9]; var b = new Vector3[9]; var d = new Vector3[9];
            for (int i = 0; i < 9; i++) { float u = i / 8f, z = Mathf.Lerp(0f, -0.80f, u), h = 0.115f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.05f, 0.98f, u)), 0.7f); a[i] = V(0f, 0.01f, z); b[i] = V(0f, 0.03f + h, z); d[i] = V(0f, -0.01f - h * 0.85f, z); }
            s.skin = Skin.Fin; s.Sheet(a, b, c, e, 8f, 1); s.Sheet(a, d, c, e, 8f, 1); s.wave = null;
            s.EyesAt(V(0.125f, 0.075f, 0.335f), 0.030f, V(0.8f, 0.45f, 0.4f), H(0xC8A040));
        }
    }
}
