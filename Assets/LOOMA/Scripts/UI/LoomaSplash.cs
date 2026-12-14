using UnityEngine;

namespace Looma
{
    /// <summary>Écran d'accueil qui révèle le diorama et laisse le joueur lancer son exploration.</summary>
    public class LoomaSplash : MonoBehaviour
    {
        public static bool Active { get; private set; }

        Texture2D _logo, _scrim, _surface, _accent, _track;
        GUIStyle _brand, _eyebrow, _title, _body, _button, _control, _panelTitle, _number, _caption;
        GUIStyle _compactTitle, _compactBody;
        float _alpha = 1f;
        bool _started;

        void Awake()
        {
            _logo = Resources.Load<Texture2D>("Branding/stony_ai_logo");
            _scrim = Texture(Color.black);
            _surface = Texture(new Color(0.035f, 0.13f, 0.12f, 0.94f));
            _accent = Texture(new Color(0.39f, 0.88f, 0.72f));
            _track = Texture(new Color(1f, 1f, 1f, 0.15f));
            Active = true;
        }

        void OnDestroy()
        {
            Active = false;
            if (_scrim != null) Destroy(_scrim);
            if (_surface != null) Destroy(_surface);
            if (_accent != null) Destroy(_accent);
            if (_track != null) Destroy(_track);
        }

        void Update()
        {
            if (!_started) return;
            _alpha = Mathf.MoveTowards(_alpha, 0f, Time.unscaledDeltaTime * 2f);
            if (_alpha <= 0f) Destroy(this);
        }

        Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        void EnsureStyles()
        {
            if (_title != null) return;
            _brand = Style(25, FontStyle.Bold, new Color(0.96f, 1f, 0.97f));
            _eyebrow = Style(15, FontStyle.Bold, new Color(0.48f, 0.91f, 0.76f));
            _title = Style(48, FontStyle.Bold, Color.white);
            _body = Style(20, FontStyle.Normal, new Color(0.84f, 0.91f, 0.88f));
            _button = Style(21, FontStyle.Bold, new Color(0.025f, 0.15f, 0.12f));
            _control = Style(15, FontStyle.Bold, Color.white);
            _panelTitle = Style(17, FontStyle.Bold, Color.white);
            _number = Style(38, FontStyle.Bold, new Color(0.48f, 0.91f, 0.76f));
            _caption = Style(15, FontStyle.Normal, new Color(0.75f, 0.85f, 0.81f));
            _compactTitle = new GUIStyle(_title) { fontSize = 32 };
            _compactBody = new GUIStyle(_body) { fontSize = 16 };
            _eyebrow.alignment = TextAnchor.MiddleLeft;
            _title.wordWrap = true;
            _body.wordWrap = true;
            _caption.wordWrap = true;
            _number.alignment = TextAnchor.MiddleRight;
            _button.alignment = TextAnchor.MiddleCenter;
            _control.alignment = TextAnchor.MiddleCenter;
            _control.normal.background = _surface;
            _control.hover.background = _surface;
            _control.active.background = _accent;
            _button.normal.background = _accent;
            _button.hover.background = _accent;
            _button.active.background = _accent;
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

        void OnGUI()
        {
            if (!Active) return;
            EnsureStyles();

            float scale = Mathf.Max(0.5f, Screen.height / 720f);
            float width = Screen.width / scale, height = Screen.height / scale;
            Rect safe = Screen.safeArea;
            float left = safe.xMin / scale + 28f;
            float right = width - (Screen.width - safe.xMax) / scale - 28f;
            float top = (Screen.height - safe.yMax) / scale + 20f;
            float bottom = (Screen.height - safe.yMin) / scale + 20f;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
            GUI.depth = -100;

            GUI.color = new Color(0.015f, 0.08f, 0.075f, 0.77f * _alpha);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), _scrim);

            DrawHeader(left, right, top, height);
            DrawWelcome(left, right, top, height, bottom);

            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        void DrawHeader(float left, float right, float top, float height)
        {
            bool compact = right - left < 620f;
            float logoSize = Mathf.Clamp(height * 0.075f, 38f, 56f);
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.DrawTexture(new Rect(left, top, logoSize, logoSize), _surface);
            if (_logo != null)
                GUI.DrawTexture(new Rect(left + 4f, top + 4f, logoSize - 8f, logoSize - 8f), _logo, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(left + logoSize + 12f, top, compact ? 86f : 150f, 32f), "LOOMA", _brand);
            if (!compact)
                GUI.Label(new Rect(left + logoSize + 12f, top + 27f, 220f, 22f), LoomaLoc.Get("world") + "  ·  01", _caption);

            float buttonY = top + 4f;
            float soundWidth = compact ? 48f : 112f;
            float langWidth = compact ? 52f : 64f;
            Rect sound = new Rect(right - soundWidth, buttonY, soundWidth, 42f);
            Rect language = new Rect(sound.x - langWidth - 10f, buttonY, langWidth, 42f);
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            if (GUI.Button(language, LoomaLoc.LangLabel, _control)) LoomaLoc.Next();
            string soundLabel = compact
                ? (LoomaAudio.IsMuted ? "♪ ×" : "♪")
                : LoomaLoc.Get(LoomaAudio.IsMuted ? "audio_off" : "audio_on");
            if (GUI.Button(sound, soundLabel, _control))
                LoomaAudio.ToggleMute();
        }

        void DrawWelcome(float left, float right, float top, float height, float bottom)
        {
            float available = right - left;
            if (available < 620f)
            {
                DrawCompactWelcome(left, available, top, height, bottom);
                return;
            }

            float panelWidth = Mathf.Min(390f, available * 0.38f);
            float gap = Mathf.Min(38f, available * 0.05f);
            float textWidth = available - panelWidth - gap;
            float contentTop = top + 112f;
            float cardTop = contentTop + 6f;
            float cardHeight = Mathf.Min(330f, height - cardTop - bottom - 30f);
            float textY = contentTop + 16f;

            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.Label(new Rect(left, textY, textWidth, 26f), LoomaLoc.Get("home_eyebrow"), _eyebrow);
            GUI.Label(new Rect(left, textY + 36f, textWidth, 132f), LoomaLoc.Get("home_title"), _title);
            GUI.Label(new Rect(left, textY + 176f, textWidth, 92f), LoomaLoc.Get("home_body"), _body);

            float buttonWidth = Mathf.Min(390f, textWidth);
            Rect play = new Rect(left, textY + 286f, buttonWidth, 64f);
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            if (GUI.Button(play, LoomaLoc.Get("home_play") + "   →", _button))
            {
                _started = true;
            }
            GUI.Label(new Rect(left, play.yMax + 14f, textWidth, 25f), LoomaLoc.Get("home_gesture_hint"), _caption);

            float cardX = right - panelWidth;
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.DrawTexture(new Rect(cardX, cardTop, panelWidth, cardHeight), _surface);
            GUI.DrawTexture(new Rect(cardX, cardTop, 4f, cardHeight), _accent);
            GUI.Label(new Rect(cardX + 24f, cardTop + 20f, panelWidth - 48f, 28f), LoomaLoc.Get("home_level"), _eyebrow);
            GUI.Label(new Rect(cardX + 24f, cardTop + 52f, panelWidth - 48f, 34f), LoomaLoc.Get("level"), _panelTitle);
            GUI.DrawTexture(new Rect(cardX + 24f, cardTop + 105f, panelWidth - 48f, 1f), _track);
            GUI.Label(new Rect(cardX + 24f, cardTop + 126f, panelWidth - 48f, 30f), LoomaLoc.Get("home_collection"), _panelTitle);
            GUI.Label(new Rect(cardX + 24f, cardTop + 156f, panelWidth - 116f, 30f), LoomaLoc.Get("home_collection_hint"), _caption);
            GUI.Label(new Rect(cardX + panelWidth - 105f, cardTop + 145f, 78f, 54f), LoomaDiscovery.Total.ToString("00"), _number);

            float dotsWidth = panelWidth - 48f;
            float dotGap = Mathf.Min(28f, dotsWidth / LoomaDiscovery.Total);
            float dotSize = Mathf.Min(12f, dotGap * 0.55f);
            float dotY = cardTop + 220f;
            for (int i = 0; i < LoomaDiscovery.All.Length; i++)
            {
                Color dotColor = LoomaDiscovery.IsFound(LoomaDiscovery.All[i].id)
                    ? LoomaDiscovery.All[i].color
                    : new Color(1f, 1f, 1f, 0.22f);
                GUI.color = new Color(dotColor.r, dotColor.g, dotColor.b, dotColor.a * _alpha);
                GUI.DrawTexture(new Rect(cardX + 24f + i * dotGap, dotY, dotSize, dotSize), _accent);
            }

            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.Label(new Rect(cardX + 24f, cardTop + 252f, panelWidth - 48f, 42f), LoomaLoc.Get("home_card_footer"), _caption);
        }

        void DrawCompactWelcome(float left, float available, float top, float height, float bottom)
        {
            float contentTop = top + 78f;
            float contentWidth = available;
            GUI.color = new Color(1f, 1f, 1f, _alpha);
            GUI.Label(new Rect(left, contentTop, contentWidth, 22f), LoomaLoc.Get("home_eyebrow"), _eyebrow);
            GUI.Label(new Rect(left, contentTop + 26f, contentWidth, 84f), LoomaLoc.Get("home_title"), _compactTitle);
            GUI.Label(new Rect(left, contentTop + 112f, contentWidth, 74f), LoomaLoc.Get("home_body"), _compactBody);

            float buttonWidth = Mathf.Min(390f, contentWidth);
            Rect play = new Rect(left, contentTop + 194f, buttonWidth, 58f);
            if (GUI.Button(play, LoomaLoc.Get("home_play") + "   →", _button))
                _started = true;
            GUI.Label(new Rect(left, play.yMax + 8f, contentWidth, 24f), LoomaLoc.Get("home_gesture_hint"), _caption);

            float cardWidth = contentWidth;
            float cardHeight = 158f;
            float cardTop = Mathf.Min(contentTop + 288f, height - bottom - cardHeight - 12f);
            GUI.DrawTexture(new Rect(left, cardTop, cardWidth, cardHeight), _surface);
            GUI.DrawTexture(new Rect(left, cardTop, 4f, cardHeight), _accent);
            GUI.Label(new Rect(left + 18f, cardTop + 10f, cardWidth - 36f, 22f), LoomaLoc.Get("home_level"), _eyebrow);
            GUI.Label(new Rect(left + 18f, cardTop + 34f, cardWidth - 36f, 28f), LoomaLoc.Get("level"), _panelTitle);
            GUI.Label(new Rect(left + 18f, cardTop + 72f, cardWidth - 112f, 24f), LoomaLoc.Get("home_collection"), _panelTitle);
            GUI.Label(new Rect(left + 18f, cardTop + 96f, cardWidth - 112f, 34f), LoomaLoc.Get("home_collection_hint"), _caption);
            GUI.Label(new Rect(left + cardWidth - 88f, cardTop + 72f, 68f, 44f), LoomaDiscovery.Total.ToString("00"), _number);

            float dotGap = Mathf.Min(28f, (cardWidth - 36f) / LoomaDiscovery.Total);
            float dotSize = Mathf.Min(12f, dotGap * 0.55f);
            for (int i = 0; i < LoomaDiscovery.All.Length; i++)
            {
                Color dotColor = LoomaDiscovery.IsFound(LoomaDiscovery.All[i].id)
                    ? LoomaDiscovery.All[i].color
                    : new Color(1f, 1f, 1f, 0.22f);
                GUI.color = new Color(dotColor.r, dotColor.g, dotColor.b, dotColor.a * _alpha);
                GUI.DrawTexture(new Rect(left + 18f + i * dotGap, cardTop + 139f, dotSize, dotSize), _accent);
            }
        }
    }
}
