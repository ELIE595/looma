using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>
    /// Interface minimale du prototype (IMGUI, aucune dépendance) : titre du niveau, compteur d'espèces,
    /// conseils de gestes, fiche de découverte, écran de fin, choix de langue, compteur d'images/s.
    /// L'interface définitive sera faite en UI Toolkit avec la charte graphique LOOMA.
    /// </summary>
    public class LoomaHud : MonoBehaviour
    {
        static readonly List<Rect> UiRects = new List<Rect>();

        GUIStyle _title, _small, _body, _button, _cardTitle, _cardLatin;
        Texture2D _panel, _panelLight;
        float _scale;

        SpeciesInfo _card;
        float _cardTimer;
        bool _completeShown, _completeDismissed;
        float _hintTimer;
        int _hintIndex;
        float _fps, _fpsAccum; int _fpsFrames;

        public static bool IsOverUI(Vector2 screenPos)
        {
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y);
            foreach (var r in UiRects) if (r.Contains(p)) return true;
            return false;
        }

        void OnEnable()
        {
            LoomaDiscovery.Discovered += OnDiscovered;
            LoomaDiscovery.Completed += OnCompleted;
        }

        void OnDisable()
        {
            LoomaDiscovery.Discovered -= OnDiscovered;
            LoomaDiscovery.Completed -= OnCompleted;
            UiRects.Clear();
        }

        void OnDiscovered(SpeciesInfo s) { _card = s; _cardTimer = 5.5f; }
        void OnCompleted() { _completeShown = true; }

        void Update()
        {
            _cardTimer -= Time.unscaledDeltaTime;
            _hintTimer -= Time.unscaledDeltaTime;
            _fpsAccum += Time.unscaledDeltaTime; _fpsFrames++;
            if (_fpsAccum >= 0.5f) { _fps = _fpsFrames / _fpsAccum; _fpsAccum = 0f; _fpsFrames = 0; }
        }

        Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void EnsureStyles()
        {
            if (_title != null) return;
            _panel = Tex(new Color(0.04f, 0.18f, 0.14f, 0.62f));
            _panelLight = Tex(new Color(0.96f, 0.99f, 0.96f, 0.92f));
            _title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 17, normal = { textColor = new Color(0.9f, 1f, 0.95f) } };
            _body = new GUIStyle(GUI.skin.label) { fontSize = 19, wordWrap = true, normal = { textColor = new Color(0.1f, 0.25f, 0.2f) } };
            _cardTitle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.05f, 0.4f, 0.32f) } };
            _cardLatin = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.3f, 0.45f, 0.4f) } };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            _button.normal.background = _panel; _button.hover.background = _panel; _button.active.background = _panelLight;
            _button.normal.textColor = Color.white; _button.hover.textColor = Color.white; _button.active.textColor = new Color(0.05f, 0.3f, 0.25f);
        }

        void Register(Rect r) => UiRects.Add(new Rect(r.x * _scale, r.y * _scale, r.width * _scale, r.height * _scale));

        void Shadowed(Rect r, string text, GUIStyle s)
        {
            var c = s.normal.textColor;
            s.normal.textColor = new Color(0f, 0f, 0f, 0.45f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, s);
            s.normal.textColor = c;
            GUI.Label(r, text, s);
        }

        void OnGUI()
        {
            EnsureStyles();
            UiRects.Clear();
            _scale = Mathf.Max(0.5f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            // Zone sûre (encoche des téléphones)
            Rect safe = Screen.safeArea;
            float left = safe.xMin / _scale + 16f, top = (Screen.height - safe.yMax) / _scale + 12f;
            float right = w - (Screen.width - safe.xMax) / _scale - 16f;

            // Titre + compteur
            Shadowed(new Rect(left, top, 600, 34), LoomaLayout.Current.UniverseName + "  ·  " + LoomaLayout.Current.Title, _title);
            Shadowed(new Rect(left, top + 34, 600, 26), string.Format(LoomaLoc.Get("species_count"), LoomaDiscovery.Count, LoomaDiscovery.Total), _small);
            float x = left;
            foreach (var s in LoomaDiscovery.All)
            {
                bool found = LoomaDiscovery.IsFound(s.id);
                var c = GUI.color;
                GUI.color = found ? s.color : new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(x, top + 64, 18, 18), found ? _panelLight : _panel);
                GUI.color = c;
                x += 24;
            }

            // Langue
            var langRect = new Rect(right - 84, top, 84, 44);
            Register(langRect);
            if (Btn(langRect, LoomaLoc.LangLabel, _button)) LoomaLoc.Next();

            // Conseils
            DrawHint(w, h);

            // Fiche de découverte
            if (_cardTimer > 0f) DrawCard(w, h);

            // Fin du niveau
            if (_completeShown && !_completeDismissed && _cardTimer <= 1.5f) DrawComplete(w, h);

            // Images par seconde (utile pour les tests sur téléphone)
            Shadowed(new Rect(left, h - 30, 300, 24), Mathf.RoundToInt(_fps) + " fps  ·  " + LoomaLoc.Get("prototype"), _small);

            GUI.matrix = Matrix4x4.identity;
        }

        void DrawHint(float w, float h)
        {
            var hints = new List<string>();
            if (!LoomaGestures.UsedTap) hints.Add("hint_tap");
            if (!LoomaGestures.UsedLong) hints.Add("hint_long");
            if (!LoomaGestures.UsedDrag) hints.Add("hint_drag");
            if (LoomaDiscovery.Count == 0) hints.Add("hint_animal");
            if (!LoomaGestures.UsedCamera && LoomaGestures.UsedTap) hints.Add("hint_camera");
            if (hints.Count == 0 || _cardTimer > 0f) return;
            if (_hintTimer <= 0f) { _hintTimer = 4.5f; _hintIndex++; }
            string text = LoomaLoc.Get(hints[_hintIndex % hints.Count]);
            float a = Mathf.Clamp01(Mathf.Min(_hintTimer, 4.5f - _hintTimer) * 2f);
            var r = new Rect(w * 0.5f - 300, h - 92, 600, 46);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(r, _panel);
            var st = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            GUI.Label(r, text, st);
            GUI.color = c;
        }

        void DrawCard(float w, float h)
        {
            float a = Mathf.Clamp01(Mathf.Min(_cardTimer, 5.5f - _cardTimer) * 3f);
            var r = new Rect(w * 0.5f - 270, h - 230, 540, 170);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(r, _panelLight);
            GUI.color = new Color(_card.color.r, _card.color.g, _card.color.b, a);
            GUI.DrawTexture(new Rect(r.x, r.y, 10, r.height), _panelLight);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 26, r.y + 10, 500, 24), LoomaLoc.Get("new_species"), _cardLatin);
            GUI.Label(new Rect(r.x + 26, r.y + 32, 500, 34), LoomaLoc.Get(_card.key), _cardTitle);
            GUI.Label(new Rect(r.x + 26, r.y + 66, 500, 22), _card.latin, _cardLatin);
            GUI.Label(new Rect(r.x + 26, r.y + 92, 490, 70), LoomaLoc.Get(_card.key + "_fact"), _body);
            GUI.color = c;
        }

        void DrawComplete(float w, float h)
        {
            string next = LoomaLayout.Current.nextScene;
            bool hasNext = !string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next);
            float pw = hasNext ? 720f : 520f;
            var r = new Rect(w * 0.5f - pw * 0.5f, h * 0.5f - 130, pw, 260);
            Register(r);
            GUI.DrawTexture(r, _panelLight);
            var t = new GUIStyle(_cardTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 34 };
            GUI.Label(new Rect(r.x, r.y + 18, r.width, 44), LoomaLoc.Get("complete_title"), t);
            var b = new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(r.x + 30, r.y + 70, r.width - 60, 70), LoomaLayout.Current.CompleteText, b);
            if (Btn(new Rect(r.x + 30, r.y + 170, 220, 56), LoomaLoc.Get("replay"), _button))
            {
                LoomaDiscovery.Reset();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (Btn(new Rect(r.x + 270, r.y + 170, 220, 56), LoomaLoc.Get("continue"), _button)) _completeDismissed = true;
            if (hasNext && Btn(new Rect(r.x + 510, r.y + 170, 180, 56), LoomaLoc.Get("next_level") + " ›", _button))
            {
                LoomaDiscovery.Reset();
                SceneManager.LoadScene(next);
            }
        }

        /// <summary>Bouton de l'interface avec son de clic (ui_click, son provisoire en attendant les vrais sons).</summary>
        static bool Btn(Rect r, string text, GUIStyle style)
        {
            if (!GUI.Button(r, text, style)) return false;
            LoomaAudio.Play("ui_click", 0.8f, 0.03f);
            return true;
        }
    }
}
