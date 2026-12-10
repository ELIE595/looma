using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>
    /// Écran « Test » des versions de développement (APK de test) : liste de tous les niveaux, ouverts même s'ils sont
    /// bloqués, réinitialisation de la progression, affichage des images/s (symbole LOOMA_TEST ou Development Build). Il s'ouvre au lancement ; ensuite, un petit
    /// bouton « Test » en haut à droite le rouvre. Absent des versions publiées (Development Build décoché).
    /// </summary>
    public class LoomaTestScreen : MonoBehaviour
    {
        static bool _shownOnce;
        bool _open;
        Vector2 _scroll;
        float _fps, _acc; int _frames;
        GUIStyle _btn, _title, _label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
#if !(LOOMA_TEST || DEVELOPMENT_BUILD)
            return;
#else
            if (Application.isEditor) return;
            var go = new GameObject("LOOMA_TestScreen");
            DontDestroyOnLoad(go);
            var t = go.AddComponent<LoomaTestScreen>();
            t._open = !_shownOnce;
            _shownOnce = true;
#endif
        }

        void Update()
        {
            _acc += Time.unscaledDeltaTime; _frames++;
            if (_acc >= 0.5f) { _fps = _frames / _acc; _acc = 0f; _frames = 0; }
        }

        void Styles(float k)
        {
            if (_btn != null) return;
            _btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(22 * k), fontStyle = FontStyle.Bold };
            _title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * k), fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * k), normal = { textColor = new Color(0.85f, 1f, 0.92f) } };
        }

        void OnGUI()
        {
            if (LoomaSplash.Active) return; // l'écran d'ouverture Stony AI passe d'abord
            float k = Mathf.Max(1f, Screen.height / 720f);
            Styles(k);
            GUI.depth = -100;
            Rect safe = Screen.safeArea;
            float top = Screen.height - safe.yMax;
            if (!_open)
            {
                var r = new Rect(safe.xMax - 120 * k, top + 70 * k, 110 * k, 44 * k);
                if (GUI.Button(r, "Test", _btn)) _open = true;
                return;
            }
            GUI.color = new Color(0.02f, 0.12f, 0.1f, 0.94f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float x = safe.xMin + 24 * k, y = top + 16 * k, w = safe.width - 48 * k;
            GUI.Label(new Rect(x, y, w, 40 * k), "LOOMA - écran Test (version de test)", _title);
            y += 44 * k;
            GUI.Label(new Rect(x, y, w, 30 * k), $"{Mathf.RoundToInt(_fps)} images/s   ·   Éclats : {LoomaProgress.Shards}   ·   {SystemInfo.deviceModel}", _label);
            y += 38 * k;
            if (GUI.Button(new Rect(x, y, 300 * k, 54 * k), "▶  Jouer normalement", _btn)) { _open = false; }
            if (GUI.Button(new Rect(x + 320 * k, y, 340 * k, 54 * k), "Réinitialiser la progression", _btn)) LoomaProgress.ResetAll();
            bool low = LoomaAmbientFauna.QualityScale < 1f;
            if (GUI.Button(new Rect(x + 680 * k, y, 300 * k, 54 * k), low ? "Mode 30 i/s : OUI" : "Mode 30 i/s : non", _btn))
            {
                PlayerPrefs.SetInt("looma_quality_30fps", low ? 0 : 1); PlayerPrefs.Save();
                Application.targetFrameRate = low ? 60 : 30; // l'ambiance s'adapte au prochain niveau ouvert
            }
            y += 70 * k;

            float listH = safe.yMin + safe.height - y - 16 * k;
            int rows = 0;
            foreach (var u in LoomaLayout.UniverseOrder) for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) if (LoomaLayout.Exists(u, n)) rows++;
            _scroll = GUI.BeginScrollView(new Rect(x, y, w, listH), _scroll, new Rect(0, 0, w - 30 * k, rows * 64 * k));
            float yy = 0f;
            foreach (var u in LoomaLayout.UniverseOrder)
                for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                {
                    if (!LoomaLayout.Exists(u, n)) continue;
                    var l = LoomaLayout.Load(u, n);
                    int stars = LoomaProgress.Stars(u, n);
                    string state = LoomaProgress.IsUnlocked(u, n) ? (stars > 0 ? stars + " étoile(s)" : "ouvert") : "bloqué (ouvert ici pour le test)";
                    bool can = !string.IsNullOrEmpty(l.scene) && Application.CanStreamedLevelBeLoaded(l.scene);
                    GUI.enabled = can;
                    if (GUI.Button(new Rect(0, yy, Mathf.Min(w - 30 * k, 900 * k), 56 * k), $"{l.UniverseName} : {l.Title.Replace('—', '-')}    [{state}]", _btn))
                    {
                        _open = false;
                        LoomaDiscovery.Reset();
                        LoomaLevel.BypassLockOnce = true;
                        SceneManager.LoadScene(l.scene);
                    }
                    GUI.enabled = true;
                    yy += 64 * k;
                }
            GUI.EndScrollView();
        }
    }
}
