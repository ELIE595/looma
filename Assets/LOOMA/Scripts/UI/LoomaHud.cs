using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>Interface de jeu compacte : progression, commandes, découvertes et fin de niveau.</summary>
    public class LoomaHud : MonoBehaviour
    {
        static readonly List<Rect> UiRects = new List<Rect>();

        GUIStyle _title, _small, _body, _button, _cardTitle, _cardLatin, _hint, _journalItem, _journalSelected;
        GUIStyle _journalCompactItem, _journalCompactSelected;
        Texture2D _panel, _panelLight, _accent;
        readonly List<string> _hints = new List<string>(5);
        float _scale;

        SpeciesInfo _card;
        SpeciesInfo _journalSelection;
        float _cardTimer;
        bool _completeShown, _completeDismissed;
        bool _journalOpen, _hasJournalSelection;
        float _hintTimer;
        int _hintIndex;
        float _fps, _fpsAccum;
        int _fpsFrames;

        public static bool IsModalOpen { get; private set; }

        public static bool IsOverUI(Vector2 screenPos)
        {
            var point = new Vector2(screenPos.x, Screen.height - screenPos.y);
            foreach (var rect in UiRects)
                if (rect.Contains(point)) return true;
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
            _journalOpen = false;
            IsModalOpen = false;
        }

        void OnDestroy()
        {
            if (_panel != null) Destroy(_panel);
            if (_panelLight != null) Destroy(_panelLight);
            if (_accent != null) Destroy(_accent);
        }

        void OnDiscovered(SpeciesInfo species) { _card = species; _cardTimer = 7f; }
        void OnCompleted() { _completeShown = true; }

        void Update()
        {
            _cardTimer -= Time.unscaledDeltaTime;
            _hintTimer -= Time.unscaledDeltaTime;
            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            if (_fpsAccum >= 0.5f)
            {
                _fps = _fpsFrames / _fpsAccum;
                _fpsAccum = 0f;
                _fpsFrames = 0;
            }
        }

        Texture2D Tex(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        void EnsureStyles()
        {
            if (_title != null) return;
            _panel = Tex(new Color(0.035f, 0.13f, 0.12f, 0.9f));
            _panelLight = Tex(new Color(0.96f, 0.99f, 0.96f, 0.98f));
            _accent = Tex(new Color(0.39f, 0.88f, 0.72f));
            _title = Style(22, FontStyle.Bold, Color.white);
            _small = Style(15, FontStyle.Normal, new Color(0.84f, 0.92f, 0.88f));
            _body = Style(18, FontStyle.Normal, new Color(0.12f, 0.25f, 0.21f));
            _cardTitle = Style(25, FontStyle.Bold, new Color(0.05f, 0.36f, 0.29f));
            _cardLatin = Style(15, FontStyle.Italic, new Color(0.32f, 0.47f, 0.41f));
            _button = Style(17, FontStyle.Bold, Color.white);
            _hint = Style(18, FontStyle.Bold, Color.white);
            _journalItem = new GUIStyle(_button) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
            _journalSelected = new GUIStyle(_journalItem);
            _journalCompactItem = new GUIStyle(_journalItem) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _journalCompactSelected = new GUIStyle(_journalSelected) { fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _journalItem.padding = new RectOffset(14, 8, 6, 6);
            _journalSelected.padding = new RectOffset(14, 8, 6, 6);
            _body.wordWrap = true;
            _button.alignment = TextAnchor.MiddleCenter;
            _hint.alignment = TextAnchor.MiddleCenter;
            _button.normal.background = _panel;
            _button.hover.background = _panel;
            _button.active.background = _accent;
            _button.normal.textColor = Color.white;
            _button.hover.textColor = Color.white;
            _button.active.textColor = new Color(0.05f, 0.3f, 0.25f);
            _journalItem.normal.background = _panel;
            _journalItem.hover.background = _panel;
            _journalItem.active.background = _accent;
            _journalItem.normal.textColor = Color.white;
            _journalItem.hover.textColor = Color.white;
            _journalItem.active.textColor = new Color(0.05f, 0.3f, 0.25f);
            _journalSelected.normal.background = _accent;
            _journalSelected.hover.background = _accent;
            _journalSelected.active.background = _accent;
            _journalSelected.normal.textColor = new Color(0.05f, 0.3f, 0.25f);
            _journalSelected.hover.textColor = _journalSelected.normal.textColor;
            _journalSelected.active.textColor = _journalSelected.normal.textColor;
        }

        GUIStyle Style(int size, FontStyle weight, Color color)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = weight,
                normal = { textColor = color },
            };
        }

        void Register(Rect rect)
        {
            UiRects.Add(new Rect(rect.x * _scale, rect.y * _scale, rect.width * _scale, rect.height * _scale));
        }

        void OnGUI()
        {
            EnsureStyles();
            UiRects.Clear();
            _scale = Mathf.Max(0.5f, Screen.height / 720f);
            float width = Screen.width / _scale, height = Screen.height / _scale;

            Rect safe = Screen.safeArea;
            float left = safe.xMin / _scale + 18f;
            float top = (Screen.height - safe.yMax) / _scale + 14f;
            float right = width - (Screen.width - safe.xMax) / _scale - 18f;
            float bottom = (Screen.height - safe.yMin) / _scale + 18f;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_scale, _scale, 1f));

            if (_journalOpen)
                DrawJournal(width, height);
            else
            {
                bool compact = right - left < 720f;
                DrawProgress(left, top, right - left);
                DrawControls(right, top + (compact ? 96f : 0f));
                DrawHint(width, height, bottom);
                if (_cardTimer > 0f) DrawCard(width, height, bottom);
                if (_completeShown && !_completeDismissed && _cardTimer <= 1.5f)
                    DrawComplete(width, height, left, right);
            }
            if (!_journalOpen && Debug.isDebugBuild)
                Shadowed(new Rect(left, height - bottom + 2f, 120f, 22f), Mathf.RoundToInt(_fps) + " FPS", _small);

            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        void DrawProgress(float left, float top, float availableWidth)
        {
            bool compact = availableWidth < 720f;
            Rect panel = new Rect(left, top, compact ? availableWidth : 410f, compact ? 84f : 112f);
            GUI.DrawTexture(panel, _panel);
            GUI.DrawTexture(new Rect(panel.x, panel.y, 4f, panel.height), _accent);
            if (compact)
            {
                Shadowed(new Rect(left + 12f, top + 8f, panel.width - 24f, 22f),
                    LoomaLoc.Get("world") + "  ·  " + LoomaLoc.Get("level"), _small);
                GUI.Label(new Rect(left + 12f, top + 32f, panel.width - 24f, 18f),
                    string.Format(LoomaLoc.Get("collection_progress"), LoomaDiscovery.Count, LoomaDiscovery.Total), _small);
                for (int i = 0; i < LoomaDiscovery.All.Length; i++)
                {
                    SpeciesInfo species = LoomaDiscovery.All[i];
                    Color color = LoomaDiscovery.IsFound(species.id) ? species.color : new Color(1f, 1f, 1f, 0.24f);
                    GUI.color = color;
                    GUI.DrawTexture(new Rect(left + 12f + i * 19f, top + 59f, 10f, 10f), _accent);
                }
                GUI.color = Color.white;
                return;
            }

            Shadowed(new Rect(left + 18f, top + 12f, 374f, 28f),
                LoomaLoc.Get("world") + "  ·  " + LoomaLoc.Get("level"), _title);
            GUI.Label(new Rect(left + 18f, top + 46f, 374f, 21f),
                string.Format(LoomaLoc.Get("collection_progress"), LoomaDiscovery.Count, LoomaDiscovery.Total), _small);

            float dotSize = 12f;
            float dotGap = 23f;
            for (int i = 0; i < LoomaDiscovery.All.Length; i++)
            {
                SpeciesInfo species = LoomaDiscovery.All[i];
                Color color = LoomaDiscovery.IsFound(species.id) ? species.color : new Color(1f, 1f, 1f, 0.24f);
                GUI.color = color;
                GUI.DrawTexture(new Rect(left + 18f + i * dotGap, top + 78f, dotSize, dotSize), _accent);
            }
            GUI.color = Color.white;
        }

        void DrawControls(float right, float top)
        {
            Rect journal = new Rect(right - 260f, top, 100f, 46f);
            Rect language = new Rect(right - 150f, top, 66f, 46f);
            Rect audio = new Rect(right - 76f, top, 76f, 46f);
            Register(journal);
            Register(language);
            Register(audio);
            if (GUI.Button(journal, LoomaLoc.Get("journal_button"), _button))
                ToggleJournal();
            if (GUI.Button(language, LoomaLoc.LangLabel, _button)) LoomaLoc.Next();
            if (GUI.Button(audio, LoomaAudio.IsMuted ? "♪ ×" : "♪", _button)) LoomaAudio.ToggleMute();
        }

        void ToggleJournal()
        {
            _journalOpen = !_journalOpen;
            IsModalOpen = _journalOpen;
            if (!_journalOpen) return;

            _hasJournalSelection = LoomaDiscovery.All.Length > 0;
            for (int i = 0; i < LoomaDiscovery.All.Length; i++)
            {
                if (!LoomaDiscovery.IsFound(LoomaDiscovery.All[i].id)) continue;
                _journalSelection = LoomaDiscovery.All[i];
                return;
            }
            if (_hasJournalSelection) _journalSelection = LoomaDiscovery.All[0];
        }

        void DrawJournal(float width, float height)
        {
            var screen = new Rect(0f, 0f, width, height);
            Register(screen);
            GUI.color = new Color(0f, 0.08f, 0.07f, 0.72f);
            GUI.DrawTexture(screen, _panel);
            GUI.color = Color.white;

            float panelWidth = Mathf.Min(920f, width - 36f);
            float panelHeight = Mathf.Min(500f, height - 36f);
            var panel = new Rect((width - panelWidth) * 0.5f, (height - panelHeight) * 0.5f, panelWidth, panelHeight);
            Register(panel);
            GUI.DrawTexture(panel, _panelLight);
            GUI.DrawTexture(new Rect(panel.x, panel.y, 5f, panel.height), _accent);

            GUI.Label(new Rect(panel.x + 26f, panel.y + 18f, panel.width - 190f, 34f),
                LoomaLoc.Get("home_collection"), _cardTitle);
            GUI.Label(new Rect(panel.x + 26f, panel.y + 54f, panel.width - 190f, 24f),
                string.Format(LoomaLoc.Get("collection_progress"), LoomaDiscovery.Count, LoomaDiscovery.Total), _cardLatin);

            var close = new Rect(panel.xMax - 132f, panel.y + 20f, 106f, 42f);
            Register(close);
            if (GUI.Button(close, LoomaLoc.Get("journal_close"), _button))
            {
                _journalOpen = false;
                IsModalOpen = false;
                return;
            }

            float contentTop = panel.y + 94f;
            float contentHeight = panel.height - 118f;
            float inset = 24f;
            bool compact = panel.width < 620f;
            float listX = panel.x + inset;
            float detailX;
            float detailWidth;
            float detailTop;
            float detailHeight;
            if (compact)
            {
                float tileGap = 5f;
                float tileWidth = (panel.width - inset * 2f - tileGap * 2f) / 3f;
                for (int i = 0; i < LoomaDiscovery.All.Length; i++)
                {
                    SpeciesInfo species = LoomaDiscovery.All[i];
                    bool found = LoomaDiscovery.IsFound(species.id);
                    bool selected = _hasJournalSelection && _journalSelection.id == species.id;
                    string label = found
                        ? "● " + LoomaLoc.Get(species.key)
                        : "○ " + string.Format(LoomaLoc.Get("journal_species_slot"), i + 1);
                    var tile = new Rect(listX + (i % 3) * (tileWidth + tileGap),
                        contentTop + (i / 3) * 47f, tileWidth, 42f);
                    if (GUI.Button(tile, label, selected ? _journalCompactSelected : _journalCompactItem))
                    {
                        _journalSelection = species;
                        _hasJournalSelection = true;
                    }
                }
                detailX = listX;
                detailWidth = panel.width - inset * 2f;
                detailTop = contentTop + 102f;
                detailHeight = contentHeight - 102f;
            }
            else
            {
                float listWidth = Mathf.Min(330f, panel.width * 0.39f);
                GUI.DrawTexture(new Rect(listX, contentTop, listWidth, contentHeight), _panel);
                for (int i = 0; i < LoomaDiscovery.All.Length; i++)
                {
                    SpeciesInfo species = LoomaDiscovery.All[i];
                    bool found = LoomaDiscovery.IsFound(species.id);
                    bool selected = _hasJournalSelection && _journalSelection.id == species.id;
                    string label = found
                        ? "●  " + LoomaLoc.Get(species.key)
                        : "○  " + string.Format(LoomaLoc.Get("journal_species_slot"), i + 1);
                    var row = new Rect(listX + 8f, contentTop + 12f + i * 50f, listWidth - 16f, 44f);
                    if (GUI.Button(row, label, selected ? _journalSelected : _journalItem))
                    {
                        _journalSelection = species;
                        _hasJournalSelection = true;
                    }
                }
                detailX = listX + listWidth + 22f;
                detailWidth = panel.xMax - inset - detailX;
                detailTop = contentTop;
                detailHeight = contentHeight;
            }

            var detail = new Rect(detailX, detailTop, detailWidth, detailHeight);
            GUI.color = new Color(0.08f, 0.32f, 0.24f, 0.24f);
            GUI.DrawTexture(new Rect(detail.x, detail.y, 3f, detail.height), _accent);
            GUI.color = Color.white;

            if (!_hasJournalSelection) return;
            bool revealed = LoomaDiscovery.IsFound(_journalSelection.id);
            string title = revealed ? LoomaLoc.Get(_journalSelection.key) : LoomaLoc.Get("journal_hidden");
            GUI.Label(new Rect(detail.x + 24f, detail.y + 18f, detail.width - 44f, 40f), title, _cardTitle);
            if (revealed)
            {
                GUI.Label(new Rect(detail.x + 24f, detail.y + 62f, detail.width - 44f, 24f), _journalSelection.latin, _cardLatin);
                GUI.Label(new Rect(detail.x + 24f, detail.y + 102f, detail.width - 44f, detail.height - 120f),
                    LoomaLoc.Get(_journalSelection.key + "_fact"), _body);
            }
            else
            {
                GUI.Label(new Rect(detail.x + 24f, detail.y + 74f, detail.width - 44f, detail.height - 90f),
                    LoomaLoc.Get("journal_prompt"), _body);
            }
        }

        void Shadowed(Rect rect, string text, GUIStyle style)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.42f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
            style.normal.textColor = old;
            GUI.Label(rect, text, style);
        }

        void DrawHint(float width, float height, float bottom)
        {
            _hints.Clear();
            if (!LoomaGestures.UsedTap) _hints.Add("hint_tap");
            if (!LoomaGestures.UsedLong) _hints.Add("hint_long");
            if (!LoomaGestures.UsedDrag) _hints.Add("hint_drag");
            if (LoomaDiscovery.Count == 0) _hints.Add("hint_animal");
            if (!LoomaGestures.UsedCamera && LoomaGestures.UsedTap) _hints.Add("hint_camera");
            if (_hints.Count == 0 || _cardTimer > 0f) return;
            if (_hintTimer <= 0f) { _hintTimer = 5f; _hintIndex++; }

            string text = LoomaLoc.Get(_hints[_hintIndex % _hints.Count]);
            float alpha = Mathf.Clamp01(Mathf.Min(_hintTimer, 5f - _hintTimer) * 2f);
            float hintWidth = Mathf.Min(620f, width - 36f);
            var rect = new Rect((width - hintWidth) * 0.5f, height - bottom - 60f, hintWidth, 48f);
            Register(rect);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, _panel);
            GUI.Label(rect, text, _hint);
            GUI.color = Color.white;
        }

        void DrawCard(float width, float height, float bottom)
        {
            float cardWidth = Mathf.Min(560f, width - 36f);
            float cardHeight = 184f;
            var rect = new Rect((width - cardWidth) * 0.5f, height - bottom - cardHeight, cardWidth, cardHeight);
            Register(rect);
            GUI.color = Color.white;
            GUI.DrawTexture(rect, _panelLight);
            GUI.color = _card.color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, 8f, rect.height), _accent);
            GUI.color = Color.white;

            GUI.Label(new Rect(rect.x + 24f, rect.y + 12f, cardWidth - 118f, 22f), LoomaLoc.Get("new_species"), _cardLatin);
            GUI.Label(new Rect(rect.x + 24f, rect.y + 34f, cardWidth - 48f, 34f), LoomaLoc.Get(_card.key), _cardTitle);
            GUI.Label(new Rect(rect.x + 24f, rect.y + 69f, cardWidth - 48f, 22f), _card.latin, _cardLatin);
            GUI.Label(new Rect(rect.x + 24f, rect.y + 94f, cardWidth - 48f, 76f), LoomaLoc.Get(_card.key + "_fact"), _body);

            Rect dismiss = new Rect(rect.xMax - 86f, rect.y + 10f, 70f, 32f);
            Register(dismiss);
            if (GUI.Button(dismiss, LoomaLoc.Get("dismiss"), _button)) _cardTimer = 0f;
        }

        void DrawComplete(float width, float height, float left, float right)
        {
            GUI.color = new Color(0f, 0.08f, 0.07f, 0.58f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), _panel);
            GUI.color = Color.white;

            float dialogWidth = Mathf.Min(520f, right - left - 32f);
            float dialogHeight = 260f;
            var rect = new Rect((width - dialogWidth) * 0.5f, (height - dialogHeight) * 0.5f, dialogWidth, dialogHeight);
            Register(rect);
            GUI.DrawTexture(rect, _panelLight);
            var title = new GUIStyle(_cardTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 32 };
            GUI.Label(new Rect(rect.x + 12f, rect.y + 18f, rect.width - 24f, 44f), LoomaLoc.Get("complete_title"), title);
            var body = new GUIStyle(_body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(rect.x + 28f, rect.y + 70f, rect.width - 56f, 70f), LoomaLoc.Get("complete_body"), body);

            float buttonGap = 12f;
            float buttonWidth = (rect.width - 48f - buttonGap) * 0.5f;
            Rect replay = new Rect(rect.x + 24f, rect.y + 174f, buttonWidth, 56f);
            Rect keepExploring = new Rect(replay.xMax + buttonGap, replay.y, buttonWidth, 56f);
            if (GUI.Button(replay, LoomaLoc.Get("replay"), _button))
            {
                LoomaDiscovery.Reset();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (GUI.Button(keepExploring, LoomaLoc.Get("continue"), _button))
                _completeDismissed = true;
        }
    }
}
