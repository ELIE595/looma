using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Design system LOOMA (interface premium v1) : la seule source des couleurs, rayons, espacements, durées et polices
    /// de l'interface. Toutes les pages (accueil, mondes, niveaux, HUD, résultats) lisent ces valeurs.
    ///
    /// Palette mise à jour le 14/12/2026 d'après la référence CSS d'Elie (fond émeraude profond #0D2B25 → #143F36,
    /// verre blanc 6 % bordé de blanc 14 %, émeraude #1DB982 → menthe #38EF7D, or #F3C96B, texte #F4FBF9 / #9EC4BB).
    /// Avant : couleurs officielles reprises de l'identité existante (LoomaPalette, direction artistique v1.0 de Stony) :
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

        /// <summary>Vert vif LOOMA (couleur principale, bouton JOUER) #2BD46A.</summary>
        public static readonly Color Primary = Hex(0x2BD46A);
        /// <summary>Vert profond #138A43 (bas des dégradés, ombres colorées).</summary>
        public static readonly Color PrimaryDeep = Hex(0x138A43);
        /// <summary>Vert lumineux (haut des dégradés, point actif, lueurs, pousse du logo) #6CFF9A.</summary>
        public static readonly Color PrimaryLight = Hex(0x6CFF9A);
        /// <summary>Cyan ciel (couleur secondaire, anneau du logo) #3FD0FF.</summary>
        public static readonly Color Secondary = Hex(0x3FD0FF);
        /// <summary>Cyan clair, reflets et bordures lumineuses #A6E9FF.</summary>
        public static readonly Color SecondaryLight = Hex(0xA6E9FF);
        /// <summary>Or solaire : étoiles, récompenses, Éclats #FFC93D.</summary>
        public static readonly Color Accent = Hex(0xF3C96B);
        /// <summary>Lumière solaire chaude (texte de récompense, halos) #FFE8C2.</summary>
        public static readonly Color Sun = Hex(0xF6D365);
        /// <summary>Vert mousse #6B943D.</summary>
        public static readonly Color Moss = Hex(0x6B943D);
        /// <summary>Pierre naturelle #998F85 (éléments bloqués).</summary>
        public static readonly Color Stone = Hex(0x998F85);
        /// <summary>Rose fleur (pastille de notification, seule couleur chaude d'alerte, jamais de rouge) #ED85AD.</summary>
        public static readonly Color Bloom = Hex(0xED85AD);

        // ------------------------------------------------------------------ Fonds et surfaces

        /// <summary>Bleu nuit, fond des écrans #0E2A5C (thème « bleu ciel » choisi par Elie le 15/12).</summary>
        public static readonly Color Background = Hex(0x0E2A5C);
        /// <summary>Haut du dégradé de fond #1A4C9C.</summary>
        public static readonly Color BackgroundMid = Hex(0x1A4C9C);
        /// <summary>Haut du verre des panneaux.</summary>
        public static readonly Color SurfaceTop = new Color(18f / 255f, 48f / 255f, 104f / 255f, 0.72f);
        /// <summary>Bas du verre des panneaux.</summary>
        public static readonly Color SurfaceBottom = new Color(12f / 255f, 36f / 255f, 84f / 255f, 0.78f);
        /// <summary>Verre léger (pastilles du HUD, plus transparent pour ne pas cacher le jeu).</summary>
        public static readonly Color SurfaceLiteTop = new Color(20f / 255f, 52f / 255f, 110f / 255f, 0.56f);
        public static readonly Color SurfaceLiteBottom = new Color(14f / 255f, 40f / 255f, 90f / 255f, 0.62f);
        /// <summary>Bordure lumineuse fine des panneaux.</summary>
        public static readonly Color Border = new Color(1f, 1f, 1f, 0.14f);
        /// <summary>Carte « verre » très légère (cartes de niveaux, pastilles) : blanc à 6 %.</summary>
        public static readonly Color Card = new Color(1f, 1f, 1f, 0.06f);
        public static readonly Color Locked = new Color(0.30f, 0.34f, 0.42f, 0.85f);

        // ------------------------------------------------------------------ Texte

        public static readonly Color Text = Hex(0xFFFFFF);
        public static readonly Color TextMuted = Hex(0xB9D3F0);
        public static readonly Color TextOnPrimary = Color.white;
        public static readonly Color TextDark = Hex(0x0B2350);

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

        // ------------------------------------------------------------------ Typographie (Plus Jakarta Sans, licence OFL, choix d'Elie du 14/12/2026)

        public const int SizeDisplay = 52, SizeTitle = 26, SizeHeading = 19, SizeBody = 15, SizeCaption = 12, SizeButton = 18;

        static Font _regular, _semibold, _bold;
        public static Font FontRegular => _regular != null ? _regular : (_regular = Resources.Load<Font>("Fonts/PlusJakartaSans-Regular"));
        public static Font FontSemiBold => _semibold != null ? _semibold : (_semibold = Resources.Load<Font>("Fonts/PlusJakartaSans-SemiBold"));
        public static Font FontBold => _bold != null ? _bold : (_bold = Resources.Load<Font>("Fonts/PlusJakartaSans-ExtraBold"));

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
#if UNITY_WEBGL && !UNITY_EDITOR
            // Navigateur en plein écran (iPhone, page ajoutée à l'écran d'accueil) : Unity ne voit pas l'encoche,
            // on lit les zones sûres CSS (Plugins/WebGL/LoomaSafeArea.jslib).
            try
            {
                float t = LoomaSafeInset(0), b = LoomaSafeInset(1), l = LoomaSafeInset(2), r = LoomaSafeInset(3);
                if (t + b + l + r > 0f)
                    Safe = new Rect(l, t, UnityEngine.Screen.width - l - r, UnityEngine.Screen.height - t - b);
            }
            catch (System.Exception) { }
#endif
            float shortSide = Mathf.Min(Safe.width, Safe.height), longSide = Mathf.Max(Safe.width, Safe.height);
            K = Mathf.Max(0.5f, Mathf.Min(shortSide / 390f, longSide / 760f));
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float LoomaSafeInset(int side);
#endif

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
                case "stony": return Hex(0x298C52);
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
