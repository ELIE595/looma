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
        /// <summary>Zones d'interface d'autres composants (boutons de pouvoirs), en pixels écran IMGUI : les gestes y sont ignorés.</summary>
        public static readonly List<Rect> ExternalRects = new List<Rect>();

        GUIStyle _title, _small, _body, _button, _cardTitle, _cardLatin;
        Texture2D _panel, _panelLight, _star;
        bool _tasksOpen;
        float _scale, _contentTop;
        bool _portrait;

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
            foreach (var r in ExternalRects) if (r.Contains(p)) return true;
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
            _star = StarTex(64);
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
            // Portrait (le jeu se joue à la verticale) : référence 420 unités de large ; paysage : 720 de haut.
            _portrait = Screen.height > Screen.width;
            _scale = Mathf.Max(0.5f, _portrait ? Screen.width / 420f : Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));
            float w = Screen.width / _scale, h = Screen.height / _scale;

            // Zone sûre (encoche des téléphones)
            Rect safe = Screen.safeArea;
            float left = safe.xMin / _scale + 16f, top = (Screen.height - safe.yMax) / _scale + 12f;
            float right = w - (Screen.width - safe.xMax) / _scale - 16f;

            // Titre + compteur « Découvertes 3/5 » (+ rares) + liste de tâches dépliable.
            // Portrait : les boutons Carte / langue occupent la première ligne, le titre passe dessous.
            float top0 = top;
            if (_portrait) top += 52f;
            if (_portrait)
            {
                var ts = new GUIStyle(_title) { wordWrap = false, clipping = TextClipping.Clip, fontSize = Mathf.Min(_title.fontSize, 24) };
                Shadowed(new Rect(left, top, right - left, 30), LoomaLayout.Current.UniverseName, ts);
                Shadowed(new Rect(left, top + 26, right - left, 26), LoomaLayout.Current.Title, _small);
                top += 26f;
            }
            else Shadowed(new Rect(left, top, 600, 34), LoomaLayout.Current.UniverseName + "  ·  " + LoomaLayout.Current.Title, _title);
            string counter = string.Format(LoomaLoc.Get("discoveries_count"), LoomaDiscovery.Count, LoomaDiscovery.Total);
            if (LoomaDiscovery.RareTotal > 0) counter += "     " + string.Format(LoomaLoc.Get("rare_count"), LoomaDiscovery.RareCount, LoomaDiscovery.RareTotal);
            Shadowed(new Rect(left, top + 34, right - left, 26), counter, _small);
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
            foreach (var s in LoomaDiscovery.Rare)
            {
                var c = GUI.color;
                GUI.color = LoomaDiscovery.IsRareFound(s.id) ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(x, top + 62, 22, 22), _star);
                GUI.color = c;
                x += 26;
            }
            var tasksRect = new Rect(x + 8, top + 58, 116, 30);
            if (_portrait && tasksRect.xMax > right) tasksRect = new Rect(left, top + 90, 116, 30);
            Register(tasksRect);
            if (Btn(tasksRect, LoomaLoc.Get("tasks") + (_tasksOpen ? " ▴" : " ▾"), SmallButton())) _tasksOpen = !_tasksOpen;
            if (_tasksOpen) DrawTasks(left, tasksRect.yMax + 6, right - left);

            // Langue
            var langRect = new Rect(right - 84, top0, 84, 44);
            Register(langRect);
            if (Btn(langRect, LoomaLoc.LangLabel, _button)) LoomaLoc.Next();

            // Retour à la carte du monde (scène LOOMA_App), seulement si elle est dans le jeu
            if (Application.CanStreamedLevelBeLoaded(LoomaApp.SceneName))
            {
                var mapRect = _portrait ? new Rect(left, top0, 120, 44) : new Rect(right - 84 - 10 - 120, top0, 120, 44);
                Register(mapRect);
                if (Btn(mapRect, "< " + LoomaLoc.Get("map_button"), _button))
                {
                    LoomaApp.OpenUniverse = LoomaLayout.Current.universe;
                    LoomaApp.OpenOnMap = true;
                    LoomaDiscovery.Reset();
                    SceneManager.LoadScene(LoomaApp.SceneName);
                }
            }

            // Marée (Mangrove World)
            if (LoomaTide.Active)
            {
                string tide = LoomaTide.Level01 > 0.66f ? LoomaLoc.Get("tide_high") : LoomaTide.Level01 < 0.33f ? LoomaLoc.Get("tide_low") : LoomaLoc.Get("tide_mid");
                if (_portrait) Shadowed(new Rect(left, tasksRect.yMax + 4, right - left, 26), tide, _small);
                else Shadowed(new Rect(right - 300, top + 52, 300, 26), tide, new GUIStyle(_small) { alignment = TextAnchor.MiddleRight });
            }

            _contentTop = top + 130f;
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

        GUIStyle _smallButton;
        GUIStyle SmallButton()
        {
            if (_smallButton == null) _smallButton = new GUIStyle(_button) { fontSize = 16 };
            return _smallButton;
        }

        void DrawTasks(float left, float top, float maxWidth = 380f)
        {
            int rows = LoomaDiscovery.Total + LoomaDiscovery.RareTotal;
            var r = new Rect(left, top, Mathf.Min(380f, maxWidth), 14 + rows * 28);
            Register(r);
            GUI.DrawTexture(r, _panel);
            float y = top + 7;
            var st = new GUIStyle(_small) { fontSize = 17 };
            foreach (var s in LoomaDiscovery.All)
            {
                bool found = LoomaDiscovery.IsFound(s.id);
                Check(new Rect(left + 10, y + 4, 18, 18), found, s.color);
                var c = st.normal.textColor;
                if (found) st.normal.textColor = new Color(0.75f, 0.95f, 0.85f);
                GUI.Label(new Rect(left + 36, y, r.width - 40, 26), string.Format(LoomaLoc.Get("task_find"), LoomaLoc.Get(s.key)), st);
                st.normal.textColor = c;
                y += 28;
            }
            foreach (var s in LoomaDiscovery.Rare)
            {
                bool found = LoomaDiscovery.IsRareFound(s.id);
                var c = GUI.color;
                GUI.color = found ? new Color(1f, 0.82f, 0.25f) : new Color(1f, 1f, 1f, 0.4f);
                GUI.DrawTexture(new Rect(left + 8, y + 2, 22, 22), _star);
                GUI.color = c;
                GUI.Label(new Rect(left + 36, y, r.width - 40, 26), found ? LoomaLoc.Get(s.key) : LoomaLoc.Get("rare_unknown"), st);
                y += 28;
            }
        }

        void Check(Rect r, bool on, Color color)
        {
            var c = GUI.color;
            GUI.color = on ? color : new Color(1f, 1f, 1f, 0.5f);
            GUI.DrawTexture(r, _panelLight);
            if (!on) { GUI.color = new Color(0.04f, 0.18f, 0.14f, 1f); GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), _panelLight); }
            GUI.color = c;
        }

        /// <summary>Étoile à 5 branches dessinée par le code (pas de dépendance à une police).</summary>
        static Texture2D StarTex(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Atan2(u, v), r = Mathf.Sqrt(u * u + v * v);
                    float k = Mathf.Repeat(a / (Mathf.PI * 2f) * 5f, 1f);
                    float edge = Mathf.Lerp(0.95f, 0.42f, Mathf.Abs(k - 0.5f) * -2f + 1f);
                    float alpha = Mathf.Clamp01((edge - r) * n * 0.5f);
                    px[y * n + x] = new Color(1f, 1f, 1f, alpha);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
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
            float hw = Mathf.Min(600f, w - 24f);
            // Portrait : le conseil s'affiche sous le haut de l'écran, loin des doigts et des boutons de pouvoirs.
            var r = _portrait ? new Rect(w * 0.5f - hw * 0.5f, _contentTop, hw, 58) : new Rect(w * 0.5f - 300, h - 92, 600, 46);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(r, _panel);
            var st = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontSize = 20, wordWrap = true };
            GUI.Label(r, text, st);
            GUI.color = c;
        }

        void DrawCard(float w, float h)
        {
            float a = Mathf.Clamp01(Mathf.Min(_cardTimer, 5.5f - _cardTimer) * 3f);
            float cw = Mathf.Min(540f, w - 24f);
            var r = _portrait ? new Rect(w * 0.5f - cw * 0.5f, _contentTop, cw, 200) : new Rect(w * 0.5f - 270, h - 230, 540, 170);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(r, _panelLight);
            GUI.color = new Color(_card.color.r, _card.color.g, _card.color.b, a);
            GUI.DrawTexture(new Rect(r.x, r.y, 10, r.height), _panelLight);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + 26, r.y + 10, r.width - 40, 24), LoomaLoc.Get(LoomaDiscovery.IsRareFound(_card.id) ? "rare_label" : "new_species"), _cardLatin);
            GUI.Label(new Rect(r.x + 26, r.y + 32, r.width - 40, 34), LoomaLoc.Get(_card.key), _cardTitle);
            GUI.Label(new Rect(r.x + 26, r.y + 66, r.width - 40, 22), _card.latin, _cardLatin);
            GUI.Label(new Rect(r.x + 26, r.y + 92, r.width - 50, r.height - 98), LoomaLoc.Get(_card.key + "_fact"), _body);
            GUI.color = c;
        }

        void DrawComplete(float w, float h)
        {
            string next = LoomaLayout.Current.nextScene;
            bool hasNext = !string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next);
            float pw = _portrait ? w - 24f : hasNext ? 720f : 520f;
            float ph = _portrait ? 300f + (hasNext ? 3 : 2) * 64f : 350f;
            var r = new Rect(w * 0.5f - pw * 0.5f, h * 0.5f - ph * 0.5f, pw, ph);
            Register(r);
            GUI.DrawTexture(r, _panelLight);
            var t = new GUIStyle(_cardTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 34 };
            GUI.Label(new Rect(r.x, r.y + 14, r.width, 44), LoomaLoc.Get("complete_title"), t);
            // étoiles (découvertes uniquement, sans chrono)
            int stars = LoomaDiscovery.Stars;
            for (int i = 0; i < 3; i++)
            {
                var c = GUI.color;
                GUI.color = i < stars ? new Color(1f, 0.78f, 0.15f) : new Color(0.6f, 0.65f, 0.62f, 0.5f);
                float sz = i == 1 ? 64f : 52f;
                GUI.DrawTexture(new Rect(r.x + r.width * 0.5f - 100 + i * 70 - sz * 0.5f + 30, r.y + 64 + (i == 1 ? 0 : 8), sz, sz), _star);
                GUI.color = c;
            }
            var b = new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(r.x + 30, r.y + 134, r.width - 60, 54), LoomaLayout.Current.CompleteText, b);
            var sh = new GUIStyle(_cardTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
            GUI.Label(new Rect(r.x, r.y + 190, r.width, 30), string.Format(LoomaLoc.Get("shards_gain"), LoomaLevel.ShardsGainedThisRun, LoomaProgress.Shards), sh);
            if (stars < 3) GUI.Label(new Rect(r.x + 30, r.y + 222, r.width - 60, 30), LoomaLoc.Get("stars_hint"), new GUIStyle(_cardLatin) { alignment = TextAnchor.MiddleCenter });
            // Boutons : côte à côte en paysage, empilés (pleine largeur) en portrait.
            Rect B(int i, float pwid) => _portrait ? new Rect(r.x + 20, r.y + 262 + i * 64, r.width - 40, 56) : new Rect(r.x + 30 + i * 240, r.y + 262, pwid, 56);
            if (Btn(B(0, 220), LoomaLoc.Get("replay"), _button))
            {
                LoomaDiscovery.Reset();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (Btn(B(1, 220), LoomaLoc.Get("continue"), _button)) _completeDismissed = true;
            if (hasNext && Btn(B(2, 180), LoomaLoc.Get("next_level") + " ›", _button))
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
