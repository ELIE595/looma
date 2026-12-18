using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Écran d'ouverture : logo Stony AI + « Stony AI Production », fondu d'entrée et de sortie.
    /// Le logo est chargé depuis Resources/Branding/stony_ai_logo.
    /// Les gestes sont ignorés tant que l'écran est visible.
    /// </summary>
    public class LoomaSplash : MonoBehaviour
    {
        public static bool Active { get; private set; }
        static bool _shownThisLaunch; // une seule fois par lancement du jeu, pas à chaque niveau

        public float fadeIn = 0.6f;
        public float hold = 2.6f;
        public float fadeOut = 0.7f;

        public float Visibility => Mathf.Clamp01(_t / Mathf.Max(.001f, fadeIn)) *
            (1f - Mathf.Clamp01((_t - fadeIn - hold) / Mathf.Max(.001f, fadeOut)));

        Texture2D _logo, _white;
        GUIStyle _text;
        float _t;

        void Awake()
        {
            if (_shownThisLaunch) { Active = false; Destroy(this); return; }
            _shownThisLaunch = true;
            LoomaMusic.PlayMainTheme(); // thème principal pendant l'ouverture
            _logo = Resources.Load<Texture2D>("Branding/stony_ai_logo");
            _white = new Texture2D(1, 1);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
            Active = true;
        }

        void OnDestroy() { Active = false; }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t > fadeIn + hold + fadeOut)
            {
                Active = false;
                if (LoomaLayout.Current != null) LoomaMusic.PlayLevel(LoomaLayout.Current);
                Destroy(this);
            }
        }

        void OnGUI()
        {
            if (LoomaStudioModeV3.Enabled) return;
            if (_text == null)
            {
                _text = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.06f, 0.28f, 0.62f) },
                };
            }
            GUI.depth = -100;

            // Le fond blanc reste opaque, puis s'efface en dévoilant le niveau
            float bgAlpha = _t < fadeIn + hold ? 1f : 1f - Mathf.Clamp01((_t - fadeIn - hold) / fadeOut);
            float contentAlpha = Mathf.Clamp01(_t / fadeIn) * bgAlpha;

            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, bgAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _white);

            float s = Mathf.Min(Screen.width, Screen.height);
            float size = s * (Screen.height > Screen.width ? 0.62f : 0.42f); // portrait : logo plus grand
            float scale = 0.94f + 0.06f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t / (fadeIn + hold)));
            float sz = size * scale;
            var logoRect = new Rect((Screen.width - sz) * 0.5f, Screen.height * 0.43f - sz * 0.5f, sz, sz);
            GUI.color = new Color(1f, 1f, 1f, contentAlpha);
            if (_logo != null) GUI.DrawTexture(logoRect, _logo, ScaleMode.ScaleToFit);

            _text.fontSize = Mathf.RoundToInt(s * 0.055f);
            var tc = _text.normal.textColor;
            _text.normal.textColor = new Color(tc.r, tc.g, tc.b, contentAlpha);
            GUI.Label(new Rect(0, logoRect.yMax + s * 0.03f, Screen.width, s * 0.08f), "Stony AI Production", _text);
            _text.normal.textColor = tc;
            GUI.color = c;
        }
    }
}
