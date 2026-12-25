using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public static partial class LoomaAnimals
    {
        /// <summary>Poisson, requin ou cétacé : corps lissé, nageoires à rayons, queue. Museau à z = +0,5 ; queue vers -0,5.</summary>
        class Swim
        {
            public float up = 0.13f, low = 0.13f, wide = 0.075f, stem = 0.030f, stemW = 0.018f, snout = 0.35f, front = 1f, rear = 1f, stemZ = -0.32f, lift;
            public Color back = H(0x5A6A5A), side = H(0xA8B0A0), belly = H(0xEDEBE0), fin = H(0x8A9480); public Color? tailC, finEdge;
            public float eye = 0.026f, eyeZ = 0.385f, eyeY = 0.02f; public Color iris = H(0xD8B850);
            public float tail = 0.20f, tailH = 0.15f, fork = 0.45f, upper = 1f; public bool flukes;
            public readonly List<float[]> fins = new List<float[]>(); // { dessus ? 1 : -1, z avant, z arrière, hauteur, recul, pointu }
            public float pec = 0.12f, pecZ = 0.24f, pecY = -0.35f, pecDrop = 0.35f, pecW = 0.08f, pelvic = 0.07f, pelvicZ = 0.05f;
            public Skin skin = Skin.Scale; public Marks marks = Marks.None; public float mark;
            public Func<Vector3, Vector3, Color, Color> paint;
            public Action<LoomaSculptor, Swim> extra;
            public float sway = 0.11f, scale = 1f; public int segs = 12; public bool bottom, bare;
            public Swim Fin(int up, float z0, float z1, float h, float lean = 0.05f, float point = 0.5f) { fins.Add(new[] { up, z0, z1, h, lean, point }); return this; }
        }

        static void Build(LoomaSculptor s, Swim b)
        {
            float[] zs = { 0.5f, 0.485f, 0.44f, 0.36f, 0.24f, 0.10f, -0.05f, -0.20f, b.stemZ };
            float[] prof = { 0.12f, 0.46f * Mathf.Sqrt(b.front), 0.68f * b.front, 0.86f, 0.98f, 1f, 0.84f * b.rear, 0.52f * b.rear, 0f };
            var k = new LoomaSculptor.Knot[zs.Length];
            for (int i = 0; i < zs.Length; i++)
            {
                bool stem = i == 8;
                float u = stem ? b.stem : Mathf.Max(b.stem, prof[i] * b.up), l = stem ? b.stem : Mathf.Max(b.stem, prof[i] * b.low);
                float w = stem ? b.stemW : Mathf.Lerp(b.stemW, b.wide, Mathf.Min(1f, prof[i] * 1.08f));
                if (i < 3)
                {
                    // museau plus ou moins pointu
                    float q = Mathf.Lerp(b.snout, 1f, i / 3f) / Mathf.Lerp(0.35f, 1f, i / 3f);
                    u = prof[i] * b.up * q; l = prof[i] * b.low * q; w = b.wide * prof[i] * Mathf.Lerp(q, 1f, 0.5f);
                }
                k[i] = new LoomaSculptor.Knot(V(0f, (u - l) * 0.5f + (i < 2 ? b.lift : 0f), zs[i]), Mathf.Min(b.wide, w), (u + l) * 0.5f, b.side);
            }
            s.skin = b.skin; s.marks = b.marks;
            s.wave = p => (b.flukes ? -1f : 1f) * b.sway * Mathf.Pow(Mathf.Clamp01((0.35f - p.z) / 0.85f), 2f);
            s.paint = (p, n, c) =>
            {
                c = Color.Lerp(b.side, b.back, Step(0.15f, 0.75f, n.y));
                c = Color.Lerp(c, b.belly, Step(-0.05f, -0.65f, n.y));
                c.a = b.mark * Step(-0.5f, 0.1f, n.y);
                if (b.paint != null) c = b.paint(p, n, c);
                // bouche et bord de l'ouïe, qui donnent un visage au poisson
                if (!b.bare) c = Mix(c, Color.Lerp(b.back, Black, 0.6f), 0.55f * Step(0.022f, 0.010f, Mathf.Abs(p.z - 0.265f + 7f * (p.y - 0.01f) * (p.y - 0.01f))) * Step(b.up * 0.75f, b.up * 0.5f, Mathf.Abs(p.y)));
                return c;
            };
            s.Loft(k, b.segs, 4);
            Color lip = Color.Lerp(b.side, Black, 0.55f); float ly = k[2].p.y - k[2].ry * 0.28f, lz = 0.488f, lw = k[2].rx * 0.92f;
            if (!b.bare) s.Loft(new[] { K(-lw, ly - 0.006f, 0.445f, 0.004f, lip), K(-lw * 0.62f, ly, lz - 0.012f, 0.006f, lip), K(0f, ly + 0.004f, lz + 0.006f, 0.007f, lip), K(lw * 0.62f, ly, lz - 0.012f, 0.006f, lip), K(lw, ly - 0.006f, 0.445f, 0.004f, lip) }, 5, 2);
            s.marks = Marks.None; s.paint = null; s.skin = Skin.Fin;
            Color fe = b.finEdge ?? Color.Lerp(b.fin, White, 0.18f);
            foreach (var f in b.fins)
            {
                const int n = 8; bool top = f[0] > 0f;
                var root = new Vector3[n]; var edge = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float u = i / (float)(n - 1), z = Mathf.Lerp(f[1], f[2], u), y = BodyY(k, z, top) * 0.90f;
                    float h = f[3] * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.04f, 0.98f, u), 1f - 0.62f * f[5])), Mathf.Lerp(0.45f, 1f, f[5]));
                    root[i] = V(0f, y, z); edge[i] = V(0f, y + (top ? h : -h), z - f[4] * h / f[3]);
                }
                s.Sheet(root, edge, b.fin, fe, 6f, 2);
            }
            {
                // queue : fourchue (fork > 0) ou arrondie (fork < 0), couchée chez les cétacés
                const int n = 11;
                var root = new Vector3[n]; var edge = new Vector3[n]; Color tc = b.tailC ?? b.fin; float cy = k[8].p.y;
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f) * 2f - 1f, au = Mathf.Abs(u), lobe = u > 0f ? Mathf.Lerp(1f, b.upper, au) : 1f;
                    float reach = b.tail * lobe * (b.fork >= 0f ? 1f - b.fork * (1f - Mathf.Pow(au, 1.4f)) : 1f + b.fork * 0.55f * au * au), h = u * b.tailH * lobe;
                    root[i] = b.flukes ? V(u * b.stemW, cy, b.stemZ + 0.02f) : V(0f, cy + u * b.stem * 0.9f, b.stemZ + 0.02f);
                    edge[i] = b.flukes ? V(h, cy, b.stemZ - reach) : V(0f, cy + h, b.stemZ - reach);
                }
                s.Sheet(root, edge, tc, Color.Lerp(tc, fe, 0.6f), 9f, 3);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                if (b.pec > 0f) Paddle(s, b, k, sd, b.pecZ, b.pecY, b.pec, b.pecW, b.pecDrop, fe);
                if (b.pelvic > 0f) Paddle(s, b, k, sd, b.pelvicZ, -0.80f, b.pelvic, b.pelvic * 0.6f, 1.1f, fe);
            }
            s.wave = null;
            for (int i = 0; i < k.Length - 1; i++)
                if (b.eyeZ <= k[i].p.z && b.eyeZ >= k[i + 1].p.z)
                {
                    float t = Mathf.InverseLerp(k[i].p.z, k[i + 1].p.z, b.eyeZ), ry = Mathf.Lerp(k[i].ry, k[i + 1].ry, t), ey = Mathf.Lerp(k[i].p.y, k[i + 1].p.y, t) + b.eyeY;
                    float ex = Mathf.Lerp(k[i].rx, k[i + 1].rx, t) * Mathf.Sqrt(Mathf.Max(0.1f, 1f - b.eyeY * b.eyeY / (ry * ry)));
                    s.EyesAt(V(ex - b.eye * 0.35f, ey, b.eyeZ), b.eye, V(1f, 0.08f, 0.22f), b.iris);
                    break;
                }
            b.extra?.Invoke(s, b);
        }

        static float BodyY(LoomaSculptor.Knot[] k, float z, bool top)
        {
            for (int i = 0; i < k.Length - 1; i++)
                if (z <= k[i].p.z && z >= k[i + 1].p.z)
                {
                    float t = Step(0f, 1f, Mathf.InverseLerp(k[i].p.z, k[i + 1].p.z, z));
                    return Mathf.Lerp(k[i].p.y, k[i + 1].p.y, t) + (top ? 1f : -1f) * Mathf.Lerp(k[i].ry, k[i + 1].ry, t);
                }
            var e = z > 0f ? k[0] : k[k.Length - 1];
            return e.p.y + (top ? e.ry : -e.ry);
        }

        static void Paddle(LoomaSculptor s, Swim b, LoomaSculptor.Knot[] k, int sd, float z, float y01, float len, float w, float drop, Color edge)
        {
            float top = BodyY(k, z, true), bot = BodyY(k, z, false), y = Mathf.Lerp((top + bot) * 0.5f, bot, -y01), x = b.wide * Mathf.Sqrt(Mathf.Max(0.1f, 1f - y01 * y01)) * 0.86f;
            const int n = 6;
            var root = new Vector3[n]; var ed = new Vector3[n];
            Vector3 d = V(sd, -drop, -0.75f).normalized;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                root[i] = V(sd * x, y - 0.01f * u, z - w * 0.55f * u);
                ed[i] = root[i] + d * (len * (0.45f + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.42f, 0.95f, u)))) + V(0f, 0f, -w * 0.8f * u);
            }
            s.Sheet(root, ed, b.fin, edge, 5f, 2);
        }

        // ------------------------------------------------------------------ Gabarits

        static Swim Bare(int back, int side, int belly, int fin) => new Swim { back = H(back), side = H(side), belly = H(belly), fin = H(fin) };
        static Swim Fish(int back, int side, int belly, int fin) => Bare(back, side, belly, fin).Fin(1, 0.16f, -0.14f, 0.075f).Fin(-1, -0.08f, -0.24f, 0.060f);
        static Swim Disc(int back, int side, int belly, int fin, float tall = 0.26f)
        {
            var f = Bare(back, side, belly, fin);
            f.up = f.low = tall; f.wide = 0.062f; f.stem = 0.048f; f.snout = 0.20f; f.eyeZ = 0.40f; f.eyeY = 0.035f; f.eye = 0.032f; f.tail = 0.15f; f.tailH = 0.11f; f.fork = 0.1f; f.stemZ = -0.34f; f.segs = 14; f.sway = 0.07f;
            return f.Fin(1, 0.20f, -0.30f, 0.085f, 0.07f, 0.1f).Fin(-1, 0.02f, -0.30f, 0.085f, 0.07f, 0.1f);
        }
        static Swim Shark(int back, int belly)
        {
            var f = Bare(back, back, belly, back);
            f.skin = Skin.Smooth; f.bare = true; f.up = 0.080f; f.low = 0.078f; f.wide = 0.075f; f.stem = 0.018f; f.stemW = 0.016f; f.snout = 0.30f; f.eye = 0.013f; f.eyeZ = 0.40f; f.iris = H(0x6A6A5A);
            f.tail = 0.18f; f.tailH = 0.12f; f.upper = 1.45f; f.fork = 0.55f; f.pec = 0.20f; f.pecW = 0.09f; f.pecDrop = 0.45f; f.pecZ = 0.20f; f.pecY = -0.55f; f.pelvicZ = -0.10f; f.pelvic = 0.06f;
            f.finEdge = Color.Lerp(H(back), Black, 0.2f); f.side = Color.Lerp(H(back), H(belly), 0.12f);
            f.Fin(1, 0.13f, 0.00f, 0.115f, 0.08f, 0.95f).Fin(1, -0.17f, -0.23f, 0.035f, 0.03f, 0.9f).Fin(-1, -0.18f, -0.24f, 0.032f, 0.03f, 0.9f);
            f.extra = (s, q) =>
            {
                s.skin = Skin.Smooth; // fentes des branchies
                for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < 5; i++) s.Blob(V(sd * q.wide * 0.97f, 0.002f, 0.245f - i * 0.017f), V(0.0035f, 0.026f - 0.002f * i, 0.0018f), Color.Lerp(H(back), Black, 0.55f), Quaternion.Euler(12f, 0f, 0f), 1);
            };
            return f;
        }
        static Swim Whale(int back, int belly)
        {
            var f = Bare(back, back, belly, back);
            f.skin = Skin.Wet; f.bare = true; f.flukes = true; f.up = 0.115f; f.low = 0.105f; f.wide = 0.105f; f.stem = 0.026f; f.stemW = 0.018f; f.eye = 0.011f; f.eyeZ = 0.33f; f.eyeY = -0.015f; f.iris = H(0x2A2420);
            f.tail = 0.13f; f.tailH = 0.19f; f.fork = 0.35f; f.pec = 0.14f; f.pecW = 0.07f; f.pecZ = 0.20f; f.pecY = -0.45f; f.pelvic = 0f; f.sway = 0.07f; f.segs = 14;
            f.finEdge = Color.Lerp(H(back), Black, 0.25f); f.side = Color.Lerp(H(back), H(belly), 0.12f);
            return f;
        }
        static Swim SeaCow(int back, int belly)
        {
            var b = Whale(back, belly);
            b.skin = Skin.Smooth; b.up = 0.135f; b.low = 0.145f; b.wide = 0.150f; b.snout = 0.55f; b.front = 0.82f; b.stem = 0.045f; b.eyeZ = 0.40f; b.eyeY = 0.030f; b.pec = 0.17f; b.pecW = 0.08f; b.pecDrop = 1.0f; b.scale = 1.35f; b.marks = Marks.Mottle; b.mark = 0.18f;
            b.extra = (s, q) =>
            {
                s.skin = Skin.Smooth; // gros museau et narines
                for (int sd = -1; sd <= 1; sd += 2) { s.Blob(V(sd * 0.030f, -0.030f, 0.485f), V(0.042f, 0.048f, 0.034f), H(0xA49E94), null, 2); s.Blob(V(sd * 0.018f, 0.012f, 0.508f), V(0.008f, 0.005f, 0.005f), H(0x2A2624), null, 0); }
            };
            return b;
        }
        static Swim Bottomer(int back, int side, int belly)
        {
            var b = Bare(back, side, belly, side);
            b.skin = Skin.Wet; b.bottom = true; b.up = 0.100f; b.low = 0.055f; b.wide = 0.115f; b.stem = 0.026f; b.snout = 0.72f; b.front = 1.05f; b.rear = 0.75f; b.eyeY = 0.062f; b.eyeZ = 0.36f; b.fork = -0.6f; b.tail = 0.14f; b.tailH = 0.085f;
            b.pec = 0.17f; b.pecW = 0.11f; b.pecDrop = 0.12f; b.pelvic = 0.05f; b.finEdge = Color.Lerp(H(side), White, 0.35f);
            return b.Fin(1, 0.12f, 0.0f, 0.06f, 0.03f, 0.4f).Fin(1, -0.03f, -0.24f, 0.065f, 0.04f, 0.2f);
        }

        // ------------------------------------------------------------------ Dessins et accessoires

        /// <summary>Bandes verticales : couples (z, demi-largeur).</summary>
        static Func<Vector3, Vector3, Color, Color> Bands(Color c, float soft, params float[] zw) => (p, n, k) =>
        {
            for (int i = 0; i < zw.Length; i += 2) k = Mix(k, c, Step(zw[i + 1] + soft, zw[i + 1] - soft, Mathf.Abs(p.z - zw[i])));
            return k;
        };
        static Func<Vector3, Vector3, Color, Color> Line(Color c, float y, float w, float z0 = -1f, float z1 = 1f) => (p, n, k) =>
            Mathf.Abs(n.x) > 0.25f && p.z > z0 && p.z < z1 ? Mix(k, c, Step(w, w * 0.6f, Mathf.Abs(p.y - y))) : k;
        static Func<Vector3, Vector3, Color, Color> Both(Func<Vector3, Vector3, Color, Color> a, Func<Vector3, Vector3, Color, Color> b) => (p, n, c) => b(p, n, a(p, n, c));
        static Func<Vector3, Vector3, Color, Color> Blotch(Color c, float freq, float seed, float cut = 0.5f) => (p, n, k) =>
            Mix(k, c, Step(cut - 0.03f, cut + 0.03f, Mathf.PerlinNoise(p.z * freq + seed, (p.y + p.x * 0.6f) * freq + seed * 1.7f)));

        static Action<LoomaSculptor, Swim> Barbels(int count, float len, Color c) => (s, q) =>
        {
            s.skin = Skin.Smooth;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < count; i++)
                    s.Loft(new[] {
                        K(sd * q.wide * 0.35f, -q.low * 0.25f, 0.475f - i * 0.03f, 0.007f, c),
                        K(sd * (q.wide * 0.6f + len * 0.35f), -q.low * 0.4f - len * 0.25f * i, 0.48f + len * 0.3f - i * 0.05f, 0.005f, c),
                        K(sd * (q.wide * 0.7f + len * 0.6f), -q.low * 0.5f - len * 0.4f * i, 0.46f + len * 0.55f - i * 0.12f, 0.002f, c) }, 5, 3);
        };
        static Action<LoomaSculptor, Swim> Beak(Color c, float len, float r) => (s, q) =>
        {
            Color l = Color.Lerp(c, White, 0.4f); s.skin = Skin.Wet;
            s.Loft(new[] { K(0f, -0.022f, 0.445f, r * 1.6f, r * 1.1f, c), K(0f, -0.022f, 0.50f + len * 0.3f, r * 1.05f, r * 0.75f, c), K(0f, -0.020f, 0.50f + len, r * 0.75f, r * 0.55f, c), K(0f, -0.020f, 0.51f + len, r * 0.3f, c) }, 9, 2);
            s.Loft(new[] { K(0f, -0.040f, 0.44f, r * 1.4f, r * 0.8f, l), K(0f, -0.036f, 0.50f + len * 0.3f, r * 0.95f, r * 0.55f, l), K(0f, -0.032f, 0.495f + len, r * 0.5f, r * 0.35f, l) }, 8, 2);
        };
        /// <summary>Points lumineux des poissons des abysses.</summary>
        static Action<LoomaSculptor, Swim> Lights(int n, Color c, float z0, float z1, float y) => (s, q) =>
        {
            s.skin = Skin.Glow;
            for (int sd = -1; sd <= 1; sd += 2)
                for (int i = 0; i < n; i++)
                {
                    float z = Mathf.Lerp(z0, z1, i / (n - 1f)), f = Step(-0.3f, 0.05f, z);
                    s.Blob(V(sd * q.wide * 0.72f * Mathf.Lerp(0.45f, 1f, f), y * Mathf.Lerp(0.5f, 1f, f), z), Vector3.one * 0.010f, c, null, 0);
                }
        };
        static void Teeth(LoomaSculptor s, float z, float w, float h, int n, float y = 0f)
        {
            s.skin = Skin.Horn;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-1.1f, 1.1f, i / (n - 1f)), back = (1f - Mathf.Cos(a)) * w;
                Vector3 p = V(Mathf.Sin(a) * w, y - h * 0.35f, z - back), q = V(Mathf.Sin(a * 0.9f) * w * 0.9f, y + h * 0.45f, z - 0.005f - back);
                s.Spike(p, p + V(0f, h * (0.7f + 0.3f * (i % 2)), 0.006f), 0.005f, White, White);
                s.Spike(q, q - V(0f, h * 0.6f, -0.006f), 0.005f, White, White);
            }
        }
        /// <summary>Plaques osseuses de l'esturgeon.</summary>
        static void Scutes(LoomaSculptor s, Swim q)
        {
            Barbels(2, 0.035f, H(0xB0AEA0))(s, q);
            s.skin = Skin.Horn;
            for (int i = 0; i < 11; i++)
            {
                float z = Mathf.Lerp(0.30f, -0.20f, i / 10f), f = Mathf.Lerp(0.97f, 0.45f, Step(0.05f, -0.3f, z));
                s.Blob(V(0f, q.up * f, z), V(0.012f, 0.016f, 0.021f), H(0x7A8280), null, 0);
                for (int sd = -1; sd <= 1; sd += 2) s.Blob(V(sd * q.wide * f, 0.004f, z), V(0.007f, 0.014f, 0.017f), H(0xB4B8B0), null, 0);
            }
        }

        // ------------------------------------------------------------------ Espèces

        static Swim SwimFor(string look)
        {
            Swim b;
            switch (look)
            {
                // --- eau douce
                case "minnow":
                    b = Fish(0x4A5638, 0xA8A070, 0xF0EBDC, 0xB09A70); b.up = b.low = 0.095f; b.wide = 0.062f; b.paint = Line(H(0x3A3C2C), 0.008f, 0.014f); return b;
                case "trout":
                    b = Fish(0x6A6238, 0xC0A060, 0xF4E8C4, 0xC09A5A); b.up = b.low = 0.115f; b.marks = Marks.Spots; b.mark = 0.95f; b.fork = 0.18f; b.Fin(1, -0.20f, -0.25f, 0.025f, 0.03f, 0.8f);
                    b.paint = (p, n, c) => Mathf.Abs(n.x) > 0.5f ? Mix(c, H(0xD0402A), 0.8f * Step(0.74f, 0.80f, Mathf.PerlinNoise(p.z * 38f, p.y * 38f + 9f))) : c; return b;
                case "koi":
                    b = Fish(0xF4F0E6, 0xF6F3EA, 0xFAF8F2, 0xF4E8DC); b.up = 0.120f; b.low = 0.125f; b.wide = 0.095f; b.fork = 0.35f; b.pec = 0.16f; b.finEdge = White;
                    b.paint = Both(Blotch(H(0xE4501E), 5.5f, 3.1f, 0.48f), Blotch(H(0x24201E), 7f, 8.3f, 0.68f)); b.extra = Barbels(1, 0.06f, H(0xEED8C0)); return b;
                case "ayu":
                    b = Fish(0x5A6A48, 0xB8B878, 0xF0EEE0, 0xD8B848); b.up = b.low = 0.090f; b.wide = 0.055f; b.paint = Bands(H(0xF0D040), 0.01f, 0.24f, 0.02f); return b;
                case "neon_tetra":
                    b = Fish(0x4A6A3A, 0x2AC8F4, 0xEFEAE2, 0xD8D8D0); b.up = b.low = 0.115f; b.iris = H(0x4AD8F0); b.eye = 0.036f;
                    b.paint = (p, n, c) => p.y > 0.012f && p.y < 0.052f && Mathf.Abs(n.x) > 0.3f ? Mix(c, H(0x1ED8FF), 1f) : p.y <= 0.012f && p.z < 0.08f ? Mix(c, H(0xE8281E), 0.95f) : c; return b;
                case "discus":
                    b = Disc(0xB06A32, 0xD08A48, 0xE0A868, 0x9A5A34, 0.30f); b.segs = 26; b.iris = H(0xD02A20);
                    b.paint = (p, n, c) => Mix(Mix(c, H(0x2AA0C8), Step(0.35f, 0.75f, Mathf.Sin(p.y * 62f + Mathf.Sin(p.z * 22f) * 1.2f)) * 0.9f), H(0x4A2A1A), Step(0.022f, 0.012f, Mathf.Abs(p.z - 0.40f)) * 0.8f); return b;
                case "arowana":
                    b = Bare(0x7A8474, 0xC8CCB8, 0xF0EEDE, 0xC8A048); b.up = 0.075f; b.low = 0.105f; b.wide = 0.052f; b.stem = 0.036f; b.snout = 0.30f; b.fork = -0.6f; b.tail = 0.11f; b.tailH = 0.07f; b.lift = 0.02f; b.pec = 0.17f;
                    b.Fin(1, -0.10f, -0.31f, 0.060f, 0.04f, 0.1f).Fin(-1, -0.02f, -0.31f, 0.070f, 0.05f, 0.1f); b.paint = Blotch(H(0xE0BC5A), 26f, 2f, 0.6f); b.extra = Barbels(1, 0.09f, H(0xC8A048)); return b;
                case "arctic_char":
                    b = Fish(0x4A5A50, 0xB06A48, 0xE8602A, 0xD8543A); b.up = b.low = 0.105f; b.finEdge = White; b.fork = 0.25f; b.marks = Marks.Spots | Marks.Light; b.mark = 0.8f; return b;
                case "grayling":
                    b = Bare(0x5A6470, 0xB4B8BC, 0xE8E6E0, 0x7A5A8A); b.up = b.low = 0.100f; b.finEdge = H(0xD84A6A); b.marks = Marks.Fine; b.mark = 0.5f; return b.Fin(1, 0.20f, -0.12f, 0.17f, 0.12f, 0.1f).Fin(-1, -0.12f, -0.24f, 0.055f, 0.04f, 0.6f);
                case "atlantic_salmon":
                    b = Fish(0x5A666E, 0xBCC4C8, 0xF4F3EE, 0x6A747A); b.up = b.low = 0.115f; b.marks = Marks.Spots; b.mark = 0.7f; b.fork = 0.3f; b.paint = (p, n, c) => { if (p.y < 0.01f) c.a = 0f; return c; }; return b.Fin(1, -0.21f, -0.25f, 0.025f, 0.03f, 0.8f);
                case "stickleback":
                    b = Bare(0x4A6A5A, 0xA8B49A, 0xE84A2E, 0xA8B0A0); b.up = b.low = 0.105f; b.stem = 0.018f; b.eye = 0.034f; b.iris = H(0x4AC0D8); b.fork = 0f; b.tail = 0.13f; b.tailH = 0.09f;
                    b.Fin(1, -0.03f, -0.24f, 0.055f, 0.04f, 0.7f).Fin(-1, -0.08f, -0.24f, 0.050f, 0.04f, 0.7f);
                    b.extra = (s, q) => { s.skin = Skin.Horn; for (int i = 0; i < 3; i++) s.Spike(V(0f, 0.085f - 0.004f * i, 0.17f - i * 0.075f), V(0f, 0.175f - 0.025f * i, 0.12f - i * 0.075f), 0.007f, H(0x7A8474), H(0xD8D8C8)); }; return b;
                case "roach":
                    b = Fish(0x5A6A5A, 0xC4CAC0, 0xF2F0E8, 0xD8563A); b.iris = H(0xE0502A); b.fork = 0.4f; return b;
                case "pike":
                    b = Bare(0x4A5A30, 0x7A8848, 0xE8E4C8, 0xA88848); b.up = b.low = 0.074f; b.wide = 0.062f; b.snout = 0.42f; b.front = 0.92f; b.rear = 1.12f; b.eyeZ = 0.33f; b.eyeY = 0.035f; b.eye = 0.018f; b.fork = 0.35f; b.pelvicZ = 0f; b.marks = Marks.Spots | Marks.Light; b.mark = 0.65f;
                    return b.Fin(1, -0.17f, -0.30f, 0.075f).Fin(-1, -0.18f, -0.30f, 0.065f);
                case "mirror_carp":
                    b = Bare(0x7A6434, 0xB8904A, 0xF0D898, 0x9A6A3A); b.up = 0.155f; b.low = 0.120f; b.wide = 0.095f; b.Fin(1, 0.17f, -0.20f, 0.070f, 0.05f, 0.25f).Fin(-1, -0.14f, -0.24f, 0.055f, 0.04f);
                    b.paint = Both(Line(H(0xF0D898), 0.01f, 0.022f, -0.3f, 0.26f), Blotch(H(0xE8CC84), 16f, 4f, 0.70f)); b.extra = Barbels(2, 0.05f, H(0xC89A5A)); return b;
                case "perch":
                    b = Bare(0x5A6A34, 0xB0B060, 0xF2ECD0, 0xE05A24); b.up = 0.145f; b.low = 0.115f; b.Fin(1, 0.21f, -0.03f, 0.105f, 0.03f, 0.35f).Fin(1, -0.06f, -0.22f, 0.060f, 0.04f, 0.4f).Fin(-1, -0.10f, -0.22f, 0.060f, 0.04f);
                    { var bars = Bands(H(0x2E3A1C), 0.012f, 0.24f, 0.018f, 0.15f, 0.018f, 0.06f, 0.018f, -0.03f, 0.018f, -0.12f, 0.016f, -0.21f, 0.014f); b.paint = (p, n, c) => Color.Lerp(c, bars(p, n, c), Step(-0.06f, -0.03f, p.y)); } return b;
                case "sturgeon":
                    b = Bare(0x5A6260, 0x8A908A, 0xE8E4D8, 0x6A7270); b.skin = Skin.Smooth; b.up = 0.075f; b.low = 0.060f; b.wide = 0.070f; b.stem = 0.016f; b.snout = 0.30f; b.front = 0.8f; b.eye = 0.010f; b.eyeZ = 0.37f; b.upper = 1.7f; b.fork = 0.65f; b.tailH = 0.09f; b.extra = Scutes;
                    return b.Fin(1, -0.17f, -0.26f, 0.060f, 0.05f, 0.8f).Fin(-1, -0.20f, -0.27f, 0.045f, 0.04f, 0.8f);
                case "bichir":
                    b = Bare(0x5E6A4C, 0x8E9478, 0xD8D4BC, 0x6A7458); b.up = b.low = 0.062f; b.wide = 0.058f; b.stem = 0.034f; b.snout = 0.42f; b.eye = 0.016f; b.fork = -0.8f; b.tail = 0.11f; b.tailH = 0.075f; b.marks = Marks.Mottle; b.mark = 0.55f; b.pec = 0.10f;
                    for (int i = 0; i < 9; i++) b.Fin(1, 0.18f - i * 0.052f, 0.140f - i * 0.052f, 0.048f, 0.045f, 0.9f); return b;
                case "archerfish":
                    b = Bare(0xA8AC98, 0xD0D4C8, 0xF4F2EA, 0x4A4A44); b.up = 0.115f; b.low = 0.155f; b.wide = 0.062f; b.snout = 0.20f; b.fork = 0.1f; b.eye = 0.034f; b.Fin(1, -0.05f, -0.24f, 0.070f, 0.05f, 0.3f).Fin(-1, -0.06f, -0.24f, 0.075f, 0.05f, 0.3f);
                    { var bars = Bands(H(0x1C1C1A), 0.012f, 0.33f, 0.022f, 0.17f, 0.030f, 0.01f, 0.032f, -0.14f, 0.030f); b.paint = (p, n, c) => Color.Lerp(c, bars(p, n, c), Step(-0.04f, -0.005f, p.y)); } return b;
                case "pale_fish":
                    b = Fish(0xE4DAD8, 0xF0E8E6, 0xF6F2F0, 0xE8D0CC); b.skin = Skin.Smooth; b.up = b.low = 0.095f; b.eye = 0.010f; b.iris = H(0xD8B0B0); b.finEdge = H(0xF0B8B4); return b;

                // --- récif
                case "clownfish":
                    b = Bare(0xE8641A, 0xF4761E, 0xF89A44, 0xF0701E); b.up = b.low = 0.155f; b.wide = 0.085f; b.snout = 0.42f; b.eye = 0.030f; b.iris = H(0xE08A2A); b.fork = -0.8f; b.tail = 0.15f; b.tailH = 0.11f; b.finEdge = Black; b.pec = 0.13f;
                    b.Fin(1, 0.22f, -0.26f, 0.080f, 0.05f, 0.15f).Fin(-1, -0.04f, -0.25f, 0.075f, 0.05f, 0.4f);
                    b.paint = Both(Bands(H(0x1C1512), 0.008f, 0.285f, 0.046f, 0.035f, 0.056f, -0.225f, 0.040f), Bands(White, 0.006f, 0.285f, 0.032f, 0.035f, 0.042f, -0.225f, 0.027f)); return b;
                case "blue_tang":
                    b = Disc(0x1E48D8, 0x2A5CEC, 0x3A74F0, 0x1E40C8, 0.21f); b.fork = 0.25f; b.tailC = H(0xF6D21E); b.tail = 0.18f; b.tailH = 0.14f; b.finEdge = Black;
                    b.paint = (p, n, c) => { float e = V((p.z + 0.02f) * 0.55f, p.y - 0.045f, 0f).magnitude; c = Mix(c, H(0x101C3E), Step(0.012f, 0f, Mathf.Abs(e - 0.085f) - 0.022f)); return Mix(c, H(0xF6D21E), Step(-0.24f, -0.29f, p.z)); }; return b;
                case "parrotfish":
                    b = Bare(0x2EA08C, 0x4AC4A8, 0x8AE0C8, 0xF07AA8); b.up = b.low = 0.155f; b.wide = 0.085f; b.snout = 0.50f; b.finEdge = H(0x2A8AE0); b.fork = 0.2f; b.Fin(1, 0.22f, -0.26f, 0.055f, 0.03f, 0.1f).Fin(-1, -0.02f, -0.26f, 0.050f, 0.03f, 0.1f);
                    b.paint = Both(Blotch(H(0xF088B0), 13f, 5f, 0.56f), Bands(H(0xF2A83A), 0.01f, 0.35f, 0.012f)); b.extra = (s, q) => { s.skin = Skin.Horn; s.Blob(V(0f, 0f, 0.492f), V(0.022f, 0.030f, 0.016f), H(0xEFE8D8)); }; return b;
                case "butterflyfish":
                    b = Disc(0xF2D034, 0xF6DE5A, 0xFAF4DC, 0xF4CC2A, 0.27f); b.snout = 0.14f; b.front = 0.86f; b.finEdge = Black;
                    b.paint = Both(Bands(H(0x1A1816), 0.006f, 0.395f, 0.024f), (p, n, c) => p.y > 0f && p.z < 0.15f ? Mix(c, H(0x3A3A34), Step(0.5f, 0.9f, Mathf.Sin((p.y + p.z) * 95f)) * 0.7f) : c); return b;
                case "napoleon_wrasse":
                    b = Bare(0x2E7A7A, 0x4A9E96, 0x8AC8B0, 0x3A9A8A); b.up = 0.185f; b.low = 0.150f; b.wide = 0.095f; b.snout = 0.46f; b.stem = 0.055f; b.fork = -0.8f; b.tailH = 0.13f; b.finEdge = H(0xE8D84A); b.marks = Marks.Fine; b.mark = 0.5f; b.Fin(1, 0.18f, -0.27f, 0.070f, 0.06f, 0.2f).Fin(-1, -0.04f, -0.27f, 0.065f, 0.06f, 0.2f);
                    b.extra = (s, q) => { s.skin = Skin.Scale; s.Blob(V(0f, 0.135f, 0.335f), V(0.055f, 0.070f, 0.085f), H(0x3A8A86), Quaternion.Euler(-30f, 0f, 0f), 2); for (int sd = -1; sd <= 1; sd += 2) s.Blob(V(sd * 0.028f, -0.02f, 0.475f), V(0.026f, 0.020f, 0.040f), H(0x6AB8A8)); }; return b;
                case "sergeant_major":
                    b = Disc(0xD8C83A, 0xDCE4D0, 0xF2F4EE, 0xA8AC8A, 0.20f); b.fork = 0.4f; b.paint = Bands(H(0x1C1C1E), 0.008f, 0.27f, 0.018f, 0.15f, 0.020f, 0.03f, 0.020f, -0.09f, 0.020f, -0.20f, 0.016f); return b;
                case "blue_chromis":
                    b = Fish(0x2A8AD8, 0x4AB4F0, 0x9ADCFA, 0x3AA0E8); b.up = b.low = 0.150f; b.fork = 0.65f; b.tail = 0.24f; b.eye = 0.034f; b.iris = H(0x2A3A5A); return b;

                // --- grands et fuselés
                case "flying_fish":
                    b = Fish(0x2E4E9E, 0x9AB4DC, 0xF2F4F6, 0x5A7AB8); b.up = b.low = 0.085f; b.wide = 0.062f; b.fork = 0.6f; b.pec = 0.48f; b.pecW = 0.20f; b.pecDrop = -0.12f; b.pecY = -0.1f; b.finEdge = H(0xC4DCF6); b.pelvic = 0.16f; b.eye = 0.030f; return b;
                case "lemon_shark": return Shark(0xB8A464, 0xF4F0DC);
                case "reef_shark": b = Shark(0x8A928E, 0xF2F1EC); b.finEdge = Black; b.tailC = H(0x6A7270); return b;
                case "whale_shark":
                    b = Shark(0x3E5468, 0xE8ECEE); b.wide = 0.108f; b.snout = 0.62f; b.front = 1.15f; b.eyeZ = 0.42f; b.eye = 0.010f; b.marks = Marks.Spots | Marks.Light; b.mark = 0.9f; b.sway = 0.08f; return b;
                case "barracuda":
                    b = Bare(0x5A6872, 0xC0CAD0, 0xF2F4F4, 0x4A5258); b.up = b.low = 0.062f; b.wide = 0.050f; b.snout = 0.30f; b.front = 0.82f; b.eyeZ = 0.35f; b.eye = 0.021f; b.fork = 0.6f; b.marks = Marks.Stripes; b.mark = 0.35f;
                    b.Fin(1, 0.08f, 0.0f, 0.055f, 0.04f, 0.8f).Fin(1, -0.17f, -0.25f, 0.055f, 0.05f, 0.8f).Fin(-1, -0.17f, -0.25f, 0.050f, 0.05f, 0.8f);
                    b.extra = (s, q) => { s.skin = Skin.Smooth; s.Loft(new[] { K(0f, -0.036f, 0.38f, 0.022f, 0.012f, H(0xAAB4BA)), K(0f, -0.026f, 0.46f, 0.017f, 0.010f, H(0xAAB4BA)), K(0f, -0.012f, 0.525f, 0.004f, H(0x8A949A)) }, 6, 2); }; return b;
                case "sailfish":
                    b = Bare(0x1E3A8A, 0x5A80C0, 0xEEF1F4, 0x2A48A8); b.up = b.low = 0.080f; b.wide = 0.055f; b.stem = 0.014f; b.fork = 0.78f; b.tailH = 0.19f; b.snout = 0.26f; b.eye = 0.019f; b.eyeZ = 0.37f; b.finEdge = H(0x3A6AE0);
                    b.Fin(1, 0.24f, -0.18f, 0.24f, 0.10f, 0.05f).Fin(-1, -0.14f, -0.21f, 0.045f, 0.04f, 0.8f); b.paint = Bands(H(0x9ACBF0), 0.006f, 0.20f, 0.005f, 0.12f, 0.005f, 0.04f, 0.005f, -0.04f, 0.005f, -0.12f, 0.005f);
                    b.extra = (s, q) => { s.skin = Skin.Horn; s.Loft(new[] { K(0f, 0.008f, 0.46f, 0.016f, H(0x2A3E6A)), K(0f, 0.012f, 0.60f, 0.009f, H(0x2A3450)), K(0f, 0.014f, 0.76f, 0.002f, H(0x2A3450)) }, 6, 2); }; return b;
                case "tuna":
                    b = Bare(0x1E2A5A, 0x9AA8B8, 0xEEF0F0, 0xF0C82A); b.up = b.low = 0.125f; b.wide = 0.095f; b.stem = 0.011f; b.fork = 0.8f; b.tail = 0.16f; b.tailH = 0.18f; b.tailC = H(0x3A4260); b.pec = 0.20f;
                    b.Fin(1, 0.14f, 0.04f, 0.070f, 0.05f, 0.9f).Fin(1, -0.02f, -0.07f, 0.085f, 0.08f, 0.9f).Fin(-1, -0.03f, -0.08f, 0.085f, 0.08f, 0.9f);
                    for (int i = 0; i < 5; i++) { b.Fin(1, -0.11f - i * 0.038f, -0.13f - i * 0.038f, 0.020f, 0.02f, 0.9f); b.Fin(-1, -0.12f - i * 0.038f, -0.14f - i * 0.038f, 0.018f, 0.02f, 0.9f); } return b;
                case "trevally":
                    b = Bare(0x6A7886, 0xC4CCD2, 0xF2F3F2, 0xE8C84A); b.up = 0.160f; b.wide = 0.065f; b.stem = 0.014f; b.snout = 0.42f; b.fork = 0.7f; b.tailH = 0.18f; b.pec = 0.18f; return b.Fin(1, 0.02f, -0.26f, 0.090f, 0.08f, 0.95f).Fin(-1, -0.02f, -0.26f, 0.085f, 0.08f, 0.95f);
                case "sardine":
                    b = Bare(0x3A5E8A, 0xC8D4DC, 0xF4F6F6, 0x9AAABA); b.up = 0.075f; b.low = 0.090f; b.wide = 0.050f; b.fork = 0.65f; b.segs = 10; b.Fin(1, 0.06f, -0.05f, 0.055f, 0.04f, 0.8f);
                    b.paint = Line(H(0x2A3A52), 0.022f, 0.008f, -0.3f, 0.3f); return b;

                // --- abysses, préhistoire et rêve
                case "hatchetfish":
                    b = Disc(0x5A6A7E, 0xC8D4E2, 0xEAF2FA, 0xA8B8C8, 0.20f); b.low = 0.27f; b.up = 0.13f; b.wide = 0.045f; b.stem = 0.026f; b.eye = 0.050f; b.eyeY = 0.045f; b.iris = H(0x6ACBF4); b.fork = 0.5f; b.fins.Clear(); b.Fin(1, 0.02f, -0.12f, 0.07f, 0.05f, 0.7f); b.extra = Lights(7, H(0x7AE0FF), -0.24f, 0.24f, -0.10f); return b;
                case "viperfish":
                    b = Bare(0x1E2A34, 0x3A4A58, 0x4A6A7E, 0x3A4A5A); b.up = b.low = 0.062f; b.wide = 0.045f; b.snout = 0.7f; b.eye = 0.030f; b.iris = H(0x9AF0E0); b.fork = 0.4f; b.tailH = 0.08f; b.Fin(1, -0.18f, -0.26f, 0.045f, 0.03f, 0.6f);
                    b.extra = (s, q) =>
                    {
                        Teeth(s, 0.485f, 0.040f, 0.075f, 5); s.skin = Skin.Smooth;
                        s.Loft(new[] { K(0f, 0.055f, 0.20f, 0.006f, H(0x3A4A5A)), K(0f, 0.22f, 0.22f, 0.004f, H(0x3A4A5A)), K(0f, 0.24f, 0.42f, 0.003f, H(0x5A8AA0)) }, 5, 4);
                        s.skin = Skin.Glow; s.Blob(V(0f, 0.24f, 0.43f), Vector3.one * 0.018f, H(0x8AF4FF)); Lights(8, H(0x5AD8FF), -0.26f, 0.32f, -0.045f)(s, q);
                    }; return b;
                case "lanternfish":
                    b = Fish(0x2A3448, 0x5A6E8A, 0x8AA8C4, 0x4A5A74); b.up = b.low = 0.105f; b.eye = 0.046f; b.iris = H(0x4A80A8); b.snout = 0.5f; b.fork = 0.55f; b.extra = Lights(7, H(0x8AE8FF), -0.24f, 0.28f, -0.07f); return b;
                case "coelacanth":
                    b = Bare(0x2A3A5E, 0x4A5E86, 0x8A9AB4, 0x3A4A72); b.up = b.low = 0.120f; b.wide = 0.092f; b.stem = 0.078f; b.stemW = 0.034f; b.snout = 0.48f; b.fork = -0.8f; b.tail = 0.15f; b.eye = 0.022f; b.iris = H(0x8AD8B8); b.pec = 0.20f; b.pecW = 0.07f; b.pelvic = 0.13f; b.marks = Marks.Spots | Marks.Light; b.mark = 0.7f; b.sway = 0.05f;
                    return b.Fin(1, 0.16f, 0.05f, 0.11f, 0.05f, 0.6f).Fin(1, -0.06f, -0.13f, 0.095f, 0.06f, 0.7f).Fin(-1, -0.10f, -0.17f, 0.095f, 0.06f, 0.7f);
                case "chimaera":
                    b = Bare(0x9A9AA8, 0xC8C8D0, 0xEEEEF2, 0x7A7E90); b.skin = Skin.Wet; b.up = 0.100f; b.low = 0.095f; b.wide = 0.080f; b.stem = 0.008f; b.stemW = 0.007f; b.snout = 0.60f; b.rear = 0.72f; b.eye = 0.036f; b.iris = H(0x4AD8A0); b.tail = 0.34f; b.tailH = 0.030f; b.fork = 0.1f; b.pec = 0.27f; b.pecW = 0.15f; b.pecDrop = 0.2f;
                    b.Fin(1, 0.18f, 0.06f, 0.13f, 0.07f, 0.95f).Fin(1, 0.02f, -0.30f, 0.032f, 0.02f, 0.1f); b.paint = Blotch(H(0xE8E8EE), 15f, 6f, 0.62f);
                    b.extra = (s, q) => { s.skin = Skin.Horn; s.Spike(V(0f, 0.09f, 0.19f), V(0f, 0.25f, 0.12f), 0.008f, H(0x8A8A98), White); }; return b;
                case "cloud_fish":
                    b = Bare(0xB8D4F4, 0xDCEBFC, 0xFAFDFF, 0xCFE4FC); b.skin = Skin.Smooth; b.up = b.low = 0.145f; b.wide = 0.095f; b.fork = 0.3f; b.tail = 0.26f; b.tailH = 0.20f; b.finEdge = White; b.pec = 0.24f; b.pecW = 0.14f; b.iris = H(0x4A7AC8); b.eye = 0.034f; return b.Fin(1, 0.18f, -0.22f, 0.15f, 0.12f, 0.2f).Fin(-1, -0.02f, -0.24f, 0.12f, 0.10f, 0.3f);
                case "crystal_fish":
                    b = Bare(0x4AD8F0, 0x9AF0FF, 0xE4FCFF, 0xB48AF4); b.up = b.low = 0.135f; b.fork = 0.5f; b.tail = 0.25f; b.tailH = 0.19f; b.finEdge = H(0xF0D8FF); b.pec = 0.18f; b.iris = H(0x7A4AE0); b.eye = 0.033f; return b.Fin(1, 0.18f, -0.20f, 0.14f, 0.10f, 0.4f).Fin(-1, -0.04f, -0.22f, 0.11f, 0.08f);
                case "anglerfish":
                    b = Bare(0x2E2A38, 0x3E3848, 0x4A4452, 0x4A4050); b.skin = Skin.Smooth; b.up = 0.190f; b.low = 0.210f; b.wide = 0.150f; b.bare = true; b.snout = 0.95f; b.front = 1.05f; b.stem = 0.035f; b.eye = 0.018f; b.eyeZ = 0.36f; b.eyeY = 0.11f; b.iris = H(0x8AD8D0); b.fork = -0.5f; b.tail = 0.16f; b.tailH = 0.11f; b.pec = 0.10f; b.pelvic = 0f; b.marks = Marks.Mottle; b.mark = 0.4f; b.Fin(1, -0.12f, -0.27f, 0.07f, 0.04f, 0.4f);
                    b.extra = (s, q) =>
                    {
                        s.skin = Skin.Smooth; s.Blob(V(0f, -0.045f, 0.458f), V(0.120f, 0.075f, 0.062f), H(0x14101A), null, 2); Teeth(s, 0.525f, 0.095f, 0.085f, 7, -0.045f); s.skin = Skin.Smooth;
                        s.Loft(new[] { K(0f, 0.17f, 0.30f, 0.011f, H(0x4A4050)), K(0f, 0.34f, 0.38f, 0.008f, H(0x4A4050)), K(0f, 0.34f, 0.58f, 0.006f, H(0x5A6A8A)) }, 6, 4);
                        s.skin = Skin.Glow; s.Blob(V(0f, 0.325f, 0.60f), Vector3.one * 0.036f, H(0x8AF8FF), null, 2);
                    }; return b;

                // --- poissons de fond
                case "bullhead": case "sculpin": b = Bottomer(0x6A5A40, 0x8E7A56, 0xE0D4B4); b.marks = Marks.Mottle; b.mark = 0.8f; return b;
                case "goby": b = Bottomer(0xA8966A, 0xC4B484, 0xF0E8D0); b.up = 0.075f; b.wide = 0.080f; b.marks = Marks.Spots; b.mark = 0.45f; return b;
                case "mandarin_fish":
                    b = Bottomer(0x1E5AC8, 0x2A78E0, 0x4AC0D8); b.fin = H(0x2A6AE0); b.finEdge = H(0xF07A24); b.pec = 0.20f; b.up = 0.095f; b.iris = H(0xE02A2A); b.fins.Clear(); b.Fin(1, 0.18f, 0.03f, 0.18f, 0.06f, 0.6f).Fin(1, 0.0f, -0.24f, 0.10f, 0.05f, 0.2f);
                    b.paint = (p, n, c) => Mix(c, H(0xF4802A), Step(0.25f, 0.6f, Mathf.Sin(p.z * 60f + Mathf.Sin(p.y * 46f) * 2.4f + Mathf.Abs(p.x) * 30f))); return b;
                case "mudskipper":
                    b = Bottomer(0x6A5E48, 0x8E8064, 0xD8CDB0); b.up = 0.075f; b.wide = 0.075f; b.finEdge = H(0x5AA0D0); b.marks = Marks.Spots | Marks.Light; b.mark = 0.5f; b.eyeY = 0.055f; b.eye = 0.040f; b.eyeZ = 0.37f; b.iris = H(0xC87A3A); b.fins.Clear(); return b.Fin(1, 0.16f, 0.04f, 0.15f, 0.05f, 0.4f).Fin(1, -0.02f, -0.24f, 0.07f, 0.04f, 0.2f);
                case "loach":
                    b = Bottomer(0x8A7648, 0xB49E68, 0xF0E4C0); b.up = 0.050f; b.low = 0.046f; b.wide = 0.048f; b.stem = 0.028f; b.rear = 1.1f; b.eye = 0.013f; b.eyeY = 0.022f; b.pec = 0.08f; b.tail = 0.11f; b.tailH = 0.06f; b.marks = Marks.Spots; b.mark = 0.8f; b.extra = Barbels(3, 0.055f, H(0xC0A870)); return b;
                case "wels_catfish":
                    b = Bottomer(0x3E382E, 0x5A5242, 0xC8BC9C); b.up = 0.075f; b.wide = 0.105f; b.stem = 0.030f; b.eye = 0.009f; b.eyeY = 0.035f; b.tail = 0.09f; b.tailH = 0.055f; b.marks = Marks.Mottle; b.mark = 0.5f; b.extra = Barbels(2, 0.26f, H(0x4A4438)); b.fins.Clear(); return b.Fin(1, 0.14f, 0.10f, 0.05f, 0.03f, 0.8f).Fin(-1, -0.02f, -0.31f, 0.055f, 0.03f, 0.05f);

                // --- cétacés, siréniens, poissons-ballons
                case "dolphin":
                    b = Whale(0x6A7A8E, 0xEDF0F2); b.snout = 0.50f; b.up = 0.098f; b.low = 0.092f; b.wide = 0.088f; b.eye = 0.014f; b.extra = Beak(H(0x7A8A9C), 0.085f, 0.024f); b.scale = 1.5f; return b.Fin(1, 0.06f, -0.07f, 0.095f, 0.09f, 0.95f);
                case "pink_dolphin":
                    b = Whale(0xE08A96, 0xF6C4C6); b.snout = 0.55f; b.up = 0.100f; b.low = 0.092f; b.wide = 0.090f; b.pec = 0.18f; b.pecW = 0.10f; b.eye = 0.010f; b.extra = Beak(H(0xE89AA2), 0.17f, 0.018f); b.scale = 1.4f; return b.Fin(1, 0.05f, -0.16f, 0.035f, 0.02f, 0.4f);
                case "pilot_whale":
                    b = Whale(0x24262A, 0x3A3C40); b.snout = 0.95f; b.front = 1.1f; b.pec = 0.20f; b.scale = 1.6f; return b.Fin(1, 0.13f, -0.03f, 0.075f, 0.08f, 0.8f);
                case "humpback_whale":
                    b = Whale(0x2E3640, 0xD8DDE0); b.pec = 0.33f; b.pecW = 0.09f; b.finEdge = H(0xC8D0D4); b.tailH = 0.21f; b.snout = 0.42f; b.Fin(1, -0.10f, -0.17f, 0.035f, 0.04f, 0.9f);
                    b.paint = (p, n, c) => p.y < 0.01f && p.z > 0.02f && n.y < 0.15f ? Mix(c, H(0x5A646C), Step(0.2f, 0.7f, Mathf.Sin(Mathf.Atan2(p.x, -p.y) * 30f)) * 0.8f) : c; return b;
                case "sperm_whale":
                    b = Whale(0x5A5E64, 0x8A8E92); b.up = 0.120f; b.low = 0.090f; b.wide = 0.095f; b.snout = 0.95f; b.front = 1.22f; b.eyeZ = 0.24f; b.eyeY = -0.05f; b.pec = 0.09f; b.Fin(1, -0.10f, -0.18f, 0.030f, 0.02f, 0.4f);
                    b.extra = (s, q) => { s.skin = Skin.Smooth; s.Loft(new[] { K(0f, -0.088f, 0.20f, 0.030f, 0.016f, H(0xB8BABC)), K(0f, -0.105f, 0.32f, 0.020f, 0.014f, H(0xB8BABC)), K(0f, -0.108f, 0.43f, 0.010f, 0.009f, H(0xC8CACC)) }, 7, 2); }; return b;
                case "manatee": b = SeaCow(0x8A8A84, 0xA8A69E); b.fork = -0.9f; b.tail = 0.20f; b.tailH = 0.13f; return b;
                case "dugong": b = SeaCow(0x8E8A82, 0xB4AEA2); b.fork = 0.40f; b.tailH = 0.18f; return b;
                case "sunfish":
                    b = Bare(0x8E9AA6, 0xB8C0C8, 0xDCE2E6, 0x8A98A4); b.skin = Skin.Smooth; b.up = b.low = 0.30f; b.wide = 0.085f; b.stem = 0.19f; b.stemW = 0.030f; b.stemZ = -0.24f; b.rear = 1.1f; b.snout = 0.30f; b.tail = 0.055f; b.tailH = 0.21f; b.fork = -0.1f; b.eyeY = 0.05f; b.eye = 0.028f; b.pec = 0.09f; b.pelvic = 0f; b.sway = 0.03f; b.segs = 16;
                    b.paint = Blotch(H(0xDDE4EA), 8f, 3f, 0.6f); return b.Fin(1, -0.04f, -0.20f, 0.36f, 0.10f, 0.7f).Fin(-1, -0.04f, -0.20f, 0.36f, 0.10f, 0.7f);
                case "pufferfish":
                    b = Bare(0xA08A54, 0xD8C894, 0xF8F6EC, 0xE0B848); b.skin = Skin.Smooth; b.up = 0.20f; b.low = 0.24f; b.wide = 0.205f; b.snout = 0.45f; b.stem = 0.038f; b.eye = 0.052f; b.eyeY = 0.075f; b.eyeZ = 0.33f; b.iris = H(0xE8C040); b.fork = -0.6f; b.tail = 0.13f; b.tailH = 0.085f; b.pelvic = 0f; b.pec = 0.10f; b.sway = 0.05f; b.marks = Marks.Spots; b.mark = 0.85f;
                    b.Fin(1, -0.12f, -0.22f, 0.070f, 0.04f, 0.6f).Fin(-1, -0.12f, -0.22f, 0.060f, 0.04f, 0.6f);
                    b.extra = (s, q) =>
                    {
                        s.skin = Skin.Horn;
                        for (int i = 0; i < 80; i++)
                        {
                            float y = 1f - (i + 0.5f) / 40f, a = i * 2.39996f, r = Mathf.Sqrt(1f - y * y); var d = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                            if (Mathf.Abs(d.z) > 0.78f) continue;
                            Vector3 p = V(0f, -0.02f, 0.12f) + Vector3.Scale(d, V(0.195f, 0.205f, 0.29f)); s.Spike(p, p + (d + V(0f, 0f, -0.4f)).normalized * 0.050f, 0.006f, H(0xE8DCB8), White);
                        }
                    }; return b;
            }
            return null;
        }
    }
}
