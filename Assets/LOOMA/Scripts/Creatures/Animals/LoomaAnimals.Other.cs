using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>Mammifères assis, accrochés ou volants, et aiguillage des espèces hors mammifères et oiseaux.</summary>
    public static partial class LoomaAnimals
    {
        static void SquirrelSit(LoomaSculptor s, Color c, Color dark, Color belly, bool tufts, Color? mask)
        {
            s.skin = Skin.Fur;
            s.Ball(V(0f, 0.27f, -0.02f), V(0.135f, 0.215f, 0.145f), 0.07f, c, -14f); s.Ball(V(0f, 0.17f, -0.03f), V(0.155f, 0.145f, 0.155f), 0.07f, c); s.Ball(V(0.100f, 0.145f, 0.045f), V(0.065f, 0.105f, 0.115f), 0.05f, c, -20f);
            Vector3 h = V(0f, 0.535f, 0.075f), look = V(0.8f, 0.24f, 0.62f);
            s.Ball(h, V(0.108f, 0.100f, 0.118f), 0.06f, c); s.Ball(h + V(0.045f, -0.030f, 0.045f), Vector3.one * 0.058f, 0.05f, c); s.Cone(h + V(0f, -0.022f, 0.06f), h + V(0f, -0.034f, 0.127f), 0.056f, 0.032f, 0.04f, c);
            Vector3 ey = s.Surface(h + V(0f, 0f, 0.02f), look), no = s.Surface(h + V(0f, -0.03f, 0.09f), V(0f, 0.25f, 1f)), ear = s.Surface(h, V(0.55f, 1f, -0.15f));
            s.paint = (p, n, k) =>
            {
                k = Mix(k, dark, Step(0.4f, 1f, n.y) * 0.4f);
                k = Mix(k, belly, Step(0.10f, 0.055f, Mathf.Abs(p.x)) * Step(0.1f, 0.5f, n.z) * Step(0.53f, 0.49f, p.y));
                return mask.HasValue ? Mix(k, mask.Value, Step(0.062f, 0.044f, (V(Mathf.Abs(p.x), p.y, p.z) - ey).magnitude)) : k;
            };
            s.Flesh(0.031f); s.paint = null;
            s.EyesAt(ey - look.normalized * 0.008f, 0.027f, V(0.8f, 0.1f, 0.75f), H(0x140C08));
            s.skin = Skin.Wet; s.Blob(no, V(0.014f, 0.010f, 0.010f), H(0x5A3A34));
            var b = new Beast { ear = tufts ? Ear.Point : Ear.Round, earSize = 0.068f, back = c, earIn = Color.Lerp(belly, Pink, 0.4f) };
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.skin = Skin.Fur; Vector3 e = Mir(ear, sd); EarPiece(s, b, e, V(sd * 0.35f, 1f, -0.1f), sd); s.skin = Skin.Fur;
                if (tufts) for (int i = 0; i < 3; i++) s.Spike(e + V(sd * 0.022f, 0.055f, -0.010f + i * 0.006f), e + V(sd * (0.040f + 0.010f * i), 0.130f, -0.025f + i * 0.010f), 0.010f, dark, dark);
                s.Loft(new[] { K(sd * 0.105f, 0.36f, 0.06f, 0.038f, c), K(sd * 0.115f, 0.285f, 0.145f, 0.027f, c), K(sd * 0.040f, 0.330f, 0.200f, 0.020f, dark) }, 7, 3); s.Blob(V(sd * 0.028f, 0.336f, 0.207f), V(0.020f, 0.018f, 0.020f), dark);
                s.Loft(new[] { K(sd * 0.100f, 0.045f, 0.02f, 0.036f, 0.032f, c), K(sd * 0.110f, 0.026f, 0.12f, 0.030f, 0.022f, dark), K(sd * 0.112f, 0.018f, 0.185f, 0.016f, 0.012f, dark) }, 7, 2);
            }
            s.skin = Skin.Horn; s.Blob(V(0f, 0.345f, 0.222f), V(0.030f, 0.036f, 0.030f), H(0x8A5A2E), null, 2); // noisette
            s.skin = Skin.Fur; s.wave = p => 0.05f * Mathf.Clamp01(p.y - 0.15f); Color t1 = Color.Lerp(c, belly, 0.2f), t2 = Color.Lerp(c, belly, 0.35f);
            s.Loft(new[] { K(0f, 0.09f, -0.12f, 0.040f, c), K(0f, 0.13f, -0.25f, 0.075f, 0.070f, dark), K(0f, 0.32f, -0.32f, 0.100f, 0.085f, c), K(0f, 0.55f, -0.27f, 0.112f, 0.090f, c), K(0f, 0.74f, -0.25f, 0.100f, 0.080f, t1), K(0f, 0.82f, -0.34f, 0.055f, 0.050f, t2), K(0f, 0.79f, -0.41f, 0.008f, belly) }, 11, 4);
            s.wave = null;
        }

        static void Monkey(LoomaSculptor s) // nasique assis sur sa branche
        {
            Color c = H(0xB8683A), l = H(0xD8C4A4), f = H(0xD8936E), g = H(0xB0A698), hand = H(0x6A4A3A); Vector3 h = V(0f, 0.645f, 0.055f); s.skin = Skin.Fur;
            s.Ball(V(0f, 0.33f, 0f), V(0.150f, 0.215f, 0.140f), 0.07f, c, -6f); s.Ball(V(0f, 0.25f, 0.055f), V(0.135f, 0.150f, 0.125f), 0.07f, l); s.Ball(V(0.13f, 0.45f, 0f), Vector3.one * 0.066f, 0.05f, c); s.Ball(h, V(0.112f, 0.118f, 0.112f), 0.05f, c);
            s.Ball(h + V(0f, -0.015f, 0.06f), V(0.078f, 0.085f, 0.060f), 0.02f, f); s.Cone(h + V(0f, 0f, 0.11f), h + V(0f, -0.075f, 0.155f), 0.021f, 0.038f, 0.025f, f);
            Vector3 ey = s.Surface(h + V(0f, 0.018f, 0.03f), V(0.36f, 0.12f, 1f)); s.Flesh(0.031f);
            s.EyesAt(ey - V(0f, 0f, 0.005f), 0.017f, V(0.25f, 0f, 1f), H(0x4A2A14)); s.skin = Skin.Smooth; s.Blob(h + V(0f, -0.108f, 0.098f), V(0.030f, 0.006f, 0.012f), H(0x7A3E30));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.skin = Skin.Smooth; s.Blob(h + V(sd * 0.112f, 0f, 0f), V(0.014f, 0.032f, 0.024f), f); s.skin = Skin.Fur;
                s.Loft(new[] { K(sd * 0.145f, 0.46f, 0.01f, 0.052f, c), K(sd * 0.215f, 0.33f, 0.06f, 0.040f, c), K(sd * 0.155f, 0.21f, 0.17f, 0.030f, g), K(sd * 0.145f, 0.165f, 0.205f, 0.026f, hand) }, 8, 3);
                s.Loft(new[] { K(sd * 0.095f, 0.16f, 0.02f, 0.072f, c), K(sd * 0.185f, 0.235f, 0.155f, 0.052f, g), K(sd * 0.150f, 0.090f, 0.170f, 0.035f, g), K(sd * 0.145f, 0.025f, 0.205f, 0.030f, 0.020f, hand), K(sd * 0.145f, 0.018f, 0.265f, 0.018f, 0.012f, hand) }, 8, 3);
            }
            s.wave = p => 0.04f * Mathf.Clamp01(0.1f - p.y); s.Loft(new[] { K(0f, 0.12f, -0.11f, 0.028f, l), K(0f, 0f, -0.20f, 0.022f, l), K(0.03f, -0.22f, -0.21f, 0.018f, l), K(0f, -0.42f, -0.18f, 0.014f, l) }, 7, 4); s.wave = null;
            s.skin = Skin.Horn; s.Loft(new[] { K(0f, -0.045f, -0.9f, 0.06f, H(0x5B4632)), K(0.01f, -0.04f, -0.2f, 0.05f, H(0x634D38)), K(0f, -0.03f, 0.36f, 0.030f, H(0x6B553F)) }, 7, 2);
        }

        static void Sloth(LoomaSculptor s) // enlace un bout de tronc, tête tournée vers le joueur
        {
            Color c = H(0x8E8068), d = H(0x6A5E4A), f = H(0xDCCDB0), claw = H(0xCFC0A0), lip = H(0x5A4030); Vector3 h = V(0f, 0.62f, 0.115f);
            s.skin = Skin.Fur; s.marks = Marks.Fine;
            s.paint = (p, n, k) => { float z = p.z - h.z; k = Mix(k, H(0x4A3A2A), z > 0.05f ? Step(0.040f, 0.024f, V((Mathf.Abs(p.x) - 0.052f) * 0.75f, p.y - h.y - 0.004f + (Mathf.Abs(p.x) - 0.05f) * 0.4f, 0f).magnitude) : 0f); k.a = 0.5f * Step(0.05f, 0f, z); return k; };
            s.Ball(V(0f, 0.33f, 0f), V(0.165f, 0.25f, 0.145f), 0.08f, c); s.Ball(h, V(0.118f, 0.112f, 0.105f), 0.06f, c); s.Ball(h + V(0f, -0.006f, 0.050f), V(0.090f, 0.082f, 0.062f), 0.02f, f); s.Cone(h + V(0f, -0.028f, 0.09f), h + V(0f, -0.032f, 0.125f), 0.036f, 0.028f, 0.03f, f);
            Vector3 ey = s.Surface(h + V(0f, 0.006f, 0.03f), V(0.50f, 0.02f, 1f)), no = s.Surface(h + V(0f, -0.028f, 0.1f), V(0f, 0.15f, 1f)); s.Flesh(0.032f); s.paint = null; s.marks = Marks.None;
            s.EyesAt(ey - V(0f, 0f, 0.004f), 0.017f, V(0.3f, 0f, 1f), H(0x1E120C)); s.skin = Skin.Wet; s.Blob(no, V(0.024f, 0.016f, 0.012f), H(0x2A1E18)); s.skin = Skin.Smooth;
            s.Loft(new[] { K(-0.045f, h.y - 0.050f, h.z + 0.122f, 0.004f, lip), K(0f, h.y - 0.064f, h.z + 0.138f, 0.005f, lip), K(0.045f, h.y - 0.050f, h.z + 0.122f, 0.004f, lip) }, 4, 3); // sourire
            for (int sd = -1; sd <= 1; sd += 2)
                for (int k = 0; k < 2; k++)
                {
                    float y0 = k == 0 ? 0.50f : 0.18f, y1 = k == 0 ? 0.80f : 0.05f; s.skin = Skin.Fur;
                    s.Loft(new[] { K(sd * 0.115f, y0, 0f, 0.062f, c), K(sd * 0.225f, Mathf.Lerp(y0, y1, 0.45f), 0f, 0.050f, c), K(sd * 0.150f, y1, -0.10f, 0.040f, d) }, 8, 4); s.skin = Skin.Horn;
                    for (int i = -1; i <= 1; i++) s.Loft(new[] { K(sd * 0.140f, y1 + i * 0.022f, -0.09f, 0.011f, claw), K(sd * 0.075f, y1 + i * 0.024f, -0.06f, 0.008f, claw), K(sd * 0.030f, y1 + i * 0.024f, -0.09f, 0.002f, White) }, 5, 3);
                }
            s.Loft(new[] { K(0f, -0.15f, -0.17f, 0.075f, H(0x5B4632)), K(0f, 0.35f, -0.19f, 0.080f, H(0x634D38)), K(0f, 1.0f, -0.17f, 0.070f, H(0x5B4632)) }, 9, 4);
        }

        static void Bat(LoomaSculptor s, Color c, Color face, bool fox, bool leaf)
        {
            Vector3 h = V(0f, 0.17f, 0.22f); float m = fox ? 0.115f : 0.045f; s.skin = Skin.Fur;
            s.Ball(V(0f, 0.10f, 0f), V(0.115f, 0.105f, 0.200f), 0.06f, c); s.Ball(h, V(0.090f, 0.086f, 0.095f), 0.05f, face); s.Cone(h + V(0f, -0.012f, 0.05f), h + V(0f, -0.026f, 0.06f + m), 0.046f, 0.026f, 0.035f, face);
            Vector3 ey = s.Surface(h + V(0f, 0f, 0.03f), V(0.62f, 0.30f, 0.75f)), no = s.Surface(h + V(0f, -0.02f, 0.04f + m), V(0f, 0.2f, 1f)), ea = s.Surface(h, V(0.6f, 1f, -0.1f)); s.Flesh(0.030f);
            s.EyesAt(ey, fox ? 0.024f : 0.014f, V(0.6f, 0.1f, 0.8f), fox ? H(0x7A3A16) : H(0x140C0A)); s.skin = Skin.Wet; s.Blob(no, leaf ? V(0.026f, 0.032f, 0.010f) : V(0.015f, 0.011f, 0.010f), leaf ? H(0xC08A7A) : H(0x2A1C18));
            var b = new Beast { ear = Ear.Point, earSize = fox ? 0.075f : 0.105f, back = Color.Lerp(face, Black, 0.35f), earIn = H(0x8A6050) };
            for (int sd = -1; sd <= 1; sd += 2) { s.skin = Skin.Smooth; EarPiece(s, b, Mir(ea, sd), V(sd * 0.45f, 1f, 0f), sd); s.skin = Skin.Smooth; s.Loft(new[] { K(sd * 0.045f, 0.07f, -0.16f, 0.018f, c), K(sd * 0.055f, 0.04f, -0.27f, 0.010f, H(0x4A342A)), K(sd * 0.055f, 0.02f, -0.32f, 0.003f, H(0x2A1C18)) }, 5, 2); }
        }

        /// <summary>Aile de chauve-souris (côté +X) : bras, doigts et membrane au bord en feston.</summary>
        static Mesh BatWing(float size, Color bone, Color skin)
        {
            var s = new LoomaSculptor { skin = Skin.Smooth, flap = p => Mathf.Pow(Mathf.Clamp01(p.x / 0.9f), 2f) * 0.30f };
            Vector3 sh = V(0f, 0f, 0.02f), el = V(0.24f, 0.02f, -0.04f), wr = V(0.44f, 0.03f, 0.15f); Vector3[] tip = { V(0.92f, 0f, 0.06f), V(0.80f, -0.01f, -0.20f), V(0.60f, -0.015f, -0.32f), V(0.38f, -0.015f, -0.34f), V(0.02f, 0f, -0.24f) };
            s.Loft(new[] { new LoomaSculptor.Knot(sh, 0.022f, 0.022f, bone), new LoomaSculptor.Knot(el, 0.016f, 0.016f, bone), new LoomaSculptor.Knot(wr, 0.014f, 0.014f, bone) }, 6, 2);
            for (int i = 0; i < 4; i++) s.Loft(new[] { new LoomaSculptor.Knot(wr, 0.010f, 0.010f, bone), new LoomaSculptor.Knot(Vector3.Lerp(wr, tip[i], 0.5f) + V(0.01f, 0.012f, 0.02f), 0.007f, 0.007f, bone), new LoomaSculptor.Knot(tip[i], 0.002f, 0.002f, bone) }, 5, 2);
            var inner = new List<Vector3>(); var outer = new List<Vector3>();
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++) { float u = j / 4f; Vector3 q = i < 3 ? wr : Vector3.Lerp(wr, sh, u); inner.Add(q); outer.Add(Vector3.Lerp(Vector3.Lerp(tip[i], tip[i + 1], u), q, 0.16f * Mathf.Sin(u * Mathf.PI))); }
            inner.Add(sh); outer.Add(tip[4]); s.Sheet(inner, outer, skin, Color.Lerp(skin, Black, 0.2f), 0f, 3);
            return s.ToMesh("AN_BatWing", size);
        }

        // ================================================================== Aiguillage

        static LoomaAnimal CreateOther(LoomaSculptor s, string look, float size)
        {
            string name = "AN_" + look;
            var swim = SwimFor(look);
            if (swim != null)
            {
                Build(s, swim);
                return new LoomaAnimal { body = s.ToMesh(name, size * swim.scale, V(0f, swim.bottom ? swim.low * 0.9f : swim.flukes ? -swim.low * 0.15f : 0f, 0f)) };
            }
            var crawl = CrawlFor(look);
            if (crawl != null)
            {
                Build(s, crawl);
                return new LoomaAnimal { body = s.ToMesh(name, size * crawl.scale, V(0f, crawl.swim ? -crawl.stand * 0.85f : 0f, 0f)), hip = Mathf.Max(0.03f, crawl.stand) * crawl.scale };
            }
            var a = new LoomaAnimal { hip = 0.14f, wingY = 0f }; float scale = 1f; Vector3 off = Vector3.zero; Color c, glass = H(0xE8F0F4);
            switch (look)
            {
                // --- grenouilles et crapauds
                case "frog": case "frog_ambient": Frog(s, H(0x5E9A34), H(0xF0EED0), H(0x568E32), H(0xE0A83A), Marks.Spots, 0.85f, paint: (p, n, k) => n.y > 0.3f && p.z < 0.25f ? Mix(k, H(0xB8D86A), 0.9f * Step(0.022f, 0.010f, Mathf.Abs(p.x))) : k); break;
                case "tree_frog": Frog(s, H(0x6AA83A), H(0xF2F0DC), H(0x62A038), H(0xD8A03A), pads: true, paint: (p, n, k) => p.z > 0.05f && Mathf.Abs(p.x) > 0.12f ? Mix(k, H(0x3A3426), 0.9f * Step(0.028f, 0.014f, Mathf.Abs(p.y - 0.36f))) : k); break;
                case "european_tree_frog": Frog(s, H(0x5EC82E), H(0xF6F4E4), H(0x5ABE30), H(0xE0B03A), pads: true, paint: (p, n, k) => Mathf.Abs(n.x) > 0.5f ? Mix(k, H(0x4A3220), 0.9f * Step(0.024f, 0.012f, Mathf.Abs(p.y - 0.30f - p.z * 0.25f))) : k); break;
                case "red_eyed_frog":
                    Frog(s, H(0x4AB82E), H(0xF4F0E0), H(0x3E8AE0), H(0xE0201A), pads: true, toes: H(0xF08A2A), fat: 0.92f, // flancs bleus rayés de jaune
                        paint: (p, n, k) => Mathf.Abs(p.x) > 0.13f && p.z < 0.12f ? Mix(k, Color.Lerp(H(0x2A6AD8), H(0xF2D84A), Step(0.55f, 0.70f, Mathf.Abs(Mathf.Repeat(p.z * 14f, 1f) - 0.5f) * 2f)), 0.95f * Step(0.35f, 0.15f, n.y)) : k); break;
                case "dart_frog": Frog(s, H(0x1E5AE0), H(0x2A6AE8), H(0x1A3AA8), H(0x0E0A0A), Marks.Spots, 1f, fat: 0.92f); break;
                case "strawberry_frog": Frog(s, H(0xE0281C), H(0xE84A30), H(0x2A48A8), H(0x0E0A0A), Marks.Spots, 0.5f, fat: 0.92f); break;
                case "grass_frog": case "common_frog": Frog(s, H(0x8E6438), H(0xEFE2BE), H(0x8A6038), H(0xD8983A), Marks.Mottle, 0.75f); break;
                case "kajika_frog": Frog(s, H(0x857A62), H(0xE4DCC4), H(0x7E745C), H(0xC8A05A), Marks.Mottle, 0.6f, pads: true); break;
                case "common_toad": Frog(s, H(0x7E6040), H(0xD0B88E), H(0x7A5C3E), H(0xE08A2E), Marks.Mottle, 0.35f, true, fat: 1.16f); break;
                case "midwife_toad": Frog(s, H(0x8A8678), H(0xDAD4C2), H(0x857F70), H(0xD8A848), Marks.Spots, 0.4f, true, fat: 1.08f); break;
                case "tadpole": Tadpole(s); break;
                // --- tortues
                case "turtle": case "cistude": Turtle(s, H(0x3E4028), H(0x1E1F14), H(0x34362A), H(0xE0BE3A), false, false, 0.215f, Marks.Spots | Marks.Light, 0.6f); break;
                case "pond_turtle": Turtle(s, H(0x8E7444), H(0x4A3C22), H(0x5E5640), H(0xC8B470), false, false, 0.185f, Marks.None, 0f); break;
                case "river_turtle": Turtle(s, H(0x5E6A3C), H(0x32381E), H(0x4A5236), H(0xF0D84A), false, false, 0.215f, Marks.None, 0f); break;
                case "sea_turtle": Turtle(s, H(0x7A6A34), H(0xC0A860), H(0x5A6248), H(0xD8D2A8), true, false, 0.150f, Marks.Mottle, 0.4f); break;
                case "leatherback": Turtle(s, H(0x24262C), H(0x3A3C44), H(0x2A2C32), H(0x9AA0A8), true, true, 0.155f, Marks.Spots | Marks.Light, 0.45f); break;
                // --- serpents et anguilles
                case "grass_snake": Snake(s, H(0x6A7448), H(0xE8E4C8), 0.030f, Skin.Scale, Marks.Spots, 0.7f, H(0xF2DE6A), 0f, H(0xD8B040)); break;
                case "viperine_snake": Snake(s, H(0x7A6440), H(0xD8B070), 0.032f, Skin.Scale, Marks.Mottle, 0.9f, null, 0f, H(0xE09A3A)); break;
                case "eel": Snake(s, H(0x4A4A30), H(0xD8CC98), 0.036f, Skin.Wet, Marks.None, 0f, null, 0.034f, H(0xD8C060), 1.05f); break;
                case "lungfish": Snake(s, H(0x7A664A), H(0xC4AC84), 0.056f, Skin.Scale, Marks.Mottle, 0.6f, null, 0.040f, H(0xC09A50), 1.05f); break;
                case "garden_eel": Snake(s, H(0xE6E2CC), H(0xF8F6EC), 0.022f, Skin.Wet, Marks.Spots, 0.8f, H(0x2A2826), 0.012f, H(0xE8E0A0), 1.1f); break;
                case "pipefish": Snake(s, H(0xE8A056), H(0xF6E2C0), 0.020f, Skin.Scale, Marks.Stripes, 0.5f, H(0xF6F2E8), 0.010f, H(0xF0D060), 1f); s.skin = Skin.Scale; s.Loft(new[] { K(0f, 0.020f, 0.47f, 0.014f, H(0xE8A056)), K(0f, 0.022f, 0.60f, 0.009f, H(0xF0B878)) }, 6, 2); break;
                case "water_watcher": WaterWatcher(s); break;
                // --- crustacés
                case "sawagani": Crab(s, H(0xC8482A), H(0xE88A5A), H(0xD8663A)); break;
                case "ghost_crab": Crab(s, H(0xE8DCB8), H(0xF4ECD4), H(0xDCCDA4), 1.15f, 1f, true, Skin.Smooth, Marks.Spots, 0.25f); break;
                case "fiddler_crab": Crab(s, H(0x3A5A8A), H(0xF2862A), H(0x6A4A3A), 2.1f, 0.8f, true); break;
                case "red_mangrove_crab": Crab(s, H(0xA81E2A), H(0xD03A34), H(0x8A2430)); break;
                case "lantern_crab": Crab(s, H(0x3A8AC8), H(0x8AE4FF), H(0x4A9AD0), 1.2f); s.skin = Skin.Glow; for (int i = 0; i < 7; i++) s.Blob(V(Mathf.Cos(i * 0.9f) * 0.15f, 0.262f - 0.01f * (i % 2), Mathf.Sin(i * 0.9f) * 0.09f), V(0.020f, 0.010f, 0.020f), H(0xB0FBFF)); break;
                case "hermit_crab": Hermit(s); scale = 0.95f; break;
                case "crayfish": Prawn(s, H(0x7A5E38), H(0xC8A468), 1.08f, claws: true); break;
                case "mantis_shrimp": Prawn(s, H(0x2E9A54), H(0xE0D04A), 1.05f, mantis: true, paint: (p, n, k) => Mix(k, H(0x2A6AD0), Step(0.2f, 0.8f, Mathf.Sin(p.z * 42f)) * 0.6f)); break;
                case "glass_shrimp": Prawn(s, H(0xD0DED2), H(0xF4FBF4), 0.85f, feeler: 0.7f); break;
                case "cleaner_shrimp": Prawn(s, H(0xE03A28), H(0xF8E0D0), 0.9f, feeler: 0.85f, paint: (p, n, k) => Mix(Mix(k, H(0xF4C060), Step(0.1f, -0.4f, n.y)), White, n.y > 0f ? Step(0.018f, 0.008f, Mathf.Abs(p.x)) : 0f)); break;
                case "glow_shrimp": Prawn(s, H(0x6ACCF8), H(0xD8F8FF), 0.85f, feeler: 0.7f, skin: Skin.Glow); break;
                case "deep_glow_shrimp": Prawn(s, H(0xD03028), H(0xF89A7A), 0.9f, feeler: 0.8f); s.skin = Skin.Glow; for (int i = 0; i < 10; i++) s.Blob(V((i % 2 * 2 - 1) * 0.070f, 0.13f, 0.22f - i / 2 * 0.085f), Vector3.one * 0.012f, H(0x7AE8FF), null, 0); break;
                case "cave_shrimp": Prawn(s, H(0xE4E8EE), H(0xFCFDFF), 0.82f, feeler: 1f); break;
                case "shrimp": Prawn(s, H(0xD89A7A), H(0xF4D4BC), 0.95f); break;
                case "woodlouse": Isopod(s, H(0x6E6E74), false); break;
                case "giant_isopod": Isopod(s, H(0xD0C2B4), true); break;
                case "triops": Shield(s, false); break;
                case "horseshoe_crab": Shield(s, true); break;
                // --- mer
                case "stingray": Ray(s, H(0x8A7C5C), H(0xF2F0E6), 0.46f, 0.72f, 0f, false, Marks.Spots, 0.5f, 0.62f); break;
                case "eagle_ray": Ray(s, H(0x2A3244), H(0xF4F4F2), 0.66f, 0.62f, 0.10f, false, Marks.Spots | Marks.Light, 0.95f, 0.85f); s.skin = Skin.Wet; s.Blob(V(0f, 0.015f, 0.32f), V(0.075f, 0.045f, 0.095f), H(0x2A3244), null, 2); break;
                case "manta_ray": Ray(s, H(0x22242C), H(0xF2F2F0), 0.74f, 0.58f, 0.14f, true, Marks.None, 0f, 0.45f); break;
                case "upside_down_jelly": Jelly(s, H(0xA8BCC0), H(0xE4F0EA), H(0x8ACBB0), 0.12f, 16, 0.24f, true, false, true); off = V(0f, 0.13f, 0f); break;
                case "lantern_jelly": Jelly(s, H(0x8AD8FF), H(0xE0F8FF), H(0xB8ECFF), 0.34f, 14, 0.75f, true, true); break;
                case "golden_jelly": Jelly(s, H(0xE8B03A), H(0xF8DE8A), H(0xF4C86A), 0.30f, 14, 0.55f, true, false); break;
                case "crown_jelly": Jelly(s, H(0xA81E2A), H(0x4A9AF8), H(0xC83A4A), 0.46f, 18, 0.65f, false, false); s.skin = Skin.Glow; for (int i = 0; i < 18; i++) { float t = i / 18f * Mathf.PI * 2f; s.Blob(V(Mathf.Cos(t) * 0.39f, 0f, Mathf.Sin(t) * 0.39f), Vector3.one * 0.022f, H(0x7ACBFF), null, 0); } break;
                case "singing_jelly": Jelly(s, H(0xB8A0FF), H(0xF0E0FF), H(0xD8C8FF), 0.36f, 16, 0.85f, true, true); break;
                case "octopus": case "squid": case "dumbo_octopus": case "vampire_squid": case "nautilus": Cephalopod(s, look); break;
                case "giant_clam": Clam(s, H(0xD8D0B8), H(0x2A8AC8)); break;
                case "queen_conch": Conch(s, H(0xE0C49A), H(0xF4907E), true); break;
                case "mangrove_periwinkle": Conch(s, H(0xA8804A), H(0x6A4A30), false); break;
                case "starfish": Star(s, H(0x2E5CE0)); break;
                case "brittle_star": BrittleStar(s, H(0xB08AB8)); break;
                case "sea_lily": SeaLily(s, H(0xE8A84A)); break;
                case "seahorse": Seahorse(s, H(0xF2BE36)); off = V(0f, 0.50f, 0f); break;
                case "nudibranch": SeaSlug(s); break;
                case "snail": Snail(s, H(0xB8A484)); break;
                case "snail_shell": SnailShell(s, H(0xEBC46A), H(0x6A3E1E)); break;
                // --- mammifères assis, accrochés ou volants
                case "squirrel": SquirrelSit(s, H(0xB4582A), H(0x8A3E1C), H(0xF6EEDC), true, null); break;
                case "jp_squirrel": SquirrelSit(s, H(0x8E7256), H(0x6A543E), H(0xF6F2E8), true, null); break;
                case "dormouse": SquirrelSit(s, H(0x8E8E90), H(0x6E6E72), H(0xF4F2EC), false, H(0x2E2A2A)); a.upright = true; break;
                case "proboscis_monkey": Monkey(s); a.upright = true; break;
                case "sloth": Sloth(s); a.upright = true; break;
                case "bat": case "pipistrelle": case "horseshoe_bat": case "fruit_bat":
                {
                    bool fox = look == "fruit_bat"; c = fox ? H(0x3A2A20) : look == "horseshoe_bat" ? H(0x8A684A) : look == "bat" ? H(0x4A3A30) : H(0x5E4632); scale = 1.15f;
                    Bat(s, c, fox ? H(0xB0703A) : Color.Lerp(c, White, 0.08f), fox, look == "horseshoe_bat"); a.wing = BatWing(size * scale, Color.Lerp(c, Black, 0.35f), Color.Lerp(c, H(0x3A2620), 0.6f)); a.wingY = 0.13f * scale; a.wingZ = 0.08f * scale; break;
                }
                // --- insectes
                case "damselfly": Dragonfly(s, H(0x2A7AE8), H(0x1E5AC0), true, H(0x3A6AB8), Rings(H(0x141A2A))); a.wing = Veil(size, 0.80f, 0.13f, H(0xD8E8F8), true); break;
                case "azure_damselfly": Dragonfly(s, H(0x3A9AF4), H(0x2A6AD0), true, H(0x2A5AA8), Rings(H(0x141A2A))); a.wing = Veil(size, 0.80f, 0.13f, H(0xE0ECF8), true); break;
                case "red_dragonfly": Dragonfly(s, H(0xE0361E), H(0xA8421E), false, H(0x8A1E16)); a.wing = Veil(size, 0.95f, 0.22f, H(0xF4E0D0)); break;
                case "darter": Dragonfly(s, H(0xD8541E), H(0x8A5A2E), false, H(0x7A2E1E)); a.wing = Veil(size, 0.95f, 0.22f, H(0xF4E8D0)); break;
                case "goldenringed_dragonfly": Dragonfly(s, H(0x1E1C18), H(0x2E2A1E), false, H(0x3AB07A), Rings(H(0xF4D42A))); a.wing = Veil(size, 0.95f, 0.22f, H(0xF0ECDA)); break;
                case "meganeura": Dragonfly(s, H(0x3E8A74), H(0x2E5E52), false, H(0xC8A03A), Rings(H(0x1E3A34))); a.wing = Veil(size, 1f, 0.22f, H(0xC8F0E4)); break;
                case "dragonfly": Dragonfly(s, H(0x2A86D8), H(0x3AA868), false, H(0x1E6A7A), Rings(H(0x16243A))); a.wing = Veil(size, 0.80f, 0.17f, H(0xE4F4FF)); break;
                case "mayfly": c = H(0xC8B480); Fly(s, c); a.wing = Veil(size, 0.62f, 0.26f, Color.Lerp(c, White, 0.6f)); break;
                case "stonefly": c = H(0x7E6A48); Fly(s, c); a.wing = Veil(size, 0.78f, 0.26f, Color.Lerp(c, White, 0.6f)); break;
                case "bee": Bee(s, H(0xC8902E), H(0x2E2218), H(0x2E2218), false); a.wing = Veil(size, 0.58f, 0.18f, glass); a.wingY = 0.12f; break;
                case "bumblebee": Bee(s, H(0xF0BE2A), H(0x1E1A16), White, true); a.wing = Veil(size, 0.54f, 0.18f, glass); a.wingY = 0.15f; break;
                case "alpine_bumblebee": Bee(s, H(0xD8C0A0), H(0x1E1A16), H(0xE0642A), true); a.wing = Veil(size, 0.58f, 0.18f, glass); a.wingY = 0.15f; break;
                case "ladybird": Beetle(s, H(0xD8201A), Black, Black, 0.26f, Marks.Spots, 1f); a.wing = Veil(size, 0.75f, 0.26f, glass); a.wingY = 0.40f; a.foldedInBody = true; break;
                case "amber_beetle": Beetle(s, H(0xF0A02A), H(0xF8D070), H(0xC8701E), 0.21f); break;
                case "stag_beetle": Beetle(s, H(0x3A1E12), H(0x1E120C), H(0x1E1410), 0.145f, stag: true); break;
                case "diving_beetle": case "great_diving_beetle": Beetle(s, H(0x38341A), H(0xC89A3A), H(0x4A3E1E), 0.135f, diver: true, rim: H(0xD8B03A)); break;
                case "backswimmer": Beetle(s, H(0xC8B88A), H(0x6A5A3A), H(0x7A6A44), 0.13f, diver: true); scale = 0.95f; break;
                case "higurashi": Cicada(s); a.wing = Veil(size, 0.95f, 0.30f, H(0xDCEADC)); a.wingY = 0.22f; break;
                case "strider": case "pond_skater": Strider(s); break;
                case "grasshopper": Grasshopper(s); break;
                default: if (!ButterflyFor(look, s, size, out a.wing)) return null; break;
            }
            a.hip *= scale;
            a.body = s.ToMesh(name, size * scale, off);
            return a;
        }
    }
}
