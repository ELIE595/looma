using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Pouvoirs des personnages (première version jouable, provisoire). Les univers dont la fiche nomme des pouvoirs ont
    /// un ou deux boutons en bas à droite ; chaque pouvoir a un temps de recharge.
    /// Effets : révélation (repères lumineux au-dessus des espèces à découvrir, les animaux cachés sortent), marée forcée,
    /// pluie fine (gouttes sur toute l'eau), courant ascendant ou réparation (grande onde qui repart du centre).
    /// Les vrais effets de la fiche (chemins dans le reflet, fossiles, îles flottantes, mécanismes) viendront avec les décors.
    /// </summary>
    public class LoomaPowers : MonoBehaviour
    {
        enum Effect { Reveal, Tide, Rain, Surge }

        struct Power
        {
            public string character; public string[] name; public Effect effect; public float cooldown;
        }

        static readonly Dictionary<string, Power[]> ByUniverse = new Dictionary<string, Power[]>
        {
            { "mangrove_world", new[] { P("Tegra", "Marée", "Tide", "Marea", Effect.Tide, 30f) } },
            { "amberfen", new[] { P("Hadassa", "Mémoire d'ambre", "Amber memory", "Memoria de ámbar", Effect.Reveal, 25f) } },
            { "moonlit_lake", new[] { P("Kira", "Vision de lune", "Moon vision", "Visión de luna", Effect.Reveal, 25f),
                                      P("Nima", "Reflet de lune", "Moon reflection", "Reflejo de luna", Effect.Surge, 20f) } },
            { "deep_blue", new[] { P("Keys", "Carte lumineuse", "Light map", "Mapa luminoso", Effect.Reveal, 25f),
                                   P("Kevin", "Sonar", "Sonar", "Sonar", Effect.Surge, 15f) } },
            { "forgotten_waters", new[] { P("Emile", "Échos du passé", "Echoes of the past", "Ecos del pasado", Effect.Reveal, 25f),
                                          P("Benji", "Réparation", "Repair", "Reparación", Effect.Surge, 20f) } },
            { "skyfall_springs", new[] { P("Van", "Courant ascendant", "Updraft", "Corriente ascendente", Effect.Surge, 20f),
                                         P("Leya", "Pluie fine", "Gentle rain", "Lluvia fina", Effect.Rain, 25f) } },
        };

        static Power P(string c, string fr, string en, string es, Effect e, float cd) =>
            new Power { character = c, name = new[] { fr, en, es }, effect = e, cooldown = cd };

        public static bool HasPowers(string universe) => ByUniverse.ContainsKey(universe);

        Power[] _powers;
        float[] _ready;
        readonly List<Vector3> _marks = new List<Vector3>();
        float _markTimer, _rainTimer;
        Camera _cam;
        Texture2D _dot;
        GUIStyle _btn, _small;
        float _styleScale;

        void Start()
        {
            if (LoomaLayout.Current == null || !ByUniverse.TryGetValue(LoomaLayout.Current.universe, out _powers)) { enabled = false; return; }
            _ready = new float[_powers.Length];
            _cam = Camera.main;
            _dot = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f)) / 16f;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.75f) * 6f) + Mathf.Clamp01(1f - d * 3f);
                    _dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(ring)));
                }
            _dot.Apply();
        }

        void OnDisable() { LoomaHud.ExternalRects.Clear(); }

        void Use(int i)
        {
            if (Time.time < _ready[i]) return;
            _ready[i] = Time.time + _powers[i].cooldown;
            LoomaAudio.Play("reward", 0.7f, 0.02f);
            var water = LoomaWater.Instance;
            Vector3 c = new Vector3(LoomaTerrainShape.PoolCenter.x, LoomaTerrainShape.WaterLevel, LoomaTerrainShape.PoolCenter.y);
            switch (_powers[i].effect)
            {
                case Effect.Reveal:
                    LoomaAmbientFauna.Instance?.Reveal(_marks, true);
                    _markTimer = 8f;
                    water?.Disturb(c, 1.2f, -0.12f);
                    break;
                case Effect.Tide:
                    LoomaTide.Instance?.Force();
                    water?.Disturb(c, 2f, 0.1f);
                    break;
                case Effect.Rain:
                    _rainTimer = 6f;
                    break;
                case Effect.Surge:
                    water?.Disturb(c, 1.6f, -0.25f);
                    LoomaEvents.RaiseWave(c, 1.5f, true); // les animaux réagissent comme à une grande onde
                    LoomaAmbientFauna.Instance?.Reveal(_marks, false);
                    _markTimer = 4f;
                    break;
            }
        }

        void Update()
        {
            if (_markTimer > 0f) _markTimer -= Time.deltaTime;
            if (_rainTimer > 0f)
            {
                _rainTimer -= Time.deltaTime;
                var water = LoomaWater.Instance;
                var r = LoomaTerrainShape.WaterRect;
                for (int k = 0; k < 3; k++)
                {
                    var p = new Vector3(Random.Range(r.xMin, r.xMax), 0f, Random.Range(r.yMin, r.yMax));
                    if (LoomaTerrainShape.WaterDepth(p.x, p.z) > 0.05f) water?.Disturb(p, 0.12f, -0.03f);
                }
                if (_rainTimer <= 0f) { LoomaAmbientFauna.Instance?.Reveal(_marks, true); _markTimer = 6f; } // après la pluie, les animaux sortent
            }
        }

        void OnGUI()
        {
            if (_powers == null || LoomaSplash.Active) return;
            bool portrait = Screen.height > Screen.width;
            float s = Mathf.Max(0.5f, portrait ? Screen.width / 420f : Screen.height / 720f);
            if (_btn == null || Mathf.Abs(s - _styleScale) > 0.01f)
            {
                _styleScale = s;
                _btn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(17 * s), fontStyle = FontStyle.Bold, wordWrap = true };
                _small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * s), alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            }

            // Repères au-dessus des espèces à découvrir
            if (_markTimer > 0f && _cam != null)
            {
                float a = Mathf.Clamp01(_markTimer / 1.5f), pulse = 1f + 0.15f * Mathf.Sin(Time.time * 6f);
                var c = GUI.color;
                GUI.color = new Color(1f, 0.92f, 0.45f, a);
                foreach (var w in _marks)
                {
                    var sp = _cam.WorldToScreenPoint(w + Vector3.up * 0.25f);
                    if (sp.z < 0f) continue;
                    float d = 64f * s * pulse;
                    GUI.DrawTexture(new Rect(sp.x - d * 0.5f, Screen.height - sp.y - d * 0.5f, d, d), _dot);
                }
                GUI.color = c;
            }

            // Boutons de pouvoirs (en bas à droite, au-dessus de la zone sûre)
            Rect safe = Screen.safeArea;
            float bw = 210f * s, bh = 62f * s, gap = 10f * s;
            float x = safe.xMax - 16f * s - bw, y = Screen.height - safe.yMin - 16f * s - bh;
            // Portrait : les boutons se partagent le bas de l'écran, côte à côte, à portée de pouce.
            if (portrait) bw = Mathf.Min(210f * s, (safe.width - 32f * s - gap * (_powers.Length - 1)) / _powers.Length);
            LoomaHud.ExternalRects.Clear();
            for (int i = _powers.Length - 1; i >= 0; i--)
            {
                var r = portrait ? new Rect(safe.xMax - 16f * s - (_powers.Length - i) * bw - (_powers.Length - 1 - i) * gap, y, bw, bh) : new Rect(x, y, bw, bh);
                LoomaHud.ExternalRects.Add(r);
                float left = _ready[i] - Time.time;
                bool ok = left <= 0f;
                GUI.enabled = ok;
                string label = _powers[i].character + "\n" + _powers[i].name[(int)LoomaLoc.Current] + (ok ? "" : $"  ({Mathf.CeilToInt(left)} s)");
                if (GUI.Button(r, label, _btn)) Use(i);
                GUI.enabled = true;
                if (!portrait) y -= bh + gap;
            }
        }
    }
}
