using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma
{
    // Actif uniquement après ouverture de la scène d'aperçu Studio Stony.
    [DefaultExecutionOrder(-1000)]
    public sealed class LoomaStudioModeV3 : MonoBehaviour
    {
        public static bool Enabled { get; private set; }
        static Texture2D _portrait, _landscape;
        static bool _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            Enabled = false;
            _loaded = false;
            _portrait = _landscape = null;
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == LoomaApp.SceneName) Enabled = false;
        }

        void Awake() => Enabled = true;

        public static string AppScene => Enabled && Application.CanStreamedLevelBeLoaded("LOOMA_App_StonyPreview_v3")
            ? "LOOMA_App_StonyPreview_v3" : LoomaApp.SceneName;

        public static string CharacterPath(string code)
        {
            return Enabled && code == "CHR_11"
                ? "StudioStonyV3/CHR_11_Stony_v3"
                : LoomaCharacterView.ModelsFolder + code;
        }

        public static string LevelScene(LoomaLayout layout)
        {
            if (Enabled && layout.universe == "stony" && layout.number == 1 &&
                Application.CanStreamedLevelBeLoaded("Stony_01_TheGreenEntrance_v3"))
                return "Stony_01_TheGreenEntrance_v3";
            return layout.scene;
        }

        public static void DrawHome()
        {
            if (!Enabled || Event.current.type != EventType.Repaint) return;
            if (!_loaded)
            {
                _portrait = Resources.Load<Texture2D>("StudioStonyV3/HomePortrait_v3");
                _landscape = Resources.Load<Texture2D>("StudioStonyV3/HomeLandscape_v3");
                _loaded = true;
            }
            var image = Screen.height > Screen.width ? _portrait : _landscape;
            if (image == null) return;
            // Le léger mouvement du cadrage garde les commandes immobiles.
            float zoom = 1.012f + .004f * Mathf.Sin(Time.unscaledTime * .22f);
            float w = Screen.width * zoom, h = Screen.height * zoom;
            var old = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect((Screen.width-w)*.5f, (Screen.height-h)*.5f, w, h),
                image, ScaleMode.ScaleAndCrop);
            GUI.color = old;
        }
    }
}
