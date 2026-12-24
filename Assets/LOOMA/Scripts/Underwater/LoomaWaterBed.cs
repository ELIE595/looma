using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Fonds de l'eau (demande d'Elie, 24/12/2026 : « tu dois recréer le fond de l'eau et le diversifier »).
    /// Chaque univers a son sol (sable, galets, vase, tourbe, glace…) et son paysage englouti :
    ///   stony rochers moussus et troncs · dimerss lanternes et torii engloutis · wild_jungle racines géantes et tête de pierre ·
    ///   coral_kingdom jardins de corail · frozen_highlands cristaux de glace · mangrove_world racines et huîtres ·
    ///   amberfen troncs noirs et feuilles d'or · moonlit_lake barque et plantes lumineuses · deep_blue épave et cheminées ·
    ///   forgotten_waters colonnes et arches · skyfall_springs arches de roche et cristaux.
    /// Deux maillages en tout (sol, décor) plus les plantes lumineuses.
    /// </summary>
    public class LoomaWaterBed
    {
        /// <summary>Gros éléments du fond, à contourner à la nage : x, z, rayon, hauteur du sommet.</summary>
        public static readonly List<Vector4> Solids = new List<Vector4>();

        /// <summary>Volumes sous lesquels on peut passer (arches, poutres) : centre et rayon.</summary>
        public static readonly List<Vector4> Balls = new List<Vector4>();
        /// <summary>Pied et hauteur du grand élément du fond : c'est lui que l'on découvre en plongeant.</summary>
        public static Vector3 Heart { get; private set; }
        public static float HeartHeight { get; private set; }

        struct Ground { public Color a, b, streak; public float ripples; }

        readonly System.Random _rng;
        readonly bool _light;
        readonly string _u;
        readonly MeshBuilder _deco = new MeshBuilder(), _soft = new MeshBuilder();
        readonly List<Vector3> _bubbles;
        readonly List<Vector3> _used = new List<Vector3>(); // x, z, rayon occupé

        float R() => (float)_rng.NextDouble();
        float R(float a, float b) => a + (b - a) * R();
        static Color C(float r, float g, float b) => new Color(r, g, b, 0f);
        static Color Glow(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        Color Vary(Color c, float k) { float v = R(1f - k, 1f + k); return new Color(c.r * v, c.g * v, c.b * v, c.a); }

        LoomaWaterBed(string universe, int seed, bool light, List<Vector3> bubbles)
        {
            _u = universe; _light = light; _bubbles = bubbles;
            _rng = new System.Random(seed * 313 + 11);
        }

        /// <summary>Construit le fond du niveau. Les points de sortie de bulles sont ajoutés à la liste.</summary>
        public static void Build(Transform parent, LoomaMaterials mats, string universe, int seed, bool light, List<Vector3> bubbles)
        {
            Solids.Clear(); Balls.Clear(); HeartHeight = 0f;
            var bed = new LoomaWaterBed(universe, seed, light, bubbles);
            var carpet = new MeshBuilder();
            bed.Carpet(carpet);
            bed.Decor();
            var ground = new Material(mats.Props) { name = "LOOMA_WaterBedGround" };
            ground.SetFloat("_Detail", 1f);
            ground.SetFloat("_Pebbles", bed.PebblesFor());
            Spawn(parent, "WaterBedGround", carpet, ground);
            var deco = new Material(mats.Creatures) { name = "LOOMA_WaterBedDecor" }; // visible des deux côtés, avec la lumière dansante de l'eau
            deco.SetFloat("_CausticStrength", 0.8f);
            deco.SetFloat("_Detail", 0.8f);
            Spawn(parent, "WaterBedDecor", bed._deco, deco);
            Spawn(parent, "WaterBedSoft", bed._soft, mats.Foliage);      // ondule
            Debug.Log($"[LOOMA] Fond de l'eau ({universe}) : {(carpet.Triangles.Count + bed._deco.Triangles.Count + bed._soft.Triangles.Count) / 3} triangles, {Solids.Count} gros éléments, fond à {LoomaTerrainShape.Height(LoomaTerrainShape.PoolCenter.x, LoomaTerrainShape.PoolCenter.y):F1} m.");
        }

        static void Spawn(Transform parent, string name, MeshBuilder mb, Material mat)
        {
            if (mb.VertexCount == 0 || mat == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("LOOMA_" + name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
        }

        // ------------------------------------------------------------------ Sol

        Ground GroundFor()
        {
            switch (_u)
            {
                case "dimerss": return new Ground { a = C(0.86f, 0.78f, 0.66f), b = C(0.74f, 0.62f, 0.58f), streak = C(0.96f, 0.88f, 0.78f), ripples = 0.8f };
                case "wild_jungle": return new Ground { a = C(0.38f, 0.34f, 0.20f), b = C(0.24f, 0.32f, 0.16f), streak = C(0.52f, 0.46f, 0.28f), ripples = 0.2f };
                case "coral_kingdom": return new Ground { a = C(0.98f, 0.92f, 0.78f), b = C(0.92f, 0.80f, 0.70f), streak = C(1f, 0.98f, 0.90f), ripples = 1f };
                case "frozen_highlands": return new Ground { a = C(0.66f, 0.76f, 0.84f), b = C(0.48f, 0.58f, 0.68f), streak = C(0.90f, 0.96f, 1f), ripples = 0.35f };
                case "mangrove_world": return new Ground { a = C(0.46f, 0.38f, 0.26f), b = C(0.34f, 0.32f, 0.20f), streak = C(0.58f, 0.50f, 0.34f), ripples = 0.45f };
                case "amberfen": return new Ground { a = C(0.40f, 0.24f, 0.12f), b = C(0.56f, 0.36f, 0.14f), streak = C(0.74f, 0.50f, 0.20f), ripples = 0.15f };
                case "moonlit_lake": return new Ground { a = C(0.34f, 0.38f, 0.56f), b = C(0.24f, 0.26f, 0.42f), streak = C(0.52f, 0.60f, 0.82f), ripples = 0.6f };
                case "deep_blue": return new Ground { a = C(0.62f, 0.66f, 0.66f), b = C(0.36f, 0.42f, 0.48f), streak = C(0.80f, 0.82f, 0.78f), ripples = 0.9f };
                case "forgotten_waters": return new Ground { a = C(0.60f, 0.54f, 0.42f), b = C(0.40f, 0.44f, 0.36f), streak = C(0.76f, 0.70f, 0.54f), ripples = 0.3f };
                case "skyfall_springs": return new Ground { a = C(0.78f, 0.82f, 0.80f), b = C(0.56f, 0.66f, 0.72f), streak = C(0.94f, 0.96f, 0.92f), ripples = 0.5f };
                default: return new Ground { a = C(0.52f, 0.50f, 0.40f), b = C(0.34f, 0.40f, 0.26f), streak = C(0.68f, 0.64f, 0.52f), ripples = 0.25f };
            }
        }

        /// <summary>Galets et éclats semés dans le sol, selon l'univers.</summary>
        float PebblesFor()
        {
            switch (_u)
            {
                case "coral_kingdom": return 0.45f;   // éclats de coquille
                case "amberfen": case "mangrove_world": return 0.35f; // vase
                case "stony": case "skyfall_springs": case "wild_jungle": return 1f;
                default: return 0.7f;
            }
        }

        /// <summary>Tapis posé sur le lit, sur la même grille que le terrain ; il passe dessous près des rives, en un bord irrégulier.</summary>
        void Carpet(MeshBuilder mb)
        {
            const float step = 0.2f;
            float half = LoomaTerrainShape.HalfSize;
            Rect r = LoomaTerrainShape.WaterRect;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin + half) / step)), x1 = Mathf.Min(Mathf.RoundToInt(2f * half / step), Mathf.CeilToInt((r.xMax + half) / step));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin + half) / step)), z1 = Mathf.Min(Mathf.RoundToInt(2f * half / step), Mathf.CeilToInt((r.yMax + half) / step));
            var g = GroundFor();
            int w = x1 - x0 + 1, h = z1 - z0 + 1;
            var id = new int[w * h];
            float turn = R() * Mathf.PI;
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = -half + (x0 + i) * step, z = -half + (z0 + j) * step, y = LoomaTerrainShape.Height(x, z), depth = -y;
                    id[j * w + i] = -1;
                    if (depth < 0.25f) continue;
                    float n = LoomaTerrainShape.Fbm(x * 0.55f + 71f, z * 0.55f + 13f), n2 = LoomaTerrainShape.Fbm(x * 1.9f + 9f, z * 1.9f + 57f);
                    float lift = Mathf.Lerp(-0.07f, 0.03f, Mathf.InverseLerp(0.35f + n * 0.5f, 0.85f + n * 0.5f, depth));
                    // rides du sable, courbées par le bruit
                    float wave = Mathf.Sin((x * Mathf.Cos(turn) + z * Mathf.Sin(turn)) * 7f + n * 9f);
                    Color c = Color.Lerp(g.a, g.b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.62f, n)));
                    c = Color.Lerp(c, g.streak, Mathf.Clamp01(wave) * 0.45f * g.ripples + Mathf.Clamp01(n2 - 0.62f) * 1.6f * (1f - g.ripples));
                    c *= 0.9f + 0.2f * n2; c.a = 0f;
                    Vector3 nrm = LoomaTerrainShape.Normal(x, z) + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (wave * 0.16f * g.ripples);
                    id[j * w + i] = mb.AddVertex(new Vector3(x, y + lift, z), nrm.normalized, c);
                }
            for (int j = 0; j < h - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = id[j * w + i], b = id[j * w + i + 1], c = id[(j + 1) * w + i], d = id[(j + 1) * w + i + 1];
                    if (a < 0 || b < 0 || c < 0 || d < 0) continue;
                    mb.AddTriangle(a, c, b);
                    mb.AddTriangle(b, c, d);
                }
        }

        // ------------------------------------------------------------------ Places

        /// <summary>Endroit libre au fond, assez profond et à distance des autres éléments. sea = dans la mer ou le lagon autour du niveau.</summary>
        bool Spot(float minDepth, float room, out Vector3 p, bool sea = false, float clear = 0f)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < 240; i++)
            {
                float x, z;
                if (sea) { float a = R() * Mathf.PI * 2f, d = Mathf.Lerp(16f, 38f, Mathf.Sqrt(R())); x = Mathf.Cos(a) * d; z = Mathf.Sin(a) * d; }
                else { x = Mathf.Lerp(r.xMin, r.xMax, R()); z = Mathf.Lerp(r.yMin, r.yMax, R()); }
                if (sea && LoomaTerrainShape.InsideIsland(x, z, -1f)) continue;
                if (LoomaImmersion.WaterDepthAt(x, z) < minDepth) continue;
                bool free = true;
                foreach (var o in _used) if ((o.x - x) * (o.x - x) + (o.y - z) * (o.y - z) < (o.z + room) * (o.z + room)) { free = false; break; }
                if (!free) continue;
                if (clear > 0f && !sea && (x - _heart.x) * (x - _heart.x) + (z - _heart.z) * (z - _heart.z) < clear * clear) continue;
                _used.Add(new Vector3(x, z, room));
                p = new Vector3(x, LoomaImmersion.VistaHeight(x, z), z);
                return true;
            }
            p = default;
            return false;
        }

        /// <summary>Le grand élément du niveau : au plus profond du bassin, un peu décalé pour laisser la place de nager.</summary>
        Vector3 PutHeart(float off)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter, rad = LoomaTerrainShape.PoolRadii;
            float a = LoomaLayout.Current.camYaw * Mathf.Deg2Rad; // du côté opposé à la caméra d'ouverture : on arrive face à lui
            float x = c.x + Mathf.Sin(a) * rad.x * off, z = c.y + Mathf.Cos(a) * rad.y * off;
            _used.Add(new Vector3(x, z, 0.8f));
            _heart = Heart = new Vector3(x, LoomaTerrainShape.Height(x, z), z);
            HeartHeight = Mathf.Min(1.6f, -_heart.y * 0.6f);
            return _heart;
        }

        Vector3 _heart; // on garde la vue dégagée autour de lui (varech)

        /// <summary>Taille du grand élément : il ne doit pas percer la surface.</summary>
        static float Fit(Vector3 p, float wanted) => Mathf.Min(wanted, -p.y - 0.35f) * 0.86f;

        static void Block(Vector3 p, float r, float height) => Solids.Add(new Vector4(p.x, p.z, r, p.y + height + 0.25f));
        static Vector3 OnBed(float x, float z, float up = 0f) => new Vector3(x, LoomaImmersion.VistaHeight(x, z) + up, z);
        static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));

        // ------------------------------------------------------------------ Éléments

        void Boulder(Vector3 p, float size, Color stone, Color top, float topAmount = 0.8f)
        {
            Color c0 = Vary(stone, 0.12f), dark = c0 * 0.6f;
            var m = Matrix4x4.TRS(p + Vector3.up * size * 0.25f, Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f)), new Vector3(size * R(0.85f, 1.25f), size * R(0.55f, 0.9f), size * R(0.8f, 1.1f)));
            _deco.AddBlob(m, size > 0.4f ? 2 : 1, 0.3f, 1.7f, _rng.Next(900), true, (d, n) =>
            {
                Color c = Color.Lerp(dark, c0, Mathf.Clamp01(n.y * 0.6f + 0.5f));
                c = Color.Lerp(c, top, Mathf.Clamp01((n.y - 0.35f) * 2f) * topAmount); c.a = 0f;
                return c;
            });
            if (size > 0.4f) Block(p, size * 0.85f, size * 0.8f);
        }

        static void Beam(Vector3 mid, Vector3 half, float r)
        {
            for (int i = -3; i <= 3; i++) { Vector3 b = mid + half * (i / 3f); Balls.Add(new Vector4(b.x, b.y, b.z, r)); }
        }

        void Pebbles(int count, Color a, Color b, float min, float max)
        {
            for (int i = 0; i < (_light ? count * 2 / 3 : count); i++)
            {
                if (!Spot(0.45f, 0.05f, out var p)) return;
                float s = R(min, max);
                Color c = Vary(Color.Lerp(a, b, R()), 0.1f); c.a = 0f;
                _deco.AddBlob(Matrix4x4.TRS(p + Vector3.up * s * 0.25f, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(s, s * 0.55f, s * R(0.7f, 1f))), 1, 0.12f, 1.5f, i, false, (d, n) => c * (0.75f + 0.25f * n.y));
            }
        }

        /// <summary>Tube courbe qui passe par des points.</summary>
        void Curve(MeshBuilder mb, float r0, float r1, int seg, Color c0, Color c1, params Vector3[] pts)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float t0 = i / (float)(pts.Length - 1), t1 = (i + 1) / (float)(pts.Length - 1);
                mb.AddTube(pts[i], pts[i + 1], Mathf.Lerp(r0, r1, t0), Mathf.Lerp(r0, r1, t1), seg, Color.Lerp(c0, c1, t0), Color.Lerp(c0, c1, t1), i == pts.Length - 2);
            }
        }

        void Log(Vector3 p, float len, float r, Color bark, Color moss)
        {
            Vector3 d = Dir(R() * Mathf.PI * 2f) * (len * 0.5f), a = OnBed(p.x - d.x, p.z - d.z, r * 0.7f), b = OnBed(p.x + d.x, p.z + d.z, r * 0.9f), m = (a + b) * 0.5f;
            if (LoomaImmersion.WaterDepthAt(a.x, a.z) < r * 2f || LoomaImmersion.WaterDepthAt(b.x, b.z) < r * 2f) return;
            m.y = Mathf.Max(m.y, OnBed(m.x, m.z, r * 0.4f).y);
            Curve(_deco, r, r * 0.72f, 8, bark, Color.Lerp(bark, moss, 0.4f), a, m, b);
            for (int i = 0; i < 3; i++)
            {
                Vector3 q = Vector3.Lerp(a, b, R(0.2f, 0.85f)), side = new Vector3(-d.z, 0f, d.x).normalized * (i % 2 == 0 ? 1f : -1f);
                _deco.AddTube(q, q + side * r * R(2f, 4f) + Vector3.up * r * R(1.5f, 4f), r * 0.3f, r * 0.1f, 5, bark, moss);
            }
            for (int i = 0; i < 9; i++)
                _soft.AddBlade(Vector3.Lerp(a, b, R()) + Vector3.up * r * 0.8f, Vector3.up, Dir(R() * 6f) * 0.2f, R(0.08f, 0.2f), 0.03f, 2, moss, moss * 1.4f, 0.8f, MeshBuilder.GrassProfile);
        }

        void Arch(Vector3 p, float yaw, float width, float height, float r, Color dark, Color light, Color top)
        {
            Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * (width * 0.5f);
            const int n = 9;
            var pts = new Vector3[n + 1];
            float foot0 = OnBed(p.x - side.x, p.z - side.z).y, foot1 = OnBed(p.x + side.x, p.z + side.z).y;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = t * Mathf.PI;
                pts[i] = new Vector3(p.x, 0f, p.z) - side * Mathf.Cos(a) + Vector3.up * (Mathf.Lerp(foot0, foot1, t) - 0.15f + Mathf.Sin(a) * height);
                pts[i] += new Vector3(R(-1f, 1f), R(-0.6f, 0.6f), R(-1f, 1f)) * r * 0.25f;
            }
            for (int i = 0; i < n; i++)
            {
                float k0 = 1f + 0.35f * Mathf.Abs(i / (float)n - 0.5f) * 2f, k1 = 1f + 0.35f * Mathf.Abs((i + 1) / (float)n - 0.5f) * 2f;
                _deco.AddTube(pts[i], pts[i + 1], r * k0, r * k1, 9, Color.Lerp(dark, light, R(0.2f, 0.9f)), Color.Lerp(dark, light, R(0.2f, 0.9f)));
                if (i > 0 && i < n - 1) Balls.Add(new Vector4(pts[i].x, pts[i].y, pts[i].z, r * 1.3f));
                if (i > 1 && i < n - 2) _deco.AddBlob(Matrix4x4.TRS(pts[i] + Vector3.up * r * 0.75f, Quaternion.identity, new Vector3(r * 0.9f, r * 0.35f, r * 0.9f)), 1, 0.2f, 2f, i, false, (d, m) => top);
            }
            Block(OnBed(p.x - side.x, p.z - side.z), r * 1.3f, height * 0.8f);
            Block(OnBed(p.x + side.x, p.z + side.z), r * 1.3f, height * 0.8f);
        }

        void Column(Vector3 p, float h, float r, Color stone, Color worn, bool standing)
        {
            if (standing)
            {
                LoomaLandscapeKit.Cylinder(_deco, p - Vector3.up * 0.1f, r * 1.5f, r * 0.7f + 0.1f, 8, worn, stone);
                for (int i = 0; i < 3; i++) LoomaLandscapeKit.Cylinder(_deco, p + Vector3.up * (r * 0.7f + h * i / 3.3f) + new Vector3(R(-0.1f, 0.1f), 0f, R(-0.1f, 0.1f)) * r, r * (1f - i * 0.04f), h / 3.3f - 0.015f, 10, Color.Lerp(worn, stone, 0.3f + i * 0.3f), stone);
                if (R() < 0.6f) LoomaLandscapeKit.Cylinder(_deco, p + Vector3.up * (r * 0.7f + h * 3f / 3.3f), r * 1.45f, r * 0.6f, 8, stone, stone * 1.05f);
                Block(p, r * 1.5f, h + r);
                return;
            }
            // couchée, en trois tambours
            Vector3 d = Dir(R() * Mathf.PI * 2f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = OnBed(p.x + d.x * h * (i / 3f - 0.5f), p.z + d.z * h * (i / 3f - 0.5f), r * 0.65f), b = a + d * (h / 3f - 0.08f) + Vector3.up * R(-0.05f, 0.08f);
                _deco.AddTube(a, b, r, r * 0.96f, 10, worn, stone, true);
                _deco.AddTube(b, a, r * 0.96f, r, 10, stone, worn, true);
            }
            Block(p, r * 1.6f, r * 1.8f);
        }

        void Crystal(Vector3 p, float size, Color c, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f + R(-0.3f, 0.3f), h = size * (i == 0 ? 1f : R(0.35f, 0.75f)), r = h * R(0.13f, 0.18f);
                Vector3 up = (Vector3.up + Dir(a) * (i == 0 ? 0.08f : R(0.25f, 0.7f))).normalized, b = p + Dir(a) * (i == 0 ? 0f : size * 0.16f) - Vector3.up * 0.05f;
                Color low = c * 0.55f, mid = Vary(c, 0.12f), tip = Color.Lerp(c, Color.white * Mathf.Max(1f, c.maxColorComponent), 0.55f);
                low.a = mid.a = tip.a = 0f;
                _deco.AddTube(b, b + up * h * 0.72f, r, r * 0.9f, 6, low, mid);
                _deco.AddTube(b + up * h * 0.72f, b + up * h, r * 0.9f, 0.004f, 6, mid, tip);
            }
            if (size > 0.7f) Block(p, size * 0.35f, size);
        }

        void BranchCoral(Vector3 p, float size, Color c)
        {
            Color tip = Color.Lerp(c, Color.white, 0.5f); tip.a = 0f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + R(-0.3f, 0.3f);
                Vector3 m = p + (Vector3.up * R(0.45f, 0.6f) + Dir(a) * R(0.15f, 0.4f)) * size;
                _deco.AddTube(p, m, size * 0.07f, size * 0.05f, 5, c * 0.7f, c);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 e = m + (Vector3.up * R(0.25f, 0.5f) + Dir(a + (k - 1) * 0.9f) * R(0.1f, 0.35f)) * size;
                    _deco.AddTube(m, e, size * 0.045f, size * 0.022f, 5, c, tip, true);
                }
            }
        }

        void TableCoral(Vector3 p, float size, Color c)
        {
            _deco.AddTube(p, p + Vector3.up * size * 0.5f, size * 0.16f, size * 0.1f, 7, c * 0.5f, c * 0.8f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 q = p + Vector3.up * size * (0.5f + i * 0.2f) + Dir(R() * 6f) * size * 0.12f * i;
                float r = size * (0.75f - i * 0.25f);
                Color edge = Color.Lerp(c, Color.white, 0.35f); edge.a = 0f;
                _deco.AddBlob(Matrix4x4.TRS(q, Quaternion.Euler(R(-6f, 6f), R(0f, 360f), R(-6f, 6f)), new Vector3(r, size * 0.07f, r)), 2, 0.22f, 2.4f, _rng.Next(500), false, (d, n) => Color.Lerp(c, edge, new Vector2(d.x, d.z).magnitude) * (0.7f + 0.3f * n.y));
            }
            Block(p, size * 0.3f, size * 0.7f);
        }

        void BrainCoral(Vector3 p, float size, Color c)
        {
            _deco.AddBlob(Matrix4x4.TRS(p + Vector3.up * size * 0.3f, Quaternion.identity, new Vector3(size, size * 0.8f, size)), 3, 0.1f, 2f, _rng.Next(500), false, (d, n) =>
            {
                float groove = Mathf.Sin(d.x * 19f + Mathf.Sin(d.z * 13f) * 2f) * Mathf.Sin(d.z * 17f + Mathf.Sin(d.y * 11f) * 2f);
                Color k = Color.Lerp(c * 0.55f, c, Mathf.Clamp01(groove * 1.4f + 0.6f)); k.a = 0f;
                return k;
            });
            if (size > 0.4f) Block(p, size, size);
        }

        void TubeSponge(Vector3 p, float size, Color c)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 b = p + Dir(i * 1.26f) * size * 0.18f;
                float h = size * R(0.5f, 1f), r = size * R(0.09f, 0.13f);
                _deco.AddTube(b, b + Vector3.up * h + Dir(i * 1.26f) * size * 0.12f, r * 0.7f, r, 8, c * 0.6f, c);
                Color rim = Color.Lerp(c, Color.white, 0.3f); rim.a = 0f;
                _deco.AddTube(b + Vector3.up * h + Dir(i * 1.26f) * size * 0.12f, b + Vector3.up * h * 0.7f + Dir(i * 1.26f) * size * 0.08f, r, r * 0.5f, 8, rim, c * 0.25f);
            }
        }

        void Roots(Vector3 p, float reach, float height, float r, int count, Color bark, Color moss)
        {
            Block(p, reach * 0.42f, height);
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f + R(-0.25f, 0.25f), l = reach * R(0.7f, 1.15f);
                Vector3 top = p + Vector3.up * height + Dir(a) * r, mid = OnBed(p.x + Mathf.Cos(a) * l * 0.5f, p.z + Mathf.Sin(a) * l * 0.5f, height * R(0.45f, 0.7f));
                Vector3 bend = OnBed(p.x + Mathf.Cos(a + 0.2f) * l * 0.8f, p.z + Mathf.Sin(a + 0.2f) * l * 0.8f, height * 0.16f), end = OnBed(p.x + Mathf.Cos(a + 0.35f) * l, p.z + Mathf.Sin(a + 0.35f) * l, -0.08f);
                Curve(_deco, r, r * 0.35f, 7, Color.Lerp(bark, moss, 0.25f), bark, top, mid, bend, end);
            }
        }

        void Lantern(Vector3 p, float h, float tilt, Color stone, Color light)
        {
            var q = Quaternion.Euler(0f, R(0f, 360f), 0f);
            Vector3 lean = new Vector3(tilt, 1f, tilt * 0.5f).normalized;
            Color dark = stone * 0.72f; dark.a = 0f;
            LoomaLandscapeKit.Box(_deco, p - Vector3.up * 0.05f, new Vector3(h * 0.42f, h * 0.14f, h * 0.42f), q, stone, dark);
            _deco.AddTube(p + Vector3.up * h * 0.08f, p + lean * h * 0.5f, h * 0.09f, h * 0.08f, 8, dark, stone);
            LoomaLandscapeKit.Box(_deco, p + lean * h * 0.5f, new Vector3(h * 0.36f, h * 0.06f, h * 0.36f), q, stone, dark);
            LoomaLandscapeKit.Box(_deco, p + lean * h * 0.56f, new Vector3(h * 0.24f, h * 0.2f, h * 0.24f), q, light, light * 0.85f);
            LoomaLandscapeKit.Hip(_deco, p + lean * h * 0.76f, h * 0.52f, h * 0.52f, h * 0.2f, 0f, q, stone, dark, h * 0.03f);
            LoomaLandscapeKit.Bush(_deco, p + lean * h * 0.98f, h * 0.05f, stone);
            Block(p, h * 0.25f, h);
        }

        void Torii(Vector3 p, float yaw, float w, float h, Color red, Color dark)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 side = q * Vector3.right * w * 0.5f, lean = Vector3.up + q * new Vector3(0.06f, 0f, 0.05f);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 foot = OnBed(p.x + side.x * i, p.z + side.z * i, -0.1f), top = p + side * i * 0.9f + lean * h;
                _deco.AddTube(foot, foot + (top - foot) * 0.16f, h * 0.06f, h * 0.055f, 8, dark, dark, true);
                _deco.AddTube(foot + (top - foot) * 0.14f, top, h * 0.045f, h * 0.04f, 8, red * 0.6f, red);
                Block(foot, h * 0.08f, h);
            }
            Vector3 c = p + lean * h;
            _deco.AddTube(c - side * 1.35f + Vector3.up * h * 0.05f, c, h * 0.06f, h * 0.05f, 4, red, red); _deco.AddTube(c, c + side * 1.35f + Vector3.up * h * 0.05f, h * 0.05f, h * 0.06f, 4, red, red);
            _deco.AddTube(c - side * 1.42f + Vector3.up * h * 0.12f, c + Vector3.up * h * 0.07f, h * 0.05f, h * 0.045f, 4, dark, dark); _deco.AddTube(c + Vector3.up * h * 0.07f, c + side * 1.42f + Vector3.up * h * 0.12f, h * 0.045f, h * 0.05f, 4, dark, dark);
            Vector3 low = p + lean * h * 0.8f;
            Beam((c + low) * 0.5f, side * 1.3f, h * 0.18f);
            _deco.AddTube(low - side * 1.05f, low + side * 1.05f, h * 0.035f, h * 0.035f, 4, red, red, true);
        }

        /// <summary>Barque ou coque : sections en U, membrures, un trou dans le flanc.</summary>
        void Boat(Vector3 p, float yaw, float len, float roll, Color wood, Color worn, bool mast)
        {
            var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(roll * 0.25f, 0f, roll);
            const int n = 12, m = 8;
            float beam = len * 0.17f, deep = len * 0.16f;
            Vector3 P(int i, int j, float shrink)
            {
                float t = i / (float)n, a = Mathf.Lerp(-1f, 1f, j / (float)m) * 1.45f, s = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t * 0.94f + 0.03f, 0f, 1f)), 0.6f) * shrink;
                float sheer = Mathf.Pow(Mathf.Abs(t - 0.5f) * 2f, 2f) * deep * 0.6f;
                return p + Vector3.up * deep * 0.75f + q * new Vector3(Mathf.Sin(a) * beam * s, -Mathf.Cos(a) * deep * s + sheer, (t - 0.5f) * len);
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    if (i >= 7 && i <= 8 && j <= 1) continue; // brèche : on voit l'intérieur
                    Color c = Color.Lerp(wood, worn, LoomaTerrainShape.Fbm(i * 0.7f + 3f, j * 0.9f + 8f)) * (j % 2 == 0 ? 1f : 0.86f); c.a = 0f;
                    LoomaLandscapeKit.Quad(_deco, P(i, j, 1f), P(i + 1, j, 1f), P(i + 1, j + 1, 1f), P(i, j + 1, 1f), c, P(i, j, 1f) + P(i + 1, j + 1, 1f) - 2f * (p + Vector3.up * deep));
                }
            for (int i = 1; i < n; i += 2)
                for (int j = 0; j < m; j++) _deco.AddTube(P(i, j, 0.97f), P(i, j + 1, 0.97f), len * 0.009f, len * 0.009f, 4, worn, wood);
            for (int j = 0; j <= m; j += m)
                for (int i = 0; i < n; i++) _deco.AddTube(P(i, j, 1.02f), P(i + 1, j, 1.02f), len * 0.012f, len * 0.012f, 5, wood, wood);
            for (int i = 4; i <= 8; i += 4) _deco.AddTube(P(i, 0, 1f), P(i, m, 1f), len * 0.014f, len * 0.014f, 4, worn, worn);
            if (mast)
            {
                Vector3 b = p + Vector3.up * deep * 0.2f, t = b + q * new Vector3(0.12f, 0.62f, 0.1f) * len * 0.8f;
                t.y = Mathf.Min(t.y, -0.4f);
                _deco.AddTube(b, t, len * 0.02f, len * 0.013f, 7, wood, worn, true);
                Vector3 y = Vector3.Lerp(b, t, 0.75f), s = q * Vector3.right * len * 0.2f;
                _deco.AddTube(y - s, y + s * 0.6f, len * 0.009f, len * 0.007f, 5, worn, worn, true);
            }
            for (int k = -1; k <= 1; k++) Block(p + q * Vector3.forward * (k * len * 0.3f), beam * (k == 0 ? 0.95f : 0.7f), deep * 2.3f);
        }

        void StoneHead(Vector3 p, float yaw, float h, Color stone, Color moss)
        {
            var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 9f);
            Color dark = stone * 0.55f; dark.a = 0f;
            void B(float x, float y, float z, float w, float hh, float d, Color c) => LoomaLandscapeKit.Box(_deco, p + q * new Vector3(x, y, z) * h - Vector3.up * 0.1f, new Vector3(w, hh, d) * h, q, c, c * 0.8f);
            B(0f, 0f, 0f, 0.62f, 0.86f, 0.56f, stone);              // tête
            B(0f, 0.60f, -0.30f, 0.60f, 0.10f, 0.12f, stone);       // arcade
            B(0f, 0.34f, -0.32f, 0.13f, 0.28f, 0.14f, stone * 1.05f); // nez
            B(-0.17f, 0.50f, -0.285f, 0.14f, 0.08f, 0.02f, dark); B(0.17f, 0.50f, -0.285f, 0.14f, 0.08f, 0.02f, dark); // yeux
            B(0f, 0.20f, -0.29f, 0.32f, 0.05f, 0.05f, dark);        // bouche
            B(-0.36f, 0.32f, 0f, 0.09f, 0.34f, 0.2f, stone); B(0.36f, 0.32f, 0f, 0.09f, 0.34f, 0.2f, stone); // oreilles
            B(0f, 0.86f, 0f, 0.72f, 0.10f, 0.66f, stone); B(0f, 0.96f, 0f, 0.5f, 0.12f, 0.46f, stone * 1.05f); // coiffe
            for (int i = 0; i < 16; i++)
            {
                Vector3 s = p + q * new Vector3(R(-0.33f, 0.33f), R(0.93f, 1.02f), R(-0.3f, 0.3f)) * h;
                _soft.AddBlade(s, Vector3.up, Dir(R() * 6f) * 0.5f, h * R(0.12f, 0.3f), 0.04f, 3, moss, moss * 1.5f, 1f, MeshBuilder.GrassProfile);
            }
            Block(p, h * 0.42f, h);
        }

        void Chimney(Vector3 p, float h, Color rock, Color hot)
        {
            Vector3 top = p;
            for (int i = 0; i < 4; i++)
            {
                Vector3 n = top + new Vector3(R(-0.06f, 0.06f), h / 4f, R(-0.06f, 0.06f));
                float r0 = h * (0.24f - i * 0.045f), r1 = h * (0.21f - i * 0.045f);
                _deco.AddTube(top, n, r0, r1, 9, Vary(rock, 0.2f), i == 3 ? hot : Vary(rock, 0.2f));
                top = n;
            }
            _deco.AddTube(top, top - Vector3.up * h * 0.1f, h * 0.075f, h * 0.05f, 9, Glow(hot, 1.6f), Glow(hot, 2.4f));
            for (int k = 0; k < 6; k++) _bubbles.Add(top + Vector3.up * 0.05f); // panache serré
            Block(p, h * 0.28f, h);
        }

        void GlowPlant(Vector3 p, float h, Color c)
        {
            Color stem = c * 0.35f; stem.a = 0f;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + R(-0.2f, 0.2f), l = h * R(0.6f, 1f);
                Vector3 tip = p + Vector3.up * l + Dir(a) * l * 0.3f;
                Color bright = Glow(c, 2.2f); stem.a = 0.1f;
                _soft.AddTube(p, tip, 0.012f, 0.007f, 4, stem, new Color(c.r, c.g, c.b, 0.5f));
                bright.a = 0.5f;
                _soft.AddBlob(Matrix4x4.TRS(tip, Quaternion.identity, Vector3.one * h * R(0.07f, 0.11f)), 1, 0f, 1f, 0, false, (d, n) => bright);
            }
        }

        void Leaves(int count, Color a, Color b)
        {
            for (int i = 0; i < (_light ? count * 2 / 3 : count); i++)
            {
                if (!Spot(0.4f, 0.01f, out var p)) return;
                Color c = Vary(Color.Lerp(a, b, R()), 0.12f); c.a = 0f;
                _deco.AddDisc(Matrix4x4.TRS(p + Vector3.up * 0.045f, Quaternion.Euler(R(-14f, 14f), R(0f, 360f), R(-14f, 14f)), new Vector3(1f, 1f, 0.6f)), R(0.06f, 0.12f), 6, 0.5f, 0.01f, c, c * 0.8f, 0f);
            }
        }

        void Grass(int count, float h, Color low, Color tip, float width = 0.03f)
        {
            for (int i = 0; i < (_light ? count * 2 / 3 : count); i++)
            {
                if (!Spot(0.7f, 0.12f, out var p)) return;
                LoomaUnderwaterMeshes.AddRibbonClump(_soft, p - Vector3.up * 0.02f, Mathf.Min(h * R(0.7f, 1.2f), -p.y - 0.2f), 9, width, low, tip, _rng);
            }
        }

        // ------------------------------------------------------------------ Paysages par univers

        void Decor()
        {
            int k = _light ? 2 : 3; // densité
            float yaw = LoomaLayout.Current.camYaw;
            Vector3 p;
            switch (_u)
            {
                case "dimerss":
                {
                    Color stone = C(0.66f, 0.64f, 0.60f), red = C(0.78f, 0.24f, 0.18f), dark = C(0.22f, 0.18f, 0.18f), glow = Glow(C(1f, 0.72f, 0.36f), 1.7f);
                    p = PutHeart(0.36f); float h = Fit(p, 2.4f);
                    Torii(p, yaw, h * 1.05f, h * 0.86f, red, dark);
                    for (int i = 0; i < k * 2; i++) if (Spot(0.95f, 0.5f, out p)) Lantern(p, Mathf.Min(R(0.7f, 1.1f), -p.y - 0.15f), i % 2 == 0 ? 0.28f : 0.05f, stone, i % 3 == 2 ? stone * 0.4f : glow);
                    for (int i = 0; i < k * 3; i++) if (Spot(0.7f, 0.4f, out p)) Boulder(p, R(0.22f, 0.5f), C(0.52f, 0.50f, 0.52f), C(0.44f, 0.54f, 0.34f), 0.6f);
                    Leaves(70, C(0.98f, 0.66f, 0.76f), C(1f, 0.86f, 0.90f)); // pétales tombés
                    Pebbles(50, C(0.92f, 0.90f, 0.86f), C(0.56f, 0.54f, 0.56f), 0.05f, 0.13f);
                    break;
                }
                case "wild_jungle":
                {
                    Color bark = C(0.32f, 0.24f, 0.15f), moss = C(0.24f, 0.44f, 0.16f), stone = C(0.50f, 0.52f, 0.42f);
                    p = PutHeart(0.38f); StoneHead(p, yaw + 8f, Fit(p, 2.0f), stone, moss);
                    for (int i = 0; i < k; i++) if (Spot(1.1f, 0.8f, out p)) Roots(p, R(1.1f, 1.7f), Mathf.Min(R(0.8f, 1.4f), -p.y - 0.2f), R(0.09f, 0.14f), 6, bark, moss);
                    for (int i = 0; i < k * 2; i++) if (Spot(0.7f, 0.45f, out p)) Boulder(p, R(0.3f, 0.6f), stone * 0.85f, moss, 1f);
                    if (Spot(1f, 0.8f, out p)) Column(p, 1.5f, 0.17f, stone, moss, false);
                    Grass(26, 0.9f, C(0.14f, 0.34f, 0.12f), C(0.44f, 0.72f, 0.22f), 0.06f);
                    Leaves(40, C(0.52f, 0.44f, 0.16f), C(0.36f, 0.28f, 0.12f));
                    break;
                }
                case "coral_kingdom":
                {
                    Color[] reef = { C(1f, 0.42f, 0.42f), C(0.98f, 0.62f, 0.24f), C(0.72f, 0.40f, 0.92f), C(0.98f, 0.50f, 0.76f), C(0.96f, 0.86f, 0.36f), C(0.28f, 0.80f, 0.78f) };
                    p = PutHeart(0.34f); Arch(p, yaw, 2.4f, Fit(p, 1.9f), 0.26f, C(0.62f, 0.50f, 0.52f), C(0.90f, 0.72f, 0.66f), reef[3]);
                    for (int s = 0; s < 2; s++) // le bassin, puis le lagon autour
                        for (int i = 0; i < k * (s == 0 ? 8 : 11); i++)
                        {
                            if (!Spot(s == 0 ? 0.6f : 0.9f, 0.32f, out p, s == 1)) continue;
                            Color c = Vary(reef[_rng.Next(reef.Length)], 0.12f);
                            float size = Mathf.Min(R(0.4f, 0.95f), LoomaTerrainShape.WaterLevel - p.y - 0.15f);
                            switch (i % 5)
                            {
                                case 0: TableCoral(p, size, c); break;
                                case 1: BrainCoral(p, size * 0.55f, c); break;
                                case 2: TubeSponge(p, size, c); if (size > 0.5f) Block(p, size * 0.3f, size); break;
                                case 3: LoomaUnderwaterMeshes.AddSeaFan(_soft, p, size, c, R(0f, 180f)); break;
                                default: BranchCoral(p, size, c); if (size > 0.5f) Block(p, size * 0.4f, size); break;
                            }
                        }
                    Pebbles(24, C(1f, 0.94f, 0.86f), C(0.98f, 0.78f, 0.70f), 0.05f, 0.1f);
                    break;
                }
                case "frozen_highlands":
                {
                    Color ice = new Color(0.62f, 0.90f, 1.1f, 0f), stone = C(0.42f, 0.48f, 0.56f), snow = C(0.92f, 0.97f, 1f);
                    p = PutHeart(0.36f); Crystal(p, Fit(p, 2.3f), Glow(ice, 1.25f), 8);
                    for (int i = 0; i < k * 4; i++) if (Spot(0.8f, 0.45f, out p)) Crystal(p, Mathf.Min(R(0.4f, 1.1f), -p.y - 0.15f), ice, 5);
                    for (int i = 0; i < k * 3; i++) if (Spot(0.7f, 0.45f, out p)) Boulder(p, R(0.25f, 0.6f), stone, snow, 0.75f);
                    if (Spot(1f, 0.7f, out p)) Log(p, 1.8f, 0.12f, C(0.42f, 0.40f, 0.40f), snow);
                    Pebbles(50, C(0.80f, 0.88f, 0.94f), stone, 0.05f, 0.14f);
                    break;
                }
                case "mangrove_world":
                {
                    Color bark = C(0.40f, 0.30f, 0.20f), moss = C(0.42f, 0.46f, 0.20f), shell = C(0.78f, 0.74f, 0.68f);
                    p = PutHeart(0.38f); Roots(p, 1.7f, Fit(p, 1.9f), 0.13f, 9, bark, moss);
                    for (int i = 0; i < k * 3; i++) if (Spot(0.7f, 0.5f, out p)) Roots(p, R(0.6f, 1.1f), Mathf.Min(R(0.6f, 1.2f), -p.y - 0.1f), R(0.05f, 0.08f), 6, bark, moss);
                    for (int i = 0; i < k * 4; i++) // bancs d'huîtres
                    {
                        if (!Spot(0.5f, 0.3f, out p, i % 3 == 2)) continue;
                        Boulder(p, 0.24f, C(0.40f, 0.36f, 0.30f), moss, 0.4f);
                        for (int j = 0; j < 7; j++) LoomaUnderwaterMeshes.AddMusselShell(_deco, p + Dir(j * 0.9f) * R(0.05f, 0.24f) + Vector3.up * R(0.05f, 0.18f), R(0.12f, 0.2f), R(0f, 360f), shell);
                    }
                    if (Spot(0.9f, 0.7f, out p)) Log(p, 1.9f, 0.14f, bark, moss);
                    Grass(30, 0.5f, C(0.26f, 0.38f, 0.14f), C(0.62f, 0.70f, 0.30f), 0.022f);
                    Leaves(45, C(0.72f, 0.56f, 0.20f), C(0.44f, 0.36f, 0.16f));
                    break;
                }
                case "amberfen":
                {
                    Color bog = C(0.20f, 0.13f, 0.09f), gold = C(0.86f, 0.58f, 0.18f), amber = Glow(C(1f, 0.58f, 0.14f), 1.6f);
                    p = PutHeart(0.34f); Roots(p, 1.9f, Fit(p, 1.5f), 0.16f, 8, bog, gold * 0.6f);
                    _deco.AddTube(p + Vector3.up * 0.1f, p + Vector3.up * Fit(p, 2.1f) + Vector3.right * 0.25f, 0.34f, 0.24f, 10, bog, bog * 1.6f, true); // souche engloutie
                    Block(p, 0.4f, Fit(p, 2.1f));
                    for (int i = 0; i < k + 1; i++) if (Spot(0.9f, 0.7f, out p)) Log(p, R(1.4f, 2.4f), R(0.11f, 0.2f), bog, gold * 0.7f);
                    for (int i = 0; i < k * 2; i++) if (Spot(0.8f, 0.4f, out p)) Crystal(p, R(0.2f, 0.42f), amber, 4); // éclats d'ambre
                    Leaves(110, C(0.96f, 0.66f, 0.16f), C(0.80f, 0.34f, 0.10f));
                    Grass(22, 0.7f, C(0.36f, 0.26f, 0.08f), C(0.90f, 0.66f, 0.22f), 0.025f);
                    break;
                }
                case "moonlit_lake":
                {
                    Color wood = C(0.36f, 0.30f, 0.34f), worn = C(0.24f, 0.30f, 0.38f), moon = C(0.45f, 0.75f, 1f), violet = C(0.70f, 0.50f, 1f);
                    p = PutHeart(0.34f); Boat(p, yaw + 62f, 2.7f, 14f, wood, worn, false);
                    for (int i = 0; i < k * 8; i++) if (Spot(0.6f, 0.25f, out p)) GlowPlant(p, Mathf.Min(R(0.35f, 0.9f), -p.y - 0.15f), i % 3 == 0 ? violet : moon);
                    for (int i = 0; i < k * 2; i++) if (Spot(0.8f, 0.45f, out p)) Boulder(p, R(0.25f, 0.55f), C(0.34f, 0.36f, 0.50f), C(0.40f, 0.62f, 0.72f), 0.6f);
                    for (int i = 0; i < k; i++) if (Spot(0.9f, 0.4f, out p)) Crystal(p, R(0.3f, 0.6f), Glow(moon, 1.5f), 5);
                    Pebbles(40, Glow(C(0.60f, 0.80f, 1f), 1.4f), C(0.36f, 0.40f, 0.56f), 0.04f, 0.09f);
                    break;
                }
                case "deep_blue":
                {
                    Color wood = C(0.34f, 0.27f, 0.22f), worn = C(0.30f, 0.40f, 0.38f), rock = C(0.24f, 0.26f, 0.32f), hot = C(1f, 0.46f, 0.16f);
                    p = PutHeart(0.28f); Boat(p, yaw + 55f, 3.6f, 20f, wood, worn, true);
                    for (int s = 0; s < 2; s++)
                    {
                        for (int i = 0; i < k + s * 2; i++) if (Spot(1.1f, 0.6f, out p, s == 1)) Chimney(p, Mathf.Min(R(0.7f, 1.6f), -p.y - 0.4f), rock, hot);
                        for (int i = 0; i < k * (2 + s * 3); i++) if (Spot(0.8f, 0.5f, out p, s == 1)) Boulder(p, R(0.3f, 0.7f + s * 0.8f), rock * 1.3f, C(0.36f, 0.30f, 0.44f), 0.5f);
                        for (int i = 0; i < k * (3 + s * 5); i++) // forêt de varech
                            if (Spot(1.2f, 0.3f, out p, s == 1, 2.6f)) LoomaUnderwaterMeshes.AddRibbonClump(_soft, p, Mathf.Min(-p.y - 0.25f, R(1.8f, 4f)), 5, 0.12f, C(0.28f, 0.24f, 0.08f), C(0.72f, 0.60f, 0.20f), _rng);
                        for (int i = 0; i < k * 3; i++) if (Spot(0.9f, 0.3f, out p, s == 1)) TubeSponge(p, R(0.3f, 0.7f), i % 2 == 0 ? C(0.92f, 0.44f, 0.34f) : C(0.42f, 0.52f, 0.92f));
                    }
                    break;
                }
                case "forgotten_waters":
                {
                    Color stone = C(0.74f, 0.68f, 0.56f), worn = C(0.44f, 0.50f, 0.40f), glyph = Glow(C(0.30f, 0.95f, 0.88f), 2.2f);
                    p = PutHeart(0.38f); float h = Fit(p, 2.2f);
                    Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.95f;
                    for (int i = -1; i <= 1; i += 2) Column(OnBed(p.x + side.x * i, p.z + side.z * i), h * 0.86f, 0.18f, stone, worn, true);
                    LoomaLandscapeKit.Box(_deco, p + Vector3.up * h * 0.9f, new Vector3(2.5f, 0.24f, 0.4f), Quaternion.Euler(0f, yaw, 2f), stone, worn); // linteau
                    Beam(p + Vector3.up * (h * 0.9f + 0.12f), side * 1.25f, 0.22f);
                    for (int i = 0; i < 5; i++) LoomaLandscapeKit.Box(_deco, p + side * ((i - 2) * 0.42f) + Vector3.up * (h * 0.9f + 0.07f), new Vector3(0.1f, 0.12f, 0.43f), Quaternion.Euler(0f, yaw, 0f), glyph, glyph);
                    for (int i = 0; i < k * 3; i++) if (Spot(0.9f, 0.55f, out p)) Column(p, Mathf.Min(R(0.8f, 1.7f), -p.y - 0.3f), R(0.12f, 0.19f), stone, worn, i % 2 == 0);
                    for (int i = 0; i < k * 4; i++) // dalles gravées
                    {
                        if (!Spot(0.7f, 0.35f, out p)) continue;
                        var q = Quaternion.Euler(R(-5f, 5f), R(0f, 360f), R(-5f, 5f)); float s = R(0.45f, 0.75f);
                        LoomaLandscapeKit.Box(_deco, p - Vector3.up * 0.02f, new Vector3(s, 0.1f, s), q, stone * 0.95f, worn);
                        if (i % 2 == 0) LoomaLandscapeKit.Box(_deco, p + Vector3.up * 0.075f, new Vector3(s * 0.5f, 0.015f, s * 0.08f), q, glyph, glyph);
                    }
                    break;
                }
                case "skyfall_springs":
                {
                    Color rock = C(0.62f, 0.60f, 0.64f), pale = C(0.88f, 0.88f, 0.84f), moss = C(0.46f, 0.68f, 0.40f), aqua = Glow(C(0.50f, 0.95f, 0.92f), 1.4f);
                    p = PutHeart(0.28f); Arch(p, yaw, 2.6f, Fit(p, 2.1f), 0.24f, rock, pale, moss);
                    if (Spot(1.1f, 0.7f, out p)) Arch(p, yaw + 60f, 1.5f, Mathf.Min(1.1f, -p.y - 0.3f), 0.15f, rock, pale, moss);
                    for (int i = 0; i < k * 3; i++) if (Spot(0.8f, 0.4f, out p)) Crystal(p, Mathf.Min(R(0.3f, 0.9f), -p.y - 0.15f), aqua, 5);
                    for (int i = 0; i < k + 1; i++) // sources : des bulles montent du sable
                    {
                        if (!Spot(0.9f, 0.4f, out p)) continue;
                        for (int j = 0; j < 7; j++) Boulder(OnBed(p.x + Mathf.Cos(j * 0.9f) * 0.3f, p.z + Mathf.Sin(j * 0.9f) * 0.3f), R(0.08f, 0.14f), pale, moss, 0.3f);
                        for (int j = 0; j < 7; j++) _bubbles.Add(p + Vector3.up * 0.06f + Dir(j) * 0.1f);
                    }
                    for (int i = 0; i < k * 2; i++) if (Spot(0.7f, 0.45f, out p)) Boulder(p, R(0.25f, 0.55f), rock, moss, 0.6f);
                    Pebbles(50, pale, rock, 0.05f, 0.13f);
                    break;
                }
                default: // stony
                {
                    Color stone = C(0.50f, 0.52f, 0.48f), moss = C(0.30f, 0.50f, 0.20f), bark = C(0.34f, 0.26f, 0.18f);
                    p = PutHeart(0.38f); Arch(p, yaw, 2.1f, Fit(p, 1.6f), 0.3f, stone * 0.7f, stone * 1.15f, moss);
                    for (int i = 0; i < k * 4; i++) if (Spot(0.75f, 0.5f, out p)) Boulder(p, Mathf.Min(R(0.28f, 0.85f), -p.y * 0.7f), stone, moss);
                    for (int i = 0; i < k; i++) if (Spot(0.95f, 0.8f, out p)) Log(p, R(1.4f, 2.3f), R(0.1f, 0.18f), bark, moss);
                    Pebbles(80, C(0.68f, 0.66f, 0.60f), C(0.40f, 0.42f, 0.40f), 0.05f, 0.16f);
                    Grass(20, 0.8f, C(0.12f, 0.34f, 0.14f), C(0.46f, 0.76f, 0.30f));
                    break;
                }
            }
        }
    }
}
