using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>Grandes familles de relief : chaque univers en prend une (voir <see cref="LoomaLandscapeKit.StyleFor"/>).</summary>
    public enum LoomaRelief { Green, Alpine, Hills, Karst, Volcano, Mesa, Spires, Night, Islets, Golden, Lowland }

    /// <summary>Type de maisons d'un village (une famille par univers).</summary>
    public enum LoomaTown { Stone, Pagoda, Stilts, Seaside, Chalet, Thatch, Lantern, Fisher, Ancient, Sky, Chinese }

    /// <summary>Couleurs et formes du paysage d'un univers : relief, roche, neige, maisons.</summary>
    public class LoomaLandStyle
    {
        public LoomaRelief relief;
        public LoomaTown town;
        public Color foot, forest, rock, rockDark, snow, top;  // pied, forêt, roche, roche sombre, neige, sommet plat (mesa, karst)
        public float snowLine = 2f;     // fraction de la hauteur où commence la neige (> 1 = jamais) ; seuls les sommets de plus de 4,5 m en ont
        public float treeLine = 0.45f;  // fraction de la hauteur sous laquelle pousse la forêt
        public Color wall, wallShade, roof, roofShade, trim, window;
        public bool conifers;           // forêt de conifères sur les pentes (sinon feuillus en boule)
        public bool fields;             // champs, vergers ou terrasses autour du village
        public Color field1, field2;
        public Color lantern = new Color(1f, 0.86f, 0.45f, 0f); // lanternes et lampadaires des ruelles
        public Color path = new Color(0.66f, 0.62f, 0.56f, 0f); // dalles des ruelles
        public bool bamboo = true;      // bosquets de bambous dans le village (pas dans la neige)
        public Color pagoda = new Color(0.70f, 0.20f, 0.16f, 0f); // murs des étages de la pagode
        public bool ducks;              // canards plutôt que poules au bord de l'eau (villages lacustres)
    }

    /// <summary>
    /// Paysages des niveaux (demande d'Elie du 21/12/2026 : « plus de paysages, montagnes et villes ») :
    /// chaînes de montagnes coupées par le bord du diorama, collines, pitons, plateaux, et petits villages ou villes
    /// propres à chaque univers. Tout est construit par code au chargement (concept_review), en attendant les vrais
    /// modèles Blender ; aucune texture, couleurs par sommet comme le reste du décor.
    /// </summary>
    public static class LoomaLandscapeKit
    {
        // ------------------------------------------------------------------ Styles des univers

        static Color C(float r, float g, float b) => new Color(r, g, b, 0f);

        public static LoomaLandStyle StyleFor(string universe)
        {
            var s = new LoomaLandStyle
            {
                relief = LoomaRelief.Green, town = LoomaTown.Chinese, lantern = C(0.86f, 0.16f, 0.12f),
                foot = C(0.42f, 0.62f, 0.28f), forest = C(0.22f, 0.45f, 0.23f), rock = C(0.66f, 0.63f, 0.56f),
                rockDark = C(0.48f, 0.46f, 0.42f), snow = C(0.95f, 0.97f, 1f), top = C(0.36f, 0.56f, 0.26f),
                wall = C(0.93f, 0.88f, 0.78f), wallShade = C(0.80f, 0.74f, 0.64f), roof = C(0.76f, 0.38f, 0.24f),
                roofShade = C(0.58f, 0.28f, 0.18f), trim = C(0.44f, 0.30f, 0.20f), window = C(0.30f, 0.44f, 0.52f),
                snowLine = 0.86f, treeLine = 0.5f, fields = true, field1 = C(0.78f, 0.70f, 0.34f), field2 = C(0.46f, 0.64f, 0.28f),
            };
            switch (universe)
            {
                case "dimerss": // collines douces de cerisiers, un grand volcan enneigé au fond ; village chinois blanc et rouge
                    s.relief = LoomaRelief.Hills; s.town = LoomaTown.Chinese; s.pagoda = C(0.72f, 0.20f, 0.18f);
                    s.foot = C(0.52f, 0.66f, 0.38f); s.forest = C(0.86f, 0.62f, 0.72f); s.top = C(0.46f, 0.62f, 0.36f);
                    s.rock = C(0.56f, 0.52f, 0.54f); s.snowLine = 0.62f; s.treeLine = 0.55f;
                    s.wall = C(0.95f, 0.92f, 0.86f); s.wallShade = C(0.82f, 0.78f, 0.72f); s.roof = C(0.26f, 0.27f, 0.32f);
                    s.roofShade = C(0.18f, 0.19f, 0.23f); s.trim = C(0.72f, 0.20f, 0.16f); s.window = C(0.98f, 0.92f, 0.78f);
                    s.field1 = C(0.36f, 0.58f, 0.30f); s.field2 = C(0.48f, 0.68f, 0.34f); // terrasses de thé
                    break;
                case "wild_jungle": // pitons calcaires couverts de forêt ; village du Guangxi, murs ocre, rizières
                    s.relief = LoomaRelief.Karst; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.pagoda = C(0.62f, 0.30f, 0.18f);
                    s.foot = C(0.26f, 0.50f, 0.22f); s.forest = C(0.12f, 0.36f, 0.16f); s.top = C(0.20f, 0.46f, 0.20f);
                    s.rock = C(0.70f, 0.68f, 0.58f); s.rockDark = C(0.50f, 0.50f, 0.42f); s.treeLine = 0.3f;
                    s.wall = C(0.86f, 0.70f, 0.48f); s.wallShade = C(0.70f, 0.54f, 0.36f); s.roof = C(0.30f, 0.30f, 0.32f);
                    s.roofShade = C(0.22f, 0.22f, 0.24f); s.trim = C(0.46f, 0.30f, 0.18f); s.window = C(0.24f, 0.16f, 0.10f);
                    s.fields = true; s.field1 = C(0.44f, 0.66f, 0.24f); s.field2 = C(0.62f, 0.74f, 0.30f); // rizières
                    break;
                case "coral_kingdom": // île volcanique verte ; village chinois du bord de mer, murs blancs et tuiles bleues
                    s.relief = LoomaRelief.Volcano; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.pagoda = C(0.94f, 0.92f, 0.88f);
                    s.foot = C(0.86f, 0.78f, 0.58f); s.forest = C(0.24f, 0.52f, 0.26f); s.top = C(0.30f, 0.56f, 0.28f);
                    s.rock = C(0.42f, 0.36f, 0.34f); s.rockDark = C(0.28f, 0.24f, 0.24f); s.treeLine = 0.62f;
                    s.wall = C(0.97f, 0.96f, 0.93f); s.wallShade = C(0.84f, 0.84f, 0.82f); s.roof = C(0.22f, 0.48f, 0.78f);
                    s.roofShade = C(0.16f, 0.36f, 0.62f); s.trim = C(0.22f, 0.48f, 0.78f); s.window = C(0.20f, 0.40f, 0.66f);
                    s.fields = false;
                    break;
                case "frozen_highlands": // sommets crénelés et enneigés ; village chinois de montagne, bois sombre et toits enneigés
                    s.relief = LoomaRelief.Alpine; s.town = LoomaTown.Chinese; s.conifers = true; s.bamboo = false; s.pagoda = C(0.56f, 0.22f, 0.18f);
                    s.foot = C(0.50f, 0.58f, 0.44f); s.forest = C(0.12f, 0.30f, 0.24f); s.rock = C(0.50f, 0.52f, 0.56f);
                    s.rockDark = C(0.34f, 0.36f, 0.42f); s.snowLine = 0.42f; s.treeLine = 0.34f;
                    s.wall = C(0.56f, 0.38f, 0.24f); s.wallShade = C(0.44f, 0.29f, 0.18f); s.roof = C(0.94f, 0.96f, 1f);
                    s.roofShade = C(0.36f, 0.28f, 0.24f); s.trim = C(0.92f, 0.90f, 0.86f); s.window = C(0.98f, 0.86f, 0.50f);
                    s.fields = false;
                    break;
                case "mangrove_world": // basses collines boisées ; village chinois lacustre, bois et canards
                    s.relief = LoomaRelief.Lowland; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.ducks = true; s.pagoda = C(0.52f, 0.36f, 0.22f);
                    s.foot = C(0.44f, 0.56f, 0.32f); s.forest = C(0.18f, 0.40f, 0.22f); s.top = C(0.30f, 0.50f, 0.26f);
                    s.wall = C(0.62f, 0.48f, 0.34f); s.wallShade = C(0.48f, 0.36f, 0.24f); s.roof = C(0.72f, 0.60f, 0.36f);
                    s.roofShade = C(0.56f, 0.46f, 0.26f); s.trim = C(0.36f, 0.26f, 0.18f); s.window = C(0.22f, 0.16f, 0.12f);
                    s.fields = false;
                    break;
                case "amberfen": // collines dorées ; village chinois aux murs crème, champs dorés
                    s.relief = LoomaRelief.Golden; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.pagoda = C(0.78f, 0.36f, 0.18f);
                    s.foot = C(0.74f, 0.64f, 0.34f); s.forest = C(0.52f, 0.46f, 0.20f); s.top = C(0.82f, 0.68f, 0.34f);
                    s.rock = C(0.62f, 0.52f, 0.38f);
                    s.wall = C(0.90f, 0.84f, 0.70f); s.wallShade = C(0.76f, 0.68f, 0.54f); s.roof = C(0.80f, 0.62f, 0.32f);
                    s.roofShade = C(0.64f, 0.48f, 0.24f); s.trim = C(0.40f, 0.28f, 0.18f); s.window = C(0.98f, 0.80f, 0.40f);
                    s.field1 = C(0.90f, 0.74f, 0.30f); s.field2 = C(0.62f, 0.62f, 0.26f);
                    break;
                case "moonlit_lake": // montagnes bleu nuit aux sommets d'argent ; village chinois aux lanternes allumées
                    s.relief = LoomaRelief.Night; s.town = LoomaTown.Chinese; s.conifers = true; s.lantern = C(1f, 0.46f, 0.20f); s.pagoda = C(0.42f, 0.32f, 0.48f);
                    s.foot = C(0.28f, 0.34f, 0.36f); s.forest = C(0.12f, 0.20f, 0.24f); s.rock = C(0.34f, 0.32f, 0.44f);
                    s.rockDark = C(0.22f, 0.20f, 0.30f); s.snow = C(0.86f, 0.90f, 1f); s.snowLine = 0.68f; s.treeLine = 0.45f;
                    s.wall = C(0.62f, 0.58f, 0.66f); s.wallShade = C(0.46f, 0.42f, 0.52f); s.roof = C(0.30f, 0.30f, 0.44f);
                    s.roofShade = C(0.22f, 0.22f, 0.34f); s.trim = C(0.30f, 0.24f, 0.22f); s.window = C(1f, 0.82f, 0.36f);
                    s.fields = false;
                    break;
                case "deep_blue": // îlots rocheux du large ; village chinois de pêcheurs, murs blancs et bleus
                    s.relief = LoomaRelief.Islets; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.ducks = true; s.pagoda = C(0.88f, 0.86f, 0.80f);
                    s.foot = C(0.84f, 0.78f, 0.62f); s.forest = C(0.34f, 0.50f, 0.30f); s.top = C(0.38f, 0.54f, 0.30f);
                    s.rock = C(0.46f, 0.48f, 0.50f); s.rockDark = C(0.30f, 0.32f, 0.36f); s.treeLine = 0.3f;
                    s.wall = C(0.90f, 0.88f, 0.82f); s.wallShade = C(0.76f, 0.76f, 0.74f); s.roof = C(0.70f, 0.26f, 0.22f);
                    s.roofShade = C(0.54f, 0.20f, 0.16f); s.trim = C(0.26f, 0.44f, 0.60f); s.window = C(0.20f, 0.36f, 0.52f);
                    s.fields = false;
                    break;
                case "forgotten_waters": // plateaux de grès en strates ; village chinois de grès, tuiles vernissées vert-de-gris
                    s.relief = LoomaRelief.Mesa; s.town = LoomaTown.Chinese; s.snowLine = 2f; s.pagoda = C(0.72f, 0.56f, 0.40f);
                    s.foot = C(0.56f, 0.62f, 0.40f); s.forest = C(0.30f, 0.46f, 0.28f); s.top = C(0.46f, 0.58f, 0.32f);
                    s.rock = C(0.80f, 0.66f, 0.50f); s.rockDark = C(0.62f, 0.48f, 0.36f); s.treeLine = 0.25f;
                    s.wall = C(0.88f, 0.82f, 0.70f); s.wallShade = C(0.74f, 0.68f, 0.56f); s.roof = C(0.34f, 0.62f, 0.58f);
                    s.roofShade = C(0.24f, 0.48f, 0.46f); s.trim = C(0.62f, 0.56f, 0.46f); s.window = C(0.26f, 0.22f, 0.20f);
                    s.fields = false;
                    break;
                case "skyfall_springs": // aiguilles rocheuses vertigineuses ; village chinois blanc aux tuiles bleues
                    s.relief = LoomaRelief.Spires; s.town = LoomaTown.Chinese; s.pagoda = C(0.94f, 0.92f, 0.88f);
                    s.foot = C(0.46f, 0.64f, 0.38f); s.forest = C(0.22f, 0.44f, 0.26f); s.top = C(0.42f, 0.66f, 0.34f);
                    s.rock = C(0.66f, 0.64f, 0.66f); s.rockDark = C(0.48f, 0.46f, 0.52f); s.treeLine = 0.25f; s.snowLine = 2f;
                    s.wall = C(0.94f, 0.92f, 0.88f); s.wallShade = C(0.78f, 0.78f, 0.80f); s.roof = C(0.30f, 0.46f, 0.74f);
                    s.roofShade = C(0.22f, 0.34f, 0.58f); s.trim = C(0.80f, 0.66f, 0.34f); s.window = C(0.30f, 0.50f, 0.70f);
                    s.fields = false;
                    break;
            }
            return s;
        }

        // ------------------------------------------------------------------ Sommets

        /// <summary>Un sommet : centre, demi-largeurs (ellipse), hauteur, forme.</summary>
        public struct Peak
        {
            public Vector2 c; public float rx, rz, h; public LoomaRelief shape; public int seed;
            public Peak(float x, float z, float rx, float rz, float h, LoomaRelief shape, int seed)
            { c = new Vector2(x, z); this.rx = rx; this.rz = rz; this.h = h; this.shape = shape; this.seed = seed; }
        }

        /// <summary>
        /// Sommets du fond (nord) et du côté droit du diorama. Les centres sont souvent au bord, voire au-delà :
        /// la montagne est « coupée » par le bord du socle, comme sur les études de relief. Le coin arrière gauche
        /// (la source et sa petite cascade) reste dégagé.
        /// </summary>
        public static List<Peak> PeaksFor(LoomaLandStyle st, int seed)
        {
            var rng = new System.Random(seed);
            float J(float a) => ((float)rng.NextDouble() * 2f - 1f) * a;
            var list = new List<Peak>();
            void P(float x, float z, float rx, float rz, float h, LoomaRelief shape) =>
                list.Add(new Peak(x + J(0.5f), z + J(0.3f), rx * (1f + J(0.08f)), rz * (1f + J(0.08f)), h * (1f + J(0.1f)), shape, rng.Next(1000)));
            var r = st.relief;
            switch (r)
            {
                case LoomaRelief.Alpine:
                case LoomaRelief.Night:
                    P(-9.6f, 14.6f, 3.4f, 2.6f, r == LoomaRelief.Night ? 4.2f : 5.0f, r);
                    P(-3.6f, 13.4f, 4.0f, 3.2f, r == LoomaRelief.Night ? 5.4f : 6.8f, r);
                    P(1.8f, 14.0f, 5.0f, 4.2f, r == LoomaRelief.Night ? 7.0f : 8.6f, r);
                    P(7.2f, 13.2f, 3.8f, 3.1f, r == LoomaRelief.Night ? 5.6f : 7.2f, r);
                    P(11.8f, 13.6f, 4.0f, 3.6f, r == LoomaRelief.Night ? 6.2f : 8.0f, r);
                    P(13.8f, 8.2f, 3.0f, 3.6f, 5.2f, r);
                    P(14.2f, 3.0f, 2.6f, 3.0f, 3.8f, r);
                    break;
                case LoomaRelief.Hills: // collines et un grand cône enneigé au centre du fond
                    P(-9.4f, 14.4f, 3.6f, 2.8f, 2.6f, LoomaRelief.Hills);
                    P(-4.0f, 13.0f, 4.4f, 3.0f, 3.2f, LoomaRelief.Hills);
                    P(2.4f, 13.6f, 5.0f, 4.2f, 8.2f, LoomaRelief.Volcano);
                    P(7.8f, 12.8f, 4.2f, 3.0f, 3.4f, LoomaRelief.Hills);
                    P(12.0f, 13.0f, 3.6f, 3.4f, 3.0f, LoomaRelief.Hills);
                    P(13.6f, 7.4f, 3.0f, 3.6f, 2.6f, LoomaRelief.Hills);
                    break;
                case LoomaRelief.Karst:
                case LoomaRelief.Spires:
                {
                    float hk = r == LoomaRelief.Spires ? 1.15f : 1f;
                    P(-9.0f, 13.6f, 2.0f, 1.8f, 5.0f * hk, r);
                    P(-5.4f, 12.6f, 1.8f, 1.7f, 6.4f * hk, r);
                    P(-2.0f, 13.8f, 2.3f, 2.0f, 7.6f * hk, r);
                    P(1.6f, 12.4f, 1.7f, 1.6f, 5.6f * hk, r);
                    P(4.6f, 13.6f, 2.4f, 2.1f, 8.2f * hk, r);
                    P(8.2f, 12.6f, 1.9f, 1.8f, 6.0f * hk, r);
                    P(11.6f, 13.2f, 2.2f, 2.0f, 7.0f * hk, r);
                    P(12.8f, 9.0f, 1.8f, 1.8f, 5.2f * hk, r);
                    P(13.2f, 4.6f, 1.7f, 1.7f, 4.2f * hk, r);
                    P(6.6f, 15.2f, 2.8f, 2.2f, 4.2f * hk, LoomaRelief.Hills);
                    break;
                }
                case LoomaRelief.Volcano: // grande île volcanique, collines tropicales
                    P(-8.8f, 14.2f, 3.4f, 2.6f, 2.6f, LoomaRelief.Hills);
                    P(-2.4f, 13.0f, 4.0f, 3.0f, 3.4f, LoomaRelief.Hills);
                    P(4.4f, 13.6f, 5.4f, 4.4f, 7.0f, LoomaRelief.Volcano);
                    P(11.8f, 12.6f, 3.6f, 3.2f, 3.6f, LoomaRelief.Hills);
                    P(14.0f, 6.6f, 2.8f, 3.4f, 2.4f, LoomaRelief.Hills);
                    break;
                case LoomaRelief.Mesa:
                    P(-8.8f, 14.4f, 3.6f, 2.8f, 3.4f, r);
                    P(-2.6f, 13.6f, 4.6f, 3.4f, 4.6f, r);
                    P(4.4f, 13.4f, 4.2f, 3.2f, 5.6f, r);
                    P(11.2f, 13.6f, 4.4f, 3.6f, 4.2f, r);
                    P(14.0f, 6.4f, 3.0f, 3.8f, 3.0f, r);
                    P(1.0f, 16.2f, 4.0f, 3.0f, 6.6f, r);
                    break;
                case LoomaRelief.Islets:
                    P(-8.6f, 14.2f, 3.0f, 2.4f, 2.6f, r);
                    P(-1.6f, 13.6f, 3.4f, 2.8f, 3.6f, r);
                    P(5.6f, 14.0f, 4.0f, 3.2f, 4.6f, LoomaRelief.Volcano);
                    P(11.6f, 13.2f, 3.2f, 2.8f, 3.0f, r);
                    P(14.0f, 6.0f, 2.6f, 3.2f, 2.2f, r);
                    break;
                case LoomaRelief.Golden:
                case LoomaRelief.Lowland:
                    P(-9.0f, 14.2f, 4.0f, 3.0f, 2.2f, LoomaRelief.Hills);
                    P(-3.0f, 13.6f, 5.0f, 3.4f, 2.8f, LoomaRelief.Hills);
                    P(3.6f, 14.2f, 5.4f, 3.8f, 3.6f, LoomaRelief.Hills);
                    P(10.2f, 13.4f, 4.6f, 3.4f, 3.0f, LoomaRelief.Hills);
                    P(13.8f, 7.0f, 3.2f, 3.8f, 2.4f, LoomaRelief.Hills);
                    P(14.2f, 1.8f, 2.8f, 3.2f, 1.8f, LoomaRelief.Hills);
                    break;
                default: // Green : montagnes vertes boisées, rocher au sommet, un peu de neige sur le plus haut
                    P(-9.6f, 14.6f, 3.4f, 2.6f, 4.0f, r);
                    P(-3.4f, 13.4f, 4.2f, 3.2f, 5.2f, r);
                    P(2.2f, 14.2f, 4.8f, 3.8f, 7.4f, r);
                    P(7.4f, 13.2f, 4.0f, 3.1f, 5.6f, r);
                    P(11.8f, 13.6f, 4.0f, 3.6f, 6.4f, r);
                    P(13.8f, 8.0f, 3.0f, 3.6f, 4.2f, r);
                    P(14.2f, 3.0f, 2.6f, 3.0f, 3.0f, r);
                    break;
            }
            return list;
        }

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>Hauteur d'un sommet au-dessus du sol en (x, z) (0 hors de son emprise).</summary>
        public static float PeakHeight(in Peak p, float x, float z)
        {
            float dx = (x - p.c.x) / p.rx, dz = (z - p.c.y) / p.rz;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d > 1.35f) return 0f;
            float ang = Mathf.Atan2(dz, dx);
            // bord irrégulier : le contour de la montagne n'est pas une ellipse parfaite
            float jag = Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + p.seed * 0.37f, Mathf.Sin(ang) * 1.3f + p.seed * 0.11f) - 0.5f;
            float t = d / (1f + jag * 0.35f);
            if (t >= 1f) return 0f;
            float nx = x * 0.55f + p.seed, nz = z * 0.55f - p.seed;
            float n = Mathf.PerlinNoise(nx, nz) - 0.5f;                                      // bosses
            float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.9f + p.seed * 0.7f, z * 0.9f) * 2f - 1f); // arêtes
            float h;
            switch (p.shape)
            {
                case LoomaRelief.Alpine:
                case LoomaRelief.Night:
                    h = Mathf.Pow(1f - t, 1.35f) * (1f + n * 0.35f + (ridge - 0.5f) * 0.45f * (1f - t));
                    break;
                case LoomaRelief.Hills:
                case LoomaRelief.Golden:
                case LoomaRelief.Lowland:
                    h = 0.5f * (1f + Mathf.Cos(Mathf.PI * t)) * (1f + n * 0.18f);
                    break;
                case LoomaRelief.Karst:
                case LoomaRelief.Spires:
                    // flancs presque verticaux, sommet arrondi et bosselé
                    h = (1f - Smooth(0.55f, 0.95f, t)) * (0.86f + 0.14f * (1f - t * t)) * (1f + n * 0.25f);
                    break;
                case LoomaRelief.Volcano:
                    h = Mathf.Pow(1f - t, 1.15f) * (1f + n * 0.12f);
                    if (t < 0.13f) h -= (0.13f - t) * 1.4f; // cratère
                    break;
                case LoomaRelief.Mesa:
                    h = (1f - Smooth(0.62f, 0.92f, t)) * (1f + n * 0.05f);
                    break;
                case LoomaRelief.Islets:
                    h = Mathf.Pow(1f - t, 0.9f) * (1f + n * 0.3f);
                    break;
                default: // Green
                    h = Mathf.Pow(1f - t, 1.05f) * (0.75f + 0.25f * (1f - t)) * (1f + n * 0.25f + (ridge - 0.5f) * 0.25f * (1f - t));
                    break;
            }
            return Mathf.Max(0f, h) * p.h;
        }

        /// <summary>Relief ajouté au sol en (x, z) : le plus haut des sommets (les vallées restent entre eux).</summary>
        public static float Relief(List<Peak> peaks, float x, float z, out float peakH)
        {
            float best = 0f; peakH = 1f;
            for (int i = 0; i < peaks.Count; i++)
            {
                float h = PeakHeight(peaks[i], x, z);
                if (h > best) { best = h; peakH = peaks[i].h; }
            }
            return best;
        }

        /// <summary>
        /// Construit la chaîne de montagnes en champ de hauteurs au-dessus du sol du niveau, sur tout le socle :
        /// seules les mailles où le relief dépasse sont gardées. Au bord du socle, une paroi en coupe (strates de roche)
        /// descend jusqu'au sol, comme une tranche de diorama.
        /// </summary>
        /// <param name="ground">Hauteur du sol du niveau.</param>
        /// <param name="fade">0..1 : le relief s'efface (près de l'eau, du sentier, de la cascade).</param>
        public static void BuildRange(MeshBuilder b, List<Peak> peaks, LoomaLandStyle st, System.Func<float, float, float> ground,
                                      System.Func<float, float, float> fade, float half, float step)
        {
            int n = Mathf.CeilToInt(half * 2f / step) + 1;
            var hgt = new float[n, n];   // relief au-dessus du sol
            var top = new float[n, n];   // fraction de la hauteur du sommet
            var y = new float[n, n];
            for (int zi = 0; zi < n; zi++)
                for (int xi = 0; xi < n; xi++)
                {
                    float x = -half + xi * step, z = -half + zi * step;
                    float r = Relief(peaks, x, z, out float ph);
                    if (r > 0f) r *= fade(x, z);
                    hgt[xi, zi] = r;
                    top[xi, zi] = r / Mathf.Max(0.1f, ph);
                    y[xi, zi] = ground(x, z) + r - 0.08f; // juste sous le sol là où le relief est nul
                }

            int[,] idx = new int[n, n];
            for (int zi = 0; zi < n; zi++) for (int xi = 0; xi < n; xi++) idx[xi, zi] = -1;
            int V(int xi, int zi)
            {
                if (idx[xi, zi] >= 0) return idx[xi, zi];
                float x = -half + xi * step, z = -half + zi * step;
                int xl = Mathf.Max(0, xi - 1), xr = Mathf.Min(n - 1, xi + 1), zd = Mathf.Max(0, zi - 1), zu = Mathf.Min(n - 1, zi + 1);
                var nrm = new Vector3(y[xl, zi] - y[xr, zi], (xr - xl) * step, y[xi, zd] - y[xi, zu]).normalized;
                Color col = RangeColor(st, x, z, y[xi, zi], hgt[xi, zi], top[xi, zi], nrm);
                return idx[xi, zi] = b.AddVertex(new Vector3(x, y[xi, zi], z), nrm, col);
            }
            for (int zi = 0; zi < n - 1; zi++)
                for (int xi = 0; xi < n - 1; xi++)
                {
                    if (hgt[xi, zi] <= 0.02f && hgt[xi + 1, zi] <= 0.02f && hgt[xi, zi + 1] <= 0.02f && hgt[xi + 1, zi + 1] <= 0.02f) continue;
                    int i0 = V(xi, zi), i1 = V(xi + 1, zi), i2 = V(xi, zi + 1), i3 = V(xi + 1, zi + 1);
                    b.AddTriangle(i0, i2, i1); // même sens que le terrain (face visible vers le haut)
                    b.AddTriangle(i1, i2, i3);
                }

            // Parois en coupe sur les quatre bords du socle, là où la montagne dépasse du sol.
            for (int side = 0; side < 4; side++)
            {
                for (int k = 0; k < n - 1; k++)
                {
                    int ax, az, bx, bz;
                    switch (side)
                    {
                        case 0: ax = k; az = n - 1; bx = k + 1; bz = n - 1; break; // fond (z = +half)
                        case 1: ax = n - 1; az = k; bx = n - 1; bz = k + 1; break; // droite (x = +half)
                        case 2: ax = k; az = 0; bx = k + 1; bz = 0; break;         // avant
                        default: ax = 0; az = k; bx = 0; bz = k + 1; break;        // gauche
                    }
                    float ha = hgt[ax, az], hb = hgt[bx, bz];
                    if (ha <= 0.02f && hb <= 0.02f) continue;
                    var pa = new Vector3(-half + ax * step, y[ax, az], -half + az * step);
                    var pb = new Vector3(-half + bx * step, y[bx, bz], -half + bz * step);
                    float ga = ground(pa.x, pa.z) - 0.02f, gb = ground(pb.x, pb.z) - 0.02f;
                    Vector3 outward = side == 0 ? Vector3.forward : side == 1 ? Vector3.right : side == 2 ? Vector3.back : Vector3.left;
                    // bandes de strates : 3 hauteurs par paroi
                    const int bands = 4;
                    for (int s = 0; s < bands; s++)
                    {
                        float f0 = s / (float)bands, f1 = (s + 1) / (float)bands;
                        var a0 = new Vector3(pa.x, Mathf.Lerp(ga, pa.y, f0), pa.z); var a1 = new Vector3(pa.x, Mathf.Lerp(ga, pa.y, f1), pa.z);
                        var b0 = new Vector3(pb.x, Mathf.Lerp(gb, pb.y, f0), pb.z); var b1 = new Vector3(pb.x, Mathf.Lerp(gb, pb.y, f1), pb.z);
                        Color col = Strata(st, (a0.y + a1.y) * 0.5f, s == bands - 1);
                        Quad(b, a0, b0, b1, a1, col, outward);
                    }
                }
            }
        }

        static Color Strata(LoomaLandStyle st, float y, bool topBand)
        {
            float band = Mathf.PerlinNoise(y * 1.7f, 0.3f);
            Color c = Color.Lerp(st.rockDark, st.rock, 0.35f + band * 0.6f);
            if (topBand) c = Color.Lerp(c, st.rock, 0.3f);
            c.a = 0f;
            return c;
        }

        static Color RangeColor(LoomaLandStyle st, float x, float z, float y, float rel, float frac, Vector3 nrm)
        {
            float slope = 1f - nrm.y;                         // 0 = plat, 1 = vertical
            float v = Mathf.PerlinNoise(x * 0.7f + 3.1f, z * 0.7f + 8.2f);
            float v2 = Mathf.PerlinNoise(x * 2.3f, z * 2.3f);
            Color c;
            // pied : herbe du pied, puis forêt, puis roche selon la pente et la hauteur
            float forest = (1f - Smooth(st.treeLine - 0.1f, st.treeLine + 0.08f, frac + (v - 0.5f) * 0.2f)) * (1f - Smooth(0.45f, 0.75f, slope));
            float foot = 1f - Smooth(0.04f, 0.18f, frac);
            c = Color.Lerp(st.rock, st.rockDark, Smooth(0.35f, 0.9f, slope) * 0.7f + (v2 - 0.5f) * 0.3f);
            if (st.relief == LoomaRelief.Mesa) c = Strata(st, y, false);
            c = Color.Lerp(c, Color.Lerp(st.forest, st.forest * 1.25f, v2), forest);
            c = Color.Lerp(c, st.foot, foot * 0.8f);
            // sommets plats verts (karst, mesa, aiguilles) ; collines entièrement couvertes
            if (st.relief == LoomaRelief.Karst || st.relief == LoomaRelief.Spires || st.relief == LoomaRelief.Mesa)
                c = Color.Lerp(c, Color.Lerp(st.top, st.forest, v2 * 0.5f), (1f - Smooth(0.4f, 0.65f, slope)) * Smooth(0.55f, 0.75f, frac));
            if (st.relief == LoomaRelief.Karst) // pitons couverts de jungle : la roche ne paraît que par endroits
                c = Color.Lerp(c, Color.Lerp(st.forest, st.top, v), Smooth(0.35f, 0.65f, Mathf.PerlinNoise(x * 1.1f + 5f, y * 0.9f + z * 0.4f)) * 0.85f);
            if (st.relief == LoomaRelief.Hills || st.relief == LoomaRelief.Golden || st.relief == LoomaRelief.Lowland)
            {
                Color green = Color.Lerp(st.top, st.foot, v);
                green = Color.Lerp(green, st.forest, Smooth(0.55f, 0.75f, v2) * 0.8f); // bosquets (cerisiers roses à Dimerss)
                c = Color.Lerp(c, green, 1f - Smooth(0.55f, 0.85f, slope));
            }
            // neige : au-dessus de la limite, moins sur les pentes raides
            float snow = Smooth(st.snowLine - 0.04f, st.snowLine + 0.08f, frac + (v - 0.5f) * 0.18f) * (1f - Smooth(0.72f, 0.95f, slope) * 0.85f);
            snow *= Smooth(4.2f, 5.6f, rel); // les collines n'ont pas de neige, seulement les vrais sommets
            c = Color.Lerp(c, Color.Lerp(st.snow, st.snow * 0.86f, v2 * 0.5f), snow);
            c.a = 0f;
            return c;
        }

        /// <summary>Emplacements pour une petite forêt sur les pentes (conifères ou feuillus) : (position, hauteur de l'arbre).</summary>
        public static void AddSlopeForest(MeshBuilder b, List<Peak> peaks, LoomaLandStyle st, System.Func<float, float, float> ground,
                                          System.Func<float, float, float> fade, float half, int count, System.Random rng)
        {
            if (st.relief == LoomaRelief.Islets || st.relief == LoomaRelief.Mesa) count /= 2;
            int placed = 0;
            for (int i = 0; i < count * 8 && placed < count; i++)
            {
                float x = -half + 0.4f + (float)rng.NextDouble() * (half * 2f - 0.8f);
                float z = -half + 0.4f + (float)rng.NextDouble() * (half * 2f - 0.8f);
                float r = Relief(peaks, x, z, out float ph) * fade(x, z);
                if (r < 0.35f) continue;
                float frac = r / ph;
                if (frac > st.treeLine + 0.05f) continue;
                // pente : on évite les parois
                float e = 0.25f;
                float hx = Relief(peaks, x + e, z, out _) - Relief(peaks, x - e, z, out _);
                float hz = Relief(peaks, x, z + e, out _) - Relief(peaks, x, z - e, out _);
                if (new Vector2(hx, hz).magnitude / (2f * e) > 1.4f) continue;
                var p = new Vector3(x, ground(x, z) + r - 0.12f, z);
                float th = 0.55f + (float)rng.NextDouble() * 0.5f;
                Color leaf = Color.Lerp(st.forest, st.forest * 1.3f, (float)rng.NextDouble()); leaf.a = 0f;
                if (st.conifers) Cone(b, p, 0.22f * th, th * 1.2f, 7, leaf, leaf * 0.8f);
                else Bush(b, p + Vector3.up * th * 0.45f, th * 0.42f, leaf);
                placed++;
            }
        }

        // ------------------------------------------------------------------ Primitives (faces orientées vers l'extérieur)

        /// <summary>Triangle à face plate ; l'ordre des sommets est corrigé pour que la face visible regarde <paramref name="outward"/>.</summary>
        public static void Tri(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Color col, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(n, outward) < 0f) { var t = p1; p1 = p2; p2 = t; n = -n; }
            n.Normalize();
            col.a = 0f;
            int a = b.AddVertex(p0, n, col), c = b.AddVertex(p1, n, col), d = b.AddVertex(p2, n, col);
            b.AddTriangle(a, c, d);
        }

        public static void Quad(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Color col, Vector3 outward)
        {
            Tri(b, p0, p1, p2, col, outward);
            Tri(b, p0, p2, p3, col, outward);
        }

        /// <summary>Pavé (centre au sol, tourné de yaw), le dessus en couleur claire, les côtés en couleur d'ombre alternée.</summary>
        public static void Box(MeshBuilder b, Vector3 baseC, Vector3 size, Quaternion q, Color light, Color shade)
        {
            Vector3 X = q * Vector3.right * (size.x * 0.5f), Z = q * Vector3.forward * (size.z * 0.5f), Y = Vector3.up * size.y;
            Vector3 c = baseC + Y * 0.5f;
            Vector3[] p =
            {
                baseC - X - Z, baseC + X - Z, baseC + X + Z, baseC - X + Z,
                baseC - X - Z + Y, baseC + X - Z + Y, baseC + X + Z + Y, baseC - X + Z + Y,
            };
            Quad(b, p[4], p[5], p[6], p[7], light, Vector3.up);
            Quad(b, p[0], p[1], p[5], p[4], light, p[0] + p[1] - 2f * c);          // avant (-z local)
            Quad(b, p[1], p[2], p[6], p[5], shade, p[1] + p[2] - 2f * c);          // droite
            Quad(b, p[2], p[3], p[7], p[6], shade, p[2] + p[3] - 2f * c);          // arrière
            Quad(b, p[3], p[0], p[4], p[7], light * 0.94f, p[3] + p[0] - 2f * c);  // gauche
        }

        /// <summary>Toit à deux pans, faîtage le long de l'axe x local, avec débord.</summary>
        public static void Gable(MeshBuilder b, Vector3 baseC, float w, float d, float rh, Quaternion q, Color roof, Color roofShade, Color gable)
        {
            Vector3 X = q * Vector3.right * (w * 0.5f), Z = q * Vector3.forward * (d * 0.5f), Y = Vector3.up * rh;
            Vector3 l0 = baseC - X - Z, r0 = baseC + X - Z, l1 = baseC - X + Z, r1 = baseC + X + Z, lt = baseC - X + Y, rt = baseC + X + Y;
            Quad(b, l0, r0, rt, lt, roof, -Z + Y * 0.5f);
            Quad(b, r1, l1, lt, rt, roofShade, Z + Y * 0.5f);
            Tri(b, l1, l0, lt, gable, -X);
            Tri(b, r0, r1, rt, gable * 0.9f, X);
            // dessous du débord
            Quad(b, l0, r0, r1, l1, roofShade * 0.7f, Vector3.down);
        }

        /// <summary>Toit en croupe (quatre pans) ; ridge = longueur relative du faîtage (0 = pyramide). flare relève les coins (style pagode).</summary>
        public static void Hip(MeshBuilder b, Vector3 baseC, float w, float d, float rh, float ridge, Quaternion q, Color roof, Color roofShade, float flare = 0f)
        {
            Vector3 X = q * Vector3.right * (w * 0.5f), Z = q * Vector3.forward * (d * 0.5f), Y = Vector3.up * rh, F = Vector3.up * flare;
            Vector3 c0 = baseC - X - Z + F, c1 = baseC + X - Z + F, c2 = baseC + X + Z + F, c3 = baseC - X + Z + F;
            Vector3 rx = q * Vector3.right * (w * 0.5f * ridge);
            Vector3 ta = baseC + Y - rx, tb = baseC + Y + rx;
            Vector3 mid = baseC + Y * 0.3f;
            Quad(b, c0, c1, tb, ta, roof, (c0 + c1) * 0.5f - mid + Vector3.up * 0.2f);      // avant
            Quad(b, c2, c3, ta, tb, roofShade, (c2 + c3) * 0.5f - mid + Vector3.up * 0.2f); // arrière
            Tri(b, c1, c2, tb, roofShade * 0.95f, (c1 + c2) * 0.5f - mid + Vector3.up * 0.2f);
            Tri(b, c3, c0, ta, roof * 0.95f, (c3 + c0) * 0.5f - mid + Vector3.up * 0.2f);
            Quad(b, c0, c1, c2, c3, roofShade * 0.6f, Vector3.down);
        }

        /// <summary>Cône (toit pointu, conifère, cheminée de volcan miniature).</summary>
        public static void Cone(MeshBuilder b, Vector3 baseC, float r, float h, int seg, Color side, Color under)
        {
            Vector3 apex = baseC + Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = baseC + d0 * r, p1 = baseC + d1 * r;
                float shade = 0.85f + 0.15f * Mathf.Cos(a0 - 0.8f);
                Tri(b, p0, p1, apex, side * shade, (d0 + d1) + Vector3.up * (r / Mathf.Max(h, 0.01f)));
                Tri(b, p0, p1, baseC, under, Vector3.down);
            }
        }

        /// <summary>Cylindre (tour, colonne, pilotis, mur rond), fermé en haut.</summary>
        public static void Cylinder(MeshBuilder b, Vector3 baseC, float r, float h, int seg, Color side, Color topCol)
        {
            Vector3 up = Vector3.up * h;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 p0 = baseC + d0 * r, p1 = baseC + d1 * r;
                float shade = 0.82f + 0.18f * Mathf.Cos(a0 - 0.8f);
                Quad(b, p0, p1, p1 + up, p0 + up, side * shade, d0 + d1);
                Tri(b, p0 + up, p1 + up, baseC + up, topCol, Vector3.up);
            }
        }

        /// <summary>Coupole (demi-sphère à facettes).</summary>
        public static void Dome(MeshBuilder b, Vector3 baseC, float r, float hScale, Color col)
        {
            const int seg = 12, rings = 4;
            for (int j = 0; j < rings; j++)
            {
                float t0 = j / (float)rings * Mathf.PI * 0.5f, t1 = (j + 1) / (float)rings * Mathf.PI * 0.5f;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                    Vector3 P(float a, float t) => baseC + new Vector3(Mathf.Cos(a) * Mathf.Cos(t) * r, Mathf.Sin(t) * r * hScale, Mathf.Sin(a) * Mathf.Cos(t) * r);
                    Vector3 p00 = P(a0, t0), p10 = P(a1, t0), p11 = P(a1, t1), p01 = P(a0, t1);
                    Vector3 o = (p00 + p11) * 0.5f - baseC;
                    float shade = 0.85f + 0.15f * Mathf.Cos(a0 - 0.8f);
                    if (j == rings - 1) Tri(b, p00, p10, p11, col * shade, o);
                    else Quad(b, p00, p10, p11, p01, col * shade, o);
                }
            }
        }

        /// <summary>Petite boule de feuillage à facettes (arbre de pente, buisson du village).</summary>
        public static void Bush(MeshBuilder b, Vector3 c, float r, Color col)
        {
            var m = Matrix4x4.TRS(c, Quaternion.Euler(0f, c.x * 37f % 360f, 0f), new Vector3(r, r * 0.9f, r));
            Color dark = col * 0.72f; dark.a = 0f; col.a = 0f;
            b.AddBlob(m, 0, 0.15f, 1.5f, (int)(c.x * 10f + c.z * 7f), true, (dir, nrm) => Color.Lerp(dark, col, nrm.y * 0.5f + 0.5f));
        }

        // ------------------------------------------------------------------ Bâtiments

        /// <summary>Fenêtres et porte sur la façade avant (-z local) d'un volume.</summary>
        static void Openings(MeshBuilder b, Vector3 baseC, float w, float d, float h, Quaternion q, LoomaLandStyle st, bool door, int windows)
        {
            Vector3 fwd = q * Vector3.back, right = q * Vector3.right;
            Vector3 face = baseC + fwd * (d * 0.5f + 0.012f);
            if (door) Box(b, face + Vector3.down * 0.0f, new Vector3(w * 0.2f, h * 0.55f, 0.02f), q, st.trim, st.trim);
            for (int i = 0; i < windows; i++)
            {
                float u = windows == 1 ? (door ? 0.3f : 0f) : Mathf.Lerp(-0.32f, 0.32f, i / (float)(windows - 1));
                if (door && Mathf.Abs(u) < 0.12f) continue;
                Vector3 wp = face + right * (u * w) + Vector3.up * (h * 0.48f);
                Box(b, wp, new Vector3(w * 0.13f, h * 0.24f, 0.02f), q, st.window, st.window);
            }
            // fenêtres sur le côté droit aussi
            Vector3 sideFace = baseC + right * (w * 0.5f + 0.012f) + Vector3.up * (h * 0.48f);
            Box(b, sideFace, new Vector3(0.02f, h * 0.24f, d * 0.16f), q, st.window, st.window);
        }

        /// <summary>
        /// Une maison du village. size ≈ largeur de la façade (mètres). Variante 0..n pour varier les formes.
        /// La façade principale regarde -z local (yaw tourne le tout).
        /// </summary>
        public static void House(MeshBuilder b, Vector3 p, float yaw, float size, LoomaLandStyle st, int variant, System.Random rng)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float w = size, d = size * (0.72f + 0.12f * (variant % 3)), h = size * (0.68f + 0.1f * (variant % 2));
            switch (st.town)
            {
                case LoomaTown.Chinese:
                {
                    // maison de village chinois : soubassement de pierre, bas de mur en brique grise, murs chaulés (ou terre
                    // ocre au Guangxi), colonnes et porte rouges, fenêtres à croisillons, toit de tuiles sombres aux coins relevés,
                    // épis de faîtage ; parfois un étage en retrait avec galerie, toujours deux lanternes à la porte.
                    Color red = C(0.72f, 0.18f, 0.14f), brick = C(0.50f, 0.50f, 0.52f), tile = st.roof, tileS = st.roofShade;
                    Box(b, p, new Vector3(w * 1.08f, h * 0.1f, d * 1.08f), q, C(0.62f, 0.60f, 0.56f), C(0.48f, 0.46f, 0.44f));
                    Vector3 f0 = p + Vector3.up * h * 0.1f;
                    Box(b, f0, new Vector3(w, h * 0.22f, d), q, brick, brick * 0.85f);
                    Box(b, f0 + Vector3.up * h * 0.22f, new Vector3(w, h * 0.5f, d), q, st.wall, st.wallShade);
                    for (int i = 0; i < 4; i++) // colonnes rouges aux angles, devant
                    {
                        Vector3 o = q * new Vector3((i % 2 == 0 ? -0.52f : 0.52f) * w, 0f, (i < 2 ? -0.56f : 0.5f) * d);
                        Box(b, f0 + o, new Vector3(0.06f * size, h * 0.72f, 0.06f * size), q, red, red * 0.8f);
                    }
                    Vector3 fwd = q * Vector3.back, right = q * Vector3.right;
                    Vector3 face = f0 + fwd * (d * 0.5f + 0.012f);
                    Box(b, face, new Vector3(w * 0.24f, h * 0.5f, 0.025f), q, red, red);                       // porte
                    Box(b, face + Vector3.up * h * 0.5f, new Vector3(w * 0.3f, h * 0.05f, 0.03f), q, st.trim, st.trim); // linteau
                    for (int i = -1; i <= 1; i += 2)                                                             // fenêtres à croisillons
                    {
                        Vector3 wp = face + right * (i * w * 0.3f) + Vector3.up * h * 0.32f;
                        Box(b, wp, new Vector3(w * 0.18f, h * 0.2f, 0.02f), q, st.window, st.window);
                        Box(b, wp + fwd * 0.012f, new Vector3(w * 0.19f, h * 0.018f, 0.01f), q, red, red);
                        Box(b, wp + fwd * 0.012f, new Vector3(h * 0.018f, h * 0.21f, 0.01f), q, red, red);
                    }
                    float roofY = h * 0.82f;
                    Hip(b, p + Vector3.up * roofY, w * 1.42f, d * 1.48f, h * 0.42f, 0.55f, q, tile, tileS, h * 0.1f);
                    // épis de faîtage relevés et faîtière claire
                    Vector3 ridgeC = p + Vector3.up * (roofY + h * 0.42f);
                    Box(b, ridgeC, new Vector3(w * 0.8f, 0.04f * size, 0.06f * size), q, tileS * 1.4f, tileS);
                    for (int i = -1; i <= 1; i += 2)
                        Cone(b, ridgeC + right * (i * w * 0.4f), 0.05f * size, 0.16f * size, 5, tileS * 1.4f, tileS);
                    if (variant % 3 == 1) // étage en retrait avec balustrade
                    {
                        Vector3 up2 = p + Vector3.up * (roofY + h * 0.18f);
                        Box(b, up2, new Vector3(w * 0.6f, h * 0.45f, d * 0.6f), q, st.wall, st.wallShade);
                        Box(b, up2 + fwd * (d * 0.3f + 0.012f) + Vector3.up * h * 0.12f, new Vector3(w * 0.36f, h * 0.18f, 0.02f), q, st.window, st.window);
                        Hip(b, up2 + Vector3.up * h * 0.45f, w * 0.95f, d * 0.98f, h * 0.36f, 0.4f, q, tile, tileS, h * 0.08f);
                    }
                    // lanternes rouges suspendues de chaque côté de la porte
                    for (int i = -1; i <= 1; i += 2)
                        Bush(b, face + fwd * 0.12f + right * (i * w * 0.22f) + Vector3.up * h * 0.6f, 0.06f * size, st.lantern);
                    break;
                }
                case LoomaTown.Pagoda:
                {
                    // maison de thé : murs blancs sur soubassement rouge, large toit en croupe sombre aux coins relevés
                    Box(b, p, new Vector3(w * 1.06f, h * 0.18f, d * 1.06f), q, st.wallShade, st.wallShade * 0.85f);
                    Box(b, p + Vector3.up * h * 0.18f, new Vector3(w, h * 0.62f, d), q, st.wall, st.wall * 0.86f);
                    Openings(b, p + Vector3.up * h * 0.18f, w, d, h * 0.62f, q, st, true, 2);
                    Hip(b, p + Vector3.up * h * 0.8f, w * 1.45f, d * 1.5f, h * 0.55f, 0.45f, q, st.roof, st.roofShade, h * 0.08f);
                    break;
                }
                case LoomaTown.Stilts:
                {
                    // case sur pilotis, plancher, toit de palmes en croupe très pentu
                    float lift = h * 0.55f;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 o = q * new Vector3((i % 2 == 0 ? -0.42f : 0.42f) * w, 0f, (i < 2 ? -0.42f : 0.42f) * d);
                        Cylinder(b, p + o - Vector3.up * 0.3f, 0.05f * size, lift + 0.3f, 5, st.trim, st.trim);
                    }
                    Box(b, p + Vector3.up * lift, new Vector3(w * 1.1f, 0.06f * size, d * 1.15f), q, st.trim * 1.2f, st.trim);
                    Box(b, p + Vector3.up * (lift + 0.06f * size), new Vector3(w * 0.86f, h * 0.55f, d * 0.8f), q, st.wall, st.wallShade);
                    Openings(b, p + Vector3.up * (lift + 0.06f * size), w * 0.86f, d * 0.8f, h * 0.55f, q, st, true, 1);
                    Hip(b, p + Vector3.up * (lift + 0.06f * size + h * 0.55f), w * 1.3f, d * 1.25f, h * 0.85f, 0.25f, q, st.roof, st.roofShade);
                    // échelle
                    Vector3 front = p + q * new Vector3(0f, 0f, -d * 0.75f);
                    Quad(b, front, front + q * new Vector3(0.12f * size, 0f, 0f), p + q * new Vector3(0.12f * size, lift, -d * 0.55f), p + q * new Vector3(0f, lift, -d * 0.55f), st.trim, q * Vector3.back + Vector3.up);
                    break;
                }
                case LoomaTown.Seaside:
                {
                    // cubes blancs à toit plat, parfois un étage décalé, une coupole bleue ou une terrasse
                    Box(b, p, new Vector3(w, h, d), q, st.wall, st.wallShade);
                    Openings(b, p, w, d, h, q, st, true, 2);
                    Box(b, p + Vector3.up * h, new Vector3(w * 1.04f, 0.05f * size, d * 1.04f), q, st.wall * 1.02f, st.wallShade);
                    if (variant % 3 == 0) Dome(b, p + Vector3.up * (h + 0.05f * size) + q * new Vector3(w * 0.15f, 0f, 0f), w * 0.3f, 1f, st.roof);
                    else if (variant % 3 == 1)
                    {
                        Vector3 up2 = p + Vector3.up * (h + 0.05f * size) + q * new Vector3(-w * 0.2f, 0f, d * 0.12f);
                        Box(b, up2, new Vector3(w * 0.55f, h * 0.7f, d * 0.6f), q, st.wall, st.wallShade);
                        Openings(b, up2, w * 0.55f, d * 0.6f, h * 0.7f, q, st, false, 1);
                    }
                    break;
                }
                case LoomaTown.Chalet:
                {
                    // chalet de bois sur socle de pierre, toit très débordant couvert de neige
                    Box(b, p, new Vector3(w, h * 0.3f, d), q, C(0.62f, 0.62f, 0.64f), C(0.48f, 0.48f, 0.52f));
                    Box(b, p + Vector3.up * h * 0.3f, new Vector3(w, h * 0.6f, d), q, st.wall, st.wallShade);
                    Openings(b, p + Vector3.up * h * 0.3f, w, d, h * 0.6f, q, st, true, 2);
                    // faîtage dans l'axe de la profondeur : le pignon regarde l'avant
                    var qg = q * Quaternion.Euler(0f, 90f, 0f);
                    Gable(b, p + Vector3.up * h * 0.9f, d * 1.3f, w * 1.35f, h * 0.5f, qg, st.roof, st.roof * 0.9f, st.wall);
                    // balcon
                    Box(b, p + Vector3.up * h * 0.55f + q * new Vector3(0f, 0f, -d * 0.56f), new Vector3(w * 0.9f, 0.05f, 0.12f * size), q, st.trim, st.wallShade);
                    break;
                }
                case LoomaTown.Thatch:
                {
                    // chaumière : murs chaulés, colombages, toit de chaume épais et arrondi
                    Box(b, p, new Vector3(w, h * 0.75f, d), q, st.wall, st.wallShade);
                    Openings(b, p, w, d, h * 0.75f, q, st, true, 2);
                    Box(b, p + Vector3.up * h * 0.36f + q * new Vector3(0f, 0f, -d * 0.5f - 0.01f), new Vector3(w * 1.0f, 0.04f, 0.02f), q, st.trim, st.trim);
                    Hip(b, p + Vector3.up * h * 0.75f, w * 1.22f, d * 1.3f, h * 0.75f, 0.5f, q, st.roof, st.roofShade);
                    break;
                }
                case LoomaTown.Ancient:
                {
                    // maison de pierre à toit plat et corniche, porte en arc ; certaines ont une petite coupole de cuivre
                    Box(b, p, new Vector3(w, h, d), q, st.wall, st.wallShade);
                    Openings(b, p, w, d, h, q, st, true, 2);
                    Box(b, p + Vector3.up * h, new Vector3(w * 1.1f, 0.07f * size, d * 1.1f), q, st.trim, st.trim * 0.9f);
                    if (variant % 2 == 0) Dome(b, p + Vector3.up * (h + 0.07f * size), Mathf.Min(w, d) * 0.32f, 0.9f, st.roof);
                    break;
                }
                case LoomaTown.Sky:
                {
                    // maison étroite et haute, toit pointu, souvent flanquée d'une tourelle
                    Box(b, p, new Vector3(w * 0.8f, h * 1.2f, d * 0.8f), q, st.wall, st.wallShade);
                    Openings(b, p, w * 0.8f, d * 0.8f, h * 1.2f, q, st, true, 1);
                    Hip(b, p + Vector3.up * h * 1.2f, w * 0.98f, d * 0.98f, h * 0.8f, 0f, q, st.roof, st.roofShade);
                    if (variant % 2 == 1)
                    {
                        Vector3 tp = p + q * new Vector3(w * 0.5f, 0f, -d * 0.3f);
                        Cylinder(b, tp, w * 0.18f, h * 1.6f, 8, st.wall, st.wall);
                        Cone(b, tp + Vector3.up * h * 1.6f, w * 0.24f, h * 0.7f, 8, st.roof, st.roofShade);
                    }
                    break;
                }
                case LoomaTown.Fisher:
                {
                    // cabane de pêcheur colorée, toit à deux pans, filets et caisse
                    Color wall = variant % 2 == 0 ? st.wall : st.wallShade;
                    Box(b, p, new Vector3(w, h * 0.7f, d), q, wall, wall * 0.85f);
                    Openings(b, p, w, d, h * 0.7f, q, st, true, 1);
                    Gable(b, p + Vector3.up * h * 0.7f, w * 1.15f, d * 1.2f, h * 0.45f, q, st.roof, st.roofShade, wall);
                    Box(b, p + q * new Vector3(w * 0.7f, 0f, -d * 0.2f), Vector3.one * 0.18f * size, q, st.trim, st.trim * 0.8f);
                    break;
                }
                default: // Stone (Stony) et Lantern (Moonlit Lake) : maison de pierre ou de crépi, toit à deux pans, cheminée
                {
                    Box(b, p, new Vector3(w, h, d), q, st.wall, st.wallShade);
                    Openings(b, p, w, d, h, q, st, true, 2);
                    Color roof = variant % 3 == 2 && st.town == LoomaTown.Stone ? C(0.42f, 0.44f, 0.50f) : st.roof; // quelques toits d'ardoise
                    Color roofS = variant % 3 == 2 && st.town == LoomaTown.Stone ? C(0.32f, 0.34f, 0.40f) : st.roofShade;
                    Gable(b, p + Vector3.up * h, w * 1.16f, d * 1.24f, h * 0.62f, q, roof, roofS, st.wall);
                    Box(b, p + Vector3.up * h * 1.1f + q * new Vector3(w * 0.28f, 0f, d * 0.2f), new Vector3(0.1f * size, h * 0.55f, 0.1f * size), q, st.wallShade * 0.85f, st.wallShade * 0.7f);
                    if (st.town == LoomaTown.Lantern) // lanterne allumée devant la porte
                    {
                        Vector3 lp = p + q * new Vector3(w * 0.32f, 0f, -d * 0.75f);
                        Cylinder(b, lp, 0.025f * size, h * 0.75f, 5, st.trim, st.trim);
                        Box(b, lp + Vector3.up * h * 0.75f, Vector3.one * 0.1f * size, q, st.window, st.window);
                    }
                    break;
                }
            }
        }

        /// <summary>Bâtiment repère du village : clocher, pagode, phare, temple, tour… (le plus haut de la ville).</summary>
        public static void Landmark(MeshBuilder b, Vector3 p, float yaw, float size, LoomaLandStyle st)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            switch (st.town)
            {
                case LoomaTown.Chinese:
                case LoomaTown.Pagoda:
                {
                    if (st.town == LoomaTown.Chinese) // portique paifang devant la pagode (entrée du village)
                    {
                        Color red = C(0.74f, 0.18f, 0.14f);
                        Vector3 gate = p + q * new Vector3(0f, 0f, -size * 1.25f), gr = q * Vector3.right;
                        for (int i = -1; i <= 1; i += 2)
                        {
                            Box(b, gate + gr * (i * size * 0.55f), new Vector3(0.09f * size, size * 1.15f, 0.09f * size), q, red, red * 0.8f);
                            Box(b, gate + gr * (i * size * 0.55f), new Vector3(0.18f * size, size * 0.1f, 0.18f * size), q, C(0.6f, 0.58f, 0.54f), C(0.48f, 0.46f, 0.44f));
                        }
                        Box(b, gate + Vector3.up * size * 0.92f, new Vector3(size * 1.35f, size * 0.08f, 0.08f * size), q, red, red * 0.8f);
                        Box(b, gate + Vector3.up * size * 0.78f, new Vector3(size * 0.5f, size * 0.16f, 0.04f * size), q, C(0.12f, 0.24f, 0.36f), C(0.12f, 0.24f, 0.36f)); // tablette
                        Hip(b, gate + Vector3.up * size * 1.0f, size * 1.55f, size * 0.32f, size * 0.2f, 0.7f, q, st.roof, st.roofShade, size * 0.06f);
                    }
                    // pagode à cinq étages, toits sombres aux coins relevés, flèche dorée
                    float y = 0f, w = size;
                    Box(b, p, new Vector3(w * 1.3f, size * 0.16f, w * 1.3f), q, C(0.70f, 0.66f, 0.60f), C(0.56f, 0.52f, 0.48f));
                    y += size * 0.16f;
                    for (int i = 0; i < 5; i++)
                    {
                        float fh = size * (i == 0 ? 0.5f : 0.36f);
                        Box(b, p + Vector3.up * y, new Vector3(w * 0.72f, fh, w * 0.72f), q, st.pagoda, st.pagoda * 0.85f);
                        y += fh;
                        Hip(b, p + Vector3.up * y, w * 1.25f, w * 1.25f, size * 0.22f, 0f, q, st.roof, st.roofShade, size * 0.06f);
                        y += size * 0.1f;
                        w *= 0.84f;
                    }
                    Cylinder(b, p + Vector3.up * (y + size * 0.05f), size * 0.03f, size * 0.55f, 6, C(0.86f, 0.70f, 0.30f), C(0.86f, 0.70f, 0.30f));
                    break;
                }
                case LoomaTown.Seaside:
                case LoomaTown.Fisher:
                {
                    // phare rayé blanc et rouge
                    float h = size * 2.6f;
                    Color red = C(0.80f, 0.24f, 0.20f), white = C(0.97f, 0.96f, 0.93f);
                    for (int i = 0; i < 5; i++)
                    {
                        float y0 = h * i / 5f, r0 = Mathf.Lerp(size * 0.34f, size * 0.24f, i / 5f);
                        Cylinder(b, p + Vector3.up * y0, r0, h / 5f + 0.01f, 12, i % 2 == 0 ? white : red, white);
                    }
                    Cylinder(b, p + Vector3.up * h, size * 0.2f, size * 0.28f, 10, C(1f, 0.92f, 0.62f), C(1f, 0.92f, 0.62f));
                    Cone(b, p + Vector3.up * (h + size * 0.28f), size * 0.27f, size * 0.32f, 10, red, red * 0.8f);
                    House(b, p + q * new Vector3(size * 0.75f, 0f, size * 0.2f), yaw, size * 0.7f, st, 1, null);
                    break;
                }
                case LoomaTown.Ancient:
                {
                    // temple : socle à degrés, colonnade circulaire, grande coupole de cuivre et lanternon
                    float r = size * 0.95f;
                    Cylinder(b, p, r * 1.25f, size * 0.12f, 16, st.trim, st.wall);
                    Cylinder(b, p + Vector3.up * size * 0.12f, r * 1.12f, size * 0.12f, 16, st.trim, st.wall);
                    Vector3 fl = p + Vector3.up * size * 0.24f;
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        Cylinder(b, fl + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, size * 0.07f, size * 1.0f, 6, st.wall, st.wall);
                    }
                    Cylinder(b, fl, r * 0.72f, size * 1.0f, 12, st.wallShade, st.wall);           // cella
                    Cylinder(b, fl + Vector3.up * size * 1.0f, r * 1.08f, size * 0.12f, 16, st.trim, st.wall); // entablement
                    Dome(b, fl + Vector3.up * size * 1.12f, r * 0.9f, 0.85f, st.roof);
                    Cylinder(b, fl + Vector3.up * size * (1.12f + 0.76f), size * 0.12f, size * 0.22f, 8, st.wall, st.wall);
                    Cone(b, fl + Vector3.up * size * (1.12f + 0.98f), size * 0.16f, size * 0.22f, 8, st.roof, st.roofShade);
                    break;
                }
                case LoomaTown.Stilts:
                {
                    // grande maison commune sur pilotis, toit de palmes très haut
                    House(b, p, yaw, size * 1.6f, st, 0, null);
                    break;
                }
                case LoomaTown.Thatch:
                {
                    // moulin à vent : tour ronde, toit conique, quatre ailes (fixes) tournées vers l'avant
                    float h = size * 1.7f;
                    Cylinder(b, p, size * 0.42f, h, 12, st.wall, st.wall);
                    Cone(b, p + Vector3.up * h, size * 0.5f, size * 0.55f, 12, st.roof, st.roofShade);
                    Vector3 hub = p + Vector3.up * (h * 0.92f) + q * Vector3.back * (size * 0.5f);
                    for (int i = 0; i < 4; i++)
                    {
                        var qa = q * Quaternion.Euler(0f, 0f, 20f + i * 90f);
                        Vector3 dir = qa * Vector3.up;
                        Vector3 side = qa * Vector3.right * (size * 0.12f);
                        Vector3 a0 = hub + dir * size * 0.12f, a1 = hub + dir * size * 1.15f;
                        Quad(b, a0, a1, a1 + side, a0 + side, C(0.96f, 0.93f, 0.86f), q * Vector3.back);
                        Quad(b, a0 - side * 0.15f, a1 - side * 0.15f, a1, a0, st.trim, q * Vector3.back);
                    }
                    break;
                }
                case LoomaTown.Chalet:
                {
                    // chapelle de montagne : nef, clocher à bulbe
                    Box(b, p, new Vector3(size * 0.9f, size * 0.8f, size * 1.4f), q, C(0.94f, 0.92f, 0.88f), C(0.80f, 0.78f, 0.74f));
                    Gable(b, p + Vector3.up * size * 0.8f, size * 1.05f, size * 1.55f, size * 0.5f, q * Quaternion.Euler(0f, 90f, 0f), st.roof, st.roof * 0.9f, C(0.94f, 0.92f, 0.88f));
                    Vector3 tp = p + q * new Vector3(0f, 0f, -size * 0.8f);
                    Box(b, tp, new Vector3(size * 0.45f, size * 1.9f, size * 0.45f), q, C(0.94f, 0.92f, 0.88f), C(0.80f, 0.78f, 0.74f));
                    Dome(b, tp + Vector3.up * size * 1.9f, size * 0.28f, 1.4f, C(0.36f, 0.28f, 0.22f));
                    Cone(b, tp + Vector3.up * size * 2.28f, size * 0.06f, size * 0.35f, 6, C(0.36f, 0.28f, 0.22f), C(0.36f, 0.28f, 0.22f));
                    break;
                }
                case LoomaTown.Sky:
                {
                    // tour de guet, toit bleu pointu, girouette dorée (assez basse pour tenir dans la vue portrait)
                    float h = size * 2.1f;
                    Cylinder(b, p, size * 0.4f, h, 12, st.wall, st.wall);
                    Cylinder(b, p + Vector3.up * h, size * 0.48f, size * 0.12f, 12, st.trim, st.trim);
                    Cone(b, p + Vector3.up * (h + size * 0.12f), size * 0.52f, size * 0.9f, 12, st.roof, st.roofShade);
                    Cylinder(b, p + Vector3.up * (h + size * 1.0f), size * 0.025f, size * 0.3f, 5, st.trim, st.trim);
                    break;
                }
                default: // Stone, Lantern : église au clocher pointu
                {
                    Box(b, p, new Vector3(size * 0.95f, size * 0.85f, size * 1.5f), q, st.wall, st.wallShade);
                    Gable(b, p + Vector3.up * size * 0.85f, size * 1.1f, size * 1.62f, size * 0.55f, q * Quaternion.Euler(0f, 90f, 0f), C(0.42f, 0.44f, 0.50f), C(0.32f, 0.34f, 0.40f), st.wall);
                    Vector3 tp = p + q * new Vector3(0f, 0f, -size * 0.85f);
                    Box(b, tp, new Vector3(size * 0.5f, size * 2.0f, size * 0.5f), q, st.wall, st.wallShade);
                    Box(b, tp + Vector3.up * size * 1.6f + q * Vector3.back * (size * 0.26f), new Vector3(size * 0.18f, size * 0.22f, 0.02f), q, st.window, st.window);
                    Hip(b, tp + Vector3.up * size * 2.0f, size * 0.56f, size * 0.56f, size * 0.9f, 0f, q, C(0.42f, 0.44f, 0.50f), C(0.32f, 0.34f, 0.40f));
                    if (st.town == LoomaTown.Lantern)
                        Box(b, tp + Vector3.up * size * 1.2f + q * Vector3.back * (size * 0.26f), new Vector3(size * 0.2f, size * 0.2f, 0.02f), q, st.window, st.window);
                    break;
                }
            }
        }

        /// <summary>Champ, verger ou terrasse de thé : parcelle légèrement surélevée avec des rangs.</summary>
        public static void Field(MeshBuilder b, Vector3 p, float w, float d, float yaw, Color a, Color c, bool rows, System.Func<float, float, float> ground)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 X = q * Vector3.right, Z = q * Vector3.forward;
            int nx = Mathf.Max(2, Mathf.RoundToInt(w / 0.5f)), nz = Mathf.Max(2, Mathf.RoundToInt(d / 0.5f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float u0 = -w * 0.5f + w * i / nx, u1 = -w * 0.5f + w * (i + 1) / nx;
                    float v0 = -d * 0.5f + d * j / nz, v1 = -d * 0.5f + d * (j + 1) / nz;
                    Vector3 G(float u, float v) { Vector3 o = p + X * u + Z * v; o.y = ground(o.x, o.z) + 0.04f; return o; }
                    Color col = (rows ? i % 2 == 0 : (i + j) % 2 == 0) ? a : c;
                    Quad(b, G(u0, v0), G(u1, v0), G(u1, v1), G(u0, v1), col, Vector3.up);
                }
            if (rows) // rangs en relief (vigne, thé, maïs)
                for (int i = 0; i < nx; i += 2)
                {
                    float u = -w * 0.5f + w * (i + 0.5f) / nx;
                    for (int j = 0; j < nz; j++)
                    {
                        float v = -d * 0.5f + d * (j + 0.5f) / nz;
                        Vector3 o = p + X * u + Z * v; o.y = ground(o.x, o.z) + 0.04f;
                        Bush(b, o + Vector3.up * 0.1f, 0.16f, a * 0.85f);
                    }
                }
        }

        // ------------------------------------------------------------------ Mobilier et vie du village

        /// <summary>Ruelle dallée qui suit le sol, de a à c (les tronçons dans l'eau sont sautés).</summary>
        public static void Path(MeshBuilder b, Vector3 a, Vector3 c, float width, Color col, System.Func<float, float, float> ground,
                                System.Func<float, float, bool> wet, int seed)
        {
            Vector3 dir = c - a; dir.y = 0f;
            float len = Mathf.Sqrt(dir.x * dir.x + dir.z * dir.z);
            if (len < 0.2f) return;
            dir = dir / len;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x) * (width * 0.5f);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.32f));
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n * len, t1 = (i + 1) / (float)n * len - 0.03f; // joints entre les dalles
                Vector3 p0 = a + dir * t0, p1 = a + dir * t1;
                if (wet(p0.x, p0.z) || wet(p1.x, p1.z)) continue;
                float jig = (Mathf.PerlinNoise(i * 0.7f + seed, seed * 0.3f) - 0.5f) * 0.1f;
                Vector3 G(Vector3 v) { v.y = ground(v.x, v.z) + 0.035f; return v; }
                float k = 0.88f + 0.24f * Mathf.PerlinNoise(i * 1.3f, seed * 0.7f);
                Quad(b, G(p0 - side * (1f + jig)), G(p0 + side * (1f - jig)), G(p1 + side), G(p1 - side), col * k, Vector3.up);
            }
        }

        /// <summary>Puits de pierre avec son petit toit de bois, sa poulie et son seau.</summary>
        public static void Well(MeshBuilder b, Vector3 p, float yaw, LoomaLandStyle st)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color stone = C(0.62f, 0.60f, 0.56f), wood = C(0.46f, 0.32f, 0.20f);
            Cylinder(b, p - Vector3.up * 0.05f, 0.26f, 0.36f, 12, stone, stone * 1.05f);
            Cylinder(b, p + Vector3.up * 0.3f, 0.2f, 0.02f, 12, C(0.10f, 0.26f, 0.30f), C(0.12f, 0.34f, 0.40f)); // eau sombre
            Vector3 r = q * Vector3.right;
            for (int i = -1; i <= 1; i += 2) Box(b, p + r * (i * 0.27f), new Vector3(0.05f, 0.78f, 0.05f), q, wood, wood * 0.8f);
            Box(b, p + Vector3.up * 0.62f, new Vector3(0.6f, 0.04f, 0.04f), q, wood, wood * 0.8f); // traverse
            Gable(b, p + Vector3.up * 0.78f, 0.72f, 0.5f, 0.2f, q, st.roof, st.roofShade, wood);
            Cylinder(b, p + Vector3.up * 0.4f, 0.05f, 0.08f, 6, wood, wood); // seau
        }

        /// <summary>Petit banc de bois (assise, pieds, dossier).</summary>
        public static void Bench(MeshBuilder b, Vector3 p, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color wood = C(0.58f, 0.40f, 0.24f), dark = C(0.40f, 0.27f, 0.16f);
            Box(b, p + Vector3.up * 0.16f, new Vector3(0.56f, 0.04f, 0.16f), q, wood, dark);
            Box(b, p + Vector3.up * 0.2f + q * new Vector3(0f, 0.1f, 0.07f), new Vector3(0.56f, 0.12f, 0.03f), q, wood, dark);
            for (int i = 0; i < 4; i++)
                Box(b, p + q * new Vector3((i % 2 == 0 ? -0.23f : 0.23f), 0f, (i < 2 ? -0.05f : 0.05f)), new Vector3(0.04f, 0.16f, 0.04f), q, dark, dark);
        }

        /// <summary>Poteau de ruelle avec sa lanterne (rouge en Chine, ambrée ailleurs).</summary>
        public static void LanternPost(MeshBuilder b, Vector3 p, LoomaLandStyle st)
        {
            Color wood = C(0.36f, 0.26f, 0.18f);
            Cylinder(b, p - Vector3.up * 0.05f, 0.025f, 0.95f, 5, wood, wood);
            Box(b, p + Vector3.up * 0.88f + Vector3.right * 0.08f, new Vector3(0.18f, 0.025f, 0.025f), Quaternion.identity, wood, wood);
            if (st.town == LoomaTown.Chinese) Bush(b, p + Vector3.up * 0.76f + Vector3.right * 0.15f, 0.07f, st.lantern);
            else Box(b, p + Vector3.up * 0.72f + Vector3.right * 0.15f, new Vector3(0.09f, 0.12f, 0.09f), Quaternion.identity, st.lantern, st.lantern * 0.85f);
        }

        /// <summary>Bosquet de bambous : tiges fines à nœuds, feuillage léger en haut.</summary>
        public static void Bamboo(MeshBuilder b, Vector3 p, System.Random rng)
        {
            int n = 5 + rng.Next(4);
            for (int i = 0; i < n; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = (float)rng.NextDouble() * 0.22f;
                Vector3 s = p + new Vector3(Mathf.Cos(a) * d, -0.05f, Mathf.Sin(a) * d);
                float h = 1.1f + (float)rng.NextDouble() * 0.9f;
                Color stem = C(0.44f + (float)rng.NextDouble() * 0.1f, 0.62f, 0.26f);
                for (int k = 0; k < 4; k++) Cylinder(b, s + Vector3.up * (h * k / 4f), 0.025f, h / 4f - 0.015f, 5, stem, stem * 1.1f);
                // bouquets de feuilles fines, de mi-hauteur au sommet (à la place des boules à facettes)
                Color leafA = C(0.26f, 0.50f, 0.18f), leafB = C(0.54f, 0.76f, 0.34f);
                for (int k = 0; k < 16; k++)
                {
                    float y = h * (0.52f + 0.5f * k / 15f), yaw = k * 2.4f + a;
                    Vector3 o = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    Blade2(b, s + Vector3.up * y, (o + Vector3.up * 0.7f).normalized, Vector3.down * 0.65f, 0.26f + (float)rng.NextDouble() * 0.14f, 0.055f, 3, leafA, leafB);
                }
            }
        }

        /// <summary>Feuille visible des deux côtés, pour les maillages dont le matériau cache l'envers.</summary>
        static void Blade2(MeshBuilder b, Vector3 p, Vector3 up, Vector3 bend, float length, float width, int seg, Color foot, Color tip)
        {
            int from = b.Triangles.Count;
            b.AddBlade(p, up, bend, length, width, seg, foot, tip, 0f, MeshBuilder.LeafProfile);
            for (int i = from, end = b.Triangles.Count; i < end; i += 3) b.AddTriangle(b.Triangles[i], b.Triangles[i + 2], b.Triangles[i + 1]);
        }

        // ------------------------------------------------------------------ Arbres propres à un univers (niveau et vue immersive)

        /// <summary>Sapin : étages de branches en étoile qui retombent, neige posée au cœur de chaque étage. w = demi-largeur en bas.</summary>
        public static void Spruce(MeshBuilder wood, MeshBuilder leaves, Vector3 p, float h, float w, bool snowy, System.Random rng)
        {
            float Rn(float a, float c) => Mathf.Lerp(a, c, (float)rng.NextDouble());
            Color bark = C(0.32f, 0.24f, 0.18f), deep = LoomaPalette.Vary(new Color(0.09f, 0.20f, 0.15f, 0f), 0.15f, rng), needle = LoomaPalette.Vary(new Color(0.17f, 0.33f, 0.24f, 0f), 0.18f, rng), snow = C(0.94f, 0.96f, 1f);
            deep.a = 0f; needle.a = 0.06f; snow.a = 0.03f;
            wood.AddTube(p - Vector3.up * 0.1f, p + Vector3.up * h * 0.9f, w * 0.12f, 0.01f, 5, bark, bark);
            const int tiers = 7, points = 9;
            for (int k = 0; k < tiers; k++)
            {
                float f = k / (float)tiers, rr = w * Mathf.Pow(1f - f, 0.85f) * Rn(0.92f, 1.08f), y = h * (0.14f + f * 0.74f), rise = h * 0.20f, turn = Rn(0f, 6.28f);
                int apex = leaves.AddVertex(p + Vector3.up * (y + rise), Vector3.up, k == tiers - 1 && snowy ? snow : deep);
                int start = leaves.VertexCount;
                for (int i = 0; i <= points * 2; i++)
                {
                    float a = turn + (i % (points * 2)) * Mathf.PI / points;
                    bool tip = i % 2 == 0;
                    var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float len = rr * (tip ? 1f + 0.12f * Mathf.Sin(i * 2.7f + k) : 0.66f);
                    Vector3 n = (o * 0.75f + Vector3.up * 0.65f).normalized;
                    leaves.AddVertex(p + o * len * 0.52f + Vector3.up * (y + rise * 0.40f), n, snowy ? Color.Lerp(snow, needle, tip ? 0f : 0.35f) : needle * 0.9f);
                    leaves.AddVertex(p + o * len + Vector3.up * (y - (tip ? rise * 0.28f : 0f)), n, tip ? needle : deep);
                }
                for (int i = 0; i < points * 2; i++)
                {
                    int m0 = start + i * 2, e0 = m0 + 1, m1 = m0 + 2, e1 = m0 + 3;
                    leaves.AddTriangle(apex, m1, m0);
                    leaves.AddTriangle(m0, m1, e0);
                    leaves.AddTriangle(m1, e1, e0);
                }
            }
        }

        /// <summary>Cocotier : tronc courbe évasé au pied, palmes arquées à folioles, noix de coco.</summary>
        public static void Palm(MeshBuilder wood, MeshBuilder leaves, Vector3 p, float h, Vector3 lean, System.Random rng)
        {
            float Rn(float a, float c) => Mathf.Lerp(a, c, (float)rng.NextDouble());
            Color trunk = C(0.44f, 0.36f, 0.27f), trunkL = C(0.58f, 0.49f, 0.37f), foot = new Color(0.13f, 0.32f, 0.12f, 0.05f), tip = new Color(0.42f, 0.62f, 0.22f, 0.35f);
            Vector3 prev = p - Vector3.up * 0.15f;
            float Thick(float f) => h * (0.017f + 0.022f * Mathf.Pow(1f - f, 5f));
            for (int k = 1; k <= 8; k++)
            {
                float f = k / 8f;
                Vector3 next = p + Vector3.up * h * f + lean * f * f;
                wood.AddTube(prev, next, Thick(f - 0.125f), Thick(f) * 0.92f, 7, trunk, trunkL);
                prev = next;
            }
            int fronds = 13;
            float turn = Rn(0f, 6.28f);
            for (int k = 0; k < fronds; k++)
            {
                float a = turn + k * 2.4f, lift = Mathf.Lerp(0.95f, 0.10f, k / (fronds - 1f)), len = h * Rn(0.36f, 0.44f) * Mathf.Lerp(0.8f, 1f, k / (fronds - 1f)); // les jeunes palmes se dressent au centre
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.up, o);
                Vector3 At(float t) => prev + (o * (t * (1f - 0.18f * t)) + Vector3.up * (lift * t - (0.45f + lift * 0.55f) * t * t)) * len;
                const int pairs = 9;
                for (int j = 0; j < pairs; j++)
                {
                    float t = 0.10f + 0.90f * j / pairs, reach = len * 0.30f * Mathf.Sin(Mathf.PI * (0.16f + 0.76f * t));
                    Vector3 c0 = At(t), c1 = At(t + 0.95f / pairs), along = (c1 - c0).normalized;
                    Color cIn = Color.Lerp(foot, tip, t * 0.6f), cOut = Color.Lerp(foot, tip, 0.35f + t * 0.65f);
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        Vector3 end = c0 + side * sg * reach + along * reach * 0.75f - Vector3.up * reach * 0.42f, n = (Vector3.up + side * sg * 0.45f + o * 0.2f).normalized;
                        int i0 = leaves.AddVertex(c0, n, cIn), i1 = leaves.AddVertex(c1, n, cIn), i2 = leaves.AddVertex(end, n, cOut);
                        if (sg > 0) leaves.AddTriangle(i0, i1, i2); else leaves.AddTriangle(i0, i2, i1);
                    }
                }
            }
            for (int k = 0; k < 4; k++)
                wood.AddBlob(Matrix4x4.TRS(prev + new Vector3(Mathf.Cos(k * 1.6f + turn), -0.9f, Mathf.Sin(k * 1.6f + turn)) * h * 0.028f, Quaternion.identity, Vector3.one * h * 0.024f), 1, 0f, 1f, k, false, (d, n) => C(0.36f, 0.26f, 0.14f));
        }

        /// <summary>Île flottante : dessus d'herbe bombé aux bords irréguliers, roche ravinée qui s'effile vers le bas.</summary>
        public static void FloatingIsland(MeshBuilder b, Vector3 c, float r, float depth, Color grass, Color rock, Color dark, System.Random rng)
        {
            const int seg = 28;
            float sx = (float)rng.NextDouble() * 50f + 100f, px = (float)rng.NextDouble() - 0.5f, pz = (float)rng.NextDouble() - 0.5f;
            // profil : rayon et hauteur, du centre de l'herbe à la pointe de roche
            var ring = new (float r, float y)[] { (0.50f, 0.13f), (0.86f, 0.07f), (1f, -0.02f), (0.97f, -0.10f), (0.84f, -0.28f), (0.62f, -0.50f), (0.38f, -0.72f), (0.18f, -0.90f) };
            Vector3 P(int j, int i)
            {
                float a = i % seg / (float)seg * Mathf.PI * 2f, cs = Mathf.Cos(a), sn = Mathf.Sin(a), t = Mathf.InverseLerp(2f, ring.Length, j);
                float edge = 0.80f + 0.40f * Mathf.PerlinNoise(cs * 1.6f + sx, sn * 1.6f + sx);
                float gully = j < 3 ? 1f : 1f + (Mathf.PerlinNoise(cs * 4.5f + sx * 2f, sn * 4.5f + j * 0.35f + sx) - 0.5f) * 0.55f;
                float k = r * ring[j].r * edge * gully;
                float drop = ring[j].y < 0f ? ring[j].y * depth * (0.85f + 0.3f * Mathf.PerlinNoise(cs * 3f + sx, sn * 3f + 7f)) : ring[j].y * r;
                return c + new Vector3(cs * k + px * r * 0.5f * t * t, drop, sn * k + pz * r * 0.5f * t * t);
            }
            int top = b.AddVertex(c + Vector3.up * r * 0.16f, Vector3.up, grass);
            int start = b.VertexCount, w = seg + 1;
            for (int j = 0; j < ring.Length; j++)
                for (int i = 0; i <= seg; i++)
                {
                    Vector3 p = P(j, i), du = P(j, (i + 1) % seg) - P(j, (i + seg - 1) % seg), dv = P(Mathf.Min(j + 1, ring.Length - 1), i) - P(Mathf.Max(j - 1, 0), i);
                    Vector3 n = Vector3.Cross(dv, du).normalized;
                    if (Vector3.Dot(n, j < 2 ? Vector3.up : p - c + Vector3.up * depth * 0.4f) < 0f) n = -n;
                    float strata = 0.86f + 0.28f * Mathf.PerlinNoise(i * 0.9f + sx, j * 1.7f);
                    Color col = j < 3 ? grass * (0.88f + 0.06f * (2 - j) + 0.1f * Mathf.PerlinNoise(i * 0.7f, j + sx)) : Color.Lerp(rock, dark, Mathf.InverseLerp(3f, ring.Length - 1f, j)) * strata;
                    col.a = 0f;
                    b.AddVertex(p, n, col);
                }
            for (int i = 0; i < seg; i++) b.AddTriangle(top, start + i + 1, start + i);
            for (int j = 0; j < ring.Length - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a0 = start + j * w + i, a1 = a0 + 1, b0 = a0 + w, b1 = b0 + 1;
                    b.AddTriangle(a0, a1, b0);
                    b.AddTriangle(a1, b1, b0);
                }
            int point = b.AddVertex(c + new Vector3(px * r * 0.5f, -depth, pz * r * 0.5f), Vector3.down, new Color(dark.r, dark.g, dark.b, 0f));
            int last = start + (ring.Length - 1) * w;
            for (int i = 0; i < seg; i++) b.AddTriangle(point, last + i, last + i + 1);
        }

        /// <summary>Pot de fleurs en terre cuite.</summary>
        public static void FlowerPot(MeshBuilder b, Vector3 p, Color flower)
        {
            Color pot = C(0.70f, 0.38f, 0.24f);
            Cylinder(b, p - Vector3.up * 0.02f, 0.08f, 0.14f, 8, pot, C(0.30f, 0.22f, 0.14f));
            Bush(b, p + Vector3.up * 0.2f, 0.09f, C(0.30f, 0.55f, 0.24f));
            Bush(b, p + Vector3.up * 0.26f, 0.05f, flower);
        }

        /// <summary>Poule (ou canard au bord de l'eau) : corps, tête, crête ou bec.</summary>
        public static void Hen(MeshBuilder b, Vector3 p, float yaw, bool duck, System.Random rng)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color body = duck ? C(0.96f, 0.96f, 0.94f) : (rng.Next(2) == 0 ? C(0.96f, 0.94f, 0.88f) : C(0.66f, 0.40f, 0.20f));
            Bush(b, p + Vector3.up * 0.09f, 0.08f, body);
            Vector3 head = p + q * new Vector3(0f, 0.17f, -0.07f);
            Bush(b, head, 0.045f, body);
            Box(b, head + q * new Vector3(0f, 0f, -0.05f), new Vector3(0.025f, 0.02f, 0.04f), q, C(0.96f, 0.66f, 0.16f), C(0.86f, 0.56f, 0.12f));
            if (!duck) Box(b, head + Vector3.up * 0.04f, new Vector3(0.012f, 0.035f, 0.04f), q, C(0.86f, 0.14f, 0.12f), C(0.86f, 0.14f, 0.12f));
        }

        /// <summary>Caisses empilées et botte de foin (marché du village).</summary>
        public static void Crates(MeshBuilder b, Vector3 p, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Color wood = C(0.66f, 0.48f, 0.28f), dark = C(0.50f, 0.36f, 0.20f), hay = C(0.88f, 0.74f, 0.36f);
            Box(b, p, new Vector3(0.24f, 0.2f, 0.24f), q, wood, dark);
            Box(b, p + q * new Vector3(0.27f, 0f, 0.02f), new Vector3(0.22f, 0.18f, 0.22f), q, wood, dark);
            Box(b, p + Vector3.up * 0.2f + q * new Vector3(0.12f, 0f, 0f), new Vector3(0.2f, 0.18f, 0.2f), q, wood * 1.05f, dark);
            Cylinder(b, p + q * new Vector3(-0.32f, 0f, 0.05f), 0.16f, 0.2f, 9, hay, hay * 1.05f);
        }

        // ------------------------------------------------------------------ Carte du monde

        /// <summary>
        /// Petit sommet posé sur une île de la carte (forme radiale), même famille de relief que l'univers.
        /// <paramref name="g"/> = sol (dessus de l'herbe de l'île).
        /// </summary>
        public static void MapPeak(MeshBuilder b, Vector3 g, float r, float h, LoomaLandStyle st, int seed)
        {
            var peak = new Peak(g.x, g.z, r, r * 0.85f, h, st.relief == LoomaRelief.Hills ? LoomaRelief.Volcano : st.relief, seed);
            const int rings = 7, seg = 18;
            var pts = new Vector3[rings + 1, seg];
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f, t = j / (float)rings * 0.98f;
                    float x = g.x + Mathf.Cos(a) * r * t, z = g.z + Mathf.Sin(a) * r * 0.85f * t;
                    pts[j, i] = new Vector3(x, g.y + PeakHeight(peak, x, z) - 0.01f, z);
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int i1 = (i + 1) % seg;
                    Vector3 p00 = pts[j, i], p01 = pts[j, i1], p10 = pts[j + 1, i], p11 = pts[j + 1, i1];
                    float frac = ((p00.y + p11.y) * 0.5f - g.y) / Mathf.Max(0.01f, h);
                    Vector3 n = Vector3.Cross(p10 - p00, p01 - p00); if (n.y < 0f) n = -n;
                    Color col = RangeColor(st, p00.x * 6f, p00.z * 6f, p00.y, frac * 7f, frac, n.normalized); // hauteur « à l'échelle du niveau » pour la neige
                    if (j == 0) Tri(b, p00, p11, p10, col, Vector3.up);
                    else Quad(b, p00, p01, p11, p10, col, Vector3.up);
                }
        }
    }
}
