using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Matière dessinée par le shader LOOMA/Creature (détail fin sans texture à télécharger).</summary>
    public enum Skin { Smooth = 0, Fur = 1, Feather = 2, Scale = 3, Wet = 4, Shell = 5, Horn = 6, Eye = 7, Fin = 8, Glow = 9, Wing = 10, Chitin = 11 }

    /// <summary>Marques du pelage ou de la peau, dessinées nettes par le shader. + Light : marques claires au lieu de foncées.</summary>
    public enum Marks { None = 0, Spots = 1, Rosettes = 2, Stripes = 3, Mottle = 4, Fine = 5, Light = 16 }

    /// <summary>
    /// Atelier de sculpture des animaux : des volumes fondus les uns dans les autres (muscles, tête, museau), puis des
    /// pièces fines (pattes, cornes, nageoires, plumes, yeux). Tout est calculé au chargement du niveau : rien à télécharger.
    /// On sculpte à l'échelle 1 (regard vers +Z, sol à y = 0) ; ToMesh met à la taille voulue.
    /// </summary>
    public class LoomaSculptor
    {
        struct Prim
        {
            public Vector3 a, ab, r; public float inv, ra, rb, k, fx; public Quaternion rot; public Color c; public Vector3 m0, m1, m2, inR; // rotation dépliée et inverses des rayons
            public bool ball, cut;
        }

        struct Vert { public Vector3 p, n; public Color c; public Vector4 u0, u1; }

        readonly List<Prim> _prims = new List<Prim>();
        readonly List<Vert> _v = new List<Vert>();
        readonly List<int> _t = new List<int>();

        // ------------------------------------------------------------------ Réglages des prochaines pièces

        public Skin skin = Skin.Smooth;
        public Marks marks = Marks.None;
        /// <summary>Peinture : reçoit position, normale et couleur de base ; l'alpha rendu = force des marques.</summary>
        public Func<Vector3, Vector3, Color, Color> paint;
        /// <summary>Ondulation (queue, nage) : poids selon la position. Positif = de côté, négatif = de haut en bas.</summary>
        public Func<Vector3, float> wave;
        /// <summary>Battement (ailes de raie, ombrelle de méduse, bout d'aile).</summary>
        public Func<Vector3, float> flap;
        /// <summary>Cou long qui peut se pencher : poids de 0 (base) à 1 (tête), autour du point neckAt.</summary>
        public Func<Vector3, float> neck;
        public Vector3 neckAt;
        /// <summary>Une pièce au moins bat (ailes de raie, ombrelle).</summary>
        public bool Flaps { get; private set; }
        float _hip, _legPhase;
        public int Vertices => _v.Count;
        public int Triangles => _t.Count / 3;

        /// <summary>Les pièces suivantes sont une patte qui balance depuis la hauteur de hanche ; phase de 0 à 1 dans la foulée.</summary>
        public void Leg(float hip, float phase) { _hip = hip; _legPhase = phase; }
        public void NoLeg() { _hip = 0f; _legPhase = 0f; }

        int Add(Vector3 p, Vector3 n, Color c, float aux = 0f)
        {
            if (paint != null) c = paint(p, n, c);
            float leg = _hip > 0f ? Mathf.Clamp01((_hip - p.y) / _hip) : 0f;
            if (flap != null) Flaps = true;
            float bend = neck != null && leg <= 0f ? Mathf.Clamp01(neck(p)) : 0f;
            if (bend > 0f)
            {
                _v.Add(new Vert { p = p, n = n, c = c, u0 = new Vector4((float)skin, 1f, (float)marks, neckAt.y), u1 = new Vector4(0f, neckAt.z, 0f, -bend) });
                return _v.Count - 1;
            }
            _v.Add(new Vert
            {
                p = p, n = n, c = c,
                u0 = new Vector4((float)skin, 1f, (float)marks, _hip > 0f ? _hip : aux),
                u1 = new Vector4(leg, _legPhase, wave != null ? wave(p) : 0f, flap != null ? flap(p) : 0f),
            });
            return _v.Count - 1;
        }

        void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }

        /// <summary>Version allégée, pour un animal qui n'occupe que quelques dizaines de points à l'écran.</summary>
        public static bool Coarse;

        // ------------------------------------------------------------------ Volumes fondus

        /// <summary>Volume allongé de a vers b (rayons ra, rb). k = douceur du raccord, flat = largeur relative (x).</summary>
        public void Cone(Vector3 a, Vector3 b, float ra, float rb, float k, Color c, float flat = 1f)
        {
            var ab = b - a;
            _prims.Add(new Prim { a = a, ab = ab, inv = 1f / Mathf.Max(1e-6f, ab.sqrMagnitude), ra = ra, rb = rb, k = k, c = c, fx = 1f / flat, r = new Vector3(Mathf.Min(1f, flat), 0f, 0f) });
        }

        /// <summary>Ellipsoïde (rayons r), penché de pitch degrés (positif = nez vers le bas), roulé de roll degrés.</summary>
        public void Ball(Vector3 o, Vector3 r, float k, Color c, float pitch = 0f, float roll = 0f, bool cut = false)
        {
            var rot = Quaternion.Inverse(Quaternion.Euler(pitch, 0f, roll));
            Vector3 cx = rot * Vector3.right, cy = rot * Vector3.up, cz = rot * Vector3.forward;
            _prims.Add(new Prim
            {
                a = o, r = r, k = k, c = c, ball = true, cut = cut, rot = rot, ra = Mathf.Min(r.x, Mathf.Min(r.y, r.z)), inR = new Vector3(1f / r.x, 1f / r.y, 1f / r.z),
                m0 = new Vector3(cx.x, cy.x, cz.x), m1 = new Vector3(cx.y, cy.y, cz.y), m2 = new Vector3(cx.z, cy.z, cz.z),
            });
        }

        /// <summary>Creux (bouche, orbite).</summary>
        public void Carve(Vector3 o, Vector3 r, float k, Color c) => Ball(o, r, k, c, 0f, 0f, true);

        // Appelée des centaines de milliers de fois par niveau : tableau lu sur place, calculs dépliés.
        Prim[] _hot = new Prim[32];
        int _hotCount = -1;

        void Heat()
        {
            if (_hot.Length < _prims.Count) _hot = new Prim[_prims.Count * 2];
            _prims.CopyTo(_hot);
            _hotCount = _prims.Count;
        }

        float Dist(Vector3 p, bool color, out Color col)
        {
            if (_hotCount != _prims.Count) Heat();
            float px = p.x < 0f ? -p.x : p.x, py = p.y, pz = p.z, d = 1e3f;
            col = Color.white;
            for (int i = 0; i < _hotCount; i++)
            {
                ref Prim q = ref _hot[i];
                float e, x = px - q.a.x, y = py - q.a.y, z = pz - q.a.z;
                if (q.ball)
                {
                    float lx = (q.m0.x * x + q.m0.y * y + q.m0.z * z) * q.inR.x, ly = (q.m1.x * x + q.m1.y * y + q.m1.z * z) * q.inR.y, lz = (q.m2.x * x + q.m2.y * y + q.m2.z * z) * q.inR.z;
                    float s0 = lx * lx + ly * ly + lz * lz;
                    lx *= q.inR.x; ly *= q.inR.y; lz *= q.inR.z;
                    float s1 = lx * lx + ly * ly + lz * lz;
                    e = s1 > 1e-12f ? (s0 - (float)Math.Sqrt(s0)) / (float)Math.Sqrt(s1) : -q.ra;
                }
                else
                {
                    x *= q.fx;
                    float t = (x * q.ab.x + y * q.ab.y + z * q.ab.z) * q.inv;
                    t = t < 0f ? 0f : t > 1f ? 1f : t;
                    x -= q.ab.x * t; y -= q.ab.y * t; z -= q.ab.z * t;
                    e = ((float)Math.Sqrt(x * x + y * y + z * z) - (q.ra + (q.rb - q.ra) * t)) * q.r.x;
                }
                if (q.cut)
                {
                    float g = 0.5f - 0.5f * (d + e) / q.k;
                    if (g <= 0f) continue;
                    if (g > 1f) g = 1f;
                    if (color) col = Color.Lerp(col, q.c, g);
                    d = d + (-e - d) * g + q.k * g * (1f - g);
                    continue;
                }
                float h = 0.5f + 0.5f * (d - e) / q.k;
                if (h <= 0f && i > 0) continue; // trop loin pour compter
                h = h < 0f ? 0f : h > 1f ? 1f : h;
                if (color) col = Color.Lerp(col, q.c, i == 0 ? 1f : h);
                d = d + (e - d) * h - q.k * h * (1f - h);
            }
            return d;
        }

        public float Dist(Vector3 p) => Dist(p, false, out _);

        Vector3 Gradient(Vector3 p)
        {
            const float e = 0.004f;
            float a = Dist(new Vector3(p.x + e, p.y - e, p.z - e)), b = Dist(new Vector3(p.x - e, p.y - e, p.z + e));
            float c = Dist(new Vector3(p.x - e, p.y + e, p.z - e)), d = Dist(new Vector3(p.x + e, p.y + e, p.z + e));
            return new Vector3(a - b - c + d, -a - b + c + d, -a + b - c + d) / (4f * e);
        }

        /// <summary>Point de la surface sculptée en partant de l'intérieur vers dir (pour poser yeux, oreilles, cornes).</summary>
        public Vector3 Surface(Vector3 from, Vector3 dir)
        {
            dir = dir.normalized;
            float t = 0f;
            for (int i = 0; i < 60; i++)
            {
                float d = Dist(from + dir * t);
                if (d > -0.0015f) break;
                t += Mathf.Max(0.003f, -d * 0.7f);
            }
            return from + dir * t;
        }

        /// <summary>Transforme les volumes en peau lisse et vide l'atelier. cell = finesse (unités de l'animal).</summary>
        public void Flesh(float cell)
        {
            if (Coarse) cell *= 1.75f;
            Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
            foreach (var q in _prims)
            {
                if (q.cut) continue;
                if (q.ball)
                {
                    float m = Mathf.Max(q.r.x, Mathf.Max(q.r.y, q.r.z));
                    var e = new Vector3(q.r.x, m, m);
                    if (Mathf.Abs(q.rot.z) > 0.01f) e.x = m;
                    lo = Vector3.Min(lo, q.a - e); hi = Vector3.Max(hi, q.a + e);
                }
                else
                {
                    var e = new Vector3(q.ra / q.fx, q.ra, q.ra); var f = new Vector3(q.rb / q.fx, q.rb, q.rb);
                    lo = Vector3.Min(lo, Vector3.Min(q.a - e, q.a + q.ab - f)); hi = Vector3.Max(hi, Vector3.Max(q.a + e, q.a + q.ab + f));
                }
            }
            float pad = cell * 2.2f;
            hi.x = Mathf.Max(hi.x, -lo.x) + pad;
            // grille symétrique : le plan x = 0 tombe sur une ligne de la grille, on ne calcule qu'une moitié
            int hx = Mathf.CeilToInt(hi.x / cell), nx = 2 * hx + 1;
            int ny = Mathf.CeilToInt((hi.y - lo.y + 2f * pad) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z + 2f * pad) / cell) + 1;
            var o = new Vector3(-hx * cell, lo.y - pad, lo.z - pad);
            var g = new float[nx * ny * nz];
            const int B = 4;
            for (int bz = 0; bz < nz; bz += B)
                for (int by = 0; by < ny; by += B)
                    for (int bx = hx; bx < nx; bx += B)
                    {
                        // bloc loin de la surface : une seule valeur suffit
                        float half = (B - 1) * 0.5f * cell;
                        float dc = Dist(o + new Vector3(bx * cell + half, by * cell + half, bz * cell + half));
                        bool far = Mathf.Abs(dc) > half * 1.732f * 1.6f + cell * 2f;
                        for (int z = bz; z < Mathf.Min(bz + B, nz); z++)
                            for (int y = by; y < Mathf.Min(by + B, ny); y++)
                                for (int x = bx; x < Mathf.Min(bx + B, nx); x++)
                                {
                                    float d = far ? dc : Dist(o + new Vector3(x * cell, y * cell, z * cell));
                                    g[x + nx * (y + ny * z)] = d;
                                    g[2 * hx - x + nx * (y + ny * z)] = d;
                                }
                    }
            var id = new int[g.Length];
            int sy = nx, sz = nx * ny;
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int i = x + sy * y + sz * z;
                        id[i] = -1;
                        int mask = 0;
                        for (int c = 0; c < 8; c++) if (g[i + (c & 1) + ((c >> 1) & 1) * sy + (c >> 2) * sz] < 0f) mask |= 1 << c;
                        if (mask == 0 || mask == 255) continue;
                        Vector3 sum = Vector3.zero; int cnt = 0;
                        for (int c = 0; c < 8; c++)
                            for (int ax = 0; ax < 3; ax++)
                            {
                                int c2 = c | (1 << ax);
                                if (c2 == c || ((mask >> c) & 1) == ((mask >> c2) & 1)) continue;
                                float d0 = g[i + (c & 1) + ((c >> 1) & 1) * sy + (c >> 2) * sz], d1 = g[i + (c2 & 1) + ((c2 >> 1) & 1) * sy + (c2 >> 2) * sz];
                                float t = d0 / (d0 - d1);
                                var q = new Vector3(c & 1, (c >> 1) & 1, c >> 2);
                                q[ax] = t;
                                sum += q; cnt++;
                            }
                        Vector3 p = o + (new Vector3(x, y, z) + sum / cnt) * cell;
                        for (int k = 0; k < 2; k++)
                        {
                            Vector3 gr = Gradient(p);
                            float m = gr.sqrMagnitude;
                            if (m > 1e-4f) p -= Vector3.ClampMagnitude(gr * (Dist(p) / m), cell * 0.5f);
                        }
                        Dist(p, true, out Color col);
                        id[i] = Add(p, Gradient(p).normalized, col);
                    }
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int i = x + sy * y + sz * z;
                        bool s0 = g[i] < 0f;
                        if (s0 != g[i + 1] < 0f) Quad(id[i], id[i - sy], id[i - sy - sz], id[i - sz]);
                        if (s0 != g[i + sy] < 0f) Quad(id[i], id[i - 1], id[i - 1 - sz], id[i - sz]);
                        if (s0 != g[i + sz] < 0f) Quad(id[i], id[i - 1], id[i - 1 - sy], id[i - sy]);
                    }
            _prims.Clear();
            _hotCount = -1;
        }

        void Quad(int a, int b, int c, int d)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            Vector3 n = Vector3.Cross(_v[c].p - _v[a].p, _v[d].p - _v[b].p);
            if (Vector3.Dot(n, _v[a].n + _v[b].n + _v[c].n + _v[d].n) > 0f) { Tri(a, b, c); Tri(a, c, d); }
            else { Tri(a, c, b); Tri(a, d, c); }
        }

        // ------------------------------------------------------------------ Pièces fines

        public struct Knot
        {
            public Vector3 p; public float rx, ry; public Color c;
            public Knot(Vector3 p, float rx, float ry, Color c) { this.p = p; this.rx = rx; this.ry = ry; this.c = c; }
        }
        public static Knot K(float x, float y, float z, float r, Color c) => new Knot(new Vector3(x, y, z), r, r, c);
        public static Knot K(float x, float y, float z, float rx, float ry, Color c) => new Knot(new Vector3(x, y, z), rx, ry, c);

        /// <summary>Gaine lissée le long d'une ligne de points (patte, cou, queue, corne, corps de poisson). side = axe de la largeur rx.</summary>
        public void Loft(IList<Knot> knots, int segs, int sub, Vector3? side = null, float power = 1f)
        {
            if (Coarse)
            {
                segs = Mathf.Max(4, segs * 3 / 5); sub = (sub + 1) / 2;
                if (knots.Count > 20)
                {
                    var few = new List<Knot>();
                    for (int i = 0; i < knots.Count - 1; i += 2) few.Add(knots[i]);
                    few.Add(knots[knots.Count - 1]);
                    knots = few;
                }
            }
            Vector3 hint = side ?? Vector3.right;
            int n = (knots.Count - 1) * sub + 1, start = _v.Count;
            var ring = new Knot[n];
            for (int i = 0; i < n; i++)
            {
                int k = Mathf.Min(i / sub, knots.Count - 2);
                float t = i / (float)sub - k;
                Knot a = knots[Mathf.Max(0, k - 1)], b = knots[k], c = knots[k + 1], d = knots[Mathf.Min(knots.Count - 1, k + 2)];
                ring[i] = new Knot(Catmull(a.p, b.p, c.p, d.p, t), Mathf.Max(0.0004f, Catmull(a.rx, b.rx, c.rx, d.rx, t)),
                    Mathf.Max(0.0004f, Catmull(a.ry, b.ry, c.ry, d.ry, t)), Color.Lerp(b.c, c.c, t));
            }
            var pos = new Vector3[n * segs + 2]; var col = new Color[pos.Length]; var nor = new Vector3[pos.Length];
            for (int i = 0; i < n; i++)
            {
                Vector3 tan = (ring[Mathf.Min(i + 1, n - 1)].p - ring[Mathf.Max(i - 1, 0)].p).normalized;
                Vector3 s = hint - tan * Vector3.Dot(hint, tan);
                if (s.sqrMagnitude < 1e-4f) s = Vector3.Cross(tan, Mathf.Abs(tan.y) > 0.8f ? Vector3.forward : Vector3.up);
                s.Normalize();
                Vector3 u = Vector3.Cross(tan, s);
                for (int j = 0; j < segs; j++)
                {
                    float an = j / (float)segs * Mathf.PI * 2f, x = Mathf.Cos(an), y = Mathf.Sin(an);
                    if (power != 1f) { x = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), power); y = Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), power); }
                    pos[i * segs + j] = ring[i].p + s * (x * ring[i].rx) + u * (y * ring[i].ry);
                    col[i * segs + j] = ring[i].c;
                }
            }
            int c0 = n * segs, c1 = c0 + 1;
            pos[c0] = ring[0].p; col[c0] = ring[0].c; pos[c1] = ring[n - 1].p; col[c1] = ring[n - 1].c;
            var tris = new List<int>(n * segs * 6);
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < segs; j++)
                {
                    int a = i * segs + j, b = i * segs + (j + 1) % segs, c = a + segs, d = b + segs;
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(c); tris.Add(b); tris.Add(d);
                }
            for (int j = 0; j < segs; j++)
            {
                tris.Add(c0); tris.Add((j + 1) % segs); tris.Add(j);
                tris.Add(c1); tris.Add((n - 1) * segs + j); tris.Add((n - 1) * segs + (j + 1) % segs);
            }
            Smooth(pos, nor, tris);
            for (int i = 0; i < pos.Length; i++) Add(pos[i], nor[i], col[i]);
            foreach (int t in tris) _t.Add(start + t);
        }

        static void Smooth(Vector3[] pos, Vector3[] nor, List<int> tris)
        {
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 f = Vector3.Cross(pos[tris[i + 1]] - pos[tris[i]], pos[tris[i + 2]] - pos[tris[i]]);
                nor[tris[i]] += f; nor[tris[i + 1]] += f; nor[tris[i + 2]] += f;
            }
            for (int i = 0; i < nor.Length; i++) nor[i] = nor[i].sqrMagnitude > 1e-20f ? nor[i].normalized : Vector3.up;
        }

        static float Catmull(float a, float b, float c, float d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        static Vector3 Catmull(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        /// <summary>Petite boule déformée (nez, coussinet, doigt). subdiv 1 suffit de loin comme de près.</summary>
        public void Blob(Vector3 o, Vector3 r, Color c, Quaternion? rot = null, int subdiv = 1)
        {
            var (iv, it) = MeshBuilder.GetIco(Coarse ? 0 : subdiv);
            Quaternion q = rot ?? Quaternion.identity;
            int start = _v.Count;
            foreach (var d in iv)
                Add(o + q * Vector3.Scale(d, r), (q * new Vector3(d.x / r.x, d.y / r.y, d.z / r.z)).normalized, c);
            for (int i = 0; i < it.Count; i += 3) Tri(start + it[i], start + it[i + 1], start + it[i + 2]);
        }

        /// <summary>Piquant ou cil : une aiguille à trois faces.</summary>
        public void Spike(Vector3 a, Vector3 b, float r, Color ca, Color cb)
        {
            Vector3 t = (b - a).normalized, u = Vector3.Cross(t, Mathf.Abs(t.x) > 0.8f ? Vector3.up : Vector3.right).normalized, w = Vector3.Cross(t, u);
            int s0 = _v.Count;
            for (int i = 0; i < 3; i++) { float an = i * 2.0944f; Vector3 d = u * Mathf.Cos(an) + w * Mathf.Sin(an); Add(a + d * r, d, ca); }
            Add(b, t, cb);
            bool flip = Vector3.Dot(Vector3.Cross(_v[s0 + 1].p - _v[s0].p, b - _v[s0].p), _v[s0].n + _v[s0 + 1].n) < 0f;
            for (int i = 0; i < 3; i++) if (flip) Tri(s0 + i, s0 + 3, s0 + (i + 1) % 3); else Tri(s0 + i, s0 + (i + 1) % 3, s0 + 3);
        }

        /// <summary>Œil vivant : iris, pupille et reflet dessinés par le shader. gaze = direction du regard, slit = pupille fendue (0 à 1).</summary>
        public void Eye(Vector3 o, float r, Vector3 gaze, Color iris, float slit = 0f)
        {
            float bend = neck != null ? Mathf.Clamp01(neck(o)) : 0f;
            var (iv, it) = MeshBuilder.GetIco(Coarse ? 0 : 1);
            gaze = gaze.normalized;
            int start = _v.Count;
            foreach (var d in iv)
                _v.Add(new Vert { p = o + d * r, n = d, c = new Color(iris.r, iris.g, iris.b, slit), u0 = new Vector4((float)Skin.Eye, 1f, bend > 0f ? neckAt.z : 0f, bend > 0f ? neckAt.y : 0f), u1 = new Vector4(gaze.x, gaze.y, gaze.z, -bend) });
            for (int i = 0; i < it.Count; i += 3) Tri(start + it[i], start + it[i + 1], start + it[i + 2]);
        }

        /// <summary>Deux yeux symétriques posés sur la surface sculptée, en partant du centre de la tête.</summary>
        public void Eyes(Vector3 head, Vector3 dir, float r, Color iris, float sink = 0.45f, float slit = 0f, List<Vector3> spots = null)
        {
            Vector3 s = Surface(head, dir) - dir.normalized * (r * sink);
            EyesAt(s, r, dir, iris, slit);
        }

        public void EyesAt(Vector3 s, float r, Vector3 dir, Color iris, float slit = 0f)
        {
            Eye(s, r, dir, iris, slit);
            Eye(new Vector3(-s.x, s.y, s.z), r, new Vector3(-dir.x, dir.y, dir.z), iris, slit);
        }

        /// <summary>
        /// Voile à deux faces entre une base et un bord (nageoire, aile, oreille plate). Couleur de la base vers le bord ;
        /// rays = nombre de rayons ou de plumes dessinés par le shader.
        /// </summary>
        public void Sheet(IList<Vector3> root, IList<Vector3> edge, Color cRoot, Color cEdge, float rays = 0f, int rows = 2, float bulge = 0f, Func<float, float, Color> tint = null)
        {
            if (Coarse && root.Count > 8)
            {
                var r = new List<Vector3>(); var e = new List<Vector3>();
                for (int i = 0; i < root.Count - 1; i += 2) { r.Add(root[i]); e.Add(edge[i]); }
                r.Add(root[root.Count - 1]); e.Add(edge[root.Count - 1]);
                root = r; edge = e; rows = 1;
            }
            int n = root.Count;
            var pos = new Vector3[n * (rows + 1)]; var nor = new Vector3[pos.Length];
            var tris = new List<int>();
            for (int i = 0; i < n; i++)
                for (int j = 0; j <= rows; j++) pos[i * (rows + 1) + j] = Vector3.Lerp(root[i], edge[i], j / (float)rows);
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < rows; j++)
                {
                    int a = i * (rows + 1) + j, b = a + 1, c = a + rows + 1, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(c); tris.Add(b); tris.Add(d);
                }
            Smooth(pos, nor, tris);
            if (bulge != 0f)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j <= rows; j++)
                    {
                        float u = i / (float)(n - 1), v = j / (float)rows;
                        int k = i * (rows + 1) + j;
                        pos[k] += nor[k] * (bulge * Mathf.Sin(u * Mathf.PI) * (1f - v * v));
                    }
            for (int face = 0; face < 2; face++)
            {
                int start = _v.Count;
                for (int i = 0; i < n; i++)
                    for (int j = 0; j <= rows; j++)
                    {
                        int k = i * (rows + 1) + j;
                        float u = i / (float)(n - 1), v = j / (float)rows;
                        Color c = tint != null ? tint(u, v) : Color.Lerp(cRoot, cEdge, v);
                        Add(pos[k], face == 0 ? nor[k] : -nor[k], c, u * rays);
                    }
                for (int i = 0; i < tris.Count; i += 3)
                    if (face == 0) Tri(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
                    else Tri(start + tris[i], start + tris[i + 2], start + tris[i + 1]);
            }
        }

        /// <summary>Peau tendue sur une grille de points (raie, ombrelle, coquille), une seule face : flip la retourne.</summary>
        public void Grid(IList<Vector3[]> rows, Color c, bool flip)
        {
            if (Coarse && rows.Count > 5 && rows.Count % 2 == 1 && rows[0].Length > 8 && rows[0].Length % 2 == 1)
            {
                var few = new List<Vector3[]>();
                for (int j = 0; j < rows.Count; j += 2)
                {
                    var r = new Vector3[rows[j].Length / 2 + 1];
                    for (int i = 0; i < r.Length; i++) r[i] = rows[j][i * 2];
                    few.Add(r);
                }
                rows = few;
            }
            int m = rows.Count, n = rows[0].Length, start = _v.Count;
            var pos = new Vector3[m * n]; var nor = new Vector3[m * n]; var tris = new List<int>();
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) pos[j * n + i] = rows[j][i];
            for (int j = 0; j < m - 1; j++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = j * n + i, b = a + 1, d = a + n, e = d + 1;
                    if (flip) { tris.Add(a); tris.Add(d); tris.Add(b); tris.Add(d); tris.Add(e); tris.Add(b); }
                    else { tris.Add(a); tris.Add(b); tris.Add(d); tris.Add(d); tris.Add(b); tris.Add(e); }
                }
            Smooth(pos, nor, tris);
            // grille refermée sur elle-même : la couture partage ses normales
            for (int j = 0; j < m; j++)
                if ((rows[j][0] - rows[j][n - 1]).sqrMagnitude < 1e-8f) nor[j * n] = nor[j * n + n - 1] = (nor[j * n] + nor[j * n + n - 1]).normalized;
            for (int i = 0; i < pos.Length; i++) Add(pos[i], nor[i], c);
            foreach (int t in tris) _t.Add(start + t);
        }

        // ------------------------------------------------------------------ Sortie

        public Mesh ToMesh(string name, float size, Vector3 offset = default)
        {
            int n = _v.Count;
            var p = new List<Vector3>(n); var nn = new List<Vector3>(n); var c = new List<Color>(n);
            var u0 = new List<Vector4>(n); var u1 = new List<Vector4>(n);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            foreach (var v in _v)
            {
                p.Add((v.p + offset) * size);
                nn.Add(v.n);
                Color k = linear ? v.c.linear : v.c;
                k.a = v.c.a;
                c.Add(k);
                var a = v.u0; a.y = 1f / size; if (v.u1.w < 0f) a.w += offset.y; // le shader retrouve l'échelle 1 : même finesse de poil pour une souris et un ours
                u0.Add(a); u1.Add(v.u1);
            }
            var m = new Mesh { name = name, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(p); m.SetNormals(nn); m.SetColors(c); m.SetUVs(0, u0); m.SetUVs(1, u1);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
