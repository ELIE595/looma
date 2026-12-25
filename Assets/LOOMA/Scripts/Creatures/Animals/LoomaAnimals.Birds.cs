using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    public static partial class LoomaAnimals
    {
        enum Bill { Fine, Cone, Dagger, Long, Curved, Hook, Duck, Spoon, Toucan, Flamingo, Parrot, Chicken }
        enum TailShape { Square, Fork, Long, Fan, Short }

        /// <summary>Oiseau : corps, tête et ailes repliées sculptés d'un seul tenant, bec, pattes et plumes en pièces fines.</summary>
        class Fowl
        {
            public float body = 0.30f, plump = 1f, tilt = 28f;                  // demi-longueur du corps, rondeur, redressement
            public float head = 0.135f, neck = 0.0f, neckR = 0.05f, neckS = 0f; // neckS = courbe en S
            public Bill bill = Bill.Fine; public float billLen = 0.13f, billR = 0.028f; public Color billC = H(0x2A2622); public Color? billTip;
            public float leg = 0.17f, legR = 0.012f; public Color legC = H(0x5A4636); public bool web; public bool noLegs;
            public TailShape tail = TailShape.Square; public float tailLen = 0.26f; public Color? tailC, tailTipC;
            public Color back = H(0x7A6248), under = H(0xE6DCC6), headC = H(0x7A6248), wing = H(0x6A543E), tip = H(0x2E2620), bar = H(0xCDBB98); public float bars = 0f;
            public Color? cheek, cap, throat, breast;
            public float eye = 0.026f; public Color iris = H(0x1A100A); public Vector3 eyeDir = new Vector3(0.86f, 0.18f, 0.48f);
            public float crest = 0f; public Color crestC = H(0x222222);
            public Marks marks = Marks.None; public float mark = 0f;
            public bool owl; public Color disc = H(0xE9DDC4); public float tufts = 0f;
            public float span = 0.72f, chord = 0.30f, fingers = 0f, sweep = 0.05f;  // ailes ouvertes
            public Func<Vector3, Vector3, Color, Color> paint;
            public Action<LoomaSculptor, Fowl> extra;
            public float cell = 0.031f, scale = 1f;
            public bool swim, perch, trousers, bends; public float crestUp = 0.5f;                                               // flotte ; posé droit sur un bout de branche
            public Vector3 headAt, chestAt, tailAt, eyePos; public float shoulderY, shoulderZ;
        }

        static void Build(LoomaSculptor s, Fowl b)
        {
            float R = b.body, th = R * 0.62f * b.plump;
            float a = b.tilt * Mathf.Deg2Rad;
            Vector3 ax = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));                  // de la queue vers la poitrine
            Vector3 nrm = new Vector3(0f, ax.z, -ax.y);
            float legL = b.noLegs || b.swim ? 0f : b.leg;
            Vector3 c = new Vector3(0f, legL + th * 0.92f + Mathf.Sin(a) * R * 0.30f, 0f);
            b.chestAt = c + ax * R * 0.35f;
            Color breast = b.breast ?? b.under;
            s.Ball(c + ax * R * 0.18f - nrm * th * 0.06f, new Vector3(th * 0.92f, th * 0.98f, R * 0.78f), 0.06f, b.back, -b.tilt);
            s.Cone(c - ax * R * 0.1f, c - ax * R * 0.98f + nrm * th * 0.12f, th * 0.72f, th * 0.22f, 0.08f, b.back);
            b.tailAt = c - ax * R * 0.92f + nrm * th * 0.16f;
            // cou
            LoomaSculptor.Knot[] neckLine = null;
            Vector3 n0 = c + ax * R * 0.62f + nrm * th * 0.22f, h;
            if (b.neck > 0.02f)
            {
                float L = b.neck; float S = b.neckS;
                Vector3 p1 = n0 + new Vector3(0f, L * 0.30f, L * 0.22f * (1f + S)), p2 = n0 + new Vector3(0f, L * 0.65f, L * (0.16f - 0.35f * S)), p3 = n0 + new Vector3(0f, L, L * 0.18f);
                s.Cone(n0 - ax * R * 0.12f, Vector3.Lerp(n0, p1, 0.5f), th * 0.55f, b.neckR * 1.3f, 0.07f, b.headC);
                neckLine = new[] { new LoomaSculptor.Knot(n0 - ax * R * 0.15f, b.neckR * 1.5f, b.neckR * 1.7f, b.headC), new LoomaSculptor.Knot(p1, b.neckR * 1.2f, b.neckR * 1.3f, b.headC),
                    new LoomaSculptor.Knot(p2, b.neckR, b.neckR, b.headC), new LoomaSculptor.Knot(p3, b.neckR * 0.95f, b.neckR * 0.95f, b.headC), new LoomaSculptor.Knot(p3 + new Vector3(0f, b.head * 0.4f, b.head * 0.25f), b.neckR * 0.9f, b.neckR * 0.9f, b.headC) };
                h = p3 + new Vector3(0f, b.head * 0.35f, b.head * 0.25f);
            }
            else
            {
                h = n0 + new Vector3(0f, b.head * 0.78f, b.head * 0.30f);
                s.Cone(n0 - ax * R * 0.2f, h, th * 0.68f, b.head * 0.85f, 0.07f, b.headC);
            }
            b.headAt = h;
            float hr = b.head;
            s.Ball(h, b.owl ? new Vector3(hr * 1.12f, hr * 0.98f, hr * 0.92f) : new Vector3(hr * 0.88f, hr * 0.90f, hr), b.neck > 0.02f ? 0.03f : 0.05f, b.headC);
            // ailes repliées : deux volumes plats qui enveloppent le dos
            Vector3 wc = c + nrm * th * 0.22f - ax * R * 0.10f;
            if (b.span > 0f)
            {
                s.Ball(wc + new Vector3(th * 0.66f, 0f, 0f), new Vector3(th * 0.34f, th * 0.70f, R * 0.74f), 0.014f, Region(b.wing, 1f), -b.tilt, -10f);
                s.Cone(wc + new Vector3(th * 0.66f, 0f, 0f) - ax * R * 0.35f, wc + new Vector3(th * 0.30f, 0f, 0f) - ax * R * 1.12f + nrm * th * 0.05f, th * 0.34f, th * 0.08f, 0.02f, Region(b.tip, 1f));
            }
            b.shoulderY = wc.y + nrm.y * th * 0.35f; b.shoulderZ = wc.z + ax.z * R * 0.35f;
            Vector3 billAt = s.Surface(h, new Vector3(0f, b.owl ? -0.10f : -0.08f, 1f));
            Vector3 eyeAt = s.Surface(h + new Vector3(0f, hr * 0.05f, hr * 0.12f), b.eyeDir);

            b.eyePos = eyeAt;

            Color Coat(Vector3 p, Vector3 n, Color k)
            {
                float lx = Vector3.Dot(p - c, ax), ln = Vector3.Dot(p - c, nrm);
                Vector3 hp = (p - h) / hr;
                bool onHead = hp.sqrMagnitude < 1.9f && (b.neck > 0.02f || p.y > h.y - hr * 1.1f);
                float onWing = onHead ? 0f : Step(0.25f, 0.75f, k.a);
                float mk = b.mark;
                if (!onHead && onWing < 1f)
                {
                    float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.10f, 0.28f, ln / th));
                    float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, lx / R));
                    Color belly = Color.Lerp(b.under, breast, front);
                    if (p.y > c.y + th * 0.9f && b.neck > 0.02f) up = 1f;
                    k = Color.Lerp(belly, p.y > c.y + th && b.neck > 0.02f ? b.headC : b.back, up);
                    if (b.neck <= 0.02f && front > 0f && up > 0f) k = Color.Lerp(k, b.headC, front * up * 0.8f);
                }
                if (onWing > 0f)
                {
                    Color under0 = k;
                    float w = Mathf.InverseLerp(R * 0.55f, -R * 0.95f, lx);
                    k = Color.Lerp(b.wing, b.tip, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.95f, w)));
                    if (b.bars > 0f && (Mathf.Abs(w - 0.42f) < 0.05f || Mathf.Abs(w - 0.6f) < 0.04f)) k = Color.Lerp(k, b.bar, b.bars);
                    k = Color.Lerp(under0, k, onWing);
                }
                if (onHead)
                {
                    if (b.throat.HasValue) k = Color.Lerp(k, b.throat.Value, Step(-0.12f, -0.36f, hp.y) * Step(-0.5f, -0.2f, hp.z));
                    if (b.cheek.HasValue) k = Color.Lerp(k, b.cheek.Value, Step(0.25f, 0.5f, Mathf.Abs(hp.x)) * Step(0.22f, 0.0f, hp.y) * Step(-0.8f, -0.5f, hp.y));
                    if (b.cap.HasValue) k = Color.Lerp(k, b.cap.Value, Step(0.24f, 0.44f, hp.y));
                    if (b.owl && hp.z > 0.18f)
                    {
                        // disque facial : deux ronds clairs cernés de foncé
                        float dx = Mathf.Abs(hp.x) - 0.42f, dy = hp.y - 0.05f, rr = Mathf.Sqrt(dx * dx + dy * dy);
                        k = rr < 0.52f ? Color.Lerp(b.disc, b.headC, Mathf.InverseLerp(0.20f, 0f, rr) * 0.5f) : rr < 0.66f ? Color.Lerp(b.headC, Color.black, 0.45f) : k;
                        mk *= rr < 0.6f ? 0f : 1f;
                    }
                }
                k.a = mk;
                return b.paint != null ? b.paint(p, n, k) : k;
            }
            s.skin = Skin.Feather; s.marks = b.marks; s.paint = Coat;
            Func<Vector3, float> bend = null;
            if (b.neck > 0.14f) // le cou se penche pour pêcher ou picorer (voir CreatureMove)
            {
                // poids = avancée le long du cou : la courbure se répartit de la base à la tête, sans pli
                s.neckAt = n0;
                var bone = new[] { n0 - ax * R * 0.10f, neckLine[1].p, neckLine[2].p, neckLine[3].p };
                float total = 0f;
                for (int i = 1; i < bone.Length; i++) total += (bone[i] - bone[i - 1]).magnitude;
                float zb = n0.z - b.neck * 0.25f;
                bend = p =>
                {
                    float best = 9f, at = 0f, run = 0f;
                    for (int i = 1; i < bone.Length; i++)
                    {
                        Vector3 d = bone[i] - bone[i - 1]; float l = d.magnitude, k = Mathf.Clamp01(Vector3.Dot(p - bone[i - 1], d) / (l * l)), far = (p - bone[i - 1] - d * k).sqrMagnitude;
                        if (far < best) { best = far; at = run + l * k; }
                        run += l;
                    }
                    at /= total;
                    return at * at * (1.6f - 0.6f * at) * Step(zb - 0.08f, zb + 0.02f, p.z);
                };
                s.neck = bend;
                b.bends = true;
            }
            s.Flesh(b.cell);
            if (neckLine != null) s.Loft(neckLine, 9, 4);
            s.paint = null; s.marks = Marks.None; s.neck = null;

            TailPiece(s, b, ax, nrm, th);
            if (b.bends) s.neck = p => 1f; // bec, yeux et huppe suivent la tête
            BillPiece(s, b, billAt, hr);
            s.EyesAt(eyeAt - b.eyeDir.normalized * (b.eye * (b.owl ? 0.55f : 0.35f)), b.eye, b.eyeDir + new Vector3(0f, 0f, 0.15f), b.iris);
            if (b.crest > 0f)
            {
                s.skin = Skin.Feather;
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 4f;
                    Vector3 r0 = h + new Vector3(0f, hr * (0.82f - 0.25f * u), hr * (0.35f - 1.0f * u));
                    Vector3 d = new Vector3(0f, b.crestUp * 1.6f - 0.75f * u * b.crestUp, -1f - 0.4f * u + b.crestUp * 0.7f).normalized;
                    s.Loft(new[] { new LoomaSculptor.Knot(r0 - d * 0.02f, 0.016f, 0.022f, b.crestC), new LoomaSculptor.Knot(r0 + d * b.crest * 0.6f, 0.013f, 0.020f, b.crestC), new LoomaSculptor.Knot(r0 + d * b.crest + Vector3.back * b.crest * 0.25f, 0.002f, 0.002f, b.crestC) }, 5, 2);
                }
            }
            if (b.tufts > 0f)
            {
                s.skin = Skin.Feather;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector3 r0 = h + new Vector3(sd * hr * 0.62f, hr * 0.62f, hr * 0.12f), d = new Vector3(sd * 0.45f, 1f, -0.1f).normalized;
                    s.Loft(new[] { new LoomaSculptor.Knot(r0 - d * 0.03f, 0.030f, 0.022f, b.headC), new LoomaSculptor.Knot(r0 + d * b.tufts * 0.5f, 0.022f, 0.015f, b.headC), new LoomaSculptor.Knot(r0 + d * b.tufts, 0.002f, 0.002f, Color.Lerp(b.headC, Color.black, 0.6f)) }, 6, 2);
                }
            }
            s.neck = null;
            if (!b.noLegs && !b.swim) LegPieces(s, b, c, th);
            if (b.perch)
            {
                s.skin = Skin.Horn; // bout de branche sous les serres
                s.Loft(new[] { LoomaSculptor.K(0f, -0.045f, -0.9f, 0.05f, H(0x5B4632)), LoomaSculptor.K(0.01f, -0.04f, -0.3f, 0.045f, H(0x634D38)), LoomaSculptor.K(0f, -0.035f, 0.2f, 0.036f, H(0x6B553F)), LoomaSculptor.K(0.02f, -0.02f, 0.33f, 0.018f, H(0x7A644C)) }, 7, 2);
            }
            s.neck = bend; // collerette, sourcils : suivent le cou eux aussi
            b.extra?.Invoke(s, b);
            s.neck = null;
        }

        static Color Region(Color c, float id) { c.a = id; return c; }

        static void TailPiece(LoomaSculptor s, Fowl b, Vector3 ax, Vector3 nrm, float th)
        {
            if (b.tailLen <= 0f) return;
            s.skin = Skin.Fin; // barbes le long de la plume
            Color c = b.tailC ?? b.tip, t = b.tailTipC ?? c;
            int n = b.tail == TailShape.Fan ? 9 : b.tail == TailShape.Long ? 5 : 7;
            float open = b.tail == TailShape.Fan ? 38f : b.tail == TailShape.Fork ? 13f : b.tail == TailShape.Long ? 5f : 9f;
            Vector3 dir0 = (-ax + Vector3.up * (b.swim ? 0.25f : 0.02f)).normalized;
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0f : i / (float)(n - 1) * 2f - 1f, au = Mathf.Abs(u);
                float L = b.tailLen * (b.tail == TailShape.Fork ? 0.62f + 0.38f * au * au : b.tail == TailShape.Long ? 1f - 0.45f * au : 1f - 0.12f * au);
                Vector3 d = (Quaternion.Euler(0f, -u * open, 0f) * dir0).normalized;
                Vector3 r0 = b.tailAt + ax * 0.05f + new Vector3(u * th * 0.16f, 0f, 0f) - nrm * (0.012f * au);
                float w = Mathf.Max(0.020f, b.tailLen * 0.085f) * (b.tail == TailShape.Fan ? 1.5f : 1f);
                s.Loft(new[] { new LoomaSculptor.Knot(r0, w * 0.6f, 0.008f, c), new LoomaSculptor.Knot(r0 + d * L * 0.5f, w, 0.007f, c), new LoomaSculptor.Knot(r0 + d * L * 0.88f, w * 1.0f, 0.005f, t), new LoomaSculptor.Knot(r0 + d * L, w * 0.35f, 0.002f, t) }, 6, 1);
            }
        }

        static void BillPiece(LoomaSculptor s, Fowl b, Vector3 at, float hr)
        {
            s.skin = Skin.Horn;
            float L = b.billLen, r = b.billR; Color c = b.billC, t = b.billTip ?? c, lo = Color.Lerp(c, Color.black, 0.25f);
            LoomaSculptor.Knot N(float y, float z, float rx, float ry, Color k) => new LoomaSculptor.Knot(at + new Vector3(0f, y, z), rx, ry, k);
            switch (b.bill)
            {
                case Bill.Hook: case Bill.Parrot:
                {
                    float p = b.bill == Bill.Parrot ? 1.5f : 1f;
                    s.Loft(new[] { N(r * 0.35f, -r * 0.6f, r * 0.9f, r * p, b.bill == Bill.Hook ? (b.billTip.HasValue ? c : H(0xE0B23C)) : c), N(r * 0.35f, L * 0.35f, r * 0.8f, r * 0.95f * p, c), N(-r * 0.35f, L * 0.80f, r * 0.45f, r * 0.62f * p, t), N(-r * 1.9f * p, L * 0.92f, r * 0.08f, r * 0.12f, t) }, 8, 3);
                    s.Loft(new[] { N(-r * 0.65f, -r * 0.5f, r * 0.7f, r * 0.45f, lo), N(-r * 0.95f * p, L * 0.35f, r * 0.5f, r * 0.35f, lo), N(-r * 1.05f * p, L * 0.62f, r * 0.12f, r * 0.12f, lo) }, 7, 2);
                    break;
                }
                case Bill.Duck: case Bill.Spoon:
                {
                    bool sp = b.bill == Bill.Spoon;
                    s.Loft(new[] { N(r * 0.25f, -r * 0.7f, r * 1.05f, r * 1.0f, c), N(-r * 0.15f, L * 0.4f, r * (sp ? 0.75f : 1.0f), r * 0.45f, c), N(-r * 0.4f, L * 0.82f, r * (sp ? 1.7f : 1.25f), r * 0.28f, c), N(-r * 0.45f, L, r * (sp ? 1.2f : 0.7f), r * 0.18f, t) }, 9, 3);
                    s.Loft(new[] { N(-r * 0.6f, -r * 0.6f, r * 0.8f, r * 0.4f, lo), N(-r * 0.6f, L * 0.45f, r * (sp ? 0.6f : 0.85f), r * 0.2f, lo), N(-r * 0.75f, L * 0.92f, r * (sp ? 1.3f : 0.8f), r * 0.12f, lo) }, 8, 2);
                    break;
                }
                case Bill.Toucan:
                    s.Loft(new[] { N(r * 0.1f, -r * 0.4f, r * 0.75f, r * 1.1f, H(0x16120F)), N(r * 0.25f, r * 0.15f, r * 0.72f, r * 1.12f, c), N(r * 0.30f, L * 0.45f, r * 0.62f, r * 1.0f, c), N(-r * 0.15f, L * 0.82f, r * 0.42f, r * 0.72f, Color.Lerp(c, t, 0.7f)), N(-r * 1.1f, L, r * 0.08f, r * 0.15f, t) }, 9, 3);
                    s.Loft(new[] { N(-r * 0.75f, -r * 0.4f, r * 0.6f, r * 0.5f, H(0x16120F)), N(-r * 0.75f, L * 0.4f, r * 0.48f, r * 0.45f, lo), N(-r * 1.05f, L * 0.9f, r * 0.12f, r * 0.12f, t) }, 8, 2);
                    break;
                case Bill.Flamingo:
                    s.Loft(new[] { N(0f, -r * 0.5f, r * 0.9f, r * 1.05f, c), N(-r * 0.2f, L * 0.42f, r * 0.9f, r * 1.05f, c), N(-r * 1.4f, L * 0.68f, r * 0.75f, r * 0.85f, t), N(-r * 3.3f, L * 0.72f, r * 0.15f, r * 0.2f, t) }, 8, 3);
                    break;
                default:
                {
                    float drop = b.bill == Bill.Curved ? L * 0.42f : b.bill == Bill.Chicken ? L * 0.25f : b.bill == Bill.Long ? 0f : L * 0.04f;
                    float fat = b.bill == Bill.Cone ? 1.35f : 1f;
                    s.Loft(new[] { N(r * 0.25f, -r * 0.7f, r * 0.9f, r * 0.8f * fat, c), N(r * 0.22f - drop * 0.10f, L * 0.35f, r * 0.62f, r * 0.56f * fat, c), N(-drop * 0.42f, L * 0.72f, r * 0.35f, r * 0.32f, t), N(-drop, L, r * 0.06f, r * 0.06f, t) }, 7, 3);
                    s.Loft(new[] { N(-r * 0.45f, -r * 0.7f, r * 0.75f, r * 0.5f * fat, lo), N(-r * 0.32f - drop * 0.10f, L * 0.35f, r * 0.5f, r * 0.33f, lo), N(-r * 0.18f - drop * 0.42f, L * 0.72f, r * 0.25f, r * 0.18f, lo), N(-r * 0.05f - drop, L * 0.94f, r * 0.05f, r * 0.05f, lo) }, 6, 2);
                    break;
                }
            }
        }

        static void LegPieces(LoomaSculptor s, Fowl b, Vector3 c, float th)
        {
            float L = b.leg, r = b.legR; Color k = b.legC, d = Color.Lerp(k, Color.black, 0.25f);
            float hip = c.y - th * 0.55f;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float x = sd * th * 0.42f, z = 0.015f;
                s.Leg(hip, sd < 0 ? 0f : 0.5f);
                if (L > 0.05f && (b.leg > 0.30f || b.trousers))
                {
                    s.skin = Skin.Feather; // culotte de plumes
                    Color pant = Color.Lerp(b.under, b.back, 0.25f);
                    float ph = Mathf.Min(L * 0.55f, th * 0.55f);
                    s.Loft(new[] { LoomaSculptor.K(x, hip, z - 0.01f, th * 0.30f, th * 0.36f, pant), LoomaSculptor.K(x, L - ph * 0.25f, z - 0.015f, th * 0.20f, th * 0.24f, pant), LoomaSculptor.K(x, L - ph * 0.8f, z - 0.02f, r * 1.3f, r * 1.4f, pant) }, 7, 2);
                }
                s.skin = Skin.Scale;
                float knee = L * 0.55f;
                s.Loft(new[] { LoomaSculptor.K(x, Mathf.Max(L, hip * 0.8f), z - 0.01f, r * 1.1f, k), LoomaSculptor.K(x, knee, z - 0.025f - L * 0.06f, r * 1.25f, k), LoomaSculptor.K(x, knee * 0.5f, z - 0.012f - L * 0.03f, r * 0.9f, k), LoomaSculptor.K(x, r * 0.8f, z, r, k) }, 6, 2);
                float tl = Mathf.Clamp(L * 0.42f, 0.075f, 0.14f);
                var tips = new Vector3[3];
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 e = new Vector3(x + Mathf.Sin(i * 0.5f) * tl, r * 0.35f, z + Mathf.Cos(i * 0.5f) * tl);
                    tips[i + 1] = e;
                    s.Loft(new[] { LoomaSculptor.K(x, r * 0.9f, z - r * 0.3f, r * 0.8f, k), new LoomaSculptor.Knot(Vector3.Lerp(new Vector3(x, 0f, z), e, 0.55f) + Vector3.up * r * 0.75f, r * 0.62f, r * 0.62f, k), new LoomaSculptor.Knot(e, r * 0.18f, r * 0.18f, d) }, 5, 1);
                }
                s.Loft(new[] { LoomaSculptor.K(x, r * 0.8f, z, r * 0.75f, k), LoomaSculptor.K(x, r * 0.35f, z - tl * 0.55f, r * 0.2f, d) }, 5, 1);
                if (b.web)
                {
                    s.skin = Skin.Smooth;
                    var o = new Vector3(x, r * 0.5f, z);
                    s.Sheet(new[] { o, o, o }, new[] { tips[0], Vector3.Lerp(tips[1], o, 0.05f), tips[2] }, k, k, 0f, 1);
                }
            }
            s.NoLeg();
        }

        /// <summary>Aile ouverte (attache à l'origine, s'étend vers +X) : couvertures, puis grandes plumes séparées au bout.</summary>
        static void WingOf(LoomaSculptor s, Fowl b)
        {
            float S = b.span, C = b.chord;
            s.skin = Skin.Wing;
            s.flap = p => Mathf.Pow(Mathf.Clamp01(p.x / S), 2f) * 0.35f;
            Color cov = b.wing, tip = b.tip, under = Color.Lerp(b.under, b.wing, 0.35f);
            const int n = 13;
            var root = new Vector3[n]; var edge = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                float lead = C * (0.32f + 0.10f * Mathf.Sin(u * Mathf.PI)) - b.sweep * u * u * 1.6f;       // bord d'attaque
                float ch = C * (u < 0.62f ? Mathf.Lerp(1f, 0.92f, u / 0.62f) : Mathf.Lerp(0.92f, b.fingers > 0f ? 0.62f : 0.16f, Mathf.Pow((u - 0.62f) / 0.38f, 1.4f)));
                float y = 0.05f * Mathf.Sin(u * Mathf.PI) * S;
                root[i] = new Vector3(u * S * (b.fingers > 0f ? 0.78f : 1f), y, lead);
                edge[i] = new Vector3(u * S * (b.fingers > 0f ? 0.78f : 1f), y - 0.012f, lead - ch);
            }
            s.Sheet(root, edge, cov, tip, 14f, 4, 0.03f, (u, v) =>
            {
                Color k = v < 0.45f ? cov : Color.Lerp(cov, tip, 0.35f + 0.65f * Mathf.Max(Mathf.InverseLerp(0.75f, 1f, v), Mathf.InverseLerp(0.45f, 0.85f, u)));
                if (b.bars > 0f && Mathf.Abs(v - 0.5f) < 0.1f) k = Color.Lerp(k, b.bar, b.bars);
                k.a = v; return k;
            });
            if (b.fingers > 0f)
                for (int i = 0; i < 6; i++)
                {
                    float u = i / 5f, an = Mathf.Lerp(12f, 78f, u) * Mathf.Deg2Rad;
                    Vector3 o = new Vector3(S * 0.74f, 0.012f + 0.003f * i, C * (0.26f - 0.62f * u) - b.sweep), d = new Vector3(Mathf.Cos(an * 0.8f), 0.10f, -Mathf.Sin(an * 0.8f));
                    float L = S * (0.34f - 0.10f * u);
                    s.Loft(new[] { new LoomaSculptor.Knot(o - d * 0.06f, C * 0.075f, 0.004f, tip), new LoomaSculptor.Knot(o + d * L * 0.6f, C * 0.075f, 0.004f, tip), new LoomaSculptor.Knot(o + d * L, 0.004f, 0.002f, tip) }, 5, 2, new Vector3(-d.z, 0f, d.x));
                }
            s.flap = null;
        }
    }
}
