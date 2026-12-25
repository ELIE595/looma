using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma
{
    /// <summary>
    /// Deux profils de qualité : haute qualité dans les applications Android / iPhone, profil allégé dans le navigateur
    /// (version test iPhone, Safari limite fortement la mémoire et le processeur des pages web).
    /// Allégé = 60 i/s visés avec qualité adaptative (rendu de 85 % à 60 % de la résolution selon la vitesse réelle), pas d'anticrénelage, ombres courtes, pas de bloom ni de vignette,
    /// 25 animaux d'ambiance au plus, herbe divisée par deux, eau calculée à 30 Hz sur une grille de 0,3 m.
    /// Les couleurs, la brume, l'eau turquoise et la lumière chaude sont gardées.
    /// </summary>
    /// <summary>
    /// Navigateur : garde le jeu fluide. Si la moyenne passe sous 50 i/s pendant 2 s, la 3D est rendue un cran plus petite
    /// (85 % → 70 % → 60 % de l'écran) ; si elle reste au-dessus de 58 i/s pendant 5 s, elle remonte d'un cran.
    /// Si la cadence ne remonte pas au cran le plus bas, la résolution n'y est pour rien (iPhone en mode économie d'énergie : le
    /// navigateur est bloqué à 30 i/s) : l'image reprend toute sa netteté et y reste, sauf si la cadence baisse encore nettement.
    /// L'interface (textes, boutons) reste toujours nette : seul le rendu 3D change de résolution.
    /// </summary>
    public class LoomaAdaptiveQuality : MonoBehaviour
    {
        public static readonly float[] Steps = { 0.85f, 0.7f, 0.6f };
        public static int Step { get; private set; }
        public static float AverageFps { get; private set; } = 60f;
        float _acc; int _frames; float _low, _high, _cool;
        float _before;   // cadence au cran le plus net, avant de réduire l'image
        float _ceiling;  // cadence plafonnée par autre chose que la résolution (0 = pas de plafond connu)

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.5f) return;              // retour d'arrière-plan, chargement de scène
            _acc += dt; _frames++;
            if (_acc < 0.5f) return;                        // moyenne sur une demi-seconde
            AverageFps = _frames / _acc;
            float window = _acc; _acc = 0f; _frames = 0;
            _cool -= window;
            if (AverageFps > 55f) _ceiling = 0f;
            float floor = _ceiling > 0f ? Mathf.Min(50f, _ceiling * 0.8f) : 50f;
            if (AverageFps < floor) { _low += window; _high = 0f; } else if (AverageFps > 58f) { _high += window; _low = 0f; } else { _low = _high = 0f; }
            if (_cool > 0f) return;
            if (_low >= 2f && Step < Steps.Length - 1)
            {
                if (Step == 0) _before = AverageFps;
                Set(Step + 1);
            }
            else if (_low >= 2f && _before > 0f && AverageFps < _before * 1.1f) { _ceiling = _before; _before = 0f; Set(0); }
            else if (_high >= 5f && Step > 0) Set(Step - 1);
        }

        void Set(int s)
        {
            Step = s; _low = _high = 0f; _cool = 2f;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = Steps[s];
            Debug.Log($"[LOOMA] Qualité adaptative : rendu à {Mathf.RoundToInt(Steps[s] * 100)} % ({AverageFps:0} i/s)");
        }
    }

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
            Application.targetFrameRate = 60; // à chaque scène (d'autres réglages peuvent l'avoir changé)
            SetShadowDistance(22f);
            if (_applied) return;
            _applied = true;
            QualitySettings.vSyncCount = 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = LoomaAdaptiveQuality.Steps[0];
                urp.msaaSampleCount = 1;
                urp.supportsHDR = false;
                urp.shadowDistance = 22f;
                urp.shadowCascadeCount = 1;
            }
            var go = new GameObject("LOOMA_AdaptiveQuality");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<LoomaAdaptiveQuality>();
        }
    }
}
