using UnityEngine;

namespace Looma
{
    /// <summary>Ce qui entoure le niveau en vue immersive.</summary>
    public enum LoomaSurround { Valley, Lagoon, Sea, Clouds }
    /// <summary>Arbres plantés autour du niveau : ceux de la bibliothèque réaliste, ou les formes propres à un univers.</summary>
    public enum LoomaWoods { Nature, Spruce, Palm, Mangrove }
    /// <summary>Heure et temps qu'il fait : ce qui change d'un niveau à l'autre dans un même univers.</summary>
    public enum LoomaMoment { GoldenMorning, ClearDay, Mist, Afternoon, Sunset, Dawn, Dusk, Night }

    /// <summary>
    /// Décor de la vue immersive d'un niveau (demande d'Elie du 24/12/2026 : dans tous les niveaux, « mais juste diversifié »).
    /// L'univers donne le relief, la végétation et ce qui vole dans l'air ; le numéro du niveau donne l'heure, le ciel et la
    /// ligne des sommets. Les valeurs par défaut sont celles de Dimerss 01, le premier niveau montré à Elie.
    /// </summary>
    public class LoomaImmersiveStyle
    {
        public bool original = true;             // Dimerss 01 : garde exactement le relief et le tirage d'origine
        public int seed;
        public LoomaMoment moment = LoomaMoment.GoldenMorning;

        // Relief
        public LoomaRelief relief = LoomaRelief.Hills;
        public float height = 1f;                // hauteur des montagnes
        public Color[] layers = { new Color(0.24f, 0.37f, 0.27f), new Color(0.25f, 0.37f, 0.36f), new Color(0.30f, 0.40f, 0.48f), new Color(0.38f, 0.46f, 0.60f) };
        public Color snow = new Color(0.95f, 0.97f, 1f), top = new Color(0.36f, 0.56f, 0.26f);
        public float snowLine = 2f;              // part de la hauteur où commence la neige (> 1 = jamais)
        public LoomaSurround around = LoomaSurround.Valley;
        public float hills = 1f;                 // collines de la vallée

        // Végétation
        public LoomaWoods woods = LoomaWoods.Nature;
        public bool tinted = true;               // feuillage recoloré (cerisiers, arbres d'or)
        public Color leafDeep = new Color(0.86f, 0.42f, 0.56f), leafLight = new Color(1f, 0.90f, 0.92f);
        public float trees = 1f, grass = 1f, plumes = 0.05f;
        public Color grassFoot = new Color(0.16f, 0.30f, 0.13f), grassTip = new Color(0.40f, 0.58f, 0.24f), grassDry = new Color(0.72f, 0.70f, 0.36f);

        // Ciel, lumière, brume
        public Color zenith = new Color(0.30f, 0.56f, 0.84f), mid = new Color(0.76f, 0.83f, 0.93f), fog = new Color(1f, 0.89f, 0.78f);
        public Color cloud = new Color(1f, 0.95f, 0.92f), disc = new Color(1.9f, 1.55f, 1.10f), far = new Color(0.68f, 0.75f, 0.88f);
        public float clouds = 0.75f, stars, aurora;
        public Color sun = new Color(1f, 0.80f, 0.56f);
        public float sunPower = 1.75f, sunElevation = 15f, sunYaw = 170f; // sunYaw : par rapport à la vue de départ (180 = en face)
        public Color skyAmbient = new Color(0.62f, 0.62f, 0.74f), groundAmbient = new Color(0.38f, 0.33f, 0.30f);
        public Color water = new Color(0.46f, 0.76f, 0.88f), horizon = new Color(0.88f, 0.80f, 0.74f);
        public Color mist = new Color(1f, 0.93f, 0.90f);
        public float mistAlpha = 0.20f, mistHeight = 14f, fogEnd = 210f, exposure = 0.28f;
        public float light = 1f;                 // lumière sur les montagnes (1 = plein jour)

        // Ce qui vole dans l'air : pétales, feuilles, neige, lucioles
        public Color airA = new Color(1f, 0.88f, 0.92f), airB = new Color(0.98f, 0.70f, 0.80f);
        public float air = 1f, airSize = 1f, airFall = 1f;
        public bool airGlow;

        static LoomaImmersiveStyle _cached;
        static string _cachedId;

        /// <summary>Style du niveau en cours (le même objet tant que le niveau ne change pas).</summary>
        public static LoomaImmersiveStyle Current
        {
            get
            {
                var l = LoomaLayout.Current;
                if (_cached == null || _cachedId != l.id) { _cached = For(l); _cachedId = l.id; }
                return _cached;
            }
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;

        public static LoomaImmersiveStyle For(LoomaLayout l)
        {
            var s = new LoomaImmersiveStyle();
            if (l.universe == "dimerss" && l.number == 1) return s;
            s.original = false;
            s.seed = 23;
            foreach (char ch in l.id ?? "niveau") s.seed = (s.seed * 31 + ch) & 0xffff;
            s.Universe(l);
            s.moment = MomentOf(l);
            s.Moment(l);
            // la ligne des sommets change à chaque niveau : plus ou moins haute, en plus d'un tirage différent
            s.height *= 0.85f + 0.1f * ((l.number * 3 + s.seed) % 5);
            return s;
        }

        // ------------------------------------------------------------------ Univers

        void Universe(LoomaLayout l)
        {
            var land = LoomaLandscapeKit.StyleFor(l.universe);
            relief = land.relief;
            snow = land.snow; top = land.top; snowLine = land.snowLine;
            for (int i = 0; i < 4; i++)
            {
                Color c = Color.Lerp(land.forest, land.rock, new[] { 0f, 0.3f, 0.62f, 0.85f }[i]) * 0.86f;
                layers[i] = Color.Lerp(c, new Color(0.38f, 0.46f, 0.60f), i * 0.12f);
            }
            tinted = false;
            airGlow = false;
            switch (l.universe)
            {
                case "dimerss": // cerisiers partout, du rose vif au blanc selon le niveau
                    tinted = true; relief = LoomaRelief.Hills; snowLine = 0.72f;
                    layers = new LoomaImmersiveStyle().layers;
                    float pale = (l.number * 2 % 5) / 5f;
                    leafDeep = Color.Lerp(C(0.84f, 0.32f, 0.50f), C(0.92f, 0.62f, 0.70f), pale);
                    leafLight = Color.Lerp(C(1f, 0.80f, 0.86f), C(1f, 0.96f, 0.96f), pale);
                    airA = leafLight; airB = Color.Lerp(leafDeep, leafLight, 0.45f);
                    height = 1.05f;
                    break;
                case "stony": // grandes montagnes vertes boisées, prairie fraîche, feuilles dans le vent
                    height = 1.35f; snowLine = 0.80f; trees = 0.8f;
                    grassFoot = C(0.13f, 0.30f, 0.12f); grassTip = C(0.36f, 0.62f, 0.24f); grassDry = C(0.62f, 0.70f, 0.32f); plumes = 0.01f;
                    airA = C(0.62f, 0.80f, 0.34f); airB = C(0.42f, 0.62f, 0.22f); air = 0.45f;
                    break;
                case "wild_jungle": // pitons calcaires au-dessus d'une forêt dense
                    height = 1.45f; trees = 1.6f; hills = 0.7f; grass = 0.8f; plumes = 0f;
                    grassFoot = C(0.08f, 0.24f, 0.09f); grassTip = C(0.24f, 0.54f, 0.18f); grassDry = C(0.44f, 0.62f, 0.24f);
                    airA = C(0.40f, 0.66f, 0.26f); airB = C(0.24f, 0.46f, 0.16f); air = 0.4f; airSize = 1.2f;
                    mistAlpha = 0.28f;
                    break;
                case "coral_kingdom": // île au milieu d'un lagon, volcans verts à l'horizon
                    around = LoomaSurround.Lagoon; woods = LoomaWoods.Palm; height = 1.2f; grass = 0.45f; plumes = 0f;
                    grassFoot = C(0.36f, 0.42f, 0.18f); grassTip = C(0.62f, 0.72f, 0.32f); grassDry = C(0.86f, 0.80f, 0.50f);
                    airA = C(1f, 0.62f, 0.60f); airB = C(0.95f, 0.38f, 0.46f); air = 0.25f; // fleurs d'hibiscus
                    mistAlpha = 0.10f;
                    break;
                case "frozen_highlands": // pics enneigés, sapins, flocons
                    woods = LoomaWoods.Spruce; height = 1.55f; snowLine = 0.34f; grass = 0.55f; plumes = 0.02f;
                    grassFoot = C(0.34f, 0.36f, 0.26f); grassTip = C(0.72f, 0.74f, 0.62f); grassDry = C(0.92f, 0.94f, 0.96f); // herbe givrée
                    airA = airB = C(1f, 1f, 1f); air = 2.2f; airSize = 0.55f; airFall = 1.8f;
                    break;
                case "mangrove_world": // eau peu profonde, palétuviers, collines basses
                    around = LoomaSurround.Lagoon; woods = LoomaWoods.Mangrove; height = 0.75f; grass = 0.7f; plumes = 0.03f;
                    grassFoot = C(0.22f, 0.32f, 0.14f); grassTip = C(0.50f, 0.60f, 0.26f); grassDry = C(0.74f, 0.70f, 0.38f);
                    airA = C(0.86f, 0.80f, 0.36f); airB = C(0.60f, 0.62f, 0.24f); air = 0.35f;
                    break;
                case "amberfen": // plaines d'automne, arbres d'or, plumeaux
                    tinted = true; leafDeep = C(0.80f, 0.36f, 0.08f); leafLight = C(1f, 0.80f, 0.30f);
                    height = 0.8f; hills = 0.6f; trees = 0.8f; grass = 1.15f; plumes = 0.16f;
                    grassFoot = C(0.36f, 0.28f, 0.10f); grassTip = C(0.76f, 0.60f, 0.22f); grassDry = C(0.94f, 0.78f, 0.38f);
                    airA = C(1f, 0.74f, 0.24f); airB = C(0.86f, 0.42f, 0.12f); air = 0.8f; airSize = 1.2f;
                    break;
                case "moonlit_lake": // monts d'argent, sapins sombres, lucioles
                    woods = LoomaWoods.Spruce; height = 1.35f; snowLine = 0.66f; grass = 0.9f;
                    grassFoot = C(0.12f, 0.20f, 0.18f); grassTip = C(0.32f, 0.46f, 0.38f); grassDry = C(0.52f, 0.56f, 0.52f);
                    airGlow = true; airA = airB = C(1f, 0.86f, 0.36f); air = 0.5f; airSize = 0.4f; airFall = 0f;
                    break;
                case "deep_blue": // îlots rocheux au large
                    around = LoomaSurround.Sea; woods = LoomaWoods.Palm; trees = 0.35f; height = 0.95f; grass = 0.35f; plumes = 0f;
                    grassFoot = C(0.34f, 0.36f, 0.24f); grassTip = C(0.60f, 0.64f, 0.42f); grassDry = C(0.80f, 0.78f, 0.58f);
                    air = 0f; mistAlpha = 0.12f;
                    break;
                case "forgotten_waters": // plateaux de grès, colonnes perdues dans la plaine
                    height = 1.25f; hills = 0.7f; trees = 0.5f; grass = 0.95f; plumes = 0.07f;
                    grassFoot = C(0.24f, 0.28f, 0.14f); grassTip = C(0.54f, 0.58f, 0.30f); grassDry = C(0.80f, 0.74f, 0.46f);
                    airA = airB = C(0.96f, 0.94f, 0.86f); air = 0.4f; airSize = 0.5f; airFall = 0.3f; // graines légères
                    break;
                case "skyfall_springs": // aiguilles au-dessus d'une mer de nuages, îles flottantes
                    around = LoomaSurround.Clouds; height = 1.5f; trees = 0.6f; plumes = 0f;
                    grassFoot = C(0.14f, 0.32f, 0.14f); grassTip = C(0.42f, 0.70f, 0.30f); grassDry = C(0.72f, 0.82f, 0.46f);
                    airA = airB = C(1f, 1f, 1f); air = 0.5f; airSize = 0.8f; airFall = 0.5f;
                    break;
            }
        }

        // ------------------------------------------------------------------ Moment du jour

        /// <summary>
        /// Les niveaux sombres de l'Art Bible restent sombres (crépuscule ou nuit d'après leur palette). Les autres passent par
        /// six moments, décalés d'un univers à l'autre pour que deux niveaux voisins ne se ressemblent pas.
        /// </summary>
        static LoomaMoment MomentOf(LoomaLayout l)
        {
            var p = l.palette;
            if (Lum(p.background) < 0.42f || l.universe == "moonlit_lake")
                return p.sunColor.b >= p.sunColor.r - 0.02f ? LoomaMoment.Night : LoomaMoment.Dusk;
            if (p.sunColor.r - p.sunColor.b > 0.58f) return LoomaMoment.Sunset;
            if (l.IsHiddenZone) return LoomaMoment.Afternoon; // « heure dorée » des zones cachées
            int shift = l.universe == "coral_kingdom" ? 1 : l.universe == "frozen_highlands" ? 1 : l.universe == "wild_jungle" ? 2
                      : l.universe == "mangrove_world" ? 3 : l.universe == "forgotten_waters" ? 2 : l.universe == "skyfall_springs" ? 4 : l.universe == "deep_blue" ? 1 : 0;
            return (LoomaMoment)((l.number - 1 + shift) % 6);
        }

        void Moment(LoomaLayout l)
        {
            var p = l.palette;
            float keep = 0.30f; // part de la palette du niveau dans la brume
            switch (moment)
            {
                case LoomaMoment.GoldenMorning: break;
                case LoomaMoment.ClearDay:
                    zenith = C(0.16f, 0.46f, 0.86f); mid = C(0.62f, 0.80f, 0.95f); fog = C(0.86f, 0.92f, 0.96f); cloud = C(1f, 1f, 1f);
                    sun = C(1f, 0.95f, 0.84f); sunPower = 1.85f; sunElevation = 38f; sunYaw = 120f;
                    mistAlpha *= 0.5f; mistHeight = 9f; fogEnd = 260f; clouds = 0.85f; exposure = 0.18f;
                    break;
                case LoomaMoment.Mist:
                    zenith = C(0.62f, 0.73f, 0.82f); mid = C(0.82f, 0.87f, 0.89f); fog = C(0.88f, 0.90f, 0.89f); cloud = C(0.96f, 0.97f, 0.98f);
                    sun = C(1f, 0.93f, 0.82f); sunPower = 1.35f; sunElevation = 22f; sunYaw = 172f;
                    mistAlpha *= 1.6f; mistHeight = 24f; fogEnd = 130f; clouds = 0.6f; exposure = 0.22f;
                    break;
                case LoomaMoment.Afternoon:
                    zenith = C(0.22f, 0.50f, 0.82f); mid = C(0.80f, 0.84f, 0.88f); fog = C(0.98f, 0.91f, 0.80f);
                    sun = C(1f, 0.86f, 0.64f); sunPower = 1.8f; sunElevation = 26f; sunYaw = 215f; mistAlpha *= 0.8f; mistHeight = 11f; clouds = 0.95f;
                    break;
                case LoomaMoment.Sunset:
                    zenith = C(0.34f, 0.38f, 0.66f); mid = C(0.98f, 0.68f, 0.56f); fog = C(1f, 0.72f, 0.56f); cloud = C(1f, 0.80f, 0.74f);
                    sun = C(1f, 0.60f, 0.36f); sunPower = 1.65f; sunElevation = 8f; sunYaw = 174f; disc = C(1.9f, 1.15f, 0.62f); light = 0.86f;
                    skyAmbient = C(0.60f, 0.52f, 0.68f); groundAmbient = C(0.38f, 0.28f, 0.26f); clouds = 0.95f;
                    break;
                case LoomaMoment.Dawn:
                    zenith = C(0.46f, 0.50f, 0.80f); mid = C(0.93f, 0.78f, 0.86f); fog = C(0.98f, 0.84f, 0.88f); cloud = C(1f, 0.90f, 0.94f);
                    sun = C(1f, 0.80f, 0.74f); sunPower = 1.6f; sunElevation = 12f; sunYaw = 190f; disc = C(1.8f, 1.40f, 1.30f); mistHeight = 18f; light = 0.92f;
                    break;
                case LoomaMoment.Dusk:
                    zenith = C(0.15f, 0.15f, 0.36f); mid = C(0.62f, 0.40f, 0.55f); fog = C(0.62f, 0.42f, 0.50f); cloud = C(0.76f, 0.52f, 0.62f);
                    sun = C(1f, 0.58f, 0.44f); sunPower = 1.25f; sunElevation = 7f; sunYaw = 174f; disc = C(1.8f, 0.95f, 0.60f);
                    skyAmbient = C(0.44f, 0.38f, 0.56f); groundAmbient = C(0.26f, 0.20f, 0.24f);
                    stars = 0.35f; light = 0.60f; keep = 0.55f; exposure = 0.16f;
                    break;
                case LoomaMoment.Night:
                    zenith = C(0.02f, 0.05f, 0.16f); mid = C(0.08f, 0.15f, 0.32f); fog = C(0.12f, 0.19f, 0.34f); cloud = C(0.26f, 0.34f, 0.52f);
                    sun = C(0.62f, 0.74f, 1f); sunPower = 1.0f; sunElevation = 24f; sunYaw = 172f; disc = C(1.15f, 1.20f, 1.30f); // la lune
                    skyAmbient = C(0.26f, 0.34f, 0.54f); groundAmbient = C(0.13f, 0.16f, 0.24f);
                    stars = 1f; light = 0.40f; keep = 0.45f; clouds = 0.5f; exposure = 0.12f;
                    if (l.universe == "frozen_highlands") aurora = 1f; // Aurora Tarn
                    if (l.universe == "deep_blue" || l.crystals > 0 || l.universe == "forgotten_waters" || l.universe == "mangrove_world") // plancton, cristaux, lueurs de grotte
                    {
                        airGlow = true; airA = airB = C(0.36f, 0.92f, 1f); air = 0.5f; airSize = 0.4f; airFall = 0f;
                    }
                    break;
            }
            bool dark = moment == LoomaMoment.Dusk || moment == LoomaMoment.Night;
            fog = Color.Lerp(fog, p.fogColor, keep); fog.a = 1f;
            horizon = Color.Lerp(fog, mid, 0.25f);
            water = Color.Lerp(Color.Lerp(mid, zenith, 0.55f), p.waterShallow, dark ? 0.1f : 0.35f); water.a = 1f;
            far = Color.Lerp(mid, zenith, 0.35f);
            mist = Color.Lerp(fog, dark ? mid : Color.white, 0.35f);
            if (around != LoomaSurround.Valley) mistHeight *= 0.5f; // au-dessus de l'eau, les îles sortent mieux de la brume
        }
    }
}
