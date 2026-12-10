using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>
    /// Écran « Test » des versions de développement (APK de test) : liste de tous les niveaux, ouverts même s'ils sont
    /// bloqués, réinitialisation de la progression, affichage des images/s (symbole LOOMA_TEST ou Development Build). Il s'ouvre au lancement ; ensuite, un petit
    /// bouton « Test » discret, en haut au centre du menu (pas dans les niveaux), le rouvre. Absent des versions publiées (Development Build décoché).
    /// </summary>
    public class LoomaTestScreen : MonoBehaviour
    {
        static bool _shownOnce;
        bool _open;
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

        float _styleK = -1f;
        string _universe;
        GUIStyle _tab;

        void Styles(float k)
        {
            if (_btn != null && Mathf.Approximately(k, _styleK)) return;
            _styleK = k;
            _btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(13 * k), fontStyle = FontStyle.Bold, wordWrap = true };
            _tab = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(11 * k), fontStyle = FontStyle.Bold, wordWrap = true };
            _title = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(11 * k), normal = { textColor = new Color(0.85f, 1f, 0.92f) } };
        }

        /// <summary>Mise en page sans défilement, pensée pour un écran portrait de 390×844 points (iPhone ; le jeu se joue
        /// à la verticale) et qui reste lisible en paysage : onglets d'univers, puis les 6 niveaux en gros boutons (≥ 44 points).</summary>
        void OnGUI()
        {
            if (LoomaSplash.Active) return; // l'écran d'ouverture Stony AI passe d'abord
            Rect safe = Screen.safeArea;
            bool portrait = Screen.height >= Screen.width;
            float k = portrait ? Mathf.Max(0.5f, Mathf.Min(safe.width / 390f, safe.height / 844f)) : Mathf.Max(0.5f, Mathf.Min(safe.height / 390f, safe.width / 844f));
            Styles(k);
            GUI.depth = -100;
            float top = Screen.height - safe.yMax;
            if (!_open)
            {
                // Bouton discret, seulement dans le menu (scène LOOMA_App) : rien de plus sur l'écran de jeu (HUD épuré).
                if (SceneManager.GetActiveScene().name != LoomaApp.SceneName) return;
                var r = new Rect(safe.center.x - 28 * k, top + 2 * k, 56 * k, 26 * k);
                var keep = GUI.color; GUI.color = new Color(1f, 1f, 1f, 0.45f);
                if (GUI.Button(r, "Test", _tab)) _open = true;
                GUI.color = keep;
                return;
            }
            GUI.color = new Color(0.02f, 0.12f, 0.1f, 0.94f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float pad = 10 * k, gap = 6 * k;
            float x = safe.xMin + pad, y = top + 6 * k, w = safe.width - 2 * pad;

            string info = $"{Mathf.RoundToInt(_fps)} images/s  ·  Éclats : {LoomaProgress.Shards}  ·  {SystemInfo.deviceModel}";
            if (portrait)
            {
                GUI.Label(new Rect(x, y, w, 24 * k), "LOOMA - écran Test", _title); y += 24 * k;
                GUI.Label(new Rect(x, y, w, 20 * k), info, _label); y += 22 * k;
            }
            else
            {
                GUI.Label(new Rect(x, y, w * 0.5f, 24 * k), "LOOMA - écran Test", _title);
                GUI.Label(new Rect(x + w * 0.42f, y + 4 * k, w * 0.58f, 20 * k), info, _label);
                y += 26 * k;
            }

            float bw = (w - 2 * gap) / 3f, bh = 44 * k;
            if (GUI.Button(new Rect(x, y, bw, bh), "Jouer normalement", _btn)) _open = false;
            if (GUI.Button(new Rect(x + bw + gap, y, bw, bh), "Réinitialiser la progression", _btn)) LoomaProgress.ResetAll();
            bool low = LoomaAmbientFauna.QualityScale < 1f;
            if (GUI.Button(new Rect(x + 2 * (bw + gap), y, bw, bh), low ? "Mode 30 i/s : OUI" : "Mode 30 i/s : non", _btn))
            {
                PlayerPrefs.SetInt("looma_quality_30fps", low ? 0 : 1); PlayerPrefs.Save();
                Application.targetFrameRate = low ? 60 : 30; // l'ambiance s'adapte au prochain niveau ouvert
            }
            y += bh + gap * 1.5f;

            // Onglets : seulement les univers qui ont au moins un niveau.
            if (_unis == null)
            {
                _unis = new System.Collections.Generic.List<string>();
                foreach (var u in LoomaLayout.UniverseOrder)
                    for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
                    {
                        bool ex = LoomaLayout.Exists(u, n);
                        _exists[u + n] = ex;
                        if (ex && !_unis.Contains(u)) _unis.Add(u);
                    }
            }
            var unis = _unis;
            if (unis.Count == 0) return;
            if (_universe == null || !unis.Contains(_universe)) _universe = unis[0];
            int perRow = Mathf.Min(unis.Count, portrait ? 3 : 6), tabRows = (unis.Count + perRow - 1) / perRow;
            float tw = (w - (perRow - 1) * gap) / perRow, th = 44 * k;
            for (int i = 0; i < unis.Count; i++)
            {
                var r = new Rect(x + (i % perRow) * (tw + gap), y + (i / perRow) * (th + gap), tw, th);
                bool sel = unis[i] == _universe;
                GUI.backgroundColor = sel ? new Color(0.35f, 0.95f, 0.7f) : Color.white;
                var l0 = FirstLevel(unis[i]);
                if (GUI.Button(r, (sel ? "> " : "") + (l0 != null ? l0.UniverseName : unis[i]), _tab)) _universe = unis[i];
            }
            GUI.backgroundColor = Color.white;
            y += tabRows * (th + gap) + gap;

            // Les 6 niveaux de l'univers choisi : 2 rangées de 3 gros boutons, occupant la place restante.
            float bottom = Screen.height - safe.yMin - pad; // bas de la zone sûre (repère IMGUI : y vers le bas)
            int cols = portrait ? 2 : 3, rows = 6 / cols;
            float lh = Mathf.Max(48 * k, (bottom - y - (rows - 1) * gap) / rows);
            float lw = (w - (cols - 1) * gap) / cols;
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++)
            {
                var r = new Rect(x + ((n - 1) % cols) * (lw + gap), y + ((n - 1) / cols) * (lh + gap), lw, lh);
                if (!_exists.TryGetValue(_universe + n, out bool exists) || !exists) { GUI.enabled = false; GUI.Button(r, $"0{n} — à venir", _btn); GUI.enabled = true; continue; }
                var l = Cached(_universe, n);
                int stars = LoomaProgress.Stars(_universe, n);
                string state = LoomaProgress.IsUnlocked(_universe, n) ? (stars > 0 ? stars + " étoile(s)" : "ouvert") : "bloqué (ouvert ici)";
                bool can = !string.IsNullOrEmpty(l.scene) && Application.CanStreamedLevelBeLoaded(l.scene);
                GUI.enabled = can;
                if (GUI.Button(r, $"{l.Title.Replace('—', '-')}\n[{state}]", _btn))
                {
                    _open = false;
                    LoomaDiscovery.Reset();
                    LoomaLevel.BypassLockOnce = true;
                    SceneManager.LoadScene(l.scene);
                }
                GUI.enabled = true;
            }
        }

        static System.Collections.Generic.List<string> _unis;
        static readonly System.Collections.Generic.Dictionary<string, bool> _exists = new System.Collections.Generic.Dictionary<string, bool>();
        static readonly System.Collections.Generic.Dictionary<string, LoomaLayout> _cache = new System.Collections.Generic.Dictionary<string, LoomaLayout>();
        static LoomaLayout Cached(string u, int n)
        {
            string key = u + n;
            if (!_cache.TryGetValue(key, out var l)) _cache[key] = l = LoomaLayout.Load(u, n);
            return l;
        }

        static LoomaLayout FirstLevel(string u)
        {
            for (int n = 1; n <= LoomaProgress.LevelsPerUniverse; n++) if (_exists.TryGetValue(u + n, out bool e) && e) return Cached(u, n);
            return null;
        }
    }
}
