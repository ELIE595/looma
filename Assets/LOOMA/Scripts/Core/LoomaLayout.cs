using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Géographie et population d'un niveau de l'univers Stony. LoomaTerrainShape lit toujours la mise en page
    /// courante ; LoomaLevel la choisit au lancement selon son numéro de niveau.
    /// </summary>
    public class LoomaLayout
    {
        public int number;
        public string levelKey;          // titre du niveau (LoomaLoc)
        public string completeKey;       // texte de l'écran de fin
        public string nextScene;         // scène du niveau suivant (null = dernier niveau prêt)

        // Eau courante : de la source (cascade) jusqu'au bassin
        public Vector2[] streamPath;
        public float widthStart, widthEnd;
        public float bedDepth;           // profondeur du lit sous la surface
        public float streamSpeed;        // courant naturel (m/s)
        public float[] rapids = new float[0]; // petits rapides : positions le long du tracé (0..1)
        public int fordSegment;          // segment du tracé où passe le gué de pierres plates
        public int fordStones = 3;

        public Vector2 poolCenter, poolRadii;
        public float poolDepth = 1.45f;
        public Rect waterRect;
        public float fallHeight = 1.3f;

        // Tronc mort (habitat de l'escargot)
        public Vector3 logA, logB;

        // Caméra de départ
        public Vector3 camTarget;
        public float camYaw, camDistance;
        public Vector2 panMin, panMax;

        // Population
        public SpeciesId[] species;
        public int minnows, trout, dragonflies, butterflies, kingfishers, lilyPads, reeds;
        public bool frog;
        public int turtles, herons, salamanders, baskingRocks;

        // Ambiance
        public float waterDamping = 0.986f; // plus proche de 1 = les ondulations portent plus loin (eau calme)
        public bool shadedGlade;            // sous-bois : lumière filtrée, rayons doux, canopée dense

        public static LoomaLayout Current = Stony01();

        public static LoomaLayout ForLevel(int n) => n == 3 ? Stony03() : n == 2 ? Stony02() : Stony01();

        /// <summary>Stony 01 « The Green Entrance » : petit ruisseau, cascade, bassin aux nénuphars.</summary>
        public static LoomaLayout Stony01() => new LoomaLayout
        {
            number = 1, levelKey = "level", completeKey = "complete_body", nextScene = "Stony_02_LittleRiver",
            streamPath = new[]
            {
                new Vector2(-8.6f, 9.0f), new Vector2(-6.6f, 7.3f), new Vector2(-4.6f, 7.5f), new Vector2(-2.7f, 5.7f),
                new Vector2(-1.5f, 3.4f), new Vector2(-0.3f, 1.6f), new Vector2(1.0f, 0.2f),
            },
            widthStart = 0.7f, widthEnd = 1.1f, bedDepth = 0.42f, streamSpeed = 0.55f, fordSegment = 3,
            poolCenter = new Vector2(1.2f, -1.6f), poolRadii = new Vector2(4.4f, 3.4f),
            waterRect = Rect.MinMaxRect(-10.8f, -6.6f, 7.4f, 11.2f), fallHeight = 1.3f,
            logA = new Vector3(5.6f, 0f, 2.2f), logB = new Vector3(8.4f, 0f, 0.4f),
            camTarget = new Vector3(0.6f, 0f, -0.8f), camYaw = -18f, camDistance = 11f,
            panMin = new Vector2(-7f, -5.5f), panMax = new Vector2(7f, 7.5f),
            species = new[] { SpeciesId.Frog, SpeciesId.Minnow, SpeciesId.Trout, SpeciesId.Dragonfly, SpeciesId.Butterfly, SpeciesId.Snail },
            minnows = 7, trout = 2, dragonflies = 2, butterflies = 3, kingfishers = 0, lilyPads = 11, reeds = 24, frog = true,
        };

        /// <summary>
        /// Stony 02 « Little River » : une petite rivière plus large et plus vive qui serpente sur tout le diorama,
        /// avec deux petits rapides, un gué de pierres plates et un calme bassin d'arrivée.
        /// </summary>
        public static LoomaLayout Stony02() => new LoomaLayout
        {
            number = 2, levelKey = "level_02", completeKey = "complete_body_02", nextScene = "Stony_03_TheHiddenPond",
            streamPath = new[]
            {
                new Vector2(-9.8f, 9.6f), new Vector2(-7.2f, 8.2f), new Vector2(-4.4f, 9.0f), new Vector2(-1.6f, 8.0f),
                new Vector2(-0.4f, 5.6f), new Vector2(-2.2f, 3.2f), new Vector2(-4.6f, 1.6f), new Vector2(-5.0f, -1.0f),
                new Vector2(-3.0f, -3.0f), new Vector2(0.2f, -3.2f), new Vector2(2.8f, -2.0f), new Vector2(4.6f, -3.0f),
            },
            widthStart = 1.25f, widthEnd = 1.7f, bedDepth = 0.6f, streamSpeed = 0.95f,
            rapids = new[] { 0.3f, 0.66f }, fordSegment = 5, fordStones = 4,
            poolCenter = new Vector2(6.6f, -4.4f), poolRadii = new Vector2(3.0f, 2.5f), poolDepth = 1.35f,
            waterRect = Rect.MinMaxRect(-12.0f, -7.6f, 10.4f, 11.6f), fallHeight = 1.0f,
            logA = new Vector3(3.2f, 0f, 3.6f), logB = new Vector3(6.0f, 0f, 2.2f),
            camTarget = new Vector3(-0.8f, 0f, 0.4f), camYaw = -12f, camDistance = 13f,
            panMin = new Vector2(-8f, -6f), panMax = new Vector2(8f, 8f),
            species = new[] { SpeciesId.Trout, SpeciesId.Minnow, SpeciesId.Kingfisher, SpeciesId.Dragonfly, SpeciesId.Snail },
            minnows = 8, trout = 3, dragonflies = 3, butterflies = 2, kingfishers = 1, lilyPads = 0, reeds = 30, frog = false,
        };

        /// <summary>
        /// Stony 03 « The Hidden Pond » : un étang caché, calme et profond, au milieu d'un sous-bois dense.
        /// Un mince filet d'eau l'alimente ; l'eau est presque immobile, les ondulations y portent loin.
        /// </summary>
        public static LoomaLayout Stony03() => new LoomaLayout
        {
            number = 3, levelKey = "level_03", completeKey = "complete_body_03", nextScene = null,
            streamPath = new[]
            {
                new Vector2(-8.2f, 9.2f), new Vector2(-6.4f, 7.6f), new Vector2(-4.6f, 6.4f), new Vector2(-3.0f, 4.6f),
                new Vector2(-1.8f, 3.0f),
            },
            widthStart = 0.6f, widthEnd = 0.9f, bedDepth = 0.35f, streamSpeed = 0.25f, fordSegment = 1, fordStones = 3,
            poolCenter = new Vector2(0.6f, -0.4f), poolRadii = new Vector2(5.4f, 4.3f), poolDepth = 1.6f,
            waterRect = Rect.MinMaxRect(-11f, -6.6f, 7.8f, 11f), fallHeight = 0.7f,
            logA = new Vector3(4.6f, 0f, 4.6f), logB = new Vector3(7.2f, 0f, 2.8f),
            camTarget = new Vector3(0.4f, 0f, -0.6f), camYaw = -14f, camDistance = 12.5f,
            panMin = new Vector2(-7f, -6f), panMax = new Vector2(7f, 7.5f),
            species = new[] { SpeciesId.Turtle, SpeciesId.Frog, SpeciesId.Salamander, SpeciesId.Heron, SpeciesId.Butterfly },
            minnows = 6, trout = 0, dragonflies = 2, butterflies = 4, kingfishers = 0, lilyPads = 18, reeds = 36, frog = true,
            turtles = 1, herons = 1, salamanders = 1, baskingRocks = 2,
            waterDamping = 0.994f, shadedGlade = true,
        };
    }
}
