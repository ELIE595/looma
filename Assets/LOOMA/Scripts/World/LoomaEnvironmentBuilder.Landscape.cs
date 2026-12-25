using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Paysage du niveau (21/12/2026, demande d'Elie : « plus de paysages, montagnes et villes ») : une chaîne de
    /// montagnes au fond et sur le côté droit du diorama, une forêt sur ses pentes, et un village ou une petite ville
    /// propre à l'univers sur un côté, avec son bâtiment repère et ses champs. Le paysage reste hors de la zone de jeu
    /// (eau, sentier, cascade, premier plan) : il encadre le niveau sans rien cacher.
    /// </summary>
    public partial class LoomaEnvironmentBuilder
    {
        /// <summary>Désactive le paysage (comparaisons avant / après, mesures de performance).</summary>
        public static bool LandscapeDisabled;

        List<LoomaLandscapeKit.Peak> _peaks;
        LoomaLandStyle _landStyle;
        MeshBuilder _landMb;
        System.Random _landRng;
        float _townSide = 1f;          // bord du diorama si le village ne trouve pas de place près de l'eau
        bool _townNear, _townLandmark; // village près de l'eau ; place du bâtiment repère réservée
        Vector2 _townCenter;
        float _townYaw;                // orientation du bâtiment repère (le portique est devant)
        readonly List<Vector3> _townPlots = new List<Vector3>(); // maisons réservées avant les arbres : x, z, taille

        /// <summary>Relief des montagnes ajouté au sol en (x, z), 0 sans paysage.</summary>
        float LandRelief(float x, float z)
        {
            if (_peaks == null) return 0f;
            return LoomaLandscapeKit.Relief(_peaks, x, z, out _) * LandFade(x, z);
        }

        /// <summary>
        /// Montagnes miniatures du diorama, à part sur les niveaux à vue immersive : faites pour être vues d'en haut,
        /// elles paraissent en plastique à hauteur d'homme, où les grandes montagnes de l'horizon les remplacent.
        /// </summary>
        public GameObject MiniatureRange { get; private set; }
        /// <summary>Maisons et bâtiment repère visibles en jeu : pied en x et z, demi-largeur en y (cadrage de la vue immersive).</summary>
        public List<Vector3> Village { get; } = new List<Vector3>();

        /// <summary>Relief des montagnes miniatures : leur place, une fois cachées, est plantée de cerisiers.</summary>
        public float ReliefAt(float x, float z) => Mathf.Max(0f, LandRelief(x, z));

        /// <summary>Feuillages bas (sapins, palétuviers, bambous) : pied en x et z, demi-largeur en y.</summary>
        readonly List<Vector3> _lowCrowns = new List<Vector3>();

        /// <summary>Vue immersive : ce qui boucherait la vue de près (arbres, maisons, bâtiment repère).</summary>
        public List<Vector3> CameraObstacles()
        {
            var list = new List<Vector3>();
            foreach (var p in _res.TreeBases) list.Add(new Vector3(p.x, 0f, p.z));
            list.AddRange(_lowCrowns);
            foreach (var p in _townPlots) list.Add(new Vector3(p.x, 0f, p.y));
            if (_townLandmark) list.Add(new Vector3(_townCenter.x, 0f, _townCenter.y));
            return list;
        }

        readonly List<Vector4> _bigRocks = new List<Vector4>();

        /// <summary>Déplacement libre : ce que l'on contourne (x, z, rayon, hauteur du sommet).</summary>
        public List<Vector4> Solids()
        {
            var list = new List<Vector4>(_bigRocks);
            foreach (var p in _res.TreeBases) list.Add(new Vector4(p.x, p.z, 0.3f, p.y + 4.5f));
            foreach (var p in _lowCrowns) list.Add(new Vector4(p.x, p.z, p.y * 0.75f, LoomaTerrainShape.Height(p.x, p.z) + p.y * 3f));
            foreach (var p in _townPlots) list.Add(new Vector4(p.x, p.y, p.z * 0.85f, LoomaTerrainShape.Height(p.x, p.y) + p.z * 1.9f));
            if (_townLandmark) list.Add(new Vector4(_townCenter.x, _townCenter.y, 1.1f, LoomaTerrainShape.Height(_townCenter.x, _townCenter.y) + 5f));
            return list;
        }

        /// <summary>Le relief s'efface près de l'eau, du sentier, de la cascade et de la zone de jeu de la caméra.</summary>
        float LandFade(float x, float z)
        {
            float f = 1f;
            float ds = LoomaTerrainShape.DistanceToStream(x, z, out float t, out _) - LoomaTerrainShape.StreamWidth(t) * 0.5f;
            f = Mathf.Min(f, Mathf.Clamp01((ds - 1.4f) / 2.2f));
            float pd = LoomaTerrainShape.PoolDistance01(x, z);
            f = Mathf.Min(f, Mathf.Clamp01((pd - 1.35f) / 0.6f));
            Vector3 lip = LoomaTerrainShape.FallLip;
            float dl = Vector2.Distance(new Vector2(x, z), new Vector2(lip.x, lip.z));
            f = Mathf.Min(f, Mathf.Clamp01((dl - 2.6f) / 2.4f));
            if (HasTrail) f = Mathf.Min(f, 1f - Mathf.Clamp01(TrailMask(x, z) * 1.5f));
            return f * f * (3f - 2f * f);
        }

        void BuildLandscape()
        {
            var lay = LoomaLayout.Current;
            LoomaCameraRig.DioramaTop = LoomaCameraRig.DefaultDioramaTop;
            if (LandscapeDisabled) return; // 24/12 (Elie : « dans tous les niveaux ») : les niveaux à cristaux aussi ont montagnes et village

            int seed = 17;
            foreach (char ch in lay.id ?? "level") seed = seed * 31 + ch;
            var rng = _landRng = new System.Random(seed);
            _landStyle = LoomaLandscapeKit.StyleFor(lay.universe);
            _peaks = LoomaLandscapeKit.PeaksFor(_landStyle, seed);

            var mb = _landMb = new MeshBuilder();
            float half = LoomaTerrainShape.HalfSize;
            System.Func<float, float, float> ground = LoomaTerrainShape.Height;
            LoomaLandscapeKit.BuildRange(mb, _peaks, _landStyle, ground, LandFade, half, 0.32f);
            LoomaLandscapeKit.AddSlopeForest(mb, _peaks, _landStyle, ground, LandFade, half, LoomaWebProfile.Light ? 70 : 120, rng);

            // Le cœur des montagnes réserve sa place ; sur le pied des pentes (moins de 1,5 m de relief), les arbres du
            // niveau (couronne de Stony, palmiers…) restent où ils étaient : ils paraissent pousser sur la pente.
            for (float x = -half; x <= half; x += 0.7f)
                for (float z = -half; z <= half; z += 0.7f)
                    if (LandRelief(x, z) > 1.5f) _occupied.Add(new Vector2(x, z));

            // Cadrage de la vue diorama : le plus haut sommet doit tenir dans l'écran.
            float topY = 0f;
            foreach (var v in mb.Vertices) topY = Mathf.Max(topY, v.y);
            LoomaCameraRig.DioramaTop = Mathf.Max(LoomaCameraRig.DefaultDioramaTop, topY + 0.6f);

            if (LoomaImmersion.Available(lay))
            {
                var mat = new Material(_m.Props) { name = "LOOMA_MiniatureRange" };
                mat.SetFloat("_CausticStrength", 0f);
                MiniatureRange = Spawn("MiniatureRange", mb.ToMesh("LOOMA_MiniatureRange"), mat, true);
                _landMb = new MeshBuilder(); // le village a son propre maillage
            }
            ReserveTown(rng);
        }

        /// <summary>
        /// Dans le champ de la caméra de jeu tenue en portrait (le jeu se joue à la verticale) : derrière la visée,
        /// dans un cône étroit autour de l'axe de la caméra (≈ 3 m de part et d'autre près du bassin, un peu plus au fond).
        /// </summary>
        bool InGameView(float x, float z, bool wide = false, bool loose = false)
        {
            Vector3 ct = CamT;
            float yaw = LoomaLayout.Current.camYaw * Mathf.Deg2Rad;
            Vector2 fwd = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)), right = new Vector2(fwd.y, -fwd.x);
            Vector2 d = new Vector2(x - ct.x, z - ct.z);
            float depth = Vector2.Dot(d, fwd), side = Vector2.Dot(d, right), lateral = Mathf.Abs(side);
            // étroit : bâtiment repère près de l'axe ; large : maisons, champs, arbres (un peu en dedans des ≈ 4,5 m visibles au
            // bassin, pour qu'aucune maison ne soit coupée par le bord de l'écran)
            // Captures du 23/12 : 8 scènes sur 9 avaient une maison coupée par le bord DROIT de l'écran portrait ; le côté
            // droit est donc plus serré que le gauche.
            // (v7 trop serré : 16 maisons au lieu de 49 sur 9 scènes ; v8 prend une limite intermédiaire).
            float limit = wide ? (side > 0f ? (loose ? 3.4f + depth * 0.24f : 3.0f + depth * 0.21f) : 3.5f + depth * 0.25f)
                               : (side > 0f ? 2.0f + depth * 0.16f : 2.4f + depth * 0.2f);
            if (_townDeep && !loose) limit = side > 0f ? 2.2f + depth * 0.16f : 3.0f + depth * 0.20f; // plus loin de la rive, il finissait coupé à droite
            return wide ? depth > 0.6f && depth < (_townDeep ? 12.5f : 9f) && lateral < limit && !InFrontView(x, z)
                        : depth > 1.2f && depth < 8.5f && lateral < limit && !InFrontView(x, z);
        }

        bool _townDeep; // village au-delà de la rive, faute de place près de l'eau

        /// <summary>
        /// Avant les arbres : choisit le bord le plus libre et réserve la place du bâtiment repère (il lui faut 2,4 m libres,
        /// qu'il ne trouverait plus une fois les arbres posés). Choix d'Elie (21/12) : d'abord près de l'eau, dans le champ
        /// de la caméra de jeu, à moins de 3,5 m du bassin ou du ruisseau, jamais au premier plan.
        /// </summary>
        void ReserveTown(System.Random rng)
        {
            float half = LoomaTerrainShape.HalfSize;
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            int Count(float sx)
            {
                int c = 0;
                for (float z = -half + 1.5f; z < 4f; z += 1f)
                    for (float x = 0f; x < 3f; x += 1f)
                        if (TownSpotOk(sx * (half - 1.2f - x), z, 0f, 0.6f)) c++;
                return c;
            }
            _townSide = Count(1f) >= Count(-1f) ? 1f : -1f;
            Vector3 ct = CamT;
            _townDeep = false;
            for (int tries = 0; tries < 2760 && !_townLandmark; tries++)
            {
                bool tryNear = tries < 2680, wideZone = tries >= 400; // d'abord près de l'axe, puis dans tout le champ portrait
                // 24/12 (Elie : villages « dans tous les niveaux ») : si la rive n'a pas de place (niveaux à îlot), on cherche plus
                // loin dans le champ de la caméra, au lieu de finir sur un bord que l'écran portrait ne montre pas
                _townDeep = tryNear && tries >= 680;
                float x = tryNear ? Rn(ct.x - 6f, ct.x + 6f) : _townSide * (half - Rn(1.6f, 2.6f));
                float z = tryNear ? Rn(ct.z, ct.z + (_townDeep ? 12f : 9f)) : Rn(-6f, 2f);
                if (tryNear && (!InGameView(x, z, wideZone, tries >= 2200) || (!_townDeep && !NearWater(x, z, 3.5f)))) continue;
                if (!TownSpotOk(x, z, tries >= 1700 && tryNear ? 1.6f : 2.4f, tries >= 1700 && tryNear ? 0.9f : 1.1f)) continue;
                _townNear = tryNear; _townCenter = new Vector2(x, z); _townLandmark = true;
                // place réservée : le repère et un petit cercle autour (les arbres du niveau poussent plus loin)
                _occupied.Add(_townCenter);
                for (int k = 0; k < 6; k++)
                {
                    float a = k / 6f * Mathf.PI * 2f;
                    _occupied.Add(_townCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.1f);
                }
            }
            _townPlots.Clear();
            if (!_townNear) return;

            // Les maisons aussi réservent leur place avant les arbres : sans ça, sur les collines de Dimerss ou dans la
            // jungle, les arbres du niveau prenaient presque tout et il ne restait qu'une maison visible.
            _townYaw = LoomaLayout.Current.camYaw + Rn(-20f, 20f);
            int want = LoomaWebProfile.Light ? 6 : 9, minHouses = 4;
            float cy = LoomaLayout.Current.camYaw * Mathf.Deg2Rad;
            Vector2 toCam = new Vector2(-Mathf.Sin(cy), -Mathf.Cos(cy));
            for (int tries = 0; tries < 2400 && _townPlots.Count < want; tries++)
            {
                // après 1200 essais, s'il manque des maisons pour faire village (4 au moins), on en cherche de plus petites,
                // un peu plus serrées ; après 1800, un peu plus près du bord droit de l'écran
                bool small = tries >= 1200, loose = tries >= 1800;
                if (small && _townPlots.Count >= minHouses) break;
                float a = Rn(0f, Mathf.PI * 2f), d = Rn(1.4f, tries < 600 ? 4.0f : 5.4f);
                float x = _townCenter.x + Mathf.Cos(a) * d, z = _townCenter.y + Mathf.Sin(a) * d;
                float size = small ? Rn(0.6f, 0.74f) : Rn(0.72f, 0.98f);
                if (!InGameView(x, z, true, loose)) continue;
                if (!TownSpotOk(x, z, (small ? 1.05f : 1.2f) * size + 0.12f, 0.5f * size)) continue;
                _townPlots.Add(new Vector3(x, z, size));
                _occupied.Add(new Vector2(x, z));
                for (int k = 0; k < 4; k++) // arbres et rochers restent à distance du toit
                {
                    float b = k * Mathf.PI * 0.5f + 0.785f;
                    _occupied.Add(new Vector2(x + Mathf.Cos(b) * 0.55f * size, z + Mathf.Sin(b) * 0.55f * size));
                }
                // façade dégagée côté caméra : ni rocher (Skyfall v6), ni sapin ou petit arbre devant (Frozen, Jungle v7)
                _occupied.Add(new Vector2(x, z) + toCam * (1.0f * size));
                _occupied.Add(new Vector2(x, z) + toCam * (1.8f * size));
            }
        }

        /// <summary>Village (après les arbres du niveau : il prend les places libres), puis le maillage du paysage.</summary>
        void FinishLandscape()
        {
            if (_landMb == null) return;
            var mb = _landMb;
            BuildTown(mb, _landRng);

            var mat = new Material(_m.Props) { name = "LOOMA_Landscape" };
            mat.SetFloat("_CausticStrength", 0f);
            Spawn("Landscape", mb.ToMesh("LOOMA_Landscape"), mat, true);
            Debug.Log($"[LOOMA] Paysage {_landStyle.relief} / {_landStyle.town} : {_peaks.Count} sommets, {mb.VertexCount} sommets de maillage, village {(!_townNear ? "hors du champ" : _townDeep ? "au fond" : "près de l'eau")} ({_townPlots.Count} places).");
        }

        /// <summary>Emplacement plat, sec, libre, hors des montagnes, de l'eau, du sentier et de la cascade.</summary>
        bool TownSpotOk(float x, float z, float spacing, float footprint)
        {
            if (!LoomaTerrainShape.InsideIsland(x, z, footprint + 0.3f)) return false;
            if (LoomaTerrainShape.Height(x, z) < 0.3f || NearWater(x, z, footprint + 1.4f)) return false;
            if (1f - LoomaTerrainShape.Normal(x, z, footprint * 0.5f).y > 0.16f) return false;
            if (LandRelief(x, z) > 0.05f || LandRelief(x + footprint, z) > 0.05f || LandRelief(x - footprint, z) > 0.05f) return false;
            if (TrailMask(x, z) > 0.1f || FallView(x, z)) return false;
            return Free(x, z, spacing);
        }

        /// <summary>
        /// Village ou petite ville sur un côté du diorama (droite ou gauche selon le niveau), hors du champ central :
        /// un bâtiment repère, des maisons orientées vers l'avant, des champs et quelques arbres de village.
        /// </summary>
        void BuildTown(MeshBuilder mb, System.Random rng)
        {
            float half = LoomaTerrainShape.HalfSize;
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var st = _landStyle;

            float side = _townSide;
            float X(float inward) => side * (half - inward);

            // Choix d'Elie (21/12) : le village se voit pendant le jeu, près du bassin ou du ruisseau. On cherche d'abord
            // une place pour le bâtiment repère dans le champ de la caméra de jeu, à moins de 3,5 m de l'eau (mais pas
            // au premier plan) ; les maisons se groupent autour. Sans place, la ville reste sur le bord du diorama.
            bool near = _townNear; Vector2 center = _townCenter;
            (float x, float z) Spot(float bandMin, float bandMax, float zMin, float zMax, float ring)
            {
                if (!near) return (X(Rn(bandMin, bandMax)), Rn(zMin, zMax));
                float a = Rn(0f, Mathf.PI * 2f), d = Rn(1.3f, ring);
                return (center.x + Mathf.Cos(a) * d, center.y + Mathf.Sin(a) * d);
            }

            float Ground(float x, float z) => LoomaTerrainShape.Height(x, z);
            void Plinth(Vector3 p, float w, float d, float yaw)
            {
                // socle de pierre qui rattrape la pente sous la maison
                var q = Quaternion.Euler(0f, yaw, 0f);
                float lo = p.y, hi = p.y;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 o = p + q * new Vector3((i % 2 == 0 ? -0.5f : 0.5f) * w, 0f, (i < 2 ? -0.5f : 0.5f) * d);
                    float g = Ground(o.x, o.z);
                    lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g);
                }
                LoomaLandscapeKit.Box(mb, new Vector3(p.x, lo - 0.15f, p.z), new Vector3(w * 1.06f, hi - lo + 0.18f, d * 1.06f), q,
                                      LoomaPalette.Stone, LoomaPalette.StoneDark);
            }
            float Top(float x, float z, float w, float d, float yaw)
            {
                var q = Quaternion.Euler(0f, yaw, 0f);
                float hi = Ground(x, z);
                for (int i = 0; i < 4; i++)
                {
                    Vector3 o = new Vector3(x, 0f, z) + q * new Vector3((i % 2 == 0 ? -0.5f : 0.5f) * w, 0f, (i < 2 ? -0.5f : 0.5f) * d);
                    hi = Mathf.Max(hi, Ground(o.x, o.z));
                }
                return hi + 0.03f;
            }
            float FaceYaw(float x, float z) => near ? LoomaLayout.Current.camYaw + Rn(-25f, 25f)              // façades vers la caméra de jeu
                                                    : Mathf.Clamp(-side * 25f + Rn(-15f, 15f), -45f, 45f); // vers l'avant, un peu vers le centre

            // 1. Bâtiment repère, à la place réservée avant les arbres.
            bool landmark = false;
            if (_townLandmark)
            {
                float x = center.x, z = center.y;
                float yaw = near ? _townYaw : FaceYaw(x, z), size = 1.0f;
                _townYaw = yaw;
                var p = new Vector3(x, Top(x, z, 1.6f, 1.6f, yaw), z);
                Plinth(p, 1.5f, 1.5f, yaw);
                LoomaLandscapeKit.Landmark(mb, p, yaw, size, st);
                Occupy(p); _occupied.Add(new Vector2(x + 0.7f, z)); _occupied.Add(new Vector2(x - 0.7f, z));
                landmark = true;
                if (near) Village.Add(new Vector3(x, 1.5f, z)); // avec son portique
            }

            // 2. Maisons : près de l'eau, aux places réservées avant les arbres ; sinon une ville serrée le long du bord.
            var doors = new List<Vector3>();
            int houses = 0;
            void PutHouse(float x, float z, float size)
            {
                float yaw = FaceYaw(x, z);
                var p = new Vector3(x, Top(x, z, size, size, yaw), z);
                Plinth(p, size, size * 0.9f, yaw);
                LoomaLandscapeKit.House(mb, p, yaw, size, st, houses, rng);
                float depth = size * (0.72f + 0.12f * (houses % 3));
                Vector3 door = p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, -(depth * 0.5f + 0.32f));
                door.y = Ground(door.x, door.z);
                doors.Add(door);
                if (near) Village.Add(new Vector3(x, size * 0.6f, z));
                Occupy(p);
                houses++;
            }
            if (near)
                foreach (var plot in _townPlots) PutHouse(plot.x, plot.y, plot.z);
            int want = near ? (LoomaWebProfile.Light ? 6 : 9) : (LoomaWebProfile.Light ? 8 : 11);
            for (int tries = 0; tries < 700 && houses < want; tries++)
            {
                var (x, z) = Spot(0.9f, 3.4f, -half + 1.2f, 4.5f, 4.6f);
                float size = Rn(0.72f, 1.0f);
                if (near && !InGameView(x, z, true)) continue; // le premier plan reste dégagé
                if (!TownSpotOk(x, z, 1.2f * size + 0.15f, 0.5f * size)) continue;
                PutHouse(x, z, size);
            }

            // 2b. Vie du village (demande d'Elie, 21/12 : « plusieurs ruelles, des petits bancs, des puits, et d'autres trucs »).
            BuildTownLife(mb, rng, st, near, center, doors, landmark);

            // 3. Champs, vergers ou terrasses autour (côté intérieur de la ville).
            if (st.fields)
            {
                int fields = 0;
                for (int tries = 0; tries < 120 && fields < 3; tries++)
                {
                    var (x, z) = Spot(2.2f, 4.2f, -half + 2f, 3f, 5.5f);
                    if (near && !InGameView(x, z, true)) continue;
                    float w = Rn(1.6f, 2.4f), d = Rn(1.1f, 1.6f);
                    if (!TownSpotOk(x, z, 1.6f, w * 0.5f) || !TownSpotOk(x, z + d * 0.5f, 0f, 0.4f) || !TownSpotOk(x, z - d * 0.5f, 0f, 0.4f)) continue;
                    float yaw = Rn(-12f, 12f);
                    bool rows = fields % 2 == 0;
                    LoomaLandscapeKit.Field(mb, new Vector3(x, 0f, z), w, d, yaw, st.field1, st.field2, rows, Ground);
                    // haie basse autour
                    var q = Quaternion.Euler(0f, yaw, 0f);
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 o = new Vector3(x, 0f, z) + q * new Vector3(Rn(-0.5f, 0.5f) * w, 0f, (k % 2 == 0 ? -0.5f : 0.5f) * d * 1.08f);
                        o.y = Ground(o.x, o.z);
                        LoomaLandscapeKit.Bush(mb, o + Vector3.up * 0.12f, Rn(0.14f, 0.22f), LoomaPalette.Moss);
                    }
                    Occupy(new Vector3(x, 0f, z)); _occupied.Add(new Vector2(x + w * 0.4f, z)); _occupied.Add(new Vector2(x - w * 0.4f, z));
                    fields++;
                }
            }

            // 4. Arbres de village et lampadaires entre les maisons.
            for (int i = 0, tries = 0; i < 8 && tries < 120; tries++)
            {
                var (x, z) = Spot(0.6f, 3.8f, -half + 1f, 4.5f, 4.8f);
                if (near && !InGameView(x, z, true)) continue;
                if (!TownSpotOk(x, z, 0.8f, 0.3f)) continue;
                var p = new Vector3(x, Ground(x, z), z);
                Color leaf = LoomaLayout.Current.universe == "dimerss" ? new Color(0.92f, 0.66f, 0.76f) : Color.Lerp(LoomaPalette.Emerald, LoomaPalette.MossLight, Rn(0f, 0.6f));
                float h = Rn(0.7f, 1.2f);
                LoomaLandscapeKit.Cylinder(mb, p - Vector3.up * 0.05f, 0.05f, h * 0.6f, 5, LoomaPalette.Bark, LoomaPalette.Bark);
                if (st.conifers) LoomaLandscapeKit.Cone(mb, p + Vector3.up * h * 0.3f, h * 0.32f, h * 1.1f, 7, LoomaPalette.EmeraldDeep, LoomaPalette.EmeraldDeep);
                else LoomaLandscapeKit.Bush(mb, p + Vector3.up * h * 0.75f, h * 0.34f, leaf);
                Occupy(p); i++;
            }
            Debug.Log($"[LOOMA] Village ({(near ? $"près de l'eau, {center.x:F1} ; {center.y:F1}" : side > 0 ? "bord droit" : "bord gauche")}) : {houses} maisons, repère {(landmark ? "oui" : "non")}.");
        }

        /// <summary>
        /// Ruelles dallées entre les portes et le portique, bancs le long des ruelles, puits, lanternes sur poteaux,
        /// bambous, pots de fleurs aux portes, poules (ou canards près de l'eau) et caisses. Tout reste sur la terre
        /// ferme, hors de l'eau, du sentier et des places déjà prises.
        /// </summary>
        void BuildTownLife(MeshBuilder mb, System.Random rng, LoomaLandStyle st, bool near, Vector2 center, List<Vector3> doors, bool landmark)
        {
            if (doors.Count == 0) return;
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float Ground(float x, float z) => LoomaTerrainShape.Height(x, z);
            bool Wet(float x, float z) => LoomaTerrainShape.Height(x, z) < 0.25f || NearWater(x, z, 0.2f);
            bool Dry(float x, float z, float spacing) => LoomaTerrainShape.InsideIsland(x, z, 0.4f) && !Wet(x, z)
                && !NearWater(x, z, 0.45f) && TrailMask(x, z) < 0.1f && !FallView(x, z) && LandRelief(x, z) < 0.05f && Free(x, z, spacing);
            bool light = LoomaWebProfile.Light;

            // Ruelles : le portique (ou la première porte) est la place du village ; chaque porte rejoint le point déjà
            // relié le plus proche, ce qui dessine un petit réseau de ruelles plutôt qu'une étoile.
            var q = Quaternion.Euler(0f, _townYaw, 0f);
            Vector3 square = landmark && near ? new Vector3(center.x, 0f, center.y) + q * new Vector3(0f, 0f, -1.9f) : doors[0];
            square.y = Ground(square.x, square.z);
            var nodes = new List<Vector3> { square };
            var alleys = new List<(Vector3 a, Vector3 c)>();
            if (landmark && near) // l'allée du portique jusqu'au pied de la pagode
            {
                Vector3 foot = new Vector3(center.x, 0f, center.y) + q * new Vector3(0f, 0f, -0.85f);
                alleys.Add((square, foot));
            }
            var order = new List<Vector3>(doors);
            order.Sort((u, v) => (u - square).sqrMagnitude.CompareTo((v - square).sqrMagnitude));
            foreach (var door in order)
            {
                Vector3 best = nodes[0];
                foreach (var n in nodes) if ((n - door).sqrMagnitude < (best - door).sqrMagnitude) best = n;
                if ((best - door).sqrMagnitude > 0.04f && (best - door).sqrMagnitude < 36f) alleys.Add((door, best));
                nodes.Add(door);
            }
            foreach (var (a, c) in alleys)
                LoomaLandscapeKit.Path(mb, a, c, 0.36f, st.path, Ground, Wet, rng.Next(1000));

            // Lanternes sur poteaux le long des ruelles, bancs au bord des plus longues.
            int lanterns = 0, benches = 0, maxLanterns = light ? 5 : 9, maxBenches = light ? 2 : 4;
            foreach (var (a, c) in alleys)
            {
                Vector3 dir = c - a; dir.y = 0f;
                float len = dir.magnitude;
                if (len < 0.8f) continue;
                dir /= len;
                Vector3 side = new Vector3(dir.z, 0f, -dir.x);
                for (float t = 0.6f; t < len - 0.3f && lanterns < maxLanterns; t += 1.7f)
                {
                    Vector3 p = a + dir * t + side * (lanterns % 2 == 0 ? 0.32f : -0.32f);
                    if (!Dry(p.x, p.z, 0.4f)) continue;
                    p.y = Ground(p.x, p.z);
                    LoomaLandscapeKit.LanternPost(mb, p, st);
                    Occupy(p); lanterns++;
                }
                if (len > 1.4f && benches < maxBenches)
                {
                    float sgn = rng.Next(2) == 0 ? 1f : -1f;
                    Vector3 p = a + dir * (len * 0.5f) + side * (0.42f * sgn);
                    if (Dry(p.x, p.z, 0.45f))
                    {
                        p.y = Ground(p.x, p.z);
                        // le banc regarde la ruelle (son dossier est vers l'extérieur)
                        float yaw = Mathf.Atan2(side.x * sgn, side.z * sgn) * Mathf.Rad2Deg;
                        LoomaLandscapeKit.Bench(mb, p, yaw);
                        Occupy(p); benches++;
                    }
                }
            }

            // Au moins un banc bien en vue, sur la place, face à la caméra (les captures du 23/12 n'en montraient pas
            // dans 5 villages sur 9).
            // (v8 : les bancs des ruelles restaient souvent cachés derrière une maison ; celui-ci est toujours posé, entre la
            // place et la caméra.)
            float camA = LoomaLayout.Current.camYaw * Mathf.Deg2Rad;
            Vector2 toCam = new Vector2(-Mathf.Sin(camA), -Mathf.Cos(camA)), across = new Vector2(toCam.y, -toCam.x);
            bool plazaBench = false;
            Vector2 benchPos = new Vector2(1e5f, 1e5f);
            // Une maison entre le banc et la caméra le cacherait (v10 : le banc de Wild Jungle était derrière un toit).
            // Le centre d'une maison est à environ 0,75 m derrière sa porte, côté opposé à la caméra.
            bool Hidden(float x, float z)
            {
                foreach (var door in doors)
                {
                    Vector2 hc = new Vector2(door.x, door.z) - toCam * 0.75f, rel = hc - new Vector2(x, z);
                    float along = Vector2.Dot(rel, toCam), perp = Mathf.Abs(Vector2.Dot(rel, across));
                    if (along > -0.2f && along < 3.2f && perp < 0.75f) return true;
                }
                return false;
            }
            for (int tries = 0; tries < 200 && !plazaBench; tries++)
            {
                // d'abord entre la place et la caméra, puis autour de la place, puis près d'une porte, un peu plus serré
                // (v9 : Wild Jungle n'avait pas trouvé de place pour son banc)
                Vector2 o = tries < 50 ? toCam * Rn(0.6f, 1.5f) + across * Rn(-1.2f, 1.2f)
                          : tries < 120 ? new Vector2(Mathf.Cos(tries * 2.4f), Mathf.Sin(tries * 2.4f)) * Rn(0.5f, 2.2f)
                          : new Vector2(doors[tries % doors.Count].x - square.x, doors[tries % doors.Count].z - square.z) + toCam * Rn(0.4f, 0.9f) + across * Rn(-0.6f, 0.6f);
                float x = square.x + o.x, z = square.z + o.y;
                if (near && !InGameView(x, z, true, tries >= 120)) continue;
                if (!Dry(x, z, tries < 120 ? 0.45f : 0.32f)) continue;
                if (Hidden(x, z) && tries < 170) continue;
                var p = new Vector3(x, Ground(x, z), z);
                LoomaLandscapeKit.Bench(mb, p, _townYaw + Rn(-20f, 20f)); // assise tournée vers la caméra
                Occupy(p); benches++; plazaBench = true; benchPos = new Vector2(x, z);
            }

            // Puits sur la place, un second plus loin dans les grands villages.
            Vector2 hub = new Vector2(square.x, square.z);
            Vector2 firstWell = hub;
            int wells = 0, maxWells = light || doors.Count < 5 ? 1 : 2;
            for (int tries = 0; tries < 320 && wells < maxWells; tries++)
            {
                bool late = tries >= 160; // derniers essais : plus loin, un peu plus serré, cône portrait plus large
                float a = Rn(0f, Mathf.PI * 2f), d = wells == 0 ? Rn(0.6f, late ? 3.4f : 1.8f) : Rn(1.8f, 3.6f);
                float x = hub.x + Mathf.Cos(a) * d, z = hub.y + Mathf.Sin(a) * d;
                if (near && !InGameView(x, z, true, late)) continue;
                if (!Dry(x, z, tries < 110 ? 0.85f : late ? 0.5f : 0.6f)) continue; // un puits au moins (Wild Jungle n'en avait plus en v9)
                // ni entre le banc de la place et la caméra (v11 : un puits cachait celui de Wild Jungle)
                Vector2 wr = new Vector2(x, z) - benchPos;
                float wAlong = Vector2.Dot(wr, toCam), wPerp = Mathf.Abs(Vector2.Dot(wr, across));
                if (wAlong > -0.2f && wAlong < 2.6f && wPerp < 0.7f) continue;
                if (wells == 1 && (new Vector2(x, z) - firstWell).sqrMagnitude < 2.4f * 2.4f) continue; // deux puits bien séparés
                var p = new Vector3(x, Ground(x, z), z);
                firstWell = new Vector2(x, z);
                LoomaLandscapeKit.Well(mb, p, _townYaw + Rn(-30f, 30f), st);
                Occupy(p); wells++;
            }

            Debug.Log($"[LOOMA] Vie du village : {alleys.Count} ruelles, {lanterns} lanternes, {benches} bancs (place : {(plazaBench ? "oui" : "non")}), {wells} puits.");

            // Pots de fleurs aux portes, caisses contre quelques maisons.
            Color[] flowers = { new Color(0.92f, 0.28f, 0.30f, 0f), new Color(0.98f, 0.80f, 0.30f, 0f), new Color(0.92f, 0.56f, 0.72f, 0f), new Color(0.96f, 0.95f, 0.92f, 0f) };
            int crates = 0;
            for (int i = 0; i < doors.Count; i++)
            {
                Vector3 door = doors[i];
                for (int k = -1; k <= 1; k += 2)
                {
                    if (rng.NextDouble() < 0.35) continue;
                    Vector3 p = door + new Vector3(Rn(-0.1f, 0.1f), 0f, Rn(-0.1f, 0.1f)) + Quaternion.Euler(0f, _townYaw, 0f) * new Vector3(k * 0.3f, 0f, 0f);
                    if (Wet(p.x, p.z) || !Free(p.x, p.z, 0.2f)) continue;
                    p.y = Ground(p.x, p.z);
                    LoomaLandscapeKit.FlowerPot(mb, p, flowers[rng.Next(flowers.Length)]);
                }
                if (crates < (light ? 1 : 3) && i % 3 == 1)
                {
                    Vector3 p = door + Quaternion.Euler(0f, _townYaw, 0f) * new Vector3(0.55f, 0f, 0.15f);
                    if (Dry(p.x, p.z, 0.3f)) { p.y = Ground(p.x, p.z); LoomaLandscapeKit.Crates(mb, p, _townYaw + Rn(-20f, 20f)); Occupy(p); crates++; }
                }
            }

            // Bosquets de bambous en lisière du village.
            if (st.bamboo)
                for (int n = 0, tries = 0; n < (light ? 2 : 4) && tries < 140; tries++)
                {
                    float a = Rn(0f, Mathf.PI * 2f), d = Rn(2.8f, 5.4f);
                    float x = hub.x + Mathf.Cos(a) * d, z = hub.y + Mathf.Sin(a) * d;
                    if (near && !InGameView(x, z, true)) continue;
                    if (!Dry(x, z, 1.15f)) continue; // loin des façades et des puits
                    var p = new Vector3(x, Ground(x, z), z);
                    LoomaLandscapeKit.Bamboo(mb, p, rng);
                    _lowCrowns.Add(new Vector3(x, 0.8f, z));
                    Occupy(p); n++;
                }

            // Poules qui picorent dans les ruelles, canards au bord de l'eau dans les villages lacustres.
            for (int n = 0, tries = 0; n < (light ? 3 : 6) && tries < 120; tries++)
            {
                Vector3 door = doors[rng.Next(doors.Count)];
                float x = door.x + Rn(-1.2f, 1.2f), z = door.z + Rn(-1.2f, 1.2f);
                if (!LoomaTerrainShape.InsideIsland(x, z, 0.4f) || Wet(x, z) || !Free(x, z, 0.22f)) continue;
                bool duck = st.ducks && NearWater(x, z, 1.6f);
                var p = new Vector3(x, Ground(x, z), z);
                LoomaLandscapeKit.Hen(mb, p, Rn(0f, 360f), duck, rng);
                n++;
            }
        }
    }
}
