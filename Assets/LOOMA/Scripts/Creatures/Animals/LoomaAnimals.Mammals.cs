using System;
using UnityEngine;

namespace Looma
{
    public static partial class LoomaAnimals
    {
        enum Ear { None, Round, Point, Long, Leaf, Tuft }
        enum Foot { Paw, Hoof, Web }
        enum Horn { None, Antlers, Reindeer, Ibex, Chamois, Musk }

        /// <summary>
        /// Mammifère à quatre pattes, réglé par quelques mesures. Unité : longueur du corps, épaule à hanche ≈ len, sol à y = 0.
        /// Les volumes (cage thoracique, épaules, cuisses, joues, museau) sont fondus pour une silhouette d'un seul tenant.
        /// </summary>
        class Beast
        {
            public float len = 0.5f, leg = 0.3f, deep = 0.27f, wide = 0.21f, chest = 1f, rump = 1f, arch = 0f, belly = 0f;
            public float neck = 0.16f, neckUp = 40f, neckR = 0.09f;
            public float head = 0.105f, headLong = 1.1f, muzzle = 0.12f, muzzleR = 0.055f, muzzleWide = 1f, muzzleDrop = 0.03f, cheek = 1f, nod = 0f;
            public Ear ear = Ear.Round; public float earSize = 0.07f, earOut = 35f;
            public float eye = 0.024f; public Vector3 eyeDir = new Vector3(0.75f, 0.42f, 0.62f); public Color iris = H(0x2A170C);
            public Color nose = H(0x1E1614); public float noseR = 0.02f;
            public float legR = 0.042f, footR = 0.045f, thigh = 1f; public Foot foot = Foot.Paw; public float hock = 0.05f;
            public float tail = 0.3f, tailR = 0.03f, tailTip = 0.012f, tailUp = -25f, tailCurl = 0.1f, tailFlat = 1f; public Color? tailEnd;
            public Color back = H(0x8A6A48), side = H(0x8A6A48), under = H(0xD8C6A6), legs = H(0x6B5138), face = H(0x8A6A48), muzzleC = H(0xB59A78), earIn = H(0xC79A86);
            public Skin skin = Skin.Fur; public Marks marks = Marks.None; public float mark = 0f;
            public Horn horn = Horn.None; public Color hornC = H(0x6E5A42);
            public Func<Vector3, Vector3, Color, Color> paint;      // après la couleur de base (masque, rayures, dossard…)
            public Action<LoomaSculptor, Beast> extra;              // pièces propres à l'espèce
            public float cell = 0.031f, scale = 1f;
            public bool swim;                                       // nage : corps à demi immergé
            // calculés
            public float spine; public Vector3 headAt, muzzleAt;
        }

        static void Build(LoomaSculptor s, Beast b)
        {
            float z1 = b.len * 0.5f, z0 = -z1;
            float cy = b.leg + b.deep * 0.36f;                      // axe du corps
            b.spine = cy + b.deep * 0.5f;
            Color top = b.back, mid = b.side;
            float dip = b.belly;

            // tronc
            s.Ball(new Vector3(0f, cy, z1 * 0.55f), new Vector3(b.wide * 0.5f * b.chest, b.deep * 0.53f * b.chest, b.len * 0.40f), 0.08f, mid, 6f);
            s.Ball(new Vector3(0f, cy + b.arch * 0.6f - dip * 0.1f, z0 * 0.12f), new Vector3(b.wide * (0.46f + dip), b.deep * (0.47f + dip * 0.6f), b.len * 0.46f), 0.10f, mid);
            s.Ball(new Vector3(0f, cy + 0.01f, z0 * 0.78f), new Vector3(b.wide * 0.47f * b.rump, b.deep * 0.47f * b.rump, b.len * 0.30f), 0.09f, mid, -8f);
            // épaules et cuisses
            s.Ball(new Vector3(b.wide * 0.36f * b.chest, cy - b.deep * 0.08f, z1 * 0.82f), new Vector3(b.legR * 1.35f, b.deep * 0.36f, b.legR * 2.1f), 0.06f, mid, -14f);
            s.Ball(new Vector3(b.wide * 0.34f * b.rump, cy - b.deep * 0.16f, z0 * 0.80f), new Vector3(b.legR * 1.5f * b.thigh, b.deep * 0.42f * b.thigh, b.legR * 2.5f * b.thigh), 0.06f, mid, 16f);
            // cou et tête
            float na = b.neckUp * Mathf.Deg2Rad;
            Vector3 n0 = new Vector3(0f, cy + b.deep * 0.12f, z1 * 0.80f);
            Vector3 n1 = n0 + new Vector3(0f, Mathf.Sin(na), Mathf.Cos(na)) * (b.neck + b.head * 0.6f);
            s.Cone(n0, n1, b.neckR * 1.35f, b.neckR, 0.09f, mid);
            Vector3 hd = n1 + new Vector3(0f, b.head * 0.25f, b.head * 0.35f);
            b.headAt = hd;
            Quaternion nq = Quaternion.Euler(b.nod, 0f, 0f);
            s.Ball(hd, new Vector3(b.head * 0.92f, b.head * 0.95f, b.head * b.headLong), 0.05f, b.face, b.nod);
            s.Ball(hd + nq * new Vector3(b.head * 0.42f * b.cheek, -b.head * 0.30f, b.head * 0.20f), Vector3.one * (b.head * 0.55f * b.cheek), 0.05f, b.face);
            Vector3 m0 = hd + nq * new Vector3(0f, -b.head * 0.22f, b.head * 0.55f);
            Vector3 m1 = hd + nq * new Vector3(0f, -b.head * 0.22f - b.muzzleDrop, b.head * b.headLong * 0.85f + b.muzzle);
            b.muzzleAt = m1;
            s.Cone(m0, m1, b.muzzleR * 1.35f, b.muzzleR, 0.045f, b.muzzleC, b.muzzleWide);
            s.Cone(m0 + nq * new Vector3(0f, -b.muzzleR * 0.75f, 0f), m1 + nq * new Vector3(0f, -b.muzzleR * 0.72f, -b.muzzleR * 0.7f), b.muzzleR * 0.75f, b.muzzleR * 0.5f, 0.008f, b.muzzleC, b.muzzleWide); // mâchoire
            // arcade au-dessus des yeux
            s.Ball(hd + nq * new Vector3(b.head * 0.46f, b.head * 0.42f, b.head * 0.55f), Vector3.one * (b.head * 0.26f), 0.05f, b.face);

            Vector3 eyeAt = s.Surface(hd + nq * new Vector3(0f, 0f, b.head * 0.25f), nq * b.eyeDir), noseAt = s.Surface(m1, nq * new Vector3(0f, 0.55f, 1f));
            Vector3 earFrom = hd + nq * new Vector3(0f, 0f, -b.head * 0.25f);
            float eo = b.earOut * Mathf.Deg2Rad;
            Vector3 earDir = nq * new Vector3(Mathf.Sin(eo), Mathf.Cos(eo), -0.1f), earAt = s.Surface(earFrom, earDir);
            Vector3 hornAt = s.Surface(hd, nq * new Vector3(0.38f, 1f, 0.1f));

            Color Coat(Vector3 p, Vector3 n, Color c)
            {
                bool body = p.z < n1.z - b.head * 0.4f;
                float up = Mathf.InverseLerp(-0.75f, 0.1f, n.y);
                if (body)
                {
                    c = Color.Lerp(c, top, Mathf.InverseLerp(0.25f, 0.95f, n.y) * 0.9f);
                    c = Color.Lerp(b.under, c, Mathf.SmoothStep(0f, 1f, up));
                }
                else c = Color.Lerp(Color.Lerp(c, b.under, 0.75f), c, Mathf.SmoothStep(0f, 1f, up));
                c.a = b.mark * Mathf.Clamp01(up + 0.2f);
                return b.paint != null ? b.paint(p, n, c) : c;
            }
            s.skin = b.skin; s.marks = b.marks; s.paint = Coat;
            s.wave = null;
            s.Flesh(b.cell);

            // pattes
            s.paint = b.paint;
            float hipF = cy, hipB = cy;
            float lx = b.wide * 0.33f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float r = b.legR, f = b.footR, L = b.leg;
                float phF = sd < 0 ? 0f : 0.5f, phB = sd < 0 ? 0.5f : 0f;
                float zf = z1 * 0.80f, zb = z0 * 0.86f;
                Color up = b.side, low = b.legs;
                up.a = low.a = b.mark * 0.8f;
                s.Leg(hipF, phF);
                s.Loft(new[] {
                    LoomaSculptor.K(sd * lx * 0.9f, cy - 0.02f, zf - r * 0.3f, r * 1.05f, r * 1.4f, up),
                    LoomaSculptor.K(sd * lx * 1.05f, L * 0.72f, zf - r * 0.6f, r * 0.95f, r * 1.15f, up),
                    LoomaSculptor.K(sd * lx * 1.06f, L * 0.40f, zf + r * 0.1f, r * 0.72f, r * 0.78f, Color.Lerp(up, low, 0.7f)),
                    LoomaSculptor.K(sd * lx * 1.05f, f * 1.1f, zf - r * 0.05f, r * 0.60f, r * 0.62f, low),
                    LoomaSculptor.K(sd * lx * 1.05f, f * 0.45f, zf + r * 0.35f, r * 0.68f, r * 0.7f, low) }, 8, 2);
                Feet(s, b, new Vector3(sd * lx * 1.05f, 0f, zf + f * 0.45f), f, low);
                s.Leg(hipB, phB);
                s.Loft(new[] {
                    LoomaSculptor.K(sd * lx * 0.9f, cy - 0.02f, zb + r * 0.4f, r * 1.1f, r * 1.8f * b.thigh, up),
                    LoomaSculptor.K(sd * lx * 1.08f, L * 0.72f, zb + r * 0.9f, r * 1.05f, r * 1.5f * b.thigh, up),
                    LoomaSculptor.K(sd * lx * 1.06f, L * 0.42f, zb - b.hock, r * 0.66f, r * 0.85f, Color.Lerp(up, low, 0.7f)),
                    LoomaSculptor.K(sd * lx * 1.05f, f * 1.1f, zb - b.hock * 0.55f, r * 0.58f, r * 0.62f, low),
                    LoomaSculptor.K(sd * lx * 1.05f, f * 0.45f, zb - b.hock * 0.2f, r * 0.68f, r * 0.75f, low) }, 8, 2);
                Feet(s, b, new Vector3(sd * lx * 1.05f, 0f, zb - b.hock * 0.2f + f * 0.4f), f, low);
            }
            s.NoLeg();

            // queue
            if (b.tail > 0f)
            {
                float ta = b.tailUp * Mathf.Deg2Rad;
                Vector3 t0 = new Vector3(0f, cy + b.deep * 0.26f * b.rump, z0 * 0.78f - b.len * 0.22f), dir = new Vector3(0f, Mathf.Sin(ta), -Mathf.Cos(ta));
                Vector3 curl = new Vector3(0f, b.tailCurl, 0f);
                Color te = b.tailEnd ?? b.back, tm = Color.Lerp(b.back, te, 0.25f);
                te.a = tm.a = b.mark;
                float tl = b.tail;
                s.wave = p => 0.35f * Mathf.Pow(Mathf.Clamp01((t0.z - p.z + (p.y - t0.y) * 0.4f) / tl), 2f);
                float w = b.tailR, wf = b.tailFlat;
                s.Loft(new[] {
                    new LoomaSculptor.Knot(t0 - dir * 0.04f, w * 0.8f * Mathf.Min(1.4f, wf), w * 0.8f, b.back),
                    new LoomaSculptor.Knot(t0 + dir * tl * 0.3f + curl * 0.1f, w * wf, w, tm),
                    new LoomaSculptor.Knot(t0 + dir * tl * 0.7f + curl * 0.5f, Mathf.Lerp(w, b.tailTip, 0.22f) * wf, Mathf.Lerp(w, b.tailTip, 0.22f), Color.Lerp(tm, te, 0.6f)),
                    new LoomaSculptor.Knot(t0 + dir * tl + curl, b.tailTip * wf, b.tailTip, te),
                    new LoomaSculptor.Knot(t0 + dir * (tl + b.tailTip * 0.9f) + curl, b.tailTip * wf * 0.35f, b.tailTip * 0.35f, te) }, 9, 4);
                s.wave = null;
            }

            // oreilles
            for (int sd = -1; sd <= 1; sd += 2) EarPiece(s, b, Mir(earAt, sd), Mir(earDir, sd), sd);
            s.marks = Marks.None;
            // truffe, bouche, yeux
            s.paint = null;
            if (b.noseR > 0f)
            {
                s.skin = Skin.Wet;
                s.Blob(noseAt - nq * new Vector3(0f, 0f, b.noseR * 0.35f), new Vector3(b.noseR * 1.25f, b.noseR * 0.85f, b.noseR * 0.8f), b.nose);
            }
            s.EyesAt(eyeAt - (nq * b.eyeDir).normalized * (b.eye * 0.35f), b.eye, (nq * b.eyeDir + new Vector3(0f, -0.1f, 0.25f)), b.iris);
            HornPiece(s, b, hornAt);
            s.skin = b.skin; s.marks = b.marks;
            b.extra?.Invoke(s, b);
        }

        static Vector3 Mir(Vector3 v, int sd) => new Vector3(v.x * sd, v.y, v.z);

        static void Feet(LoomaSculptor s, Beast b, Vector3 at, float f, Color c)
        {
            if (b.foot == Foot.Hoof)
            {
                var sk = s.skin; var pt = s.paint; s.skin = Skin.Horn; s.paint = null;
                for (int k = -1; k <= 1; k += 2)
                    s.Loft(new[] { LoomaSculptor.K(at.x + k * f * 0.27f, f * 0.95f, at.z - f * 0.25f, f * 0.30f, f * 0.42f, H(0x2B221C)), LoomaSculptor.K(at.x + k * f * 0.32f, 0.004f, at.z + f * 0.15f, f * 0.36f, f * 0.62f, H(0x1C1613)) }, 6, 1);
                s.skin = sk; s.paint = pt;
                return;
            }
            float w = b.foot == Foot.Web ? 1.35f : 1f;
            s.Blob(new Vector3(at.x, f * 0.42f, at.z), new Vector3(f * 0.85f * w, f * 0.45f, f * 1.05f), c);
            for (int k = -1; k <= 1; k++)
                s.Blob(new Vector3(at.x + k * f * 0.50f * w, f * 0.32f, at.z + f * (0.95f - 0.15f * k * k)), new Vector3(f * 0.31f, f * 0.33f, f * 0.42f), c, null, 0);
        }

        static void EarPiece(LoomaSculptor s, Beast b, Vector3 at, Vector3 dir, int sd)
        {
            if (b.ear == Ear.None) return;
            float e = b.earSize;
            float tall = b.ear == Ear.Long ? 3.2f : b.ear == Ear.Leaf ? 1.9f : b.ear == Ear.Round ? 1.0f : 1.5f;
            float wide = b.ear == Ear.Long ? 0.62f : b.ear == Ear.Leaf ? 0.62f : b.ear == Ear.Round ? 0.95f : 0.8f;
            float tip = b.ear == Ear.Round ? 0.55f : b.ear == Ear.Leaf ? 0.3f : b.ear == Ear.Long ? 0.42f : 0.06f;
            dir = dir.normalized;
            Vector3 front = new Vector3(sd * 0.45f, 0f, 1f).normalized; front = (front - dir * Vector3.Dot(front, dir)).normalized;
            Vector3 side = Vector3.Cross(dir, front).normalized;
            Color outer = b.back, inner = b.earIn;
            const int n = 7;
            // pavillon en cuillère : dos arrondi, creux clair
            for (int face = 0; face < 2; face++)
            {
                var root = new Vector3[n]; var edge = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float v = i / (float)(n - 1);
                    float w = e * wide * 0.5f * (v < 0.55f ? Mathf.Lerp(0.62f, 1f, Mathf.Sin(v / 0.55f * Mathf.PI * 0.5f)) : Mathf.Lerp(1f, tip, Mathf.Pow((v - 0.55f) / 0.45f, b.ear == Ear.Round ? 2.4f : 1.5f)));
                    if (i == n - 1) w *= 0.35f;
                    Vector3 c = at - dir * (e * 0.12f) + dir * (e * tall * v) - front * (e * 0.12f * v * v);
                    root[i] = c - side * w; edge[i] = c + side * w;
                }
                float cup = (face == 0 ? -0.26f : -0.17f) * e;
                Cup(s, root, edge, front, cup, face == 0 ? outer : inner, face == 0);
            }
        }

        /// <summary>Surface creusée à une seule face, entre deux bords (oreille).</summary>
        static void Cup(LoomaSculptor s, Vector3[] a, Vector3[] b, Vector3 front, float depth, Color c, bool back)
        {
            var k = new LoomaSculptor.Knot[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                Vector3 mid = (a[i] + b[i]) * 0.5f;
                float w = (a[i] - b[i]).magnitude * 0.5f, v = i / (float)(a.Length - 1);
                float d = Mathf.Abs(depth) * Mathf.Sin(Mathf.Clamp01(v * 0.9f + 0.1f) * Mathf.PI) * 0.5f + 0.002f;
                Color cc = back ? c : Color.Lerp(c, Color.black, 0.25f * (1f - v));
                k[i] = new LoomaSculptor.Knot(mid + front * (back ? -d * 0.5f : d * 0.55f), back ? w : w * 0.74f, back ? d : d * 0.7f, cc);
            }
            s.Loft(k, 8, 1, (a[2] - b[2]).normalized);
        }

        static void HornPiece(LoomaSculptor s, Beast b, Vector3 at)
        {
            if (b.horn == Horn.None) return;
            s.skin = Skin.Horn;
            Color c = b.hornC, t = Color.Lerp(b.hornC, H(0xE8DCC0), 0.6f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 P(float x, float y, float z) => new Vector3((at.x + x) * sd, at.y + y - 0.01f, at.z + z);
                LoomaSculptor.Knot N(float x, float y, float z, float r, Color k) => new LoomaSculptor.Knot(P(x, y, z), r, r, k);
                switch (b.horn)
                {
                    case Horn.Antlers:
                    case Horn.Reindeer:
                    {
                        bool rd = b.horn == Horn.Reindeer;
                        float h = rd ? 0.42f : 0.40f, o = rd ? 0.14f : 0.16f;
                        s.Loft(new[] { N(0f, 0f, 0f, 0.017f, c), N(o * 0.55f, h * 0.25f, rd ? -0.10f : -0.05f, 0.014f, c), N(o * 1.15f, h * 0.62f, rd ? -0.14f : -0.07f, 0.012f, c), N(o * 0.95f, h, rd ? 0.02f : -0.02f, 0.004f, t) }, 6, 4);
                        s.Loft(new[] { N(0.008f, 0.015f, 0f, 0.011f, c), N(0.03f, 0.05f, 0.09f, 0.008f, c), N(0.03f, 0.12f, 0.14f, 0.003f, t) }, 5, 3);
                        s.Loft(new[] { N(o * 0.60f, h * 0.28f, rd ? -0.105f : -0.052f, 0.011f, c), N(o * 0.8f, h * 0.36f, 0.05f, 0.008f, c), N(o * 0.85f, h * 0.52f, 0.10f, 0.003f, t) }, 5, 3);
                        s.Loft(new[] { N(o * 1.14f, h * 0.62f, rd ? -0.14f : -0.07f, 0.010f, c), N(o * 1.5f, h * 0.80f, -0.04f, 0.007f, c), N(o * 1.5f, h * 0.98f, 0f, 0.003f, t) }, 5, 3);
                        s.Loft(new[] { N(o * 1.12f, h * 0.70f, rd ? -0.13f : -0.068f, 0.010f, c), N(o * 1.1f, h * 0.88f, -0.13f, 0.007f, c), N(o * 1.15f, h * 1.05f, -0.15f, 0.003f, t) }, 5, 3);
                        break;
                    }
                    case Horn.Ibex:
                    {
                        // grandes cornes en arc, à bourrelets
                        var k = new LoomaSculptor.Knot[15];
                        for (int i = 0; i < k.Length; i++)
                        {
                            float u = i / 14f, an = u * 125f * Mathf.Deg2Rad, R = 0.24f;
                            float r = Mathf.Lerp(0.030f, 0.007f, u) * (i % 2 == 0 ? 1.12f : 0.92f);
                            k[i] = new LoomaSculptor.Knot(P(0.02f + 0.09f * u, R * Mathf.Sin(an) * 1.15f, -R * (1f - Mathf.Cos(an))), r * 0.75f, r, Color.Lerp(c, H(0x3C322A), u * 0.6f));
                        }
                        s.Loft(k, 7, 1);
                        break;
                    }
                    case Horn.Chamois:
                        s.Loft(new[] { N(-0.01f, 0f, 0f, 0.013f, c), N(0.005f, 0.09f, 0.005f, 0.010f, c), N(0.012f, 0.145f, -0.02f, 0.007f, c), N(0.014f, 0.125f, -0.06f, 0.002f, c) }, 6, 4);
                        break;
                    case Horn.Musk:
                        s.Loft(new[] { N(-at.x + 0.012f, 0.03f, 0.0f, 0.036f, H(0xB9A88A)), N(0.045f, 0.0f, 0.0f, 0.034f, H(0xA5937A)), N(0.085f, -0.10f, 0.03f, 0.022f, c), N(0.12f, -0.10f, 0.09f, 0.012f, H(0x2E2722)), N(0.13f, -0.04f, 0.12f, 0.003f, H(0x2E2722)) }, 7, 4);
                        break;
                }
            }
        }
    }
}
