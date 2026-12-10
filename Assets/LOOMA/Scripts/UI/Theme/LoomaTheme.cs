using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Design system LOOMA (interface premium v1) : la seule source des couleurs, rayons, espacements, durées et polices
    /// de l'interface. Toutes les pages (accueil, mondes, niveaux, HUD, résultats) lisent ces valeurs.
    ///
    /// Couleurs officielles reprises de l'identité existante (LoomaPalette, direction artistique v1.0 de Stony) :
    /// vert émeraude, turquoise, vert mousse, pierre naturelle, lumière solaire chaude. Le fond « nuit de forêt »
    /// et la surface « verre » prolongent le panneau du HUD d'origine (0.04, 0.18, 0.14).
    /// Le bleu Stony AI reste réservé à l'écran d'ouverture (marque du studio, pas du jeu).
    ///
    /// Unités : « points » d'un téléphone en portrait de 390 × 844. <see cref="K"/> convertit en pixels.
    /// Voir docs/LOOMA_UI_DESIGN_SYSTEM.md.
    /// </summary>
    public static class LoomaTheme
    {
        // ------------------------------------------------------------------ Couleurs de marque

        /// <summary>Vert émeraude LOOMA (couleur principale) #298C52.</summary>
        public static readonly Color Primary = Hex(0x298C52);
        /// <summary>Émeraude profond #125C38 (bas des dégradés, ombres colorées).</summary>
        public static readonly Color PrimaryDeep = Hex(0x125C38);
        /// <summary>Turquoise de l'eau LOOMA (couleur secondaire) #40D9CC.</summary>
        public static readonly Color Secondary = Hex(0x40D9CC);
        /// <summary>Turquoise clair, reflets et bordures lumineuses #9AF5EA.</summary>
        public static readonly Color SecondaryLight = Hex(0x9AF5EA);
        /// <summary>Or solaire : étoiles, récompenses, Éclats #FFC93D.</summary>
        public static readonly Color Accent = Hex(0xFFC93D);
        /// <summary>Lumière solaire chaude (texte de récompense, halos) #FFE8C2.</summary>
        public static readonly Color Sun = Hex(0xFFE8C2);
        /// <summary>Vert mousse #6B943D.</summary>
        public static readonly Color Moss = Hex(0x6B943D);
        /// <summary>Pierre naturelle #998F85 (éléments bloqués).</summary>
        public static readonly Color Stone = Hex(0x998F85);
        /// <summary>Rose fleur (pastille de notification, seule couleur chaude d'alerte, jamais de rouge) #ED85AD.</summary>
        public static readonly Color Bloom = Hex(0xED85AD);

        // ------------------------------------------------------------------ Fonds et surfaces

        /// <summary>Nuit de forêt, fond des écrans #0B1F1A.</summary>
        public static readonly Color Background = Hex(0x0B1F1A);
        /// <summary>Haut du verre des panneaux.</summary>
        public static readonly Color SurfaceTop = new Color(0.09f, 0.29f, 0.24f, 0.80f);
        /// <summary>Bas du verre des panneaux.</summary>
        public static readonly Color SurfaceBottom = new Color(0.03f, 0.13f, 0.11f, 0.88f);
        /// <summary>Verre léger (pastilles du HUD, plus transparent pour ne pas cacher le jeu).</summary>
        public static readonly Color SurfaceLiteTop = new Color(0.07f, 0.24f, 0.20f, 0.58f);
        public static readonly Color SurfaceLiteBottom = new Color(0.02f, 0.11f, 0.09f, 0.66f);
        /// <summary>Bordure lumineuse fine des panneaux.</summary>
        public static readonly Color Border = new Color(0.60f, 0.96f, 0.92f, 0.30f);
        public static readonly Color Locked = new Color(0.30f, 0.33f, 0.32f, 0.85f);

        // ------------------------------------------------------------------ Texte

        public static readonly Color Text = Hex(0xF2FFF8);
        public static readonly Color TextMuted = new Color(0.86f, 0.97f, 0.93f, 0.68f);
        public static readonly Color TextOnPrimary = Color.white;
        public static readonly Color TextDark = Hex(0x0C3326);

        // ------------------------------------------------------------------ Formes et rythme

        /// <summary>Rayon des cartes et panneaux (points).</summary>
        public const float Radius = 20f;
        public const float RadiusSmall = 12f;
        /// <summary>Hauteur minimale d'une zone tactile (Apple : 44 points).</summary>
        public const float Touch = 48f;
        public const float Space1 = 4f, Space2 = 8f, Space3 = 12f, Space4 = 16f, Space5 = 24f, Space6 = 32f;
        /// <summary>Largeur maximale de la colonne de contenu (tablettes, paysage).</summary>
        public const float MaxColumn = 480f;

        /// <summary>Durées d'animation (secondes) : retour tactile, transition d'écran, apparition d'une récompense.</summary>
        public const float Fast = 0.16f, Normal = 0.25f, Screen = 0.38f, Reward = 0.55f;

        // ------------------------------------------------------------------ Typographie (Outfit, licence OFL)

        public const int SizeDisplay = 52, SizeTitle = 26, SizeHeading = 19, SizeBody = 15, SizeCaption = 12, SizeButton = 18;

        static Font _regular, _semibold, _bold;
        public static Font FontRegular => _regular != null ? _regular : (_regular = Resources.Load<Font>("Fonts/Outfit-Regular"));
        public static Font FontSemiBold => _semibold != null ? _semibold : (_semibold = Resources.Load<Font>("Fonts/Outfit-SemiBold"));
        public static Font FontBold => _bold != null ? _bold : (_bold = Resources.Load<Font>("Fonts/Outfit-ExtraBold"));

        // ------------------------------------------------------------------ Échelle

        /// <summary>Points → pixels, d'après la zone sûre (encoche) : 1 sur un téléphone de 390 points de large.</summary>
        public static float K { get; private set; } = 1f;
        /// <summary>Zone sûre en coordonnées IMGUI (origine en haut à gauche).</summary>
        public static Rect Safe { get; private set; }

        /// <summary>À appeler au début de chaque OnGUI. Gère portrait, paysage et tablettes.</summary>
        public static void UpdateScale()
        {
            var s = UnityEngine.Screen.safeArea;
            Safe = new Rect(s.xMin, UnityEngine.Screen.height - s.yMax, s.width, s.height);
            float shortSide = Mathf.Min(Safe.width, Safe.height), longSide = Mathf.Max(Safe.width, Safe.height);
            K = Mathf.Max(0.5f, Mathf.Min(shortSide / 390f, longSide / 760f));
        }

        public static float U(float points) => points * K;
        public static int Px(float points) => Mathf.Max(1, Mathf.RoundToInt(points * K));

        /// <summary>Colonne de contenu centrée dans la zone sûre, avec marges.</summary>
        public static Rect Column(float margin = Space4)
        {
            float w = Mathf.Min(Safe.width - 2f * U(margin), U(MaxColumn));
            return new Rect(Safe.center.x - w * 0.5f, Safe.y + U(margin), w, Safe.height - 2f * U(margin));
        }

        public static Color Hex(int rgb, float a = 1f) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
        public static Color A(Color c, float a) { c.a *= a; return c; }

        // ------------------------------------------------------------------ Couleurs par univers

        /// <summary>Couleur d'ambiance d'un univers pour ses cartes (tirée de sa palette de niveau quand elle existe).</summary>
        public static Color UniverseColor(string universe, LoomaLayout lay)
        {
            switch (universe)
            {
                case "stony": return Primary;
                case "dimerss": return Hex(0xE58FB0);
                case "wild_jungle": return Hex(0x3FA34D);
                case "coral_kingdom": return Hex(0xFF8A6B);
                case "frozen_highlands": return Hex(0x9FD8F0);
                case "mangrove_world": return Hex(0x5E8C4A);
                case "amberfen": return Hex(0xE0A43A);
                case "moonlit_lake": return Hex(0x6E78D8);
                case "deep_blue": return Hex(0x2A6FD6);
                case "forgotten_waters": return Hex(0x4FB0A0);
                case "skyfall_springs": return Hex(0x8FD0FF);
            }
            if (lay != null) { var c = lay.palette.grassTint; c.a = 1f; return c; }
            return Primary;
        }
    }
}
