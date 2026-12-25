using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>Crustacés, insectes, papillons et escargot.</summary>
    public static partial class LoomaAnimals
    {
        /// <summary>Patte articulée d'arthropode : hanche, genou haut, pointe au sol. k et sd règlent l'alternance du pas.</summary>
        static void Limb(LoomaSculptor s, float hip, int k, int sd, Vector3 a, Vector3 b, Vector3 c, float r, Color col, Color tip)
        {
            s.Leg(hip, (k + (sd > 0 ? 1 : 0)) % 2 * 0.5f);
            s.Loft(new[] { new LoomaSculptor.Knot(a, r, r, col), new LoomaSculptor.Knot(b, r * 0.8f, r * 0.75f, col), new LoomaSculptor.Knot(c, r * 0.2f, r * 0.2f, tip) }, 5, 3);
            s.NoLeg();
        }

        static void Claw(LoomaSculptor s, Vector3 o, Vector3 d, float L, Color c, Color tip, int sd)
        {
            Vector3 side = Vector3.Cross(Vector3.up, d).normalized * sd;
            s.Loft(new[] { new LoomaSculptor.Knot(o - d * L * 0.05f, L * 0.14f, L * 0.13f, c), new LoomaSculptor.Knot(o + d * L * 0.35f + side * L * 0.03f, L * 0.30f, L * 0.22f, c), new LoomaSculptor.Knot(o + d * L * 0.68f + side * L * 0.13f, L * 0.13f, L * 0.13f, c), new LoomaSculptor.Knot(o + d * L * 1.12f + side * L * 0.02f, L * 0.02f, L * 0.02f, tip) }, 8, 3, side);
            s.Loft(new[] { new LoomaSculptor.Knot(o + d * L * 0.42f - side * L * 0.20f, L * 0.10f, L * 0.11f, c), new LoomaSculptor.Knot(o + d * L * 0.75f - side * L * 0.24f, L * 0.09f, L * 0.09f, c), new LoomaSculptor.Knot(o + d * L * 1.08f - side * L * 0.04f, L * 0.015f, L * 0.015f, tip) }, 7, 3, side);
        }

        static void Crab(LoomaSculptor s, Color c, Color claw, Color leg, float bigClaw = 1f, float claws = 1f, bool stalks = false, Skin skin = Skin.Chitin, Marks marks = Marks.None, float mark = 0f)
        {
            Color l = Color.Lerp(c, White, 0.4f), tip = Color.Lerp(leg, Black, 0.4f); float eh = stalks ? 0.135f : 0.055f;
            s.Ball(V(0f, 0.17f, 0f), V(0.285f, 0.095f, 0.205f), 0.05f, c); s.Ball(V(0.13f, 0.175f, 0.06f), V(0.16f, 0.080f, 0.125f), 0.05f, c); s.Ball(V(0f, 0.13f, -0.06f), V(0.19f, 0.075f, 0.16f), 0.05f, c);
            s.skin = skin; s.marks = marks; s.paint = (p, n, k) => { k = Color.Lerp(l, k, Step(-0.4f, 0.05f, n.y)); k.a = n.y > 0f ? mark : 0f; return k; };
            s.Flesh(0.032f); s.paint = null; s.marks = Marks.None;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.075f, 0.215f, 0.165f, 0.014f, c), K(sd * 0.085f, 0.225f + eh, 0.185f, 0.012f, c) }, 6, 1);
                s.Eye(V(sd * 0.085f, 0.240f + eh, 0.187f), 0.027f, V(sd * 0.35f, 0.15f, 1f), H(0x2A2018));
                for (int k = 0; k < 4; k++)
                {
                    float a = Mathf.Lerp(0.62f, -0.75f, k / 3f), L = 0.30f - 0.03f * Mathf.Abs(k - 1.5f); Vector3 d = V(sd * Mathf.Cos(a), 0f, Mathf.Sin(a)), o = V(sd * 0.20f, 0.14f, 0.07f - k * 0.055f);
                    s.Leg(0.19f, (k + (sd > 0 ? 1 : 0)) % 2 * 0.5f);
                    s.Loft(new[] { new LoomaSculptor.Knot(o, 0.030f, 0.026f, leg), new LoomaSculptor.Knot(o + d * L * 0.45f + V(0f, 0.075f, 0f), 0.026f, 0.021f, leg), new LoomaSculptor.Knot(o + d * L * 0.80f + V(0f, -0.020f, 0f), 0.019f, 0.016f, leg), new LoomaSculptor.Knot(o + d * L + V(0f, -0.136f, 0f), 0.003f, 0.003f, tip) }, 6, 2);
                    s.NoLeg();
                }
                float g = (sd > 0 ? bigClaw : 1f) * claws; Vector3 el = V(sd * 0.295f, 0.165f, 0.215f), w = V(sd * 0.215f, 0.160f + 0.03f * (g - 1f), 0.315f);
                s.Loft(new[] { K(sd * 0.20f, 0.15f, 0.11f, 0.036f, leg), new LoomaSculptor.Knot(el, 0.036f, 0.034f, claw), new LoomaSculptor.Knot(w, 0.034f, 0.034f, claw) }, 7, 2);
                Claw(s, w, V(-sd * 0.35f, 0.05f, 1f).normalized, 0.17f * g, claw, l, sd);
            }
        }

        static void Hermit(LoomaSculptor s)
        {
            Color c = H(0xD0643A), l = H(0xF0B48A);
            Conch(s, H(0xC89A6A), H(0xF0D8C0), false); s.skin = Skin.Chitin;
            s.Blob(V(0.06f, 0.13f, 0.34f), V(0.095f, 0.075f, 0.12f), c, null, 2);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = 0.06f + sd * 0.045f; Vector3 w = V(0.06f + sd * 0.115f, 0.085f, 0.46f);
                s.Loft(new[] { K(x, 0.18f, 0.42f, 0.012f, c), K(x + sd * 0.02f, 0.27f, 0.46f, 0.010f, c) }, 5, 1); s.Eye(V(x + sd * 0.022f, 0.285f, 0.465f), 0.026f, V(sd * 0.3f, 0.2f, 1f), H(0x1A1A20));
                s.Loft(new[] { K(x, 0.15f, 0.44f, 0.006f, c), K(x + sd * 0.10f, 0.22f, 0.62f, 0.004f, c), K(x + sd * 0.22f, 0.16f, 0.74f, 0.001f, l) }, 4, 3);
                s.Loft(new[] { K(x, 0.11f, 0.38f, 0.030f, c), new LoomaSculptor.Knot(w, 0.030f, 0.028f, c) }, 6, 1); Claw(s, w, V(-sd * 0.15f, -0.05f, 1f).normalized, sd > 0 ? 0.19f : 0.15f, c, l, sd);
                for (int k = 0; k < 2; k++) Limb(s, 0.15f, k, sd, V(0.06f + sd * 0.07f, 0.12f, 0.36f - k * 0.06f), V(0.06f + sd * 0.25f, 0.17f, 0.40f - k * 0.12f), V(0.06f + sd * 0.32f, 0.004f, 0.46f - k * 0.16f), 0.024f, l, c);
            }
        }

        /// <summary>Écrevisse, crevette ou squille : carapace, anneaux de l'abdomen, éventail de queue, antennes.</summary>
        static void Prawn(LoomaSculptor s, Color c, Color light, float fat, bool claws = false, bool mantis = false, float feeler = 0.6f, Skin skin = Skin.Chitin, Func<Vector3, Vector3, Color, Color> paint = null)
        {
            Color d = Color.Lerp(c, Black, 0.35f); float y = claws ? 0.115f : 0.15f, hump = claws || mantis ? 0f : 0.045f, reach = claws || mantis ? 1f : 0.75f;
            s.skin = skin; s.paint = paint;
            s.Loft(new[] { K(0f, y + 0.035f, 0.46f, 0.004f, c), K(0f, y + 0.030f, 0.36f, 0.040f * fat, c), K(0f, y + 0.010f, 0.22f, 0.082f * fat, 0.080f * fat, c), K(0f, y + 0.015f, 0.06f, 0.085f * fat, 0.082f * fat, c), K(0f, y + 0.020f, -0.01f, 0.070f * fat, d) }, 11, 3);
            s.wave = p => 0.02f * Mathf.Clamp01(-p.z * 2f);
            for (int i = 0; i < 6; i++)
            {
                float u = i / 5f, z = -0.03f - u * 0.33f, yy = y + 0.02f + hump * (Mathf.Sin(u * Mathf.PI * 0.8f) - 0.9f * u * u), r = Mathf.Lerp(0.080f, 0.046f, u) * fat; Color k = Color.Lerp(c, light, 0.25f * (i % 2));
                s.Loft(new[] { K(0f, yy, z + 0.036f, r * 0.80f, k), K(0f, yy, z + 0.008f, r * 1.04f, r, k), K(0f, yy - 0.003f, z - 0.026f, r * 1.02f, r * 0.96f, k), K(0f, yy - 0.004f, z - 0.034f, r * 0.80f, r * 0.75f, d) }, 11, 1);
                if (i < 5) continue;
                for (int j = -2; j <= 2; j++) { Vector3 e = V(j * 0.055f, -0.02f, -0.15f + 0.018f * Mathf.Abs(j)), o = V(j * 0.010f, yy - 0.01f, z - 0.02f); s.Loft(new[] { new LoomaSculptor.Knot(o, 0.018f, 0.010f, c), new LoomaSculptor.Knot(o + e * 0.6f, 0.032f, 0.008f, k), new LoomaSculptor.Knot(o + e, 0.012f, 0.004f, light) }, 6, 2); }
            }
            s.wave = null; s.paint = null; float ez = mantis ? 0.42f : 0.365f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.025f * fat, y + 0.055f, ez - 0.02f, 0.012f, c), K(sd * 0.052f * fat, y + 0.080f, ez + 0.008f, 0.010f, c) }, 5, 1);
                s.Eye(V(sd * 0.058f * fat, y + 0.086f, ez + 0.015f), mantis ? 0.034f : 0.021f, V(sd * 0.7f, 0.3f, 0.6f), mantis ? H(0x8A5AE0) : H(0x1A1412));
                for (int k = 0; k < 4; k++) { float z = 0.20f - k * 0.055f; Limb(s, y + 0.02f, k, sd, V(sd * 0.055f * fat, y - 0.02f, z), V(sd * 0.155f * reach, y + 0.015f, z + 0.012f), V(sd * 0.195f * reach, 0.003f, z - 0.012f), 0.012f, c, light); }
                s.wave = p => 0.05f * Mathf.Clamp01((p.z - 0.4f) * 2f);
                s.Loft(new[] { K(sd * 0.026f, y + 0.030f, 0.38f, 0.008f, c), K(sd * 0.12f, y + 0.10f, 0.40f + feeler * 0.45f, 0.004f, c), K(sd * 0.24f, y + 0.06f, 0.36f + feeler, 0.0015f, light) }, 4, 3);
                s.Loft(new[] { K(sd * 0.016f, y + 0.035f, 0.40f, 0.006f, c), K(sd * 0.05f, y + 0.075f, 0.55f, 0.002f, light) }, 4, 1);
                s.wave = null;
                if (claws)
                {
                    Vector3 w = V(sd * 0.155f, y, 0.42f);
                    s.Loft(new[] { K(sd * 0.055f, y - 0.01f, 0.25f, 0.022f, d), K(sd * 0.175f, y + 0.005f, 0.34f, 0.024f, c), new LoomaSculptor.Knot(w, 0.026f, 0.024f, c) }, 6, 2); Claw(s, w, V(-sd * 0.10f, 0f, 1f).normalized, 0.17f, c, light, sd);
                }
                if (mantis)
                {
                    s.Loft(new[] { K(sd * 0.05f, y - 0.01f, 0.30f, 0.020f, c), K(sd * 0.115f, y + 0.02f, 0.42f, 0.034f, H(0xE8542A)), K(sd * 0.085f, y - 0.045f, 0.34f, 0.026f, H(0xF0C040)), K(sd * 0.080f, y - 0.060f, 0.42f, 0.004f, White) }, 7, 3);
                    s.skin = Skin.Fin; s.Sheet(new[] { V(sd * 0.035f, y + 0.06f, 0.40f), V(sd * 0.05f, y + 0.05f, 0.37f) }, new[] { V(sd * 0.10f, y + 0.09f, 0.50f), V(sd * 0.135f, y + 0.06f, 0.44f) }, H(0xF05A6A), H(0xF8C04A), 3f, 1); s.skin = skin;
                }
            }
        }

        // ------------------------------------------------------------------ Insectes

        static Func<Vector3, Vector3, Color, Color> Rings(Color c) => (p, n, k) => p.z < -0.05f ? Mix(k, c, Step(0.18f, 0.10f, Mathf.Repeat(-p.z * 9f, 1f))) : k;

        static void Dragonfly(LoomaSculptor s, Color c, Color thorax, bool slim, Color eye, Func<Vector3, Vector3, Color, Color> paint = null)
        {
            float r = slim ? 0.6f : 1f; s.skin = Skin.Chitin; s.paint = paint;
            s.Loft(new[] { K(0f, 0f, 0.02f, 0.050f * r, c), K(0f, 0f, -0.10f, 0.040f * r, c), K(0f, -0.004f, -0.45f, 0.024f * r, c), K(0f, -0.008f, -0.85f, 0.030f * r, c), K(0f, -0.010f, -1.02f, 0.008f, Color.Lerp(c, Black, 0.5f)) }, 8, 6);
            s.paint = null;
            s.Blob(V(0f, 0.018f, 0.12f), V(0.078f * r, 0.098f * r, 0.140f), thorax, Quaternion.Euler(-10f, 0f, 0f), 2); s.Blob(V(0f, 0.005f, 0.285f), V(0.062f, 0.055f, 0.048f), thorax);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Blob(V(sd * (slim ? 0.085f : 0.052f), 0.022f, 0.300f), V(0.052f, 0.062f, 0.058f), eye, null, 2);
                for (int k = 0; k < 3; k++) s.Loft(new[] { K(sd * 0.03f, -0.05f, 0.19f - k * 0.05f, 0.008f, Black), K(sd * 0.09f, -0.09f, 0.24f - k * 0.05f, 0.006f, Black), K(sd * 0.06f, -0.15f, 0.27f - k * 0.05f, 0.003f, Black) }, 4, 1);
            }
        }

        static void Fly(LoomaSculptor s, Color c) // éphémère, perle
        {
            s.skin = Skin.Chitin; s.Loft(new[] { K(0f, 0f, 0.30f, 0.03f, c), K(0f, 0.01f, 0.22f, 0.062f, c), K(0f, 0.01f, 0.05f, 0.070f, c), K(0f, 0f, -0.30f, 0.040f, c), K(0f, 0.02f, -0.60f, 0.012f, c) }, 8, 3);
            s.EyesAt(V(0.045f, 0.025f, 0.25f), 0.024f, V(1f, 0.2f, 0.4f), H(0x4A2A1E)); s.skin = Skin.Chitin;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.01f, 0.02f, -0.58f, 0.005f, c), K(sd * 0.06f, 0.08f, -0.90f, 0.003f, c), K(sd * 0.13f, 0.10f, -1.25f, 0.001f, c) }, 4, 3);
                for (int k = 0; k < 3; k++) s.Loft(new[] { K(sd * 0.04f, -0.03f, 0.18f - k * 0.08f, 0.010f, c), K(sd * 0.14f, -0.02f, 0.24f - k * 0.13f, 0.007f, c), K(sd * 0.15f, -0.12f, 0.28f - k * 0.16f, 0.003f, c) }, 4, 1);
            }
        }

        /// <summary>Deux ailes transparentes d'insecte (côté +X) : nervures dessinées, bout taché.</summary>
        static Mesh Veil(float size, float span, float chord, Color c, bool slim = false)
        {
            const int n = 9; var s = new LoomaSculptor { skin = Skin.Fin };
            for (int w = 0; w < 2; w++)
            {
                float a = w == 0 ? 0.14f : -0.30f, L = span * (w == 0 ? 1f : 0.92f); Vector3 d = V(Mathf.Cos(a), 0f, Mathf.Sin(a)), o = V(0f, 0.004f * w, w == 0 ? 0.06f : -0.06f);
                var root = new Vector3[n]; var edge = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f), ch = chord * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(slim ? 0.03f : 0.10f, 0.93f, u)), 0.55f) * (w == 1 ? 1.25f : 1f);
                    root[i] = o + d * (L * u) + V(0f, 0f, ch * 0.35f); edge[i] = root[i] - V(0f, 0f, ch);
                }
                s.Sheet(root, edge, c, c, 11f, 2, 0f, (u, v) => u > 0.84f && u < 0.95f && v < 0.35f ? Color.Lerp(c, Black, 0.7f) : Color.Lerp(c, White, 0.25f * v));
            }
            return s.ToMesh("AN_Veil", size);
        }

        static void Bee(LoomaSculptor s, Color fur, Color dark, Color tail, bool bumble)
        {
            float f = bumble ? 1.28f : 1f, q = Mathf.Sqrt(f), rings = bumble ? 5.2f : 8.2f; Color band = Color.Lerp(fur, H(0x9A6A1E), bumble ? 0f : 0.25f);
            s.skin = Skin.Fur;
            s.Ball(V(0f, 0f, 0.08f), V(0.17f, 0.17f, 0.18f) * f, 0.03f, fur); s.Ball(V(0f, 0f, 0.32f * q), V(0.125f, 0.13f, 0.095f), 0.03f, dark); s.Ball(V(0f, -0.045f, -0.26f * q), V(0.165f, 0.155f, 0.27f) * Mathf.Lerp(1f, f, 0.8f), 0.03f, dark, bumble ? -8f : -14f);
            s.paint = (p, n, c) => { if (p.z > -0.07f) return c; float w = Mathf.Repeat((-p.z - 0.07f) * rings, 1f); return Mix(Mix(c, band, Step(0.40f, 0.55f, w) * Step(1f, 0.9f, w)), tail, Step(-0.44f, -0.50f, p.z)); };
            s.Flesh(0.042f); s.paint = null; s.skin = Skin.Chitin;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Blob(V(sd * 0.095f, 0.02f, 0.345f * q), V(0.040f, 0.075f, 0.055f), Black);
                s.Loft(new[] { K(sd * 0.03f, 0.08f, 0.39f * q, 0.011f, Black), K(sd * 0.06f, 0.15f, 0.47f, 0.010f, Black), K(sd * 0.09f, 0.10f, 0.56f, 0.007f, Black) }, 5, 2);
                for (int k = 0; k < 3; k++) s.Loft(new[] { K(sd * 0.08f, -0.12f * f, 0.14f - k * 0.09f, 0.016f, dark), K(sd * 0.18f, -0.17f * f, 0.17f - k * 0.13f, k == 2 ? 0.030f : 0.018f, k == 2 ? H(0xE8A82A) : dark), K(sd * 0.17f, -0.29f * f, 0.15f - k * 0.16f, 0.006f, dark) }, 5, 2);
            }
        }

        static void Beetle(LoomaSculptor s, Color shell, Color under, Color head, float dome, Marks marks = Marks.None, float mark = 0f, bool diver = false, bool stag = false, Color? rim = null)
        {
            Color seam = Color.Lerp(shell, Black, 0.7f);
            s.skin = Skin.Chitin; s.marks = marks;
            s.Ball(V(0f, 0.20f, -0.10f), V(0.30f, dome, 0.40f), 0.03f, shell); s.Ball(V(0f, 0.18f, 0.27f), V(0.225f, dome * 0.72f, 0.125f), 0.012f, head); s.Ball(V(0f, 0.17f, 0.40f), V(0.130f, dome * 0.5f, 0.085f), 0.012f, head);
            s.paint = (p, n, c) =>
            {
                bool wing = p.z < 0.17f;
                if (wing && rim.HasValue) c = Mix(c, rim.Value, Step(0.78f, 0.90f, Mathf.Sqrt(p.x * p.x / 0.09f + (p.z + 0.1f) * (p.z + 0.1f) / 0.16f)));
                if (wing) c = Mix(c, seam, Step(0.020f, 0.006f, Mathf.Abs(p.x)));
                c = Color.Lerp(c, under, Step(-0.1f, -0.35f, n.y)); c.a = wing && n.y > 0f ? mark : 0f; return c;
            };
            s.Flesh(0.040f); s.paint = null; s.marks = Marks.None;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Blob(V(sd * 0.105f, 0.19f, 0.435f), Vector3.one * 0.028f, H(0x0E0C0C));
                s.Loft(new[] { K(sd * 0.06f, 0.19f, 0.46f, 0.011f, head), K(sd * 0.17f, 0.24f, 0.56f, 0.009f, head), K(sd * 0.25f, 0.21f, 0.62f, 0.014f, head) }, 5, 2);
                for (int k = 0; k < 3; k++)
                {
                    float z = 0.26f - k * 0.20f, dz = 0.12f - k * 0.17f;
                    if (diver && k == 2) // pattes-rames
                    {
                        s.Leg(0.15f, sd > 0 ? 0.5f : 0f);
                        s.Loft(new[] { K(sd * 0.18f, 0.12f, z, 0.026f, head), K(sd * 0.36f, 0.17f, z + dz * 0.6f, 0.028f, 0.020f, head), K(sd * 0.56f, 0.10f, z + dz * 1.7f, 0.040f, 0.010f, head), K(sd * 0.66f, 0.07f, z + dz * 2.3f, 0.004f, head) }, 5, 2, Vector3.forward); s.NoLeg();
                    }
                    else Limb(s, 0.15f, k, sd, V(sd * 0.18f, 0.12f, z), V(sd * 0.36f, 0.17f, z + dz * 0.6f), V(sd * 0.48f, 0.004f, z + dz * 1.4f), 0.026f, head, head);
                }
                if (!stag) continue;
                Color m = H(0x7A3218); s.Loft(new[] { K(sd * 0.075f, 0.18f, 0.45f, 0.045f, 0.035f, m), K(sd * 0.185f, 0.21f, 0.62f, 0.036f, 0.030f, m), K(sd * 0.155f, 0.23f, 0.80f, 0.026f, 0.022f, m), K(sd * 0.045f, 0.24f, 0.90f, 0.006f, H(0x3A160C)) }, 7, 4);
                s.Spike(V(sd * 0.165f, 0.22f, 0.72f), V(sd * 0.075f, 0.23f, 0.76f), 0.018f, m, H(0x3A160C));
            }
        }

        static void Strider(LoomaSculptor s)
        {
            Color c = H(0x3A342A); s.skin = Skin.Chitin;
            s.Loft(new[] { K(0f, 0.11f, 0.42f, 0.018f, c), K(0f, 0.12f, 0.34f, 0.040f, 0.034f, c), K(0f, 0.12f, 0.12f, 0.055f, 0.040f, H(0x4E4636)), K(0f, 0.115f, -0.20f, 0.040f, 0.032f, c), K(0f, 0.11f, -0.42f, 0.006f, c) }, 8, 3);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Blob(V(sd * 0.036f, 0.135f, 0.36f), Vector3.one * 0.022f, H(0x5A2A1A));
                s.Loft(new[] { K(sd * 0.03f, 0.11f, 0.24f, 0.013f, c), K(sd * 0.14f, 0.13f, 0.36f, 0.010f, c), K(sd * 0.15f, 0.005f, 0.50f, 0.006f, c) }, 5, 3);
                s.Loft(new[] { K(sd * 0.04f, 0.11f, 0.08f, 0.014f, c), K(sd * 0.32f, 0.19f, 0.18f, 0.010f, c), K(sd * 0.72f, 0.005f, 0.42f, 0.005f, c) }, 5, 4);
                s.Loft(new[] { K(sd * 0.04f, 0.11f, 0.02f, 0.014f, c), K(sd * 0.28f, 0.19f, -0.20f, 0.010f, c), K(sd * 0.58f, 0.005f, -0.62f, 0.005f, c) }, 5, 4);
            }
        }

        static void Grasshopper(LoomaSculptor s)
        {
            Color c = H(0x6AA03A), d = H(0x4A7A2A), o = H(0xC87A3A); s.skin = Skin.Chitin;
            s.Loft(new[] { K(0f, 0.19f, 0.44f, 0.030f, 0.050f, c), K(0f, 0.22f, 0.36f, 0.062f, 0.085f, c), K(0f, 0.23f, 0.20f, 0.075f, 0.090f, d), K(0f, 0.20f, 0f, 0.066f, 0.080f, c), K(0f, 0.17f, -0.35f, 0.045f, 0.050f, H(0xA8B868)), K(0f, 0.16f, -0.55f, 0.008f, c) }, 9, 3);
            s.EyesAt(V(0.046f, 0.26f, 0.39f), 0.028f, V(1f, 0.2f, 0.4f), H(0x7A4A2A));
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.035f, 0.30f, 0.18f, 0.030f, 0.012f, d), K(sd * 0.055f, 0.27f, -0.20f, 0.045f, 0.010f, H(0x8A9A4A)), K(sd * 0.030f, 0.22f, -0.68f, 0.008f, 0.004f, H(0xA8B06A)) }, 6, 3, V(0.35f * sd, 1f, 0f));
                s.Loft(new[] { K(sd * 0.02f, 0.29f, 0.43f, 0.008f, c), K(sd * 0.09f, 0.42f, 0.66f, 0.004f, d), K(sd * 0.16f, 0.44f, 0.86f, 0.002f, d) }, 4, 3);
                s.Loft(new[] { K(sd * 0.075f, 0.17f, 0.04f, 0.030f, c), K(sd * 0.125f, 0.30f, -0.18f, 0.048f, 0.040f, c), K(sd * 0.145f, 0.44f, -0.40f, 0.018f, d), K(sd * 0.155f, 0.22f, -0.48f, 0.011f, o), K(sd * 0.160f, 0.005f, -0.52f, 0.008f, o) }, 7, 3);
                for (int k = 0; k < 2; k++) s.Loft(new[] { K(sd * 0.06f, 0.16f, 0.28f - k * 0.14f, 0.015f, c), K(sd * 0.17f, 0.17f, 0.32f - k * 0.20f, 0.011f, c), K(sd * 0.18f, 0.005f, 0.34f - k * 0.24f, 0.006f, d) }, 5, 2);
            }
        }

        static void Cicada(LoomaSculptor s)
        {
            Color c = H(0x5A6E3A), d = H(0x2E3624); s.skin = Skin.Chitin; s.marks = Marks.Mottle; s.paint = (p, n, k) => { k.a = 0.6f; return k; };
            s.Ball(V(0f, 0.16f, 0.16f), V(0.20f, 0.15f, 0.19f), 0.03f, c); s.Ball(V(0f, 0.15f, 0.36f), V(0.21f, 0.115f, 0.090f), 0.02f, c); s.Cone(V(0f, 0.14f, 0f), V(0f, 0.09f, -0.45f), 0.155f, 0.05f, 0.03f, H(0x6A5A3A)); s.Flesh(0.040f); s.marks = Marks.None; s.paint = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Blob(V(sd * 0.205f, 0.18f, 0.385f), Vector3.one * 0.046f, H(0x7A3E22), null, 2);
                for (int k = 0; k < 3; k++) s.Loft(new[] { K(sd * 0.12f, 0.08f, 0.28f - k * 0.10f, 0.020f, d), K(sd * 0.24f, 0.08f, 0.30f - k * 0.14f, 0.015f, d), K(sd * 0.27f, 0.005f, 0.30f - k * 0.16f, 0.006f, d) }, 5, 2);
            }
        }

        static void Isopod(LoomaSculptor s, Color c, bool giant)
        {
            Color l = Color.Lerp(c, White, 0.3f), d = Color.Lerp(c, Black, 0.5f); s.skin = Skin.Chitin;
            for (int i = 0; i < 9; i++)
            {
                float u = i / 8f, z = Mathf.Lerp(0.36f, -0.42f, u), r = 0.27f * Mathf.Sqrt(Mathf.Max(0.18f, 1f - Mathf.Pow((u - 0.45f) / 0.62f, 2f)));
                s.Loft(new[] { K(0f, 0.07f, z + 0.062f, r * 0.86f, r * 0.62f, c), K(0f, 0.07f, z + 0.018f, r * 1.02f, r * 0.72f, i % 2 == 0 ? c : l), K(0f, 0.07f, z - 0.045f, r * 1.06f, r * 0.74f, l), K(0f, 0.07f, z - 0.060f, r * 0.8f, r * 0.5f, d) }, 12, 1);
            }
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Eye(V(sd * 0.115f, 0.125f, 0.395f), giant ? 0.040f : 0.018f, V(sd * 0.6f, 0.25f, 0.8f), giant ? H(0xE8D8A0) : Black);
                s.Loft(new[] { K(sd * 0.05f, 0.09f, 0.42f, 0.013f, c), K(sd * 0.17f, 0.12f, 0.54f, 0.010f, c), K(sd * 0.26f, 0.06f, 0.66f, 0.004f, l) }, 5, 3); s.Loft(new[] { K(sd * 0.05f, 0.06f, -0.42f, 0.016f, c), K(sd * 0.09f, 0.045f, -0.56f, 0.004f, l) }, 5, 1);
                for (int k = 0; k < 6; k++) Limb(s, 0.10f, k, sd, V(sd * 0.17f, 0.05f, 0.27f - k * 0.095f), V(sd * 0.30f, 0.055f, 0.29f - k * 0.105f), V(sd * 0.34f, 0.003f, 0.28f - k * 0.11f), 0.015f, l, c);
            }
        }

        static void Shield(LoomaSculptor s, bool limule) // triops ou limule
        {
            Color c = limule ? H(0x7A6440) : H(0x8E7E52), l = Color.Lerp(c, White, 0.25f), d = Color.Lerp(c, Black, 0.35f); s.skin = limule ? Skin.Chitin : Skin.Wet;
            s.paint = (p, n, k) => n.y > 0f ? Mix(k, d, Step(0.022f, 0.010f, Mathf.Abs(Mathf.Abs(p.x) - 0.10f)) * 0.5f) : k;
            s.Ball(V(0f, 0.07f, 0.15f), V(0.31f, 0.135f, 0.29f), 0.03f, c); s.Ball(V(0f, 0.10f, 0.11f), V(0.10f, 0.125f, 0.22f), 0.05f, l); if (limule) s.Ball(V(0f, 0.07f, -0.20f), V(0.225f, 0.095f, 0.20f), 0.016f, c);
            s.Carve(V(0f, -0.10f, 0.12f), V(0.27f, 0.14f, 0.25f), 0.03f, d); s.Flesh(0.036f); s.paint = null;
            s.wave = p => 0.05f * Mathf.Clamp01((-0.2f - p.z) * 2f);
            if (limule) s.Loft(new[] { K(0f, 0.08f, -0.36f, 0.026f, 0.020f, c), K(0f, 0.07f, -0.60f, 0.013f, d), K(0f, 0.06f, -0.86f, 0.003f, d) }, 6, 3);
            else
            {
                s.Loft(new[] { K(0f, 0.055f, 0f, 0.075f, 0.045f, l), K(0f, 0.05f, -0.28f, 0.042f, 0.034f, l), K(0f, 0.05f, -0.48f, 0.020f, l) }, 8, 4);
                for (int sd = -1; sd <= 1; sd += 2) s.Loft(new[] { K(sd * 0.012f, 0.05f, -0.47f, 0.009f, c), K(sd * 0.07f, 0.05f, -0.68f, 0.005f, c), K(sd * 0.15f, 0.05f, -0.90f, 0.002f, d) }, 4, 3);
            }
            s.wave = null;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Eye(limule ? V(sd * 0.165f, 0.175f, 0.17f) : V(sd * 0.045f, 0.195f, 0.27f), 0.022f, V(sd * 0.7f, 0.7f, 0.3f), H(0x2A2014));
                for (int k = 0; k < 4; k++) Limb(s, 0.08f, k, sd, V(sd * 0.08f, 0.05f, 0.22f - k * 0.08f), V(sd * 0.20f, 0.045f, 0.24f - k * 0.09f), V(sd * 0.25f, 0.003f, 0.23f - k * 0.10f), 0.014f, d, d);
            }
        }

        // ------------------------------------------------------------------ Papillons

        static void Butterfly(LoomaSculptor s, Color c, bool moth)
        {
            float f = moth ? 1.7f : 1f; Color d = Color.Lerp(c, Black, 0.75f); s.skin = moth ? Skin.Fur : Skin.Chitin;
            s.Loft(new[] { K(0f, 0f, 0.20f, 0.022f, d), K(0f, 0.004f, 0.10f, 0.048f * f, 0.050f * f, d), K(0f, 0f, 0f, 0.030f * f, d), K(0f, -0.004f, -0.14f, 0.036f * f, moth ? Color.Lerp(c, d, 0.4f) : d), K(0f, -0.008f, -0.32f, 0.008f, d) }, 8, 3); s.Blob(V(0f, 0.008f, 0.21f), Vector3.one * 0.034f * Mathf.Sqrt(f), d);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.skin = Skin.Chitin; s.Blob(V(sd * 0.028f, 0.014f, 0.226f), Vector3.one * 0.019f, H(0x1A1210));
                if (moth) { s.skin = Skin.Fin; s.Sheet(new[] { V(sd * 0.015f, 0.03f, 0.23f), V(sd * 0.07f, 0.05f, 0.33f), V(sd * 0.13f, 0.05f, 0.38f) }, new[] { V(sd * 0.03f, 0.03f, 0.22f), V(sd * 0.11f, 0.05f, 0.29f), V(sd * 0.14f, 0.05f, 0.37f) }, c, d, 8f, 1); }
                else { s.Loft(new[] { K(sd * 0.012f, 0.025f, 0.23f, 0.005f, d), K(sd * 0.06f, 0.09f, 0.36f, 0.004f, d), K(sd * 0.11f, 0.11f, 0.45f, 0.004f, d) }, 4, 3); s.Blob(V(sd * 0.112f, 0.111f, 0.456f), Vector3.one * 0.012f, d, null, 0); }
            }
        }

        static readonly Vector2[] ForeWing = { new Vector2(0.02f, 0.06f), new Vector2(0.25f, 0.36f), new Vector2(0.55f, 0.62f), new Vector2(0.80f, 0.70f), new Vector2(0.88f, 0.58f), new Vector2(0.82f, 0.38f), new Vector2(0.74f, 0.20f), new Vector2(0.66f, 0.06f), new Vector2(0.40f, -0.01f) };
        static readonly Vector2[] HindWing = { new Vector2(0.03f, 0.00f), new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.00f), new Vector2(0.70f, -0.16f), new Vector2(0.64f, -0.34f), new Vector2(0.48f, -0.48f), new Vector2(0.30f, -0.52f), new Vector2(0.14f, -0.38f), new Vector2(0.03f, -0.12f) };

        /// <summary>Ailes de papillon (côté +X), avant puis arrière ; deco(avant ?, u, v, couleur) peint taches et ocelles.</summary>
        static Mesh ButterflyWing(float size, Color c, Color rim, bool moth, Func<bool, float, float, Color, Color> deco)
        {
            const int sub = 3; var s = new LoomaSculptor { skin = Skin.Fin };
            for (int w = 0; w < 2; w++)
            {
                bool fore = w == 0; var o = fore ? ForeWing : HindWing; int n = (o.Length - 1) * sub + 1; var root = new Vector3[n]; var edge = new Vector3[n]; Vector3 r0 = V(0f, fore ? 0.006f : 0f, fore ? 0.03f : -0.02f);
                for (int i = 0; i < n; i++)
                {
                    int k = Mathf.Min(i / sub, o.Length - 2); Vector2 p = Vector2.Lerp(o[k], o[k + 1], i / (float)sub - k) * (fore ? 1f : 1f + 0.03f * Mathf.Sin(i * 1.6f));
                    if (moth) p = new Vector2(p.x * 0.95f, p.y * (fore ? 0.72f : 0.8f));
                    root[i] = r0; edge[i] = V(p.x, r0.y, p.y);
                }
                s.Sheet(root, edge, c, rim, 8f, 8, 0f, (u, v) => { Color k = Color.Lerp(Color.Lerp(c, Black, 0.25f * Step(0.35f, 0f, v)), rim, Step(0.80f, 0.90f, v)); return deco != null ? deco(fore, u, v, k) : k; });
            }
            return s.ToMesh("AN_ButterflyWing", size);
        }
        static float Spot(float u, float v, float u0, float v0, float r) { float a = (u - u0) * 1.3f, b = v - v0; return Step(r + 0.03f, r - 0.03f, Mathf.Sqrt(a * a + b * b)); }

        static bool ButterflyFor(string look, LoomaSculptor s, float size, out Mesh wing)
        {
            Color c, e, k0 = H(0x201A1C), white = White; bool moth = false; Func<bool, float, float, Color, Color> d = null;
            switch (look)
            {
                case "peacock":
                    c = H(0xB8341E); e = H(0x3A2A24);
                    d = (f, u, v, k) => { float a = f ? 0.36f : 0.52f; k = Color.Lerp(k, H(0xF0D890), Spot(u, v, a, 0.70f, 0.18f)); k = Color.Lerp(k, k0, Spot(u, v, a, 0.70f, 0.13f)); return Color.Lerp(k, H(0x4A78E0), Spot(u, v, a, 0.70f, 0.075f)); }; break;
                case "brimstone": case "butterfly": c = H(0xF4E04A); e = H(0xF0D83A); d = (f, u, v, k) => Color.Lerp(k, H(0xE8822A), Spot(u, v, 0.5f, 0.55f, 0.05f)); break;
                case "cabbage_white": c = H(0xF6F5EC); e = H(0xEFEDE0); d = (f, u, v, k) => f ? Color.Lerp(k, k0, Mathf.Max(Step(0.72f, 0.9f, v) * Step(0.25f, 0.35f, u) * Step(0.62f, 0.5f, u), Spot(u, v, 0.72f, 0.62f, 0.07f))) : k; break;
                case "blue_butterfly": c = H(0x5A92F0); e = H(0x2A3050); d = (f, u, v, k) => v > 0.95f ? white : k; break;
                case "alcon_blue": c = H(0x5A7ADC); e = H(0x2A3050); d = (f, u, v, k) => v > 0.95f ? white : k; break;
                case "blue_morpho": c = H(0x1E6AF4); e = H(0x14141C); d = (f, u, v, k) => Color.Lerp(k, white, Step(0.90f, 0.93f, v) * Step(0.99f, 0.96f, v) * Step(0.35f, 0.25f, Mathf.Abs(Mathf.Repeat(u * 7f, 1f) - 0.5f))); break;
                case "heliconius": c = k0; e = H(0x18141A); d = (f, u, v, k) => f ? Color.Lerp(k, H(0xE0281E), Step(0.48f, 0.54f, v) * Step(0.82f, 0.76f, v)) : Color.Lerp(k, H(0xF4D83A), Step(0.07f, 0.04f, Mathf.Abs(u - 0.28f)) * Step(0.75f, 0.65f, v)); break;
                case "glasswing": c = H(0xDCE8EA); e = H(0x6A4030); d = (f, u, v, k) => f && u < 0.4f ? Color.Lerp(k, white, Step(0.06f, 0.03f, Mathf.Abs(v - 0.72f))) : k; break;
                case "apollo":
                    c = H(0xF4F2EA); e = H(0xC8CCC8);
                    d = (f, u, v, k) => { if (f) return Color.Lerp(k, k0, Spot(u, v, 0.30f, 0.45f, 0.09f) + Spot(u, v, 0.30f, 0.72f, 0.07f) + Spot(u, v, 0.62f, 0.62f, 0.07f)); float R(float r) => Spot(u, v, 0.35f, 0.60f, r) + Spot(u, v, 0.62f, 0.62f, r); return Color.Lerp(Color.Lerp(Color.Lerp(k, k0, R(0.125f)), H(0xD8281E), R(0.095f)), white, R(0.035f)); }; break;
                case "moth": moth = true; c = H(0xA08E70); e = H(0x6E5E46); d = (f, u, v, k) => Color.Lerp(Color.Lerp(k, H(0x5A4A36), Step(0.3f, 0.9f, Mathf.Sin(v * 26f + Mathf.Sin(u * 14f) * 1.4f)) * 0.55f), H(0x2A2018), Spot(u, v, 0.45f, 0.55f, 0.06f)); break;
                case "hawk_moth": moth = true; c = H(0x8A7A74); e = H(0x5A4E4C); d = (f, u, v, k) => f ? Color.Lerp(k, H(0x4A3E3C), Step(0.2f, 0.8f, Mathf.Sin(v * 22f + u * 9f)) * 0.55f) : Color.Lerp(k, H(0xE07A8A), Step(0.85f, 0.5f, v) * 0.85f); break;
                default: wing = null; return false;
            }
            Butterfly(s, c, moth); wing = ButterflyWing(size, c, e, moth, d);
            return true;
        }

        // ------------------------------------------------------------------ Escargot

        static void Snail(LoomaSculptor s, Color c)
        {
            s.skin = Skin.Wet; s.Ball(V(0f, 0.055f, 0.02f), V(0.105f, 0.055f, 0.40f), 0.05f, c); s.Cone(V(0f, 0.07f, 0.24f), V(0f, 0.155f, 0.40f), 0.075f, 0.060f, 0.06f, c); s.Flesh(0.034f);
            s.wave = p => 0.02f * Mathf.Clamp01((p.y - 0.15f) * 4f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Loft(new[] { K(sd * 0.032f, 0.19f, 0.41f, 0.016f, c), K(sd * 0.065f, 0.30f, 0.47f, 0.010f, c), K(sd * 0.080f, 0.355f, 0.49f, 0.012f, c) }, 6, 3); s.Blob(V(sd * 0.081f, 0.362f, 0.492f), Vector3.one * 0.018f, H(0x1E1814));
                s.Loft(new[] { K(sd * 0.022f, 0.125f, 0.44f, 0.010f, c), K(sd * 0.040f, 0.090f, 0.50f, 0.006f, c) }, 5, 1);
            }
            s.wave = null;
        }

        /// <summary>Coquille d'escargot, centre à l'origine, enroulée dans le plan YZ.</summary>
        static void SnailShell(LoomaSculptor s, Color a, Color b)
        {
            const int n = 56; var k = new LoomaSculptor.Knot[n]; s.skin = Skin.Horn;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), an = -0.4f - u * Mathf.PI * 2f * 2.6f, r = 0.155f * Mathf.Pow(1f - u, 0.85f) + 0.004f, t = (0.108f * Mathf.Pow(1f - u, 0.72f) + 0.012f) * Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(Mathf.Clamp01(u * 11f))); // ouverture arrondie
                k[i] = new LoomaSculptor.Knot(V(0.09f * u, -Mathf.Sin(an) * r * 0.95f, Mathf.Cos(an) * r), t * 1.05f, t, i % 4 == 0 ? Color.Lerp(a, b, 0.75f) : a);
            }
            s.paint = (p, nn, c) => Mix(c, b, Step(0.035f, 0.020f, Mathf.Abs(Mathf.Abs(p.x) - 0.045f)) * 0.7f);
            s.Loft(k, 10, 1); s.paint = null;
        }
    }
}
