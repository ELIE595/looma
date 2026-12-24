using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Matériaux partagés du niveau.</summary>
    public class LoomaMaterials
    {
        public Material Ground, Props, Foliage, Creatures, Water, Unlit;
        public Material Terrain; // sol texturé (null = sol coloré par sommets)
    }

    /// <summary>Points d'intérêt produits par le constructeur (pour placer les animaux).</summary>
    public class LoomaEnvironmentResult
    {
        public readonly List<Vector3> FlowerPoints = new List<Vector3>();
        public readonly List<Vector3> LilyAnchors = new List<Vector3>();
        public readonly List<Vector3> BankPerches = new List<Vector3>();
        public readonly List<Vector3> KingfisherPerches = new List<Vector3>(); // bout de branches au-dessus de l'eau
        public readonly List<Vector3> BaskRocks = new List<Vector3>();          // dessus des rochers à tortue, dans l'étang
        public readonly List<Vector3> SalamanderHomes = new List<Vector3>();    // tas de feuilles au bord de l'eau
        public readonly List<Vector3> ShrimpPockets = new List<Vector3>();      // creux entre les racines immergées
        public readonly List<Vector3> TreeBases = new List<Vector3>();          // pied des arbres (l'écureuil y grimpe)
        public readonly List<Vector3> ReedPoints = new List<Vector3>();
        public Vector3 LogStart, LogEnd;
        public float LogRadius;
    }

    /// <summary>
    /// Construit le diorama Stony 01 de façon procédurale : terrain et falaises, rochers, arbres,
    /// buissons, herbes, fougères, fleurs, champignons, tronc mort, galets et herbiers.
    /// Les maillages statiques sont fusionnés par matériau pour limiter les draw calls sur mobile.
    /// </summary>
    public partial class LoomaEnvironmentBuilder
    {
        readonly LoomaMaterials _m;
        readonly System.Random _rng;
        readonly Transform _root;
        readonly LoomaEnvironmentResult _res = new LoomaEnvironmentResult();

        MeshBuilder _props;    // rochers, troncs, galets, champignons (fixes)
        MeshBuilder _foliage;  // herbe, fougères, feuillages, fleurs (vent)
        readonly List<Vector2> _occupied = new List<Vector2>();
        readonly IEnumerable<LoomaNatureAsset> _natureAssets;
        LoomaNatureLibrary _nat; // assets réalistes (Blender + textures) ; procédural en secours

        // Vue caméra : on garde le premier plan dégagé (pas de grands arbres devant le bassin).
        static Vector3 CamT => LoomaLayout.Current.camTarget;
        static bool InFrontView(float x, float z) => z < CamT.z - 1.7f && x > CamT.x - 9.1f && x < CamT.x + 8.9f;

        // Cascade : on garde dégagés ses abords et la ligne de vue depuis la caméra de jeu (pas de grand arbre devant).
        // position de la caméra de jeu vue de dessus (cible − direction × distance × cos 42°)
        static Vector2 CamXZ
        {
            get
            {
                var l = LoomaLayout.Current;
                float yaw = l.camYaw * Mathf.Deg2Rad, flat = l.camDistance * Mathf.Cos(42f * Mathf.Deg2Rad);
                return new Vector2(l.camTarget.x - Mathf.Sin(yaw) * flat, l.camTarget.z - Mathf.Cos(yaw) * flat);
            }
        }
        /// <summary>
        /// Grand arbre entre la caméra de jeu et le bassin (vu de dessus) : il cacherait l'eau. Captures du 23/12 : un sapin
        /// de Frozen Highlands et un palétuvier de Mangrove couvraient le bord du bassin.
        /// </summary>
        static bool HidesPool(float x, float z)
        {
            Vector2 cam = CamXZ, pc = LoomaTerrainShape.PoolCenter, to = pc - cam;
            float len = to.magnitude;
            if (len < 0.01f) return false;
            Vector2 d = to / len, p = new Vector2(x, z) - cam;
            float along = Vector2.Dot(p, d), perp = Mathf.Abs(p.x * -d.y + p.y * d.x);
            float r = Mathf.Max(LoomaTerrainShape.PoolRadii.x, LoomaTerrainShape.PoolRadii.y);
            return along > 0f && along < len && perp < r + 0.8f;
        }
        static bool FallView(float x, float z)
        {
            Vector2 s = LoomaTerrainShape.SpringPos, p = new Vector2(x, z) - s;
            if (p.sqrMagnitude < 2.4f * 2.4f) return true;
            Vector2 d = (CamXZ - s).normalized;
            float along = Vector2.Dot(p, d);
            float perp = Mathf.Abs(p.x * -d.y + p.y * d.x);
            return along > 0f && along < 7f && perp < 1.6f + along * 0.12f;
        }

        public LoomaEnvironmentBuilder(LoomaMaterials materials, int seed, Transform root, IEnumerable<LoomaNatureAsset> natureAssets = null)
        {
            _m = materials;
            _rng = new System.Random(seed);
            _root = root;
            _natureAssets = natureAssets;
        }

        /// <summary>Nombre d'objets et de triangles des assets réalistes placés (pour le budget mobile).</summary>
        public int NatureInstances => _nat != null ? _nat.Instances : 0;
        public int NatureTriangles => _nat != null ? _nat.Triangles : 0;

        Quaternion Yaw() => Quaternion.Euler(0f, R(0f, 360f), 0f);

        /// <summary>Place un asset réaliste posé au sol, mis à l'échelle pour atteindre une hauteur cible.</summary>
        GameObject PlaceByHeight(LoomaNatureAsset a, Vector3 p, float targetHeight, bool shadows, float sink = 0.04f)
        {
            float h = Mathf.Max(0.01f, LoomaNatureLibrary.Size(a).y);
            float s = targetHeight / h;
            return _nat.Place(a, p - Vector3.up * (sink * targetHeight), Yaw(), Vector3.one * s, shadows, targetHeight < 0.6f);
        }

        float R() => (float)_rng.NextDouble();
        float R(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        public LoomaEnvironmentResult Build()
        {
            BuildSkirt();

            _props = new MeshBuilder();
            _foliage = new MeshBuilder();
            _nat = new LoomaNatureLibrary(_natureAssets, _root);

            BuildSpringRocks();
            BuildLog();
            BuildKingfisherPerches(LoomaLayout.Current.kingfishers > 0 ? 3 : 0);
            BuildBaskingRocks(LoomaLayout.Current.baskingRocks);
            FindSalamanderHomes(LoomaLayout.Current.salamanders);
            BuildRootMaze(LoomaLayout.Current.rootWalls);
            if (LoomaLayout.Current.universe == "dimerss") BuildDimerssProps(); // avant le reste : il réserve sa place
            BuildLandscape(); // montagnes et village : avant les rochers et les arbres, ils réservent leur place
            BuildRocks(46);
            BuildStreamStones(26);
            if (LoomaLayout.Current.universe == "skyfall_springs") BuildFloatingIslets(9); // îlots flottants autour de l'île
            if (LoomaLayout.Current.universe == "forgotten_waters") BuildRuins(28); // ruines oubliées : colonnes brisées, linteaux, marches
            BuildSteppingStones();
            BuildBankWood();
            BuildSecondTrunk();
            bool glade = LoomaLayout.Current.shadedGlade; // sous-bois : canopée dense autour de l'étang
            bool reef = LoomaLayout.Current.universe == "coral_kingdom"; // île de lagon : peu d'arbres, des cocotiers à la place
            bool frozen = LoomaLayout.Current.universe == "frozen_highlands"; // hautes terres : épicéas enneigés à la place des feuillus
            bool mangrove = LoomaLayout.Current.universe == "mangrove_world"; // palétuviers sur racines échasses au bord de l'eau
            bool ocean = LoomaLayout.Current.universe == "deep_blue"; // îlot du large : rochers, presque pas d'arbres, coraux et gorgones
            bool crown = LoomaLayout.Current.universe == "stony"; // v1.4 : couronne d'arbres qui encadre le diorama (planches Stony)
            if (crown) BuildTreeCrown(); // d'abord : elle réserve le pourtour
            BuildTrees(ocean ? 0 : reef || frozen || mangrove ? 5 : glade ? (crown ? 20 : 30) : crown ? 10 : 20);
            if (!crown) BuildEdgeTrees(ocean ? 2 : reef || frozen ? 6 : glade ? 16 : 10);
            if (frozen) BuildSpruceAndIce();
            if (mangrove) BuildMangroves(22);
            if (LoomaLayout.Current.universe == "dimerss" && !LoomaImmersion.Available(LoomaLayout.Current)) BuildBlossoms(); // (essai Dimerss 01 : vrais cerisiers)
            if (LoomaLayout.Current.universe == "wild_jungle") BuildJungle();
            if (reef || ocean) BuildCoralAndPalms(); // coraux sous l'eau, cocotiers // lianes, grandes feuilles, héliconias // Dimerss : houppiers de cerisiers en fleurs
            FinishLandscape(); // village dans les places laissées libres par les arbres
            BuildBushes(glade ? 42 : 36);
            BuildFerns(glade ? 85 : 70);
            BuildTreeUndergrowth(2);
            BuildUndergrowth(90);
            BuildGroundBranches(12);
            BuildFlowers(80);
            BuildFlowerPatches(12);
            BuildIris(9);
            BuildMushrooms(12);
            BuildPebbles(110);
            BuildShoreline(280);
            BuildWaterPlants(28);
            BuildRapids();
            BuildGrass(Mathf.RoundToInt((_m.Terrain != null ? 520 : 1100) * LoomaWebProfile.GrassFactor)); // le sol texturé porte déjà le détail de l'herbe
            CollectReedPoints(LoomaLayout.Current.reeds);
            CollectLilyAnchors(LoomaLayout.Current.lilyPads);
            BuildTerrain(); // en dernier : la terre sous les arbres dépend de leur position

            Spawn("Props", _props.ToMesh("LOOMA_Props"), _m.Props, true);
            Spawn("Foliage", _foliage.ToMesh("LOOMA_Foliage"), _m.Foliage, true);
            return _res;
        }

        GameObject Spawn(string name, Mesh mesh, Material mat, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            go.isStatic = false;
            return go;
        }

        // ------------------------------------------------------------------ Terrain

        void BuildTerrain()
        {
            const float step = 0.2f;
            float half = LoomaTerrainShape.HalfSize;
            int n = Mathf.RoundToInt(2f * half / step) + 1;
            var mb = new MeshBuilder();
            for (int zi = 0; zi < n; zi++)
            for (int xi = 0; xi < n; xi++)
            {
                float x = -half + xi * step, z = -half + zi * step;
                float h = LoomaTerrainShape.Height(x, z);
                Vector3 nrm = LoomaTerrainShape.Normal(x, z);
                mb.AddVertex(new Vector3(x, h, z), nrm, _m.Terrain != null ? GroundWeights(x, z, h, nrm) : GroundColor(x, z, h, nrm));
            }
            for (int zi = 0; zi < n - 1; zi++)
            for (int xi = 0; xi < n - 1; xi++)
            {
                int i0 = zi * n + xi, i1 = i0 + 1, i2 = i0 + n, i3 = i2 + 1;
                mb.AddTriangle(i0, i2, i1);
                mb.AddTriangle(i1, i2, i3);
            }
            Spawn("Terrain", mb.ToMesh("LOOMA_Terrain"), _m.Terrain != null ? _m.Terrain : _m.Ground, true);
        }

        readonly List<Vector4> _treeSpots = new List<Vector4>(); // x, z, rayon du houppier

        /// <summary>
        /// Poids des couches du sol texturé (R terre, G mousse, B galets, A vase ; herbe = le reste) :
        /// galets au fond de l'eau, vase sur la berge, mousse près de l'eau et à l'ombre, terre sous les arbres.
        /// </summary>
        Color GroundWeights(float x, float z, float h, Vector3 n)
        {
            float n1 = LoomaTerrainShape.Fbm(x * 0.35f + 40f, z * 0.35f + 12f);
            float n2 = LoomaTerrainShape.Fbm(x * 1.3f + 7f, z * 1.3f + 3f);
            float slope = 1f - n.y;
            float soil = 0f, moss = 0f, pebble = 0f, mud = 0f;
            if (h < -0.06f)
            {
                pebble = Mathf.Lerp(0.75f, 1f, n2);
                mud = Mathf.Clamp01(-h - 0.7f) * 0.5f * (1f - n2);
                moss = Mathf.Clamp01(-h - 1.1f) * 0.4f;
            }
            else if (h < 0.22f)
            {
                float t = Mathf.InverseLerp(-0.06f, 0.22f, h);
                mud = (1f - t) * 0.9f;
                pebble = (1f - t) * 0.35f * n2;
                moss = t * 0.75f;
            }
            else
            {
                moss = Mathf.Clamp01(1f - (h - 0.22f) / 0.9f) * 0.55f + Mathf.Clamp01(n1 * 1.8f - 0.95f) * 0.6f;
                soil = Mathf.Clamp01((slope - 0.3f) * 2.5f) + Mathf.Clamp01((0.32f - n2) * 2f) * 0.35f;
                foreach (var t in _treeSpots)
                {
                    float d = new Vector2(x - t.x, z - t.y).magnitude / t.z;
                    if (d < 1f) { soil = Mathf.Max(soil, (1f - d) * 1.1f); moss = Mathf.Max(moss, Mathf.Clamp01(1.3f - d) * 0.45f); }
                }
            }
            // paroi de la cascade : pierre mouillée et mousse plutôt que de l'herbe
            Vector2 fb = LoomaTerrainShape.FallBackDir, rel = new Vector2(x, z) - LoomaTerrainShape.SpringPos;
            float fAlong = Vector2.Dot(rel, fb), fLat = Mathf.Abs(rel.x * -fb.y + rel.y * fb.x);
            if (fAlong > 0.1f && fAlong < 1.4f && fLat < 2.2f && h > -0.06f)
            {
                float wall = Mathf.Clamp01((slope - 0.15f) * 3f) * (1f - Mathf.Clamp01((fLat - 1.4f) / 0.8f));
                pebble = Mathf.Max(pebble, wall * 0.85f);
                moss = Mathf.Max(moss, wall * 0.35f * n2);
                soil *= 1f - wall;
            }
            if (h >= 0.22f)
            {
                float trail = TrailMask(x, z) * Mathf.Clamp01(1f - (slope - 0.25f) * 3f);
                if (trail > 0f)
                {
                    // terre battue au centre, quelques galets sur les bords, l'herbe reprend doucement
                    // terre battue claire (terre + un peu de galets), pas une tranchée sombre
                    // gravier clair et terre battue : le chemin se lit tout de suite
                    pebble = Mathf.Max(pebble, trail * 0.75f);
                    soil = Mathf.Max(soil, trail * 0.4f + Mathf.Clamp01(trail * (1f - trail) * 2.2f) * n2 * 0.3f);
                    moss *= 1f - trail;
                }
            }
            soil = Mathf.Clamp01(soil); moss = Mathf.Clamp01(moss);
            float sum = soil + moss + pebble + mud;
            if (sum > 1f) { soil /= sum; moss /= sum; pebble /= sum; mud /= sum; }
            return new Color(soil, moss, pebble, mud);
        }

        Color GroundColor(float x, float z, float h, Vector3 n)
        {
            float n1 = LoomaTerrainShape.Fbm(x * 0.35f + 40f, z * 0.35f + 12f);
            float n2 = LoomaTerrainShape.Fbm(x * 1.3f + 7f, z * 1.3f + 3f);
            float slope = 1f - n.y;
            Color c;
            if (h < -0.06f)
            {
                // lit de la rivière : sable clair et galets
                c = Color.Lerp(LoomaPalette.Sand, LoomaPalette.StoneDark, Mathf.Clamp01(n2 * 1.2f - 0.2f));
                c = Color.Lerp(c, LoomaPalette.Moss * 0.8f, Mathf.Clamp01(-h - 0.9f) * 0.6f);
            }
            else if (h < 0.16f)
            {
                // berge humide
                float t = Mathf.InverseLerp(-0.06f, 0.16f, h);
                c = Color.Lerp(LoomaPalette.SoilDark, LoomaPalette.Moss, t);
                c = Color.Lerp(c, LoomaPalette.StoneDark, n2 * 0.35f);
            }
            else
            {
                c = Color.Lerp(LoomaPalette.Emerald, LoomaPalette.MossLight, Mathf.Clamp01(n1 * 1.6f - 0.45f));
                c = Color.Lerp(c, LoomaPalette.EmeraldDeep, Mathf.Clamp01((0.45f - n2) * 1.5f));
                c = Color.Lerp(c, LoomaPalette.Stone, Mathf.Clamp01((slope - 0.35f) * 3f));
            }
            c.a = 0f;
            return c;
        }

        /// <summary>
        /// Tranche du diorama sur les 4 côtés (v1.4, d'après les planches de l'Art Bible) : liseré d'herbe qui déborde un peu,
        /// bande de terre sombre traversée de racines, puis terre brune où s'enchâssent de grosses pierres arrondies,
        /// de plus en plus serrées et grosses vers le bas. Les pierres sont en relief (vrais sommets décalés, normales recalculées).
        /// </summary>
        void BuildSkirt()
        {
            float half = LoomaTerrainShape.HalfSize;
            const float step = 0.14f;
            int n = Mathf.RoundToInt(2f * half / step) + 1;
            const int rows = 36;
            // matériau à part : la tranche est sous le niveau de l'eau, mais elle est hors de l'eau (pas de teinte ni de caustiques)
            var cliffs = new Material(_m.Ground) { name = "LOOMA_Cliffs" };
            cliffs.SetFloat("_CausticStrength", 0f);
            float bottom = LoomaTerrainShape.SkirtBottom;
            var pos = new Vector3[n, rows + 1];
            var col = new Color[n, rows + 1];

            // un maillage par côté : en vue de jeu, les côtés hors champ ne sont pas dessinés
            void Side(System.Func<float, Vector2> at, Vector3 outward, int sideSeed)
            {
                var mb = new MeshBuilder();
                for (int i = 0; i < n; i++)
                {
                    float u = -half + i * step;
                    Vector2 p = at(u);
                    float top = LoomaTerrainShape.Height(p.x, p.y);
                    for (int r = 0; r <= rows; r++)
                    {
                        float t = r / (float)rows;
                        float y = Mathf.Lerp(top, bottom, Mathf.Pow(t, 1.15f)); // un peu plus de rangées en haut (herbe, racines)
                        float bulge = SkirtSample(u, y, top, bottom, sideSeed, out Color c);
                        float wobble = (Mathf.PerlinNoise(u * 0.7f + sideSeed * 9f, y * 1.1f) - 0.5f) * 0.12f * t;
                        pos[i, r] = new Vector3(p.x, y, p.y) + outward * (bulge + wobble);
                        col[i, r] = c;
                    }
                }
                const int start = 0;
                for (int i = 0; i < n; i++)
                    for (int r = 0; r <= rows; r++)
                    {
                        // normale par différences finies : les pierres en relief accrochent la lumière
                        Vector3 du = pos[Mathf.Min(i + 1, n - 1), r] - pos[Mathf.Max(i - 1, 0), r];
                        Vector3 dv = pos[i, Mathf.Min(r + 1, rows)] - pos[i, Mathf.Max(r - 1, 0)];
                        Vector3 nrm = Vector3.Cross(du, dv).normalized;
                        if (Vector3.Dot(nrm, outward) < 0f) nrm = -nrm;
                        nrm = Vector3.Slerp(outward, nrm, 0.85f);
                        mb.AddVertex(pos[i, r], nrm, col[i, r]);
                    }
                for (int i = 0; i < n - 1; i++)
                for (int r = 0; r < rows; r++)
                {
                    int a = start + i * (rows + 1) + r;
                    int b = a + 1;
                    int c = a + rows + 1;
                    int d = c + 1;
                    // ordre choisi pour que la face visible regarde vers l'extérieur
                    if (Vector3.Dot(Vector3.Cross(mb.Vertices[b] - mb.Vertices[a], mb.Vertices[c] - mb.Vertices[a]), outward) > 0f)
                    {
                        mb.AddTriangle(a, b, c);
                        mb.AddTriangle(c, b, d);
                    }
                    else
                    {
                        mb.AddTriangle(a, c, b);
                        mb.AddTriangle(c, d, b);
                    }
                }
                Spawn("Cliffs_" + sideSeed, mb.ToMesh("LOOMA_Cliffs_" + sideSeed), cliffs, false);
            }

            Side(s => new Vector2(s, -half), Vector3.back, 1);
            Side(s => new Vector2(s, half), Vector3.forward, 2);
            Side(s => new Vector2(-half, s), Vector3.left, 3);
            Side(s => new Vector2(half, s), Vector3.right, 4);
        }

        static float Hash(int a, int b, int c)
        {
            float h = Mathf.Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        static readonly Color SkirtSoil = new Color(0.45f, 0.31f, 0.19f);
        static readonly Color SkirtSoilDark = new Color(0.29f, 0.19f, 0.12f);
        static readonly Color SkirtRoot = new Color(0.50f, 0.36f, 0.23f);
        static readonly Color[] SkirtStones =
        {
            new Color(0.66f, 0.62f, 0.54f), new Color(0.58f, 0.56f, 0.52f), new Color(0.70f, 0.63f, 0.50f), new Color(0.52f, 0.50f, 0.46f),
        };

        /// <summary>Couleur d'un point de la tranche et son relief vers l'extérieur (pierres, liseré d'herbe).</summary>
        float SkirtSample(float u, float y, float top, float bottom, int side, out Color c)
        {
            float depth = top - y;
            float fine = Mathf.PerlinNoise(u * 3.1f + side * 17f, y * 7f);
            if (depth < 0.16f) // liseré d'herbe qui déborde un peu au-dessus de la terre
            {
                c = Color.Lerp(LoomaPalette.Moss, LoomaPalette.MossLight, fine * 0.6f);
                c.a = 0f;
                return 0.06f * Mathf.Sin(Mathf.PI * depth / 0.16f); // 0 tout en haut : la tranche reste collée au bord du terrain
            }
            // terre : sombre sous l'herbe, plus chaude en dessous, avec des racines claires qui pendent
            float soilT = Mathf.InverseLerp(0.16f, 1.1f, depth);
            c = Color.Lerp(SkirtSoilDark, SkirtSoil, soilT * 0.8f + fine * 0.2f);
            float root = Mathf.PerlinNoise(u * 9f + side * 5f, y * 0.7f); // racines fines qui pendent
            if (depth < 1.1f && root > 0.78f) c = Color.Lerp(c, SkirtRoot, Mathf.InverseLerp(0.78f, 0.84f, root) * (1f - soilT * 0.7f));

            // pierres arrondies enchâssées, en rangées décalées
            float v = y - bottom;
            // deux tailles de pierres : grosses en bas, plus petites au-dessus ; largeur variable d'une rangée à l'autre
            bool big = v < 1.5f;
            float rowH = big ? 0.6f : 0.42f;
            if (!big) v -= 1.5f;
            float cellW = (big ? 0.95f : 0.62f) * (0.8f + 0.4f * Hash(Mathf.FloorToInt(v / rowH), side, big ? 3 : 4));
            int row = Mathf.FloorToInt(v / rowH);
            float uu = u + Hash(row, side, big ? 7 : 8) * cellW;
            int cell = Mathf.FloorToInt(uu / cellW);
            float lu = uu / cellW - cell, lv = v / rowH - row;
            int key = big ? row : row + 100;
            float h1 = Hash(cell, key, side), h2 = Hash(cell + 31, key, side), h3 = Hash(cell, key + 17, side);
            float cx = 0.5f + (h1 - 0.5f) * 0.3f, cy = 0.5f + (h2 - 0.5f) * 0.25f;
            float rx = 0.30f + h3 * 0.2f, ry = 0.32f + h2 * 0.16f;
            float dx = (lu - cx) / rx, dy = (lv - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy) * (1f + (fine - 0.5f) * 0.18f);
            // plus haut, les pierres se raréfient : quelques cailloux dans la terre
            float density = Mathf.InverseLerp(0.75f, 1.9f, depth);
            bool isStone = depth > 0.75f && Hash(cell, key, side + 50) < Mathf.Lerp(0.25f, 0.95f, density);
            if (!isStone || d >= 1f)
            {
                if (depth > 0.75f) c = Color.Lerp(c, SkirtSoilDark, Mathf.Clamp01(1.25f - d) * 0.5f); // ombre au bord des pierres
                c.a = 0f;
                return 0f;
            }
            Color stone = SkirtStones[Mathf.Min(SkirtStones.Length - 1, (int)(Hash(cell, key, side + 90) * SkirtStones.Length))];
            stone = Color.Lerp(stone, stone * 1.12f, Mathf.Clamp01(cy - lv + 0.3f)); // dessus plus clair
            stone = Color.Lerp(stone, LoomaPalette.StoneDark, d * d * d * 0.55f + (fine - 0.5f) * 0.12f);
            if (fine > 0.7f && dy > 0f) stone = Color.Lerp(stone, LoomaPalette.Moss, 0.35f); // un peu de mousse sur le dessus
            c = stone;
            c.a = 0f;
            float size = (big ? 1f : 0.75f) * Mathf.Lerp(0.7f, 1f, density);
            return Mathf.Sqrt(Mathf.Max(0f, 1f - d * d)) * 0.16f * size;
        }

        // ------------------------------------------------------------------ Placement

        bool TryPlaceLand(out Vector3 p, float minHeight, float maxSlope, float spacing, int tries = 30)
        {
            float half = LoomaTerrainShape.HalfSize - 0.6f;
            for (int t = 0; t < tries; t++)
            {
                float x = R(-half, half), z = R(-half, half);
                float h = LoomaTerrainShape.Height(x, z);
                if (h < minHeight) continue;
                if (1f - LoomaTerrainShape.Normal(x, z).y > maxSlope) continue;
                if (spacing > 0f && !Free(x, z, spacing)) continue;
                if (TrailMask(x, z) > 0.25f) continue; // le sentier reste dégagé
                p = new Vector3(x, h, z);
                return true;
            }
            p = Vector3.zero;
            return false;
        }

        bool Free(float x, float z, float spacing)
        {
            var q = new Vector2(x, z);
            foreach (var o in _occupied)
                if ((o - q).sqrMagnitude < spacing * spacing) return false;
            return true;
        }

        void Occupy(Vector3 p) => _occupied.Add(new Vector2(p.x, p.z));

        // ------------------------------------------------------------------ Sentier de terre

        /// <summary>Univers où un sentier de terre longe le ruisseau (comme sur les planches de l'Art Bible).</summary>
        static bool HasTrail
        {
            get
            {
                string u = LoomaLayout.Current.universe;
                return u == "stony" || u == "dimerss";
            }
        }

        /// <summary>
        /// Sentier de terre battue (0 à 1). Un seul chemin continu, comme sur les planches : il entre par l'avant
        /// du diorama, fait le tour du bassin du côté opposé à l'arrivée du ruisseau, puis remonte le long du
        /// ruisseau jusqu'au pied de la cascade. Il reste toujours à bonne distance de l'eau.
        /// </summary>
        public static float TrailMask(float x, float z)
        {
            if (!HasTrail) return 0f;
            var path = TrailPath();
            if (path == null || path.Count < 2) return 0f;
            var q = new Vector2(x, z);
            float best = float.MaxValue;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a = path[i], ab = path[i + 1] - a;
                float u = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * u));
            }
            float wob = (LoomaTerrainShape.Fbm(x * 0.6f + 21f, z * 0.6f + 8f) - 0.5f) * 0.35f;
            float m = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.6f, best + wob));
            if (m <= 0f) return 0f;
            // jamais dans l'eau ni sur la berge humide
            if (LoomaTerrainShape.Height(x, z) < 0.2f) return 0f;
            float dStream = LoomaTerrainShape.DistanceToStream(x, z, out float t, out _);
            m *= Mathf.Clamp01((dStream - LoomaTerrainShape.StreamWidth(t) - 0.6f) / 0.5f);
            m *= Mathf.Clamp01((LoomaTerrainShape.PoolDistance01(x, z) - 1.15f) * 4f);
            return Mathf.Clamp01(m);
        }

        static List<Vector2> _trail;
        static string _trailFor;

        static List<Vector2> TrailPath()
        {
            var l = LoomaLayout.Current;
            if (_trail != null && _trailFor == l.id) return _trail;
            _trailFor = l.id;
            _trail = new List<Vector2>();
            if (l.streamPath == null || l.streamPath.Length < 2) return _trail;
            float half = LoomaTerrainShape.HalfSize - 0.3f;
            Vector2 c = LoomaTerrainShape.PoolCenter, rad = LoomaTerrainShape.PoolRadii * 1.42f;

            // côté du ruisseau qui reste le mieux à l'intérieur du diorama
            float Room(float side)
            {
                float worst = float.MaxValue;
                for (float t = 0.15f; t <= 0.9f; t += 0.075f)
                {
                    Vector2 p = LoomaTerrainShape.StreamSide(t, side, LoomaTerrainShape.StreamWidth(t) + 1.8f);
                    worst = Mathf.Min(worst, half - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)));
                }
                return worst;
            }
            float s = Room(1f) >= Room(-1f) ? 1f : -1f;

            // 1. le long du ruisseau, du pied de la cascade vers le bassin (on s'arrête avant le bassin)
            var along = new List<Vector2>();
            for (float t = 0.16f; t <= 1.001f; t += 0.06f)
            {
                Vector2 p = LoomaTerrainShape.StreamSide(t, s, LoomaTerrainShape.StreamWidth(t) + 1.8f);
                if (LoomaTerrainShape.PoolDistance01(p.x, p.y) < 1.42f) break;
                along.Add(p);
            }
            if (along.Count == 0) along.Add(LoomaTerrainShape.StreamSide(0.3f, s, LoomaTerrainShape.StreamWidth(0.3f) + 1.8f));

            // 2. demi-tour du bassin, du point le plus proche jusqu'à l'avant (côté caméra), sans croiser le ruisseau
            Vector2 last = along[along.Count - 1] - c;
            float aStart = Mathf.Atan2(last.y / rad.y, last.x / rad.x);
            float aFront = -Mathf.PI * 0.5f;
            Vector2 entry = LoomaTerrainShape.StreamPoint(0.97f, out _) - c;
            float aEntry = Mathf.Atan2(entry.y / rad.y, entry.x / rad.x);
            float Wrap(float a) { while (a > Mathf.PI) a -= 2f * Mathf.PI; while (a < -Mathf.PI) a += 2f * Mathf.PI; return a; }
            float dPos = Wrap(aFront - aStart); if (dPos < 0f) dPos += 2f * Mathf.PI; // sens trigonométrique
            float dNeg = dPos - 2f * Mathf.PI;                                       // sens horaire
            float ePos = Wrap(aEntry - aStart); if (ePos < 0f) ePos += 2f * Mathf.PI;
            float sweep = ePos < dPos ? dNeg : dPos; // le sens qui ne passe pas par l'arrivée du ruisseau
            int steps = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(sweep) / 0.18f));
            var arc = new List<Vector2>();
            for (int i = 1; i <= steps; i++)
            {
                float a = aStart + sweep * i / steps;
                arc.Add(c + new Vector2(Mathf.Cos(a) * rad.x, Mathf.Sin(a) * rad.y));
            }

            // 3. sortie vers l'avant du diorama
            Vector2 front = arc[arc.Count - 1];
            var tail = new Vector2(front.x + 0.6f, -half);

            // ordre final : avant → tour du bassin → ruisseau → cascade
            _trail.Add(tail);
            for (int i = arc.Count - 1; i >= 0; i--) _trail.Add(arc[i]);
            for (int i = along.Count - 1; i >= 0; i--) _trail.Add(along[i]);
            // on garde seulement ce qui tient dans le diorama
            for (int i = 0; i < _trail.Count; i++)
                _trail[i] = new Vector2(Mathf.Clamp(_trail[i].x, -half, half), Mathf.Clamp(_trail[i].y, -half, half));
            return _trail;
        }

        /// <summary>
        /// Rive naturelle : galets à moitié dans l'eau et touffes d'herbe qui penchent au-dessus de l'eau, tout le long
        /// de la ligne d'eau (la bordure ne ressemble plus à un bac net et propre).
        /// </summary>
        void BuildShoreline(int count)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            int placed = 0;
            for (int i = 0; i < count * 30 && placed < count; i++)
            {
                float x = R(r.xMin - 0.5f, r.xMax + 0.5f), z = R(r.yMin - 0.5f, r.yMax + 0.5f);
                float h = LoomaTerrainShape.Height(x, z);
                if (h < -0.08f || h > 0.1f) continue;               // juste sur la ligne d'eau
                if (FallView(x, z) && R() < 0.7f) continue;          // vue sur la cascade dégagée
                if (!Free(x, z, 0.22f)) continue;
                placed++;
                // direction de l'eau : vers le sol qui descend
                Vector3 nrm = LoomaTerrainShape.Normal(x, z);
                Vector3 toWater = new Vector3(nrm.x, 0f, nrm.z);
                toWater = toWater.sqrMagnitude > 1e-4f ? toWater.normalized : Vector3.forward;
                if (R() < 0.55f)
                {
                    int k = 2 + _rng.Next(3);
                    for (int j = 0; j < k; j++)
                    {
                        Vector3 o = new Vector3(R(-0.18f, 0.18f), 0f, R(-0.18f, 0.18f));
                        float hh = LoomaTerrainShape.Height(x + o.x, z + o.z);
                        float sz = R(0.05f, 0.14f);
                        var m = Matrix4x4.TRS(new Vector3(x + o.x, Mathf.Max(hh, -0.04f) + sz * 0.15f, z + o.z), Quaternion.Euler(R(-10f, 10f), R(0f, 360f), 0f), new Vector3(sz * 1.3f, sz * 0.65f, sz));
                        Color pc = LoomaPalette.Vary(R() < 0.6f ? LoomaPalette.Stone : LoomaPalette.Sand, 0.16f, _rng);
                        if (R() < 0.35f) pc = Color.Lerp(pc, LoomaPalette.Moss, 0.45f); // galet moussu
                        _props.AddBlob(m, 0, 0.12f, 2f, 900 + placed * 5 + j, true, (dir, n2) => { var cc = pc; cc.a = 0f; return cc; });
                    }
                }
                else
                {
                    int blades = 5 + _rng.Next(5);
                    Color baseC = LoomaPalette.Vary(LoomaPalette.EmeraldDeep, 0.12f, _rng);
                    Color tipC = LoomaPalette.Vary(R() < 0.5f ? LoomaPalette.MossLight : LoomaPalette.Moss, 0.12f, _rng);
                    float hgt = R(0.28f, 0.6f);
                    var bp = new Vector3(x, Mathf.Max(h, -0.02f), z);
                    for (int b = 0; b < blades; b++)
                    {
                        float a = R(0f, Mathf.PI * 2f);
                        Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(0f, 0.1f);
                        Vector3 up = new Vector3(R(-0.2f, 0.2f), 1f, R(-0.2f, 0.2f));
                        Vector3 bend = toWater * R(0.35f, 0.7f); // penche vers l'eau
                        _foliage.AddBlade(bp + off - Vector3.up * 0.02f, up, bend, hgt * R(0.7f, 1.2f), R(0.03f, 0.05f), 3, baseC, tipC, 1f, MeshBuilder.GrassProfile);
                    }
                }
            }
        }

        float _lastRockTop; // hauteur du dernier rocher posé (perchoirs de la grenouille)

        Matrix4x4 TRS(Vector3 p, float yawDeg, Vector3 scale) =>
            Matrix4x4.TRS(p, Quaternion.Euler(0f, yawDeg, 0f), scale);

        // ------------------------------------------------------------------ Rochers

        void AddRock(Vector3 p, float size, float flatten, int seed)
        {
            var real = _nat.Pick(LoomaNatureRole.Rock, _rng);
            if (real != null)
            {
                // Rocher moussu scanné : emprise ≈ celle du rocher procédural, à moitié enfoncé dans le sol
                Vector3 sz = LoomaNatureLibrary.Size(real);
                float k = size * 2.1f / Mathf.Max(0.05f, Mathf.Max(sz.x, sz.z));
                float kh = k * Mathf.Lerp(0.75f, 1.15f, flatten);
                _nat.Place(real, p - Vector3.up * (sz.y * kh * 0.25f), Yaw(), new Vector3(k, kh, k), size > 0.3f, size < 0.55f);
                Occupy(p);
                _lastRockTop = sz.y * kh * 0.75f;
                return;
            }
            var scale = new Vector3(size * R(0.9f, 1.3f), size * flatten, size * R(0.8f, 1.1f));
            var m = Matrix4x4.TRS(p + Vector3.up * (size * flatten * 0.35f), Quaternion.Euler(R(-8f, 8f), R(0f, 360f), R(-8f, 8f)), scale);
            Color stone = LoomaPalette.Vary(LoomaPalette.Stone, 0.12f, _rng);
            bool underwater = p.y < -0.1f;
            _props.AddBlob(m, 1, 0.28f, 1.6f, seed, true, (dir, nrm) =>
            {
                float moss = Mathf.Clamp01((nrm.y - 0.45f) * 2.5f);
                Color c = Color.Lerp(stone, LoomaPalette.StoneDark, Mathf.Clamp01(-dir.y));
                c = Color.Lerp(c, underwater ? LoomaPalette.Moss * 0.75f : LoomaPalette.MossLight, moss * (underwater ? 0.5f : 0.85f));
                c.a = 0f;
                return c;
            });
            Occupy(p);
        }

        void BuildSpringRocks()
        {
            // Rebord de la petite cascade : rochers moussus en arc autour de la nappe d'eau (le terrain fait la paroi)
            Vector2 s = LoomaTerrainShape.SpringPos, back = LoomaTerrainShape.FallBackDir;
            Vector2 side = new Vector2(-back.y, back.x);
            var rocks = new (float along, float lat, float size, float flat)[]
            {
                (1.55f, 0f, 0.7f, 0.8f),                                 // derrière le rebord : l'eau sort de dessous
                (1.0f, -1.05f, 0.5f, 0.9f), (1.0f, 1.1f, 0.55f, 0.85f),   // en haut, de chaque côté
                (0.45f, -0.95f, 0.45f, 0.9f), (0.45f, 1.0f, 0.48f, 0.9f), // sur la paroi, de chaque côté de la chute
                (0.8f, -0.78f, 0.4f, 1.0f), (0.82f, 0.8f, 0.42f, 1.0f),  // encadrent le rebord
                (0.6f, -0.72f, 0.34f, 1.1f), (0.62f, 0.74f, 0.36f, 1.1f), // le long de la nappe
                (1.8f, -1.6f, 0.65f, 0.7f), (1.85f, 1.6f, 0.6f, 0.7f),    // coins arrière
                (0.3f, -1.6f, 0.4f, 0.7f), (0.3f, 1.65f, 0.38f, 0.7f),   // pied de la paroi
            };
            int i = 0;
            foreach (var r in rocks)
            {
                Vector2 q = s + back * r.along + side * r.lat;
                AddRock(new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y), q.y), r.size, r.flat, 100 + i++);
            }
            // quelques pierres à fleur d'eau au pied de la chute
            for (int k = 0; k < 3; k++)
            {
                float sign = k % 2 == 0 ? -1f : 1f;
                Vector2 q = s + back * R(-0.1f, 0.25f) + side * (sign * R(0.6f, 0.9f));
                AddRock(new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y), q.y), R(0.15f, 0.22f), 0.6f, 120 + k);
            }
        }

        void BuildRocks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceLand(out var p, -1.6f, 0.6f, 1.0f)) continue;
                if (FallView(p.x, p.z)) continue;
                bool nearWater = p.y < 0.35f;
                if (!nearWater && R() < 0.4f) continue; // plus de rochers près de l'eau
                float size = nearWater ? R(0.25f, 0.7f) : R(0.35f, 1.1f);
                if (InFrontView(p.x, p.z)) size = Mathf.Min(size, 0.6f);
                _lastRockTop = size * 0.55f;
                AddRock(p, size, R(0.45f, 0.8f), i);
                if (nearWater && p.y > -0.15f) _res.BankPerches.Add(p + Vector3.up * _lastRockTop);
            }
        }

        void BuildSteppingStones()
        {
            // Pierres plates pour traverser le cours d'eau (un gué)
            int stones = LoomaLayout.Current.fordStones, seg = LoomaLayout.Current.fordSegment;
            for (int i = 0; i < stones; i++)
            {
                float t = 0.52f + i * 0.04f;
                Vector2 a = LoomaTerrainShape.StreamPath[seg], b = LoomaTerrainShape.StreamPath[seg + 1];
                Vector2 c = Vector2.Lerp(a, b, 0.5f);
                Vector2 dir = (b - a).normalized;
                Vector2 side = new Vector2(-dir.y, dir.x);
                Vector2 q = c + side * ((i - (stones - 1) * 0.5f) * 0.75f) + dir * R(-0.1f, 0.1f);
                float h = LoomaTerrainShape.Height(q.x, q.y);
                var m = Matrix4x4.TRS(new Vector3(q.x, Mathf.Max(h, -0.35f) + 0.12f, q.y), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(0.42f, 0.22f, 0.36f));
                _props.AddBlob(m, 1, 0.15f, 1.4f, 300 + i, true, (dir3, nrm) =>
                {
                    Color col = Color.Lerp(LoomaPalette.Stone, LoomaPalette.MossLight, Mathf.Clamp01(nrm.y - 0.6f) * 0.6f);
                    col.a = 0f;
                    return col;
                });
                _res.BankPerches.Add(new Vector3(q.x, Mathf.Max(h, -0.35f) + 0.32f, q.y));
                _ = t;
            }
        }

        // ------------------------------------------------------------------ Arbres et buissons

        void BuildTrees(int count)
        {
            int placed = 0;
            for (int i = 0; i < count * 4 && placed < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.35f, 0.45f, 2.6f)) continue;
                if (InFrontView(p.x, p.z) || FallView(p.x, p.z)) continue;
                // pas trop au milieu de la vue : surtout au fond et sur les côtés
                // (Little River : la rivière occupe déjà le centre, on garde des arbres sur ses berges)
                float clear = LoomaLayout.Current.shadedGlade ? 0.4f : LoomaLayout.Current.DecorNumber >= 2 ? 1.2f : 3.8f;
                if (p.z < CamT.z + clear && Mathf.Abs(p.x - CamT.x - 0.4f) < 6.5f) continue;
                if (!PlaceRealTree(p)) AddTree(p, R(3.4f, 6.2f), placed);
                _res.TreeBases.Add(p);
                placed++;
            }
        }

        bool NearWater(float x, float z, float r)
        {
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                if (LoomaTerrainShape.IsWater(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r, 0.05f)) return true;
            }
            return false;
        }

        int _willows, _youngs;

        /// <summary>
        /// Arbre réaliste choisi selon le milieu : saules et aulnes au bord de l'eau, chênes sur les hauteurs,
        /// bouleaux en lisière du diorama, jeunes arbres pour combler.
        /// </summary>
        bool PlaceRealTree(Vector3 p)
        {
            if (!_nat.Has(LoomaNatureRole.TreeOak)) return false;
            float edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
            bool bank = NearWater(p.x, p.z, 2.6f);
            LoomaNatureRole role;
            float h;
            if (bank && _willows < 3 && R() < 0.6f) { role = LoomaNatureRole.TreeWillow; h = R(4.2f, 5.2f); _willows++; }
            else if (bank) { role = LoomaNatureRole.TreeAlder; h = R(4.4f, 5.6f); }
            else if (edge > LoomaTerrainShape.HalfSize - 3.2f && R() < 0.6f) { role = LoomaNatureRole.TreeBirch; h = R(5.0f, 6.4f); }
            else if (_youngs < 4 && R() < 0.25f) { role = LoomaNatureRole.TreeYoung; h = R(1.8f, 2.6f); _youngs++; }
            else if (p.y > 0.9f) { role = LoomaNatureRole.TreeOak; h = R(4.6f, 6.0f); }
            else { role = LoomaNatureRole.TreeAlder; h = R(4.4f, 5.4f); }
            var a = _nat.Pick(role, _rng) ?? _nat.Pick(LoomaNatureRole.TreeOak, _rng);
            PlaceByHeight(a, p, h, true, 0.02f);
            _treeSpots.Add(new Vector4(p.x, p.z, h * 0.5f, 0f));
            Occupy(p);
            return true;
        }

        // ------------------------------------------------------------------ Skyfall Springs (formes provisoires)

        /// <summary>Îlots flottants : cône de roche renversé coiffé d'herbe, suspendus autour de l'île à différentes hauteurs.</summary>
        void BuildFloatingIslets(int count)
        {
            Color rock = new Color(0.62f, 0.6f, 0.56f, 0f), rockD = new Color(0.42f, 0.4f, 0.38f, 0f), grass = new Color(0.45f, 0.66f, 0.32f, 0f);
            float H = LoomaTerrainShape.HalfSize;
            for (int i = 0; i < count; i++)
            {
                float ang = (i + R(-0.3f, 0.3f)) / count * Mathf.PI * 2f, dist = H * R(1.05f, 1.35f);
                var c = new Vector3(Mathf.Cos(ang) * dist, R(1.5f, 4.5f), Mathf.Sin(ang) * dist);
                float r = R(0.7f, 1.6f);
                _props.AddTube(c - Vector3.up * r * R(1.3f, 1.9f), c, r * 0.12f, r, 9, rockD, rock, false); // roche
                _props.AddTube(c, c + Vector3.up * 0.12f, r * 1.02f, r * 0.95f, 9, grass, grass, true); // herbe
                if (R() < 0.6f) // petit arbre ou rocher dessus
                {
                    Vector3 t = c + new Vector3(R(-0.3f, 0.3f) * r, 0.1f, R(-0.3f, 0.3f) * r);
                    _props.AddTube(t, t + Vector3.up * 0.5f, 0.05f, 0.04f, 5, rockD, rockD);
                    _props.AddTube(t + Vector3.up * 0.3f, t + Vector3.up * 1.1f, 0.32f, 0.02f, 7, grass * 0.8f, grass, false);
                }
            }
        }

        // ------------------------------------------------------------------ The Forgotten Waters (formes provisoires)

        /// <summary>Ruines : colonnes de pierre (entières ou brisées) au bord de l'eau, linteaux posés en travers, blocs tombés couverts de mousse.</summary>
        void BuildRuins(int count)
        {
            Color stone = new Color(0.66f, 0.63f, 0.56f, 0f), stoneD = new Color(0.5f, 0.48f, 0.42f, 0f), moss = new Color(0.32f, 0.45f, 0.22f, 0f);
            var cols = new List<Vector3>();
            for (int i = 0, tries = 0; i < count && tries < 900; tries++)
            {
                float x = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize), z = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize);
                float dep = LoomaTerrainShape.WaterDepth(x, z);
                if (dep > 0.35f || dep < -2.2f || !LoomaTerrainShape.InsideIsland(x, z, 1f) || !Free(x, z, 0.9f)) continue;
                float g = LoomaTerrainShape.Height(x, z);
                bool broken = R() < 0.5f;
                float h = broken ? R(0.5f, 1.1f) : R(1.4f, 2.0f), rr = R(0.14f, 0.2f);
                var b = new Vector3(x, g - 0.1f, z);
                _props.AddTube(b, b + Vector3.up * 0.18f, rr * 1.45f, rr * 1.35f, 8, stoneD, stone, true); // socle
                _props.AddTube(b + Vector3.up * 0.18f, b + Vector3.up * h, rr, rr * 0.95f, 10, stoneD, stone, true);
                if (!broken) _props.AddTube(b + Vector3.up * h, b + Vector3.up * (h + 0.14f), rr * 1.4f, rr * 1.4f, 8, stone, stone, true); // chapiteau
                if (R() < 0.6f) _props.AddTube(b + Vector3.up * 0.18f, b + Vector3.up * (0.18f + h * 0.35f), rr * 1.04f, rr * 1.0f, 10, moss, moss); // mousse au pied
                if (!broken) cols.Add(b + Vector3.up * (h + 0.14f));
                if (broken && R() < 0.7f) // tambour tombé à côté
                {
                    Vector3 d = new Vector3(R(-1f, 1f), 0f, R(-1f, 1f)).normalized;
                    Vector3 c0 = b + d * R(0.4f, 0.7f); c0.y = LoomaTerrainShape.Height(c0.x, c0.z) + rr * 0.8f;
                    Vector3 side = Vector3.Cross(d, Vector3.up);
                    _props.AddTube(c0 - side * 0.3f, c0 + side * 0.3f, rr * 0.9f, rr * 0.9f, 10, stoneD, stone, true);
                }
                Occupy(b); i++;
            }
            // Linteaux posés sur deux colonnes proches (comme une porte ou une arche).
            for (int i = 0; i < cols.Count; i++)
                for (int j = i + 1; j < cols.Count; j++)
                {
                    Vector3 a = cols[i], c = cols[j];
                    float d = Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(c.x, 0f, c.z));
                    if (d < 1.1f || d > 2.4f || Mathf.Abs(a.y - c.y) > 0.35f) continue;
                    Vector3 mid = (a + c) * 0.5f + Vector3.up * 0.12f;
                    Vector3 right = c - a; right.y = 0f;
                    AddBox(mid, right, Vector3.up, new Vector3(d * 0.5f + 0.2f, 0.12f, 0.2f), stone);
                    cols.RemoveAt(j); break;
                }
        }

        // ------------------------------------------------------------------ Mangrove World (formes provisoires)

        /// <summary>Palétuviers : tronc court, racines échasses en arceaux qui plongent dans l'eau, houppier dense.</summary>
        void BuildMangroves(int count)
        {
            Color bark = new Color(0.42f, 0.34f, 0.26f, 0f), barkL = new Color(0.55f, 0.46f, 0.36f, 0f);
            Color leaf = new Color(0.12f, 0.32f, 0.16f, 0.3f), leafL = new Color(0.22f, 0.45f, 0.22f, 0.3f);
            float wl = LoomaTerrainShape.WaterLevel;
            for (int i = 0, tries = 0; i < count && tries < 900; tries++)
            {
                float x = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize), z = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize);
                float dep = LoomaTerrainShape.WaterDepth(x, z);
                if (dep > 0.45f || dep < -0.6f || !LoomaTerrainShape.InsideIsland(x, z, 1f) || HidesPool(x, z) || !Free(x, z, 1.6f)) continue; // au bord de l'eau, pied dans l'eau ou juste à côté
                float g = Mathf.Max(LoomaTerrainShape.Height(x, z), wl - 0.05f);
                float lift = R(0.4f, 0.7f), h = R(1.5f, 2.3f);
                var hub = new Vector3(x, g + lift, z);
                _props.AddTube(hub, hub + Vector3.up * h * 0.55f, 0.1f, 0.07f, 7, bark, barkL);
                int roots = 6 + (int)(R() * 3f);
                for (int k = 0; k < roots; k++)
                {
                    float a = k / (float)roots * Mathf.PI * 2f + R(-0.2f, 0.2f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float reach = R(0.7f, 1.2f);
                    Vector3 prev = hub + Vector3.up * R(0f, 0.25f);
                    for (int sgm = 1; sgm <= 4; sgm++)
                    {
                        float f = sgm / 4f;
                        Vector3 q = hub + d * reach * f;
                        float gy = Mathf.Min(LoomaTerrainShape.Height(q.x, q.z), wl) - 0.15f;
                        q.y = Mathf.Lerp(prev.y, gy, f) + Mathf.Sin(f * Mathf.PI) * 0.25f;
                        _props.AddTube(prev, q, 0.035f, 0.03f, 5, bark, barkL);
                        prev = q;
                    }
                }
                Vector3 top = hub + Vector3.up * h * 0.55f;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 c = top + new Vector3(R(-0.55f, 0.55f), R(0.0f, 0.4f), R(-0.55f, 0.55f));
                    _foliage.AddBlob(Matrix4x4.TRS(c, Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(1f, 0.55f, 1f) * R(0.32f, 0.5f)), 1, 0.45f, 4f, (int)(R() * 1000f), false, (dd, nn) => dd.y > 0.2f ? leafL : leaf);
                }
                _treeSpots.Add(new Vector4(x, z, 1.2f, 0f));
                Occupy(hub); i++;
            }
        }

        // ------------------------------------------------------------------ Frozen Highlands (formes provisoires)

        void BuildSpruceAndIce()
        {
            Color needle = new Color(0.12f, 0.26f, 0.2f, 0.1f), needleL = new Color(0.2f, 0.36f, 0.28f, 0.2f), snow = new Color(0.95f, 0.97f, 1f, 0.05f);
            Color bark = new Color(0.32f, 0.24f, 0.18f, 0f);
            for (int i = 0, tries = 0; i < 26 && tries < 600; tries++)
            {
                float x = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize), z = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize);
                if (!LoomaTerrainShape.InsideIsland(x, z, 0.8f) || LoomaTerrainShape.IsWater(x, z, -0.3f) || HidesPool(x, z) || !Free(x, z, 1.8f)) continue;
                var p = new Vector3(x, LoomaTerrainShape.Height(x, z), z);
                float h = R(2.4f, 4.4f), w = h * 0.3f;
                _props.AddTube(p - Vector3.up * 0.1f, p + Vector3.up * h * 0.25f, w * 0.12f, w * 0.1f, 6, bark, bark);
                int tiers = 5;
                for (int k = 0; k < tiers; k++)
                {
                    float f = k / (float)tiers;
                    Vector3 b0 = p + Vector3.up * (h * (0.18f + f * 0.72f)), b1 = b0 + Vector3.up * h * 0.26f;
                    float rr = w * (1f - f * 0.8f);
                    _foliage.AddTube(b0, b1, rr, 0.02f, 8, needle, needleL, true);
                    _foliage.AddTube(b0 + Vector3.up * h * 0.12f, b1 + Vector3.up * 0.015f, rr * 0.6f, 0.02f, 8, snow, snow, true); // neige posée
                }
                _treeSpots.Add(new Vector4(p.x, p.z, w, 0f));
                Occupy(p); i++;
            }
            // plaques de glace qui flottent au bord de l'eau
            float wl = LoomaTerrainShape.WaterLevel;
            Rect r = LoomaTerrainShape.WaterRect;
            Color ice = new Color(0.88f, 0.95f, 1f, 0f), iceE = new Color(0.7f, 0.85f, 0.95f, 0f);
            for (int i = 0, tries = 0; i < 18 && tries < 500; tries++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, R()), z = Mathf.Lerp(r.yMin, r.yMax, R());
                float dep = LoomaTerrainShape.WaterDepth(x, z);
                if (dep < 0.05f || dep > 0.35f || !Free(x, z, 0.8f)) continue;
                _props.AddBlob(Matrix4x4.TRS(new Vector3(x, wl + 0.01f, z), Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(R(0.35f, 0.7f), 0.05f, R(0.3f, 0.6f))), 1, 0.15f, 3f, (int)(R() * 1000f), true, (d, n) => d.y > 0f ? ice : iceE);
                Occupy(new Vector3(x, 0f, z)); i++;
            }
        }

        // ------------------------------------------------------------------ Coral Kingdom (formes provisoires)

        void BuildCoralAndPalms()
        {
            Color[] coral = { new Color(1f, 0.45f, 0.5f), new Color(1f, 0.62f, 0.25f), new Color(0.7f, 0.4f, 0.85f), new Color(0.98f, 0.85f, 0.35f), new Color(0.4f, 0.8f, 0.75f) };
            float wl = LoomaTerrainShape.WaterLevel;
            Rect r = LoomaTerrainShape.WaterRect;
            int placed = 0;
            for (int tries = 0; tries < 900 && placed < 70; tries++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, R()), z = Mathf.Lerp(r.yMin, r.yMax, R());
                float dep = LoomaTerrainShape.WaterDepth(x, z);
                if (dep < 0.18f || !Free(x, z, 0.45f)) continue;
                var b = new Vector3(x, wl - dep, z);
                Color c = coral[(int)(R() * coral.Length) % coral.Length]; c.a = 0f;
                Color tip = Color.Lerp(c, Color.white, 0.35f); tip.a = 0f;
                int type = (int)(R() * 3f);
                float sz = Mathf.Min(dep * 0.8f, R(0.18f, 0.4f));
                if (type == 0) // corail branchu
                {
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 d = new Vector3(R(-0.6f, 0.6f), 1f, R(-0.6f, 0.6f)).normalized;
                        Vector3 m = b + d * sz * 0.6f;
                        _props.AddTube(b, m, 0.025f, 0.02f, 4, c, c);
                        _props.AddTube(m, m + (d + new Vector3(R(-0.5f, 0.5f), 0.3f, R(-0.5f, 0.5f))).normalized * sz * 0.5f, 0.02f, 0.008f, 4, c, tip, true);
                    }
                }
                else if (type == 1) // corail cerveau
                    _props.AddBlob(Matrix4x4.TRS(b, Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(sz, sz * 0.6f, sz)), 1, 0.12f, 7f, (int)(R() * 1000f), false, (d, n) => d.y > 0.2f ? tip : c);
                else // gorgone en éventail
                {
                    var fan = Quaternion.Euler(-90f + R(-10f, 10f), R() * 360f, 0f);
                    _foliage.AddDisc(Matrix4x4.TRS(b + Vector3.up * sz * 0.55f, fan, Vector3.one), sz * 0.6f, 9, 0f, 0f, c, tip, 0.3f);
                    _props.AddTube(b, b + Vector3.up * sz * 0.3f, 0.02f, 0.015f, 4, c, c);
                }
                Occupy(b); placed++;
            }
            // cocotiers penchés vers l'eau
            Color trunk = new Color(0.55f, 0.45f, 0.32f, 0f), trunkL = new Color(0.68f, 0.58f, 0.42f, 0f);
            Color frondB = new Color(0.2f, 0.42f, 0.15f, 0.2f), frondT = new Color(0.45f, 0.7f, 0.25f, 0.8f);
            for (int i = 0, tries = 0; i < 9 && tries < 400; tries++)
            {
                float t = R(0.1f, 1f), side = R() < 0.5f ? -1f : 1f;
                Vector2 q = LoomaTerrainShape.StreamSide(t, side, LoomaTerrainShape.StreamWidth(t) * 0.5f + R(1.2f, 3f));
                if (t > 0.9f) { float a = R() * Mathf.PI * 2f; Vector2 pc = LoomaTerrainShape.PoolCenter, pr = LoomaTerrainShape.PoolRadii; q = pc + new Vector2(Mathf.Cos(a) * (pr.x + R(1f, 2.5f)), Mathf.Sin(a) * (pr.y + R(1f, 2.5f))); }
                if (LoomaTerrainShape.IsWater(q.x, q.y, -0.05f) || !LoomaTerrainShape.InsideIsland(q.x, q.y, 1.5f) || !Free(q.x, q.y, 2.2f)) continue;
                if (InFrontView(q.x, q.y)) continue; // un grand palmier au premier plan cacherait le bassin en vue de jeu
                var p = new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y), q.y);
                Vector2 toW = (LoomaTerrainShape.PoolCenter - q).normalized;
                float h = R(3.2f, 4.6f);
                Vector3 prev = p, lean = new Vector3(toW.x, 0f, toW.y) * R(0.6f, 1.2f);
                for (int k = 1; k <= 6; k++)
                {
                    float f = k / 6f;
                    Vector3 nxt = p + Vector3.up * h * f + lean * f * f;
                    _props.AddTube(prev, nxt, Mathf.Lerp(0.13f, 0.08f, f - 1f / 6f), Mathf.Lerp(0.13f, 0.08f, f), 7, k % 2 == 0 ? trunk : trunkL, k % 2 == 0 ? trunkL : trunk);
                    prev = nxt;
                }
                for (int k = 0; k < 9; k++)
                {
                    float ang = k / 9f * Mathf.PI * 2f + R(-0.2f, 0.2f);
                    Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    _foliage.AddBlade(prev, (o + Vector3.up * 0.35f).normalized, Vector3.down * 0.6f, R(1.4f, 1.9f), 0.32f, 6, frondB, frondT, 0.7f, MeshBuilder.LeafProfile);
                }
                for (int k = 0; k < 3; k++) _props.AddBlob(Matrix4x4.TRS(prev + new Vector3(R(-0.12f, 0.12f), -0.12f, R(-0.12f, 0.12f)), Quaternion.identity, Vector3.one * 0.1f), 0, 0f, 1f, k, false, (d, n) => new Color(0.4f, 0.3f, 0.15f, 0f));
                _treeSpots.Add(new Vector4(p.x, p.z, 1.6f, 0f));
                Occupy(p); i++;
            }
        }

        // ------------------------------------------------------------------ Wild Jungle (formes provisoires)

        void BuildJungle()
        {
            // lianes pendues aux houppiers : elles bougent avec le vent (alpha de sommet)
            Color vineA = new Color(0.22f, 0.32f, 0.14f, 0.1f), vineB = new Color(0.3f, 0.45f, 0.2f, 0.6f);
            foreach (var t in _treeSpots)
            {
                float h = t.z * 2f; if (h < 2.5f) continue;
                int n = 2 + (int)(R() * 3f);
                for (int i = 0; i < n; i++)
                {
                    float a = R() * Mathf.PI * 2f, rr = R(0.3f, 0.9f) * t.z;
                    float x = t.x + Mathf.Cos(a) * rr, z = t.y + Mathf.Sin(a) * rr;
                    float g = LoomaTerrainShape.Height(x, z);
                    Vector3 top = new Vector3(x, g + h * R(0.6f, 0.85f), z), prev = top;
                    float len = (top.y - g) * R(0.45f, 0.85f);
                    for (int k = 1; k <= 5; k++)
                    {
                        float f = k / 5f;
                        Vector3 nxt = top + new Vector3(Mathf.Sin(f * 3f + a) * 0.12f, -len * f, Mathf.Cos(f * 2.5f + a) * 0.12f);
                        _foliage.AddTube(prev, nxt, 0.018f, 0.015f, 4, Color.Lerp(vineA, vineB, f - 0.2f), Color.Lerp(vineA, vineB, f));
                        if (k % 2 == 0) _foliage.AddBlade(nxt, new Vector3(R(-1f, 1f), 0.3f, R(-1f, 1f)).normalized, Vector3.down * 0.04f, 0.14f, 0.07f, 3, vineA, vineB, 0.8f, MeshBuilder.LeafProfile);
                        prev = nxt;
                    }
                }
            }
            // grandes feuilles au sol (type alocasia) et héliconias rouges et jaunes près de l'eau
            Color lb = new Color(0.1f, 0.3f, 0.12f, 0f), lt = new Color(0.25f, 0.55f, 0.22f, 0.5f);
            for (int i = 0, tries = 0; i < 40 && tries < 400; tries++)
            {
                float x = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize), z = R(-LoomaTerrainShape.HalfSize, LoomaTerrainShape.HalfSize);
                if (!LoomaTerrainShape.InsideIsland(x, z, 0.8f) || LoomaTerrainShape.IsWater(x, z, -0.08f) || !Free(x, z, 1.1f)) continue;
                var p = new Vector3(x, LoomaTerrainShape.Height(x, z), z);
                int leaves = 4 + (int)(R() * 4f);
                float size = R(0.5f, 0.9f);
                for (int k = 0; k < leaves; k++)
                {
                    float ang = k / (float)leaves * Mathf.PI * 2f + R(-0.3f, 0.3f);
                    Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    _foliage.AddBlade(p, (Vector3.up * 1.3f + o).normalized, o * 0.25f + Vector3.down * 0.1f, size, size * 0.42f, 5, lb, lt, 0.5f, MeshBuilder.LeafProfile);
                }
                if (i % 3 == 0)
                {
                    Color red = new Color(0.9f, 0.18f, 0.12f, 0.2f), yel = new Color(1f, 0.8f, 0.15f, 0.2f);
                    Vector3 st = p + new Vector3(R(-0.2f, 0.2f), 0f, R(-0.2f, 0.2f)), tip = st + Vector3.up * size * 1.4f;
                    _props.AddTube(st, tip, 0.015f, 0.01f, 4, lb, lb);
                    for (int b = 0; b < 5; b++)
                    {
                        float yy = 0.45f + b * 0.11f, ang = b * Mathf.PI;
                        Vector3 bp = Vector3.Lerp(st, tip, yy), o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        _foliage.AddBlade(bp, (o + Vector3.up * 0.6f).normalized, Vector3.up * 0.03f, 0.12f, 0.035f, 3, red, yel, 0.3f, MeshBuilder.GrassProfile);
                    }
                }
                Occupy(p); i++;
            }
        }

        // ------------------------------------------------------------------ Dimerss (formes provisoires)

        void AddBox(Vector3 c, Vector3 right, Vector3 up, Vector3 half, Color col)
        {
            right = right.normalized; up = up.normalized;
            Vector3 fwd = Vector3.Cross(right, up).normalized;
            Vector3[] ax = { right, up, fwd }; float[] h = { half.x, half.y, half.z };
            col.a = 0f;
            for (int i = 0; i < 3; i++)
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    Vector3 n = ax[i] * sgn, u = ax[(i + 1) % 3] * h[(i + 1) % 3], v = ax[(i + 2) % 3] * h[(i + 2) % 3];
                    Vector3 fc = c + n * h[i];
                    int s0 = _props.AddVertex(fc - u - v, n, col), s1 = _props.AddVertex(fc + u - v, n, col);
                    int s2 = _props.AddVertex(fc + u + v, n, col), s3 = _props.AddVertex(fc - u + v, n, col);
                    if (sgn > 0) { _props.AddTriangle(s0, s1, s2); _props.AddTriangle(s0, s2, s3); }
                    else { _props.AddTriangle(s0, s2, s1); _props.AddTriangle(s0, s3, s2); }
                }
        }

        /// <summary>Pont rouge en arc (Red Bridge Pond, Tea House Stream), lanternes de pierre, lotus (Lotus Marsh).</summary>
        void BuildDimerssProps()
        {
            int n = LoomaLayout.Current.DecorNumber;
            if (n == 2 || n == 4) BuildRedBridge(n == 2 ? 0.55f : 0.4f);
            int lanterns = n == 6 ? 3 : 4;
            for (int i = 0, tries = 0; i < lanterns && tries < 60; tries++)
            {
                float t = R(0.15f, 0.95f), side = R() < 0.5f ? -1f : 1f;
                Vector2 q = LoomaTerrainShape.StreamSide(t, side, LoomaTerrainShape.StreamWidth(t) * 0.5f + R(0.9f, 1.5f));
                if (LoomaTerrainShape.IsWater(q.x, q.y, -0.05f) || !LoomaTerrainShape.InsideIsland(q.x, q.y, 1.2f) || !Free(q.x, q.y, 2.5f)) continue;
                var p = new Vector3(q.x, LoomaTerrainShape.Height(q.x, q.y), q.y);
                AddStoneLantern(p, R(1.2f, 1.45f));
                Occupy(p); i++;
            }
            if (n == 3) BuildLotus(12);
        }

        void BuildRedBridge(float t)
        {
            Vector2 c = LoomaTerrainShape.StreamPoint(t, out Vector2 d);
            Vector2 side = new Vector2(-d.y, d.x);
            float L = 0.8f;
            while (L < 6f && (LoomaTerrainShape.IsWater(c.x + side.x * L, c.y + side.y * L, -0.02f) || LoomaTerrainShape.IsWater(c.x - side.x * L, c.y - side.y * L, -0.02f))) L += 0.2f;
            L += 0.7f;
            float wl = LoomaTerrainShape.WaterLevel;
            Color red = new Color(0.82f, 0.16f, 0.1f), dark = new Color(0.32f, 0.2f, 0.14f);
            Vector3 fwd = new Vector3(d.x, 0f, d.y);
            const int seg = 14;
            var pts = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float s = Mathf.Lerp(-L, L, i / (float)seg), u = s / L;
                float x = c.x + side.x * s, z = c.y + side.y * s;
                float y = Mathf.Max(LoomaTerrainShape.Height(x, z) + 0.06f, wl + 0.22f + (1f - u * u) * 0.55f);
                pts[i] = new Vector3(x, y, z);
            }
            for (int i = 0; i < seg; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1], mid = (a + b) * 0.5f, along = b - a;
                Vector3 up = Vector3.Cross(fwd, along).normalized; if (up.y < 0f) up = -up;
                AddBox(mid, along, up, new Vector3(along.magnitude * 0.5f + 0.01f, 0.04f, 0.5f), dark);
                foreach (float sd in new[] { -0.46f, 0.46f })
                {
                    Vector3 o = fwd * sd;
                    _props.AddTube(a + o + Vector3.up * 0.32f, b + o + Vector3.up * 0.32f, 0.025f, 0.025f, 5, red, red);
                    if (i % 2 == 0) _props.AddTube(a + o - Vector3.up * 0.02f, a + o + Vector3.up * 0.36f, 0.03f, 0.03f, 5, red, red, true);
                }
            }
            foreach (float sd in new[] { -0.46f, 0.46f })
                _props.AddTube(pts[seg] + fwd * sd - Vector3.up * 0.02f, pts[seg] + fwd * sd + Vector3.up * 0.36f, 0.03f, 0.03f, 5, red, red, true);
            // piles dans l'eau
            foreach (int i in new[] { seg / 3, seg - seg / 3 })
                foreach (float sd in new[] { -0.4f, 0.4f })
                {
                    Vector3 top = pts[i] + fwd * sd;
                    float gy = LoomaTerrainShape.Height(top.x, top.z) - 0.1f;
                    if (top.y - gy > 0.15f) _props.AddTube(new Vector3(top.x, gy, top.z), top, 0.045f, 0.04f, 6, red * 0.8f, red, false);
                }
            foreach (var p in pts) Occupy(p);
        }

        void AddStoneLantern(Vector3 p, float h)
        {
            Color st = LoomaPalette.Vary(new Color(0.55f, 0.55f, 0.52f), 0.06f, _rng), stD = st * 0.8f; stD.a = 0f;
            Color glow = new Color(1f, 0.85f, 0.5f, 0f);
            Vector3 up = Vector3.up;
            _props.AddTube(p - up * 0.05f, p + up * h * 0.08f, h * 0.16f, h * 0.14f, 6, stD, st, true);
            _props.AddTube(p + up * h * 0.08f, p + up * h * 0.5f, h * 0.06f, h * 0.05f, 6, st, st);
            _props.AddTube(p + up * h * 0.5f, p + up * h * 0.56f, h * 0.15f, h * 0.15f, 6, st, st, true);
            AddBox(p + up * h * 0.64f, Vector3.right, up, new Vector3(h * 0.09f, h * 0.09f, h * 0.09f), glow);
            // montants de pierre aux angles de la lampe : on voit une fenêtre éclairée plutôt qu'un cube jaune uni
            for (int k = 0; k < 4; k++)
            {
                Vector3 o = new Vector3(k % 2 == 0 ? -1f : 1f, 0f, k < 2 ? -1f : 1f) * (h * 0.085f);
                AddBox(p + up * h * 0.64f + o, Vector3.right, up, new Vector3(h * 0.022f, h * 0.095f, h * 0.022f), stD);
            }
            AddBox(p + up * h * 0.64f, Vector3.right, up, new Vector3(h * 0.1f, h * 0.012f, h * 0.1f), stD); // traverse au milieu
            // chapeau posé sur la lampe (il commence sous le haut du bloc lumineux : avant, il paraissait flotter)
            // chapeau et pointe en cônes du kit de paysage (faces bien orientées : avec AddTube, on ne voyait que l'intérieur
            // du chapeau et il paraissait détaché de la lampe)
            Color st0 = st; st0.a = 0f; // pas de vent sur la pierre
            LoomaLandscapeKit.Cone(_props, p + up * h * 0.72f, h * 0.19f, h * 0.16f, 6, st0, stD); // pas trop large : la lumière se voit d'en haut
            LoomaLandscapeKit.Cone(_props, p + up * h * 0.86f, h * 0.035f, h * 0.1f, 6, st0, stD);
        }

        void BuildLotus(int count)
        {
            Vector2 pc = LoomaTerrainShape.PoolCenter, pr = LoomaTerrainShape.PoolRadii;
            Color stem = new Color(0.3f, 0.5f, 0.25f, 0.2f), leafC = new Color(0.25f, 0.5f, 0.28f), leafE = new Color(0.4f, 0.66f, 0.36f);
            float wl = LoomaTerrainShape.WaterLevel;
            for (int i = 0, tries = 0; i < count && tries < 300; tries++)
            {
                float a = R(0f, Mathf.PI * 2f), rr = R(0.55f, 0.95f);
                float x = pc.x + Mathf.Cos(a) * pr.x * rr, z = pc.y + Mathf.Sin(a) * pr.y * rr;
                float dep = LoomaTerrainShape.WaterDepth(x, z);
                if (dep < 0.08f || dep > 0.8f || !Free(x, z, 1.0f)) continue;
                var b = new Vector3(x, wl - dep, z);
                // feuille ronde dressée au-dessus de l'eau
                float lh = R(0.25f, 0.45f);
                Vector3 lp = new Vector3(x + R(-0.15f, 0.15f), wl + lh, z + R(-0.15f, 0.15f));
                _props.AddTube(b, lp, 0.012f, 0.01f, 4, stem, stem);
                _foliage.AddDisc(Matrix4x4.TRS(lp, Quaternion.Euler(R(-12f, 12f), R(0f, 360f), R(-12f, 12f)), Vector3.one), R(0.18f, 0.26f), 12, 0f, -0.05f, leafC, leafE, 0.25f);
                if (R() < 0.75f)
                {
                    float fh = lh + R(0.1f, 0.3f);
                    Vector3 fp = new Vector3(x, wl + fh, z);
                    _props.AddTube(b, fp, 0.012f, 0.01f, 4, stem, stem);
                    Color pin = new Color(1f, 0.72f, 0.82f, 0.3f), white = new Color(1f, 0.95f, 0.96f, 0.3f);
                    for (int k = 0; k < 9; k++)
                    {
                        float ang = k / 9f * Mathf.PI * 2f + R(-0.1f, 0.1f);
                        Vector3 o = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                        float open = k % 2 == 0 ? 0.55f : 0.3f;
                        _foliage.AddBlade(fp, (Vector3.up + o * open).normalized, o * 0.04f, 0.13f, 0.06f, 3, white, pin, 0.3f, MeshBuilder.LeafProfile);
                    }
                    Color heart = new Color(1f, 0.85f, 0.3f, 0f);
                    _props.AddTube(fp, fp + Vector3.up * 0.03f, 0.025f, 0.02f, 6, heart, heart, true);
                }
                Occupy(b); i++;
            }
        }

        /// <summary>Dimerss : nuages de fleurs roses posés sur les houppiers (forme provisoire, style diorama).</summary>
        void BuildBlossoms()
        {
            foreach (var t in _treeSpots)
            {
                float h = t.z * 2f, crown = t.z;
                if (h < 2.2f) continue;
                int n = 9 + (int)(R() * 5f);
                for (int i = 0; i < n; i++)
                {
                    float a = R() * Mathf.PI * 2f, rr = R(0.1f, 0.75f) * crown;
                    Vector3 c = new Vector3(t.x + Mathf.Cos(a) * rr, 0f, t.y + Mathf.Sin(a) * rr);
                    c.y = LoomaTerrainShape.Height(t.x, t.y) + h * R(0.62f, 0.9f);
                    float sz = crown * R(0.16f, 0.27f);
                    Color pink = Color.Lerp(new Color(1f, 0.78f, 0.86f), new Color(0.98f, 0.62f, 0.76f), R()); pink.a = 0.35f;
                    Color white = new Color(1f, 0.94f, 0.96f, 0.35f);
                    var m = Matrix4x4.TRS(c, Quaternion.Euler(0f, R() * 360f, 0f), new Vector3(sz, sz * 0.7f, sz));
                    _foliage.AddBlob(m, 1, 0.4f, 3.5f, (int)(R() * 1000f), false, (d, nrm) => d.y > 0.4f ? white : pink);
                }
            }
        }

        void AddTree(Vector3 p, float height, int seed)
        {
            float trunkR = height * 0.045f;
            Vector3 lean = new Vector3(R(-0.25f, 0.25f), 1f, R(-0.25f, 0.25f)).normalized;
            Vector3 top = p + lean * height * 0.62f;
            Color bark = LoomaPalette.Vary(LoomaPalette.Bark, 0.12f, _rng); bark.a = 0f;
            Color barkL = LoomaPalette.Vary(LoomaPalette.BarkLight, 0.1f, _rng); barkL.a = 0f;
            _props.AddTube(p - Vector3.up * 0.3f, top, trunkR * 1.5f, trunkR * 0.7f, 9, bark, barkL);
            // racines
            for (int r = 0; r < 4; r++)
            {
                float a = r * Mathf.PI * 0.5f + R(-0.4f, 0.4f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 end = p + d * trunkR * 4.5f;
                end.y = LoomaTerrainShape.Height(end.x, end.z) - 0.05f;
                _props.AddTube(p + Vector3.up * trunkR * 2f, end, trunkR * 0.6f, trunkR * 0.15f, 5, bark, bark);
            }
            // branches
            for (int b = 0; b < 3; b++)
            {
                float a = R(0f, Mathf.PI * 2f);
                Vector3 s = p + lean * height * R(0.35f, 0.55f);
                Vector3 e = s + new Vector3(Mathf.Cos(a), R(0.4f, 0.8f), Mathf.Sin(a)) * height * 0.22f;
                _props.AddTube(s, e, trunkR * 0.45f, trunkR * 0.2f, 5, bark, barkL);
            }
            // feuillage : plusieurs boules, plus claires sur le dessus (lumière du soleil)
            int blobs = 5 + _rng.Next(3);
            Color leafA = LoomaPalette.Vary(LoomaPalette.Emerald, 0.15f, _rng);
            Color leafB = LoomaPalette.Vary(LoomaPalette.EmeraldLight, 0.12f, _rng);
            for (int k = 0; k < blobs; k++)
            {
                Vector3 off = new Vector3(R(-1f, 1f), R(-0.3f, 0.8f), R(-1f, 1f)) * height * 0.22f;
                float s = height * R(0.2f, 0.3f);
                var m = Matrix4x4.TRS(top + off + Vector3.up * height * 0.12f, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(s, s * 0.85f, s));
                _foliage.AddBlob(m, 2, 0.22f, 2.2f, seed * 10 + k, false, (dir, nrm) =>
                {
                    float up = Mathf.Clamp01(nrm.y * 0.5f + 0.5f);
                    Color c = Color.Lerp(LoomaPalette.EmeraldDeep, Color.Lerp(leafA, leafB, up), up);
                    c.a = 0.18f;
                    return c;
                });
            }
            Occupy(p);
        }

        /// <summary>Souches et racines : sur les berges, là où le sol est humide (assets réalistes seulement).</summary>
        void BuildBankWood()
        {
            // Le bloc de racines Poly Haven est une motte dressée (arbre déraciné) : on ne le pose pas pour l'instant.
            int stumps = 0, roots = 1;
            for (int i = 0; i < 400 && (stumps < 3 || roots < 1); i++)
            {
                if (!TryPlaceLand(out var p, 0.15f, 0.4f, 2.2f, 4)) continue;
                if (p.y > 0.9f || InFrontView(p.x, p.z)) continue;
                if (roots < 1 && _nat.Has(LoomaNatureRole.Roots) && p.y < 0.5f)
                {
                    PlaceByHeight(_nat.Pick(LoomaNatureRole.Roots, _rng), p, R(0.7f, 0.9f), true, 0.15f);
                    roots++;
                }
                else if (stumps < 3 && _nat.Has(LoomaNatureRole.Stump))
                {
                    PlaceByHeight(_nat.Pick(LoomaNatureRole.Stump, _rng), p, R(0.45f, 0.65f), true, 0.08f);
                    _woodSpots.Add(p);
                    stumps++;
                }
                else continue;
                Occupy(p);
            }
        }

        /// <summary>Sous-bois réaliste : petits arbustes, plantes basses et touffes de mousse (assets réalistes seulement).</summary>
        void BuildUndergrowth(int count)
        {
            if (!_nat.Has(LoomaNatureRole.ShrubSmall) && !_nat.Has(LoomaNatureRole.ShrubLow) && !_nat.Has(LoomaNatureRole.Moss)) return;
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.04f, 0.55f, 0.35f, 10)) continue;
                float r = R();
                if (p.y < 0.4f && _nat.Has(LoomaNatureRole.Moss) && r < 0.35f)
                {
                    // mousse : en petits tapis près de l'eau et des rochers
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 q = p + new Vector3(R(-0.3f, 0.3f), 0f, R(-0.3f, 0.3f));
                        q.y = LoomaTerrainShape.Height(q.x, q.z);
                        PlaceByHeight(_nat.Pick(LoomaNatureRole.Moss, _rng), q, R(0.07f, 0.12f), false, 0.1f);
                    }
                }
                else if (_nat.Has(LoomaNatureRole.ShrubSmall) && r < 0.75f)
                    PlaceByHeight(_nat.Pick(LoomaNatureRole.ShrubSmall, _rng), p, R(0.25f, 0.45f), false, 0.03f);
                else if (_nat.Has(LoomaNatureRole.ShrubLow))
                    PlaceByHeight(_nat.Pick(LoomaNatureRole.ShrubLow, _rng), p, R(0.18f, 0.3f), false, 0.03f);
            }
        }

        void BuildBushes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.12f, 0.5f, 1.0f)) continue;
                if (FallView(p.x, p.z)) continue;
                float s = R(0.35f, 0.85f);
                if (InFrontView(p.x, p.z)) s *= 0.7f;
                var shrub = _nat.Pick(LoomaNatureRole.ShrubBroad, _rng);
                if (shrub != null)
                {
                    // un arbuste sur trois seulement (le sous-bois réaliste complète) ; ombre pour les plus grands
                    if (i % 3 != 0) continue;
                    float hgt = s * 1.5f;
                    PlaceByHeight(shrub, p, hgt, hgt > 0.9f, 0.06f);
                    Occupy(p);
                    continue;
                }
                Color a = LoomaPalette.Vary(LoomaPalette.Emerald, 0.18f, _rng);
                Color b = LoomaPalette.Vary(LoomaPalette.MossLight, 0.12f, _rng);
                int parts = 2 + _rng.Next(3);
                for (int k = 0; k < parts; k++)
                {
                    Vector3 off = new Vector3(R(-0.6f, 0.6f), 0f, R(-0.6f, 0.6f)) * s;
                    float ss = s * R(0.7f, 1.1f);
                    var m = Matrix4x4.TRS(p + off + Vector3.up * ss * 0.45f, Quaternion.identity, new Vector3(ss, ss * 0.8f, ss));
                    _foliage.AddBlob(m, 1, 0.25f, 2.5f, i * 7 + k, false, (dir, nrm) =>
                    {
                        float up = Mathf.Clamp01(nrm.y * 0.5f + 0.5f);
                        Color c = Color.Lerp(LoomaPalette.EmeraldDeep, Color.Lerp(a, b, up), up);
                        c.a = 0.12f * Mathf.Clamp01(dir.y + 0.5f);
                        return c;
                    });
                }
                // quelques baies sur certains buissons
                if (R() < 0.35f)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 d = new Vector3(R(-1f, 1f), R(0.2f, 1f), R(-1f, 1f)).normalized;
                        var m = Matrix4x4.TRS(p + Vector3.up * s * 0.45f + d * s * 0.85f, Quaternion.identity, Vector3.one * 0.05f);
                        _foliage.AddBlob(m, 0, 0f, 1f, k, true, (dd, nn) => new Color(0.85f, 0.18f, 0.22f, 0.12f));
                    }
                }
                Occupy(p);
            }
        }

        // ------------------------------------------------------------------ Petite végétation

        void BuildGrass(int tufts)
        {
            for (int i = 0; i < tufts; i++)
            {
                if (!TryPlaceLand(out var p, 0.02f, 0.55f, 0f, 8)) continue;
                float dens = LoomaTerrainShape.Fbm(p.x * 0.4f + 5f, p.z * 0.4f + 9f);
                if (R() > dens * 1.6f) continue;
                int blades = 4 + _rng.Next(4);
                Color baseC = LoomaPalette.Vary(LoomaPalette.EmeraldDeep, 0.15f, _rng);
                Color tipC = LoomaPalette.Vary(R() < 0.5f ? LoomaPalette.MossLight : LoomaPalette.EmeraldLight, 0.12f, _rng);
                float hgt = R(0.22f, 0.5f) * (p.y < 0.25f ? 1.4f : 1f);
                for (int b = 0; b < blades; b++)
                {
                    float a = R(0f, Mathf.PI * 2f);
                    Vector3 off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(0f, 0.12f);
                    Vector3 up = new Vector3(R(-0.25f, 0.25f), 1f, R(-0.25f, 0.25f));
                    Vector3 bend = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(0.15f, 0.45f);
                    _foliage.AddBlade(p + off - Vector3.up * 0.02f, up, bend, hgt * R(0.7f, 1.2f), R(0.035f, 0.06f), 3, baseC, tipC, 1f, MeshBuilder.GrassProfile);
                }
            }
        }

        void BuildFerns(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.05f, 0.5f, 0.6f)) continue;
                // les fougères aiment l'ombre et l'humidité : près de l'eau ou des arbres
                bool nearWater = p.y < 0.45f;
                if (!nearWater && R() < 0.5f) continue;
                float size = R(0.45f, 0.9f) * (InFrontView(p.x, p.z) ? 0.75f : 1f);
                var fern = _nat.Pick(LoomaNatureRole.Fern, _rng);
                if (fern != null)
                {
                    PlaceByHeight(fern, p, size * 0.75f, false, 0.02f);
                    Occupy(p);
                    continue;
                }
                int fronds = 6 + _rng.Next(4);
                Color baseC = LoomaPalette.Vary(LoomaPalette.EmeraldDeep, 0.1f, _rng);
                Color tipC = LoomaPalette.Vary(LoomaPalette.Emerald, 0.15f, _rng);
                for (int f = 0; f < fronds; f++)
                {
                    float a = f / (float)fronds * Mathf.PI * 2f + R(-0.2f, 0.2f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 up = (Vector3.up * 1.2f + d * 0.6f).normalized;
                    _foliage.AddBlade(p, up, d * 0.55f - Vector3.up * 0.2f, size * R(0.8f, 1.1f), size * 0.32f, 6, baseC, tipC, 0.8f,
                        t => MeshBuilder.LeafProfile(t) * (((int)(t * 12f)) % 2 == 0 ? 1f : 0.7f));
                }
                Occupy(p);
            }
        }

        void BuildFlowers(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.08f, 0.45f, 0.25f, 12)) continue;
                Color petal = LoomaPalette.Flowers[_rng.Next(LoomaPalette.Flowers.Length)];
                int stems = 1 + _rng.Next(3);
                for (int s = 0; s < stems; s++)
                {
                    Vector3 top = AddFlower(p + new Vector3(R(-0.12f, 0.12f), 0f, R(-0.12f, 0.12f)), petal, R(0.22f, 0.45f), i * 3 + s);
                    if (s == 0) _res.FlowerPoints.Add(top + Vector3.up * 0.05f);
                }
                Occupy(p);
            }
        }

        void BuildMushrooms(int count)
        {
            Vector3 center = (_res.LogStart + _res.LogEnd) * 0.5f;
            // près du tronc de l'escargot, puis en petites colonies au pied des souches et du second tronc
            int perSpot = 4;
            int total = count + _woodSpots.Count * perSpot;
            for (int i = 0; i < total; i++)
            {
                Vector3 p;
                if (i < count) p = center + new Vector3(R(-2f, 2f), 0f, R(-1.6f, 1.6f));
                else
                {
                    Vector3 w = _woodSpots[(i - count) / perSpot];
                    float a = R(0f, Mathf.PI * 2f);
                    p = w + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R(0.3f, 0.6f);
                }
                p.y = LoomaTerrainShape.Height(p.x, p.z);
                if (p.y < 0.05f) continue;
                float h = R(0.08f, 0.2f);
                Color stem = new Color(0.93f, 0.89f, 0.80f, 0f);
                _props.AddTube(p, p + Vector3.up * h, 0.025f, 0.02f, 6, stem, stem);
                Color cap = R() < 0.5f ? new Color(0.78f, 0.42f, 0.22f) : new Color(0.62f, 0.38f, 0.24f);
                var m = Matrix4x4.TRS(p + Vector3.up * h, Quaternion.identity, new Vector3(0.09f, 0.055f, 0.09f) * R(0.8f, 1.3f));
                _props.AddBlob(m, 1, 0.08f, 2f, i, false, (dir, nrm) =>
                {
                    Color c = dir.y < 0f ? new Color(0.9f, 0.84f, 0.72f) : cap;
                    c.a = 0f;
                    return c;
                });
            }
        }

        void BuildLog()
        {
            // Tronc mort couché près du bassin (côté est), habitat de l'escargot
            Vector3 a = LoomaLayout.Current.logA;
            Vector3 b = LoomaLayout.Current.logB;
            a.y = LoomaTerrainShape.Height(a.x, a.z) + 0.2f;
            b.y = LoomaTerrainShape.Height(b.x, b.z) + 0.18f;
            Color bark = LoomaPalette.Bark; bark.a = 0f;
            Color barkL = LoomaPalette.BarkLight; barkL.a = 0f;
            var trunk = _nat.Pick(LoomaNatureRole.DeadTrunk, _rng);
            if (trunk != null)
            {
                // Tronc scanné, couché dans l'axe a → b ; l'escargot grimpe dessus (rayon = celui du modèle)
                Vector3 sz = LoomaNatureLibrary.Size(trunk);
                bool alongX = sz.x >= sz.z;
                float len = alongX ? sz.x : sz.z;
                float thick = Mathf.Max(sz.y, alongX ? sz.z : sz.x);
                Vector3 axis = b - a;
                float k = axis.magnitude * 1.08f / Mathf.Max(0.1f, len);
                float kr = 0.5f / Mathf.Max(0.05f, thick);
                Vector3 flat = new Vector3(axis.x, 0f, axis.z).normalized;
                Quaternion rot = Quaternion.FromToRotation(alongX ? Vector3.right : Vector3.forward, flat);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 scale = alongX ? new Vector3(k, kr, kr) : new Vector3(kr, kr, k);
                _nat.Place(trunk, mid - Vector3.up * 0.27f, rot, scale, true);
            }
            else
                _props.AddTube(a, b, 0.26f, 0.22f, 10, bark, barkL, true);
            // mousse sur le dessus
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, R(0.1f, 0.9f)) + Vector3.up * 0.2f;
                var m = Matrix4x4.TRS(p, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(0.22f, 0.08f, 0.18f));
                _foliage.AddBlob(m, 1, 0.3f, 3f, 500 + i, false, (dir, nrm) => new Color(0.48f, 0.66f, 0.26f, 0.05f));
            }
            _res.LogStart = a;
            _res.LogEnd = b;
            _res.LogRadius = 0.25f;
            _occupied.Add(new Vector2(a.x, a.z));
            _occupied.Add(new Vector2((a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f));
            _occupied.Add(new Vector2(b.x, b.z));
        }


        // ------------------------------------------------------------------ Décor enrichi

        readonly List<Vector3> _woodSpots = new List<Vector3>(); // souches et tronc : champignons autour

        /// <summary>Une fleur sauvage (tige + corolle à cœur jaune) ; renvoie le haut de la tige.</summary>
        Vector3 AddFlower(Vector3 basePos, Color petal, float h, int seed)
        {
            Vector3 top = basePos + new Vector3(R(-0.06f, 0.06f), h, R(-0.06f, 0.06f));
            Color stem = LoomaPalette.Moss; stem.a = 0f;
            Color stemTop = LoomaPalette.Moss; stemTop.a = 0.9f;
            _foliage.AddTube(basePos, top, 0.012f, 0.009f, 4, stem, stemTop);
            var m = Matrix4x4.TRS(top, Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(0.07f, 0.035f, 0.07f));
            Color pc = LoomaPalette.Vary(petal, 0.06f, _rng);
            _foliage.AddBlob(m, 1, 0.35f, 4f, seed, true, (dir, nrm) =>
            {
                Color c = dir.y > 0.6f ? new Color(1f, 0.82f, 0.25f) : pc; // cœur jaune
                c.a = 1f;
                return c;
            });
            return top;
        }

        static Vector2 StreamSide(float t, float sideSign, float offset) => LoomaTerrainShape.StreamSide(t, sideSign, offset);

        /// <summary>Galets et pierres scannés le long des berges du ruisseau, à moitié dans l'eau.</summary>
        void BuildStreamStones(int count)
        {
            int placed = 0;
            for (int i = 0; i < count * 5 && placed < count; i++)
            {
                float t = R(0.08f, 0.95f);
                float width = LoomaTerrainShape.StreamWidth(t);
                Vector2 q = StreamSide(t, R() < 0.5f ? -1f : 1f, width * R(0.55f, 1.15f));
                float h = LoomaTerrainShape.Height(q.x, q.y);
                if (h < -0.3f || h > 0.3f || !Free(q.x, q.y, 0.45f)) continue;
                AddRock(new Vector3(q.x, h, q.y), R(0.1f, 0.26f), R(0.45f, 0.7f), 700 + i);
                placed++;
            }
        }

        /// <summary>Petits rapides : pierres scannées en travers du courant, certaines affleurent.</summary>
        void BuildRapids()
        {
            foreach (float c in LoomaLayout.Current.rapids)
            {
                for (int k = 0; k < 9; k++)
                {
                    float t = c + R(-0.035f, 0.035f);
                    float w = LoomaTerrainShape.StreamWidth(t);
                    Vector2 q = StreamSide(t, R() < 0.5f ? -1f : 1f, w * R(0f, 0.75f));
                    float h = LoomaTerrainShape.Height(q.x, q.y);
                    AddRock(new Vector3(q.x, h + 0.08f, q.y), R(0.18f, 0.34f), R(0.6f, 0.95f), 1500 + k); // le dessus affleure
                }
            }
        }

        /// <summary>Branches mortes qui avancent au-dessus de l'eau : perchoirs du martin-pêcheur.</summary>
        void BuildKingfisherPerches(int count)
        {
            Color bark = LoomaPalette.Bark; bark.a = 0f;
            Color barkL = LoomaPalette.BarkLight; barkL.a = 0f;
            int placed = 0;
            for (int i = 0; i < 200 && placed < count; i++)
            {
                float t = R(0.12f, 0.9f);
                float sideSign = R() < 0.5f ? -1f : 1f;
                float w = LoomaTerrainShape.StreamWidth(t);
                Vector2 bank = StreamSide(t, sideSign, w + 0.9f);
                Vector2 tip = StreamSide(t, sideSign, w * 0.25f);
                float hb = LoomaTerrainShape.Height(bank.x, bank.y);
                if (hb < 0.05f || hb > 1.4f || FallView(bank.x, bank.y)) continue;
                if (!Free(bank.x, bank.y, 0.6f) || LoomaTerrainShape.Rapid(t) > 0f) continue;
                bool far = true;
                foreach (var kp in _res.KingfisherPerches) if (Vector2.Distance(new Vector2(kp.x, kp.z), tip) < 4f) far = false;
                if (!far) continue;
                Vector3 a = new Vector3(bank.x, hb - 0.1f, bank.y);
                Vector3 b = new Vector3(tip.x, 0.75f, tip.y);
                _props.AddTube(a, b, 0.07f, 0.025f, 6, bark, barkL);
                Vector3 mid = Vector3.Lerp(a, b, 0.55f);
                _props.AddTube(mid, mid + new Vector3(R(-0.3f, 0.3f), 0.35f, R(-0.3f, 0.3f)), 0.025f, 0.01f, 5, bark, barkL);
                _res.KingfisherPerches.Add(b + Vector3.up * 0.03f);
                Occupy(a);
                placed++;
            }
        }

        /// <summary>Rochers moussus dans l'étang dont le dessus sort de l'eau : la tortue s'y dore au soleil.</summary>
        void BuildBaskingRocks(int count)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
            for (int i = 0; i < 400 && _res.BaskRocks.Count < count; i++)
            {
                float a = R(0f, Mathf.PI * 2f), k = R(0.86f, 1.08f);
                float x = c.x + Mathf.Cos(a) * r.x * k, z = c.y + Mathf.Sin(a) * r.y * k;
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.25f || depth > 0.8f || !Free(x, z, 2.0f)) continue;
                float size = Mathf.Clamp((depth + 0.25f) / 0.9f, 0.55f, 1.05f);
                Vector3 p = new Vector3(x, -depth, z);
                AddRock(p, size, 0.75f, 1700 + i);
                float top = -depth + _lastRockTop;
                if (top < 0.06f)
                {
                    // le scan est trop bas : une pierre plate posée dessus fait affleurer le perchoir
                    var m = Matrix4x4.TRS(new Vector3(x, 0.02f, z), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(0.5f, 0.16f, 0.42f));
                    _props.AddBlob(m, 1, 0.15f, 1.4f, 1750 + i, true, (d3, nrm) =>
                    {
                        Color col = Color.Lerp(LoomaPalette.Stone, LoomaPalette.MossLight, Mathf.Clamp01(nrm.y - 0.5f) * 0.7f);
                        col.a = 0f;
                        return col;
                    });
                    top = 0.1f;
                }
                _res.BaskRocks.Add(new Vector3(x, top, z));
            }
        }

        /// <summary>
        /// Labyrinthe de racines immergées : des murs de racines partent alternativement des deux rives du bassin.
        /// Les courants les contournent (obstacles de LoomaFlow) ; des crevettes se cachent dans les creux.
        /// </summary>
        void BuildRootMaze(int walls)
        {
            LoomaFlow.Obstacles.Clear();
            if (walls <= 0) return;
            Color bark = LoomaPalette.Bark; bark.a = 0f;
            Color barkL = LoomaPalette.BarkLight; barkL.a = 0f;
            Color mossy = Color.Lerp(LoomaPalette.Bark, LoomaPalette.Moss, 0.45f); mossy.a = 0f;
            Vector2 c = LoomaTerrainShape.PoolCenter, r = LoomaTerrainShape.PoolRadii;
            for (int w = 0; w < walls; w++)
            {
                // murs répartis d'ouest en est, partant tantôt de la rive nord, tantôt de la rive sud
                float fx = Mathf.Lerp(-0.72f, 0.72f, walls == 1 ? 0.5f : w / (float)(walls - 1));
                float north = w % 2 == 0 ? 1f : -1f;
                float bankZ = c.y + north * r.y * Mathf.Sqrt(Mathf.Max(0.05f, 1f - fx * fx)) * 1.02f;
                Vector2 start = new Vector2(c.x + fx * r.x + R(-0.3f, 0.3f), bankZ);
                Vector2 end = new Vector2(start.x + R(-0.9f, 0.9f), c.y - north * r.y * R(0.05f, 0.3f));
                // le mur avance par arcs de racines qui se chevauchent
                Vector2 dir = (end - start).normalized;
                Vector2 side = new Vector2(-dir.y, dir.x);
                float len = Vector2.Distance(start, end);
                int arcs = Mathf.Max(2, Mathf.RoundToInt(len / 0.85f));
                Vector2 prev = start;
                for (int k = 1; k <= arcs; k++)
                {
                    Vector2 q = Vector2.Lerp(start, end, k / (float)arcs) + side * R(-0.25f, 0.25f);
                    // chaque arc sort de l'eau puis replonge : les racines restent bien visibles
                    float ya = Mathf.Clamp(LoomaTerrainShape.Height(prev.x, prev.y) - 0.05f, -0.35f, 0.1f);
                    float yb = Mathf.Clamp(LoomaTerrainShape.Height(q.x, q.y) - 0.05f, -0.35f, 0.1f);
                    Vector3 a = new Vector3(prev.x, ya, prev.y);
                    Vector3 b = new Vector3(q.x, yb, q.y);
                    Vector3 mid = (a + b) * 0.5f + new Vector3(side.x, 0f, side.y) * R(-0.15f, 0.15f);
                    // point de contrôle de la courbe : le sommet de l'arc dépasse l'eau de 15 à 28 cm
                    mid.y = 2f * R(0.15f, 0.28f) - (a.y + b.y) * 0.5f;
                    float rad = R(0.1f, 0.16f);
                    // arc en 4 tronçons courbes, nœuds aux jointures : silhouette de racine plutôt que de piquet
                    Vector3 prevP = a;
                    for (int seg = 1; seg <= 4; seg++)
                    {
                        float tt = seg / 4f;
                        Vector3 pp = Vector3.Lerp(Vector3.Lerp(a, mid, tt), Vector3.Lerp(mid, b, tt), tt);
                        float r0 = rad * Mathf.Lerp(1f, 0.75f, (seg - 1) / 4f), r1 = rad * Mathf.Lerp(1f, 0.75f, tt);
                        _props.AddTube(prevP, pp, r0, r1, 7, seg % 2 == 0 ? mossy : bark, seg % 2 == 0 ? bark : mossy);
                        _props.AddBlob(Matrix4x4.TRS(pp, Quaternion.identity, Vector3.one * r1 * 1.08f), 1, 0.1f, 2f, 1900 + seg, false, (d3, n3) => mossy);
                        prevP = pp;
                    }
                    // radicelles qui plongent
                    for (int s = 0; s < 2; s++)
                    {
                        Vector3 from = Vector3.Lerp(a, b, R(0.25f, 0.75f)) + Vector3.up * 0.1f;
                        Vector3 to = from + new Vector3(R(-0.4f, 0.4f), -0.45f, R(-0.4f, 0.4f));
                        _props.AddTube(from, to, rad * 0.45f, rad * 0.12f, 5, barkL, bark);
                    }
                    LoomaFlow.Obstacles.Add(new Vector4(prev.x, prev.y, q.x, q.y));
                    prev = q;
                }
                // départ du mur : un faisceau de grosses racines qui sort de la rive
                Vector3 s0 = new Vector3(start.x, LoomaTerrainShape.Height(start.x, start.y), start.y);
                for (int f = 0; f < 4; f++)
                {
                    Vector3 tip = s0 + new Vector3(dir.x, 0f, dir.y) * R(0.6f, 1.1f) + new Vector3(side.x, 0f, side.y) * R(-0.6f, 0.6f);
                    tip.y = Mathf.Clamp(LoomaTerrainShape.Height(tip.x, tip.z), -0.3f, 0.2f);
                    Vector3 up = s0 + Vector3.up * R(0.25f, 0.5f) - new Vector3(dir.x, 0f, dir.y) * 0.3f;
                    _props.AddTube(up, (up + tip) * 0.5f + Vector3.up * 0.15f, 0.16f, 0.12f, 7, bark, mossy);
                    _props.AddTube((up + tip) * 0.5f + Vector3.up * 0.15f, tip, 0.12f, 0.06f, 7, mossy, bark);
                }
                Occupy(new Vector3(start.x, 0f, start.y));
                // creux pour les crevettes : contre le mur, près de la rive (il faut y guider le courant)
                if (_res.ShrimpPockets.Count < LoomaLayout.Current.shrimpPockets)
                {
                    Vector2 pk = Vector2.Lerp(start, end, R(0.25f, 0.45f)) + side * (R() < 0.5f ? -0.55f : 0.55f);
                    float h = LoomaTerrainShape.Height(pk.x, pk.y);
                    if (h < -0.25f) _res.ShrimpPockets.Add(new Vector3(pk.x, h + 0.04f, pk.y));
                }
            }
        }

        /// <summary>Endroits au bord de l'étang, côté joueur, où la salamandre se cache sous les feuilles.</summary>
        void FindSalamanderHomes(int count)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter;
            // Contraintes relâchées par paliers : il faut toujours une salamandre quand le niveau la demande.
            float[] pdMin = { 1.22f, 1.15f, 1.1f }, pdMax = { 1.5f, 1.8f, 2.4f }, space = { 0.7f, 0.45f, 0f };
            bool[] nearSide = { true, true, false };
            for (int pass = 0; pass < 3 && _res.SalamanderHomes.Count < count; pass++)
            for (int i = 0; i < 600 && _res.SalamanderHomes.Count < count; i++)
            {
                Vector2 o = Random2();
                float x = c.x + o.x, z = c.y + o.y;
                float pd = LoomaTerrainShape.PoolDistance01(x, z);
                float h = LoomaTerrainShape.Height(x, z);
                if (pd < pdMin[pass] || pd > pdMax[pass] || h < 0.06f || h > 0.6f || (nearSide[pass] && z > c.y)) continue;
                if (space[pass] > 0f && !Free(x, z, space[pass])) continue;
                var home = new Vector3(x, h, z);
                _res.SalamanderHomes.Add(home);
                Occupy(home);
            }
            // Dernier recours : on longe la rive côté joueur jusqu'à trouver de la terre ferme.
            Vector2 r = LoomaTerrainShape.PoolRadii;
            for (float k = 1.2f; k < 3f && _res.SalamanderHomes.Count < count; k += 0.1f)
            for (int a = 0; a < 24 && _res.SalamanderHomes.Count < count; a++)
            {
                float ang = -Mathf.PI * 0.5f + (a % 2 == 0 ? 1 : -1) * (a / 2) * 0.25f;
                float x = c.x + Mathf.Cos(ang) * r.x * k, z = c.y + Mathf.Sin(ang) * r.y * k;
                float h = LoomaTerrainShape.Height(x, z);
                if (h < 0.06f) continue;
                var home = new Vector3(x, h, z);
                _res.SalamanderHomes.Add(home);
                Occupy(home);
            }
            if (_res.SalamanderHomes.Count < count) Debug.LogError("[LOOMA] Aucune place trouvée pour la salamandre.");
        }

        Vector2 Random2() => new Vector2(R(-8f, 8f), R(-7f, 7f));

        /// <summary>Second tronc mort couché dans le sous-bois (habitat, champignons).</summary>
        void BuildSecondTrunk()
        {
            var trunk = _nat.PickId(LoomaNatureRole.DeadTrunk, "Dead_Trunk_02", _rng);
            if (trunk == null) return;
            for (int i = 0; i < 200; i++)
            {
                if (!TryPlaceLand(out var p, 0.35f, 0.18f, 2.8f)) continue;
                if (p.y > 1.3f || InFrontView(p.x, p.z) || FallView(p.x, p.z) || NearWater(p.x, p.z, 1.5f)) continue;
                Vector3 sz = LoomaNatureLibrary.Size(trunk);
                float k = R(2.6f, 3.2f) / Mathf.Max(0.1f, Mathf.Max(sz.x, sz.z));
                float yaw = R(0f, 360f);
                _nat.Place(trunk, p - Vector3.up * (sz.y * k * 0.18f), Quaternion.Euler(0f, yaw, 0f), Vector3.one * k, true);
                Vector3 axis = Quaternion.Euler(0f, yaw, 0f) * (sz.x >= sz.z ? Vector3.right : Vector3.forward) * (Mathf.Max(sz.x, sz.z) * k * 0.4f);
                Occupy(p); Occupy(p + axis); Occupy(p - axis);
                _woodSpots.Add(p + axis * 0.8f);
                _woodSpots.Add(p - axis * 0.6f);
                return;
            }
        }

        /// <summary>
        /// Couronne d'arbres (v1.4, univers Stony) : comme sur les planches de l'Art Bible, une rangée continue de grands arbres
        /// au fond, une seconde rangée plus basse juste devant, et des arbres sur les deux côtés jusqu'aux coins avant.
        /// Le devant reste dégagé (vue de jeu, cascade, sentier, berges).
        /// </summary>
        void BuildTreeCrown()
        {
            float H = LoomaTerrainShape.HalfSize;
            var spots = new List<(Vector2 p, float h)>();
            for (float x = -H + 1.1f; x <= H - 1.1f; x += R(1.8f, 2.3f))          // fond : les plus grands, rangée serrée
                spots.Add((new Vector2(x + R(-0.3f, 0.3f), H - R(1.2f, 2.2f)), R(5.6f, 7.0f)));
            foreach (float side in new[] { -1f, 1f })                              // côtés, du fond jusqu'aux coins avant
                for (float z = H - 3.2f; z >= -H + 3.2f; z -= R(2.3f, 3.0f))
                    spots.Add((new Vector2(side * (H - R(1.3f, 2.3f)), z + R(-0.3f, 0.3f)), z > 0f ? R(4.8f, 6.2f) : R(3.8f, 5.0f)));
            for (float x = -H + 2.6f; x <= H - 2.6f; x += R(3.4f, 4.4f))          // seconde rangée, plus basse (en dernier : budget)
                spots.Add((new Vector2(x + R(-0.5f, 0.5f), H - R(3.0f, 4.0f)), R(4.2f, 5.4f)));

            int placed = 0;
            const int maxCrown = 30; // budget mobile
            foreach (var (q0, ht) in spots)
            {
                if (placed >= maxCrown) break;
                // emplacement pris (rocher, berge, sentier) : on essaie quelques voisins avant d'abandonner, pour éviter les trous
                Vector2 q = q0;
                bool ok = false;
                for (int t = 0; t < 12 && !ok; t++)
                {
                    q = t == 0 ? q0 : q0 + new Vector2(R(-1.7f, 1.7f), R(-1.7f, 1.7f)) * (0.5f + t / 24f);
                    if (!LoomaTerrainShape.InsideIsland(q.x, q.y, 1.1f)) continue; // le houppier ne déborde pas du socle
                    ok = CrownSpotOk(q);
                }
                if (!ok) continue;
                float h = LoomaTerrainShape.Height(q.x, q.y);
                var p = new Vector3(q.x, h, q.y);
                if (_nat.Has(LoomaNatureRole.TreeOak))
                {
                    float r = R();
                    var role = r < 0.42f ? LoomaNatureRole.TreeOak : r < 0.72f ? LoomaNatureRole.TreeAlder : LoomaNatureRole.TreeBirch;
                    var a = _nat.Pick(role, _rng) ?? _nat.Pick(LoomaNatureRole.TreeOak, _rng);
                    PlaceByHeight(a, p, ht, true, 0.02f);
                    _treeSpots.Add(new Vector4(p.x, p.z, ht * 0.5f, 0f));
                    Occupy(p);
                }
                else AddTree(p, ht * 0.85f, 70 + placed);
                placed++;
            }
            Debug.Log($"[LOOMA] Couronne d'arbres : {placed} arbres sur {spots.Count} emplacements.");
        }

        bool CrownSpotOk(Vector2 q)
        {
            float h = LoomaTerrainShape.Height(q.x, q.y);
            if (h < 0.3f || NearWater(q.x, q.y, 1.1f)) return false;               // ni dans l'eau ni sur la berge
            if (1f - LoomaTerrainShape.Normal(q.x, q.y).y > 0.5f) return false;
            if (InFrontView(q.x, q.y) || FallView(q.x, q.y)) return false;
            return TrailMask(q.x, q.y) <= 0.25f && Free(q.x, q.y, 1.2f);
        }

        /// <summary>Arbres de plus au fond et sur les côtés du diorama : un vrai sous-bois en arrière-plan.</summary>
        void BuildEdgeTrees(int count)
        {
            int placed = 0;
            for (int i = 0; i < count * 8 && placed < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.35f, 0.5f, 2.2f)) continue;
                float edge = Mathf.Max(Mathf.Abs(p.x), p.z);
                if (edge < LoomaTerrainShape.HalfSize - 4.2f) continue; // seulement fond (nord) et côtés
                if (InFrontView(p.x, p.z) || FallView(p.x, p.z)) continue;
                if (!PlaceRealTree(p)) AddTree(p, R(3.4f, 6.2f), 50 + placed);
                placed++;
            }
        }

        /// <summary>Sous-bois au pied des arbres : fougères, petits arbustes et mousse.</summary>
        void BuildTreeUndergrowth(int perTree)
        {
            foreach (var spot in _treeSpots)
            {
                for (int k = 0; k < perTree; k++)
                {
                    float a = R(0f, Mathf.PI * 2f);
                    float d = R(0.7f, 2.0f);
                    float x = spot.x + Mathf.Cos(a) * d, z = spot.y + Mathf.Sin(a) * d;
                    float h = LoomaTerrainShape.Height(x, z);
                    if (h < 0.05f || InFrontView(x, z) || !LoomaTerrainShape.InsideIsland(x, z, 0.6f)) continue;
                    if (1f - LoomaTerrainShape.Normal(x, z).y > 0.5f) continue;
                    var p = new Vector3(x, h, z);
                    float r = R();
                    if (r < 0.5f && _nat.Has(LoomaNatureRole.Fern))
                        PlaceByHeight(_nat.Pick(LoomaNatureRole.Fern, _rng), p, R(0.35f, 0.6f), false, 0.02f);
                    else if (r < 0.78f && _nat.Has(LoomaNatureRole.ShrubSmall))
                        PlaceByHeight(_nat.Pick(LoomaNatureRole.ShrubSmall, _rng), p, R(0.25f, 0.45f), false, 0.03f);
                    else if (_nat.Has(LoomaNatureRole.Moss))
                        for (int m = 0; m < 3; m++)
                        {
                            Vector3 q = p + new Vector3(R(-0.25f, 0.25f), 0f, R(-0.25f, 0.25f));
                            q.y = LoomaTerrainShape.Height(q.x, q.z);
                            PlaceByHeight(_nat.Pick(LoomaNatureRole.Moss, _rng), q, R(0.07f, 0.12f), false, 0.1f);
                        }
                }
            }
        }

        /// <summary>Branches mortes tombées au sol, sous les arbres.</summary>
        void BuildGroundBranches(int count)
        {
            if (!_nat.Has(LoomaNatureRole.Branches) || _treeSpots.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var spot = _treeSpots[_rng.Next(_treeSpots.Count)];
                float a = R(0f, Mathf.PI * 2f), d = R(0.6f, 2.2f);
                float x = spot.x + Mathf.Cos(a) * d, z = spot.y + Mathf.Sin(a) * d;
                float h = LoomaTerrainShape.Height(x, z);
                if (h < 0.05f || InFrontView(x, z) || 1f - LoomaTerrainShape.Normal(x, z).y > 0.3f) continue;
                var br = _nat.Pick(LoomaNatureRole.Branches, _rng);
                Vector3 sz = LoomaNatureLibrary.Size(br);
                // le modèle est déjà couché : longueur = plus grande emprise au sol
                float k = R(0.7f, 1.3f) / Mathf.Max(0.05f, Mathf.Max(sz.x, sz.z));
                Quaternion rot = Quaternion.Euler(R(-4f, 4f), R(0f, 360f), R(-4f, 4f));
                _nat.Place(br, new Vector3(x, h - sz.y * k * 0.15f, z), rot, Vector3.one * k, false, true);
            }
        }

        /// <summary>Fleurs sauvages en petites touffes à la lisière du sous-bois.</summary>
        void BuildFlowerPatches(int count)
        {
            int placed = 0;
            for (int i = 0; i < count * 10 && placed < count; i++)
            {
                if (!TryPlaceLand(out var p, 0.1f, 0.4f, 0.9f, 6)) continue;
                // lisière : un arbre entre 1,8 et 4,5 m, mais pas juste dessous
                float best = 99f;
                foreach (var t in _treeSpots) best = Mathf.Min(best, Vector2.Distance(new Vector2(t.x, t.y), new Vector2(p.x, p.z)));
                if (best < 1.8f || best > 4.5f) continue;
                Color main = LoomaPalette.Flowers[_rng.Next(LoomaPalette.Flowers.Length)];
                Color second = LoomaPalette.Flowers[_rng.Next(LoomaPalette.Flowers.Length)];
                int n = 5 + _rng.Next(5);
                for (int k = 0; k < n; k++)
                {
                    float a = R(0f, Mathf.PI * 2f), d = Mathf.Sqrt(R()) * 0.55f;
                    Vector3 b = p + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                    b.y = LoomaTerrainShape.Height(b.x, b.z);
                    Vector3 top = AddFlower(b, R() < 0.75f ? main : second, R(0.18f, 0.4f), 900 + i * 10 + k);
                    if (k == 0) _res.FlowerPoints.Add(top + Vector3.up * 0.05f);
                }
                Occupy(p);
                placed++;
            }
        }

        /// <summary>Iris d'eau (jaunes et violets) dans les zones calmes du bord du bassin, côté fond et côtés.</summary>
        void BuildIris(int count)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter, rad = LoomaTerrainShape.PoolRadii;
            int placed = 0;
            for (int i = 0; i < count * 20 && placed < count; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                float k = R(0.92f, 1.08f);
                float x = c.x + Mathf.Cos(a) * rad.x * k, z = c.y + Mathf.Sin(a) * rad.y * k;
                if (z < c.y - rad.y * 0.25f) continue; // pas sur le bord avant (lisibilité du bassin)
                float h = LoomaTerrainShape.Height(x, z);
                if (h < -0.12f || h > 0.15f || !Free(x, z, 0.7f)) continue;
                var p = new Vector3(x, h, z);
                Color leafBase = new Color(0.16f, 0.36f, 0.18f, 0f);
                Color leafTip = LoomaPalette.Vary(new Color(0.36f, 0.62f, 0.30f), 0.08f, _rng); leafTip.a = 0.7f;
                int leaves = 6 + _rng.Next(4);
                for (int l = 0; l < leaves; l++)
                {
                    float la = R(0f, Mathf.PI * 2f);
                    Vector3 d = new Vector3(Mathf.Cos(la), 0f, Mathf.Sin(la));
                    _foliage.AddBlade(p + d * R(0f, 0.08f) - Vector3.up * 0.03f, Vector3.up + d * 0.18f, d * 0.12f, R(0.45f, 0.72f), 0.045f, 4, leafBase, leafTip, 0.6f, MeshBuilder.LeafProfile);
                }
                Color petal = R() < 0.6f ? new Color(0.98f, 0.84f, 0.22f) : new Color(0.52f, 0.36f, 0.82f);
                int flowers = 1 + _rng.Next(3);
                for (int f = 0; f < flowers; f++)
                {
                    Vector3 b = p + new Vector3(R(-0.08f, 0.08f), 0f, R(-0.08f, 0.08f));
                    Vector3 top = b + new Vector3(R(-0.05f, 0.05f), R(0.6f, 0.85f), R(-0.05f, 0.05f));
                    Color stem = new Color(0.22f, 0.45f, 0.22f, 0f), stemTop = stem; stemTop.a = 0.8f;
                    _foliage.AddTube(b, top, 0.011f, 0.008f, 4, stem, stemTop);
                    var m = Matrix4x4.TRS(top, Quaternion.Euler(R(-10f, 10f), R(0f, 360f), 0f), new Vector3(0.075f, 0.065f, 0.075f));
                    Color pc = LoomaPalette.Vary(petal, 0.05f, _rng);
                    _foliage.AddBlob(m, 1, 0.45f, 3f, 1200 + i * 4 + f, true, (dir, nrm) =>
                    {
                        Color col = dir.y < -0.2f ? pc * 0.8f : pc; // pétales retombants plus sombres
                        col.a = 1f;
                        return col;
                    });
                }
                Occupy(p);
                placed++;
            }
        }

        // ------------------------------------------------------------------ Sous l'eau

        void BuildPebbles(int count)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < count; i++)
            {
                float x = R(r.xMin, r.xMax), z = R(r.yMin, r.yMax);
                float h = LoomaTerrainShape.Height(x, z);
                if (h > 0.05f || h < -1.6f) continue;
                float s = R(0.06f, 0.18f);
                var m = Matrix4x4.TRS(new Vector3(x, h + s * 0.2f, z), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(s * 1.3f, s * 0.6f, s));
                Color c = LoomaPalette.Vary(R() < 0.5f ? LoomaPalette.Stone : LoomaPalette.Sand, 0.18f, _rng);
                _props.AddBlob(m, 0, 0.1f, 2f, i, true, (dir, nrm) => { var cc = c; cc.a = 0f; return cc; });
            }
        }

        void BuildWaterPlants(int count)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            int placed = 0;
            for (int i = 0; i < count * 6 && placed < count; i++)
            {
                float x = R(r.xMin, r.xMax), z = R(r.yMin, r.yMax);
                float h = LoomaTerrainShape.Height(x, z);
                if (h > -0.35f || h < -1.4f) continue;
                Color baseC = new Color(0.10f, 0.32f, 0.20f);
                Color tipC = LoomaPalette.Vary(new Color(0.28f, 0.58f, 0.30f), 0.12f, _rng);
                int blades = 5 + _rng.Next(4);
                float len = Mathf.Min(-h - 0.08f, R(0.4f, 0.9f));
                for (int b = 0; b < blades; b++)
                {
                    float a = R(0f, Mathf.PI * 2f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    _foliage.AddBlade(new Vector3(x, h, z) + d * R(0f, 0.12f), Vector3.up + d * 0.15f, d * 0.2f, len * R(0.7f, 1.1f), 0.05f, 5, baseC, tipC, 1.4f, MeshBuilder.GrassProfile);
                }
                placed++;
            }
        }

        // ------------------------------------------------------------------ Points pour objets animés

        void CollectReedPoints(int count)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < 600 && _res.ReedPoints.Count < count; i++)
            {
                float x = R(r.xMin, r.xMax), z = R(r.yMin, r.yMax);
                float h = LoomaTerrainShape.Height(x, z);
                if (h > 0.08f || h < -0.28f) continue;
                bool far = true;
                foreach (var q in _res.ReedPoints) if ((new Vector2(q.x - x, q.z - z)).sqrMagnitude < 1.3f) { far = false; break; }
                if (!far) continue;
                _res.ReedPoints.Add(new Vector3(x, h, z));
            }
        }

        void CollectLilyAnchors(int count)
        {
            Vector2 c = LoomaTerrainShape.PoolCenter;
            for (int i = 0; i < 400 && _res.LilyAnchors.Count < count; i++)
            {
                float a = R(0f, Mathf.PI * 2f);
                float rr = Mathf.Sqrt(R(0.05f, 1f)) * 0.85f;
                float x = c.x + Mathf.Cos(a) * LoomaTerrainShape.PoolRadii.x * rr;
                float z = c.y + Mathf.Sin(a) * LoomaTerrainShape.PoolRadii.y * rr;
                if (!LoomaTerrainShape.IsWater(x, z, 0.35f)) continue;
                bool far = true;
                foreach (var q in _res.LilyAnchors) if ((new Vector2(q.x - x, q.z - z)).sqrMagnitude < 0.9f) { far = false; break; }
                if (!far) continue;
                _res.LilyAnchors.Add(new Vector3(x, 0f, z));
            }
        }
    }
}
