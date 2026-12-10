using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Deux profils de qualité : haute qualité dans les applications Android / iPhone, profil allégé dans le navigateur
    /// (version test iPhone, Safari limite fortement la mémoire et le processeur des pages web).
    /// Allégé = 30 i/s, rendu à 70 % de la résolution, pas d'anticrénelage, ombres courtes, pas de bloom ni de vignette,
    /// 25 animaux d'ambiance au plus, herbe divisée par deux, eau calculée à 30 Hz sur une grille de 0,3 m.
    /// Les couleurs, la brume, l'eau turquoise et la lumière chaude sont gardées.
    /// </summary>
    public static class LoomaWebProfile
    {
        /// <summary>Vrai dans le navigateur (ou en forçant « looma_light_profile » à 1 pour tester ailleurs).</summary>
        public static bool Light => Application.platform == RuntimePlatform.WebGLPlayer || PlayerPrefs.GetInt("looma_light_profile", 0) == 1;

        public const int MaxAmbientAnimals = 25;
        public static float GrassFactor => Light ? 0.5f : 1f;
        public static float WaterCell => Light ? 0.3f : 0.2f;
        public static float WaterStep => Light ? 1f / 30f : 1f / 60f;

        static bool _applied;

        /// <summary>Règle le pipeline de rendu une fois pour toute la session (sans effet en haute qualité).</summary>
        /// <summary>Carte du monde : vue d'ensemble, les ombres doivent couvrir toute la vue (sinon une bande sombre apparaît).</summary>
        public static void SetShadowDistance(float d)
        {
            if (Light && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = d;
        }

        public static void Apply()
        {
            if (!Light) return;
            Application.targetFrameRate = 30; // à chaque scène (d'autres réglages peuvent l'avoir changé)
            SetShadowDistance(22f);
            if (_applied) return;
            _applied = true;
            QualitySettings.vSyncCount = 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = 0.7f;
                urp.msaaSampleCount = 1;
                urp.supportsHDR = false;
                urp.shadowDistance = 22f;
                urp.shadowCascadeCount = 1;
            }
        }
    }
}
