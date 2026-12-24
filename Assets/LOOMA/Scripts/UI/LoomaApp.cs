using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Looma
{
    /// <summary>
    /// Application LOOMA (scène LOOMA_App, première scène du jeu) : écran d'ouverture Stony AI Production, menu principal,
    /// carte du monde isométrique (11 îles, une par univers), fiche d'univers (6 niveaux), carnet des espèces, réglages, crédits.
    /// Formes et textes provisoires (concept_review) : la carte est construite par code en attendant les vrais décors.
    /// L'interface (accueil, mondes, niveaux, équipe, carnet, profil, réglages, crédits) est dessinée par LoomaAppUI,
    /// sur le design system LOOMA (LoomaTheme, LoomaUIKit). Cette classe garde la carte 3D et sa caméra.
    /// Pensée pour un téléphone tenu à la verticale (décision d'Elie du 10/12/2026), et utilisable en paysage :
    /// la carte se reconstruit quand le téléphone tourne.
    /// </summary>
    public class LoomaApp : MonoBehaviour, ILoomaMapHost
    {
        public const string SceneName = "LOOMA_App";

        /// <summary>Écran à ouvrir au prochain chargement de la scène (bouton « Carte » d'un niveau).</summary>
        public static string OpenUniverse;
        public static bool OpenOnMap;

        public Shader litShader;

        LoomaAppUI _ui;
        bool _drift = true;        // promenade lente de la caméra sur l'accueil
        string _focusU; float _focusOff; // dernier univers montré (repris si le téléphone tourne)

        Camera _cam;
        readonly Dictionary<string, Vector3> _islands = new Dictionary<string, Vector3>();
        float _camX, _camXTarget, _minX, _maxX, _homeX;
        // Axe de défilement de la carte sur le sol : vers la droite en paysage, vers le haut de l'écran en portrait.
        Vector3 _axis = Vector3.right, _side = Vector3.forward;
        bool _mapPortrait;
        const float MapPitch = 32f;
        static bool ScreenPortrait => UnityEngine.Screen.height > UnityEngine.Screen.width;

        static readonly Dictionary<string, LoomaLayout> _layCache = new Dictionary<string, LoomaLayout>();
        static LoomaLayout Lay(string u, int n)
        {
            string key = u + n;
            if (_layCache.TryGetValue(key, out var l)) return l;
            l = LoomaLayout.Exists(u, n) ? LoomaLayout.Load(u, n) : null;
            _layCache[key] = l;
            return l;
        }

        // ------------------------------------------------------------------ Démarrage

        void Start()
        {
            LoomaMusic.PlayHome();         // musique dès le lancement : « Le chemin de la repentance »
            LoomaContentSync.StartOnce();  // mises à jour de l'espace admin (désactivé tant qu'aucun serveur n'est en ligne)
            Application.targetFrameRate = PlayerPrefs.GetInt("looma_quality_30fps", 0) == 1 ? 30 : 60;
            Time.timeScale = 1f;           // au cas où l'on revient d'un niveau mis en pause
            LoomaWebProfile.Apply();               // navigateur : profil allégé, 30 i/s
            LoomaWebProfile.SetShadowDistance(90f); // carte : ombres sur toute la vue
            if (LoomaAudio.Instance == null) gameObject.AddComponent<LoomaAudio>().Init();
            BuildMap();
            _ui = new LoomaAppUI(this);
            if (!string.IsNullOrEmpty(OpenUniverse)) _ui.OpenUniverse(OpenUniverse);
            else if (OpenOnMap) _ui.Open(LoomaAppUI.Page.Worlds, false);
            OpenOnMap = false; OpenUniverse = null;
        }

        // ------------------------------------------------------------------ Carte isométrique (formes provisoires)

        void BuildMap()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.84f, 1f);     // ciel bleu : ombres bleutées et claires
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.72f, 0.82f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.5f, 0.62f); // le dessous des îles reçoit la lumière des nuages
            RenderSettings.fog = false;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            _cam = new GameObject("MapCamera").AddComponent<Camera>();
            _cam.orthographic = true;
            _mapPortrait = ScreenPortrait;
            _cam.orthographicSize = _mapPortrait ? 7.5f : 6f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.36f, 0.70f, 0.96f); // ciel bleu (#5CB3F5) : îles flottantes
            _cam.nearClipPlane = 0.1f; _cam.farClipPlane = 200f;
            _cam.transform.rotation = Quaternion.Euler(MapPitch, 45f, 0f);
            _axis = Quaternion.Euler(0f, 45f, 0f) * (_mapPortrait ? Vector3.forward : Vector3.right);
            _side = Quaternion.Euler(0f, 45f, 0f) * (_mapPortrait ? Vector3.right : Vector3.forward);

            if (litShader == null) { Debug.LogWarning("[LOOMA] Carte : shader manquant, carte non construite."); return; }
            var mat = new Material(litShader) { name = "LOOMA_Map" };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_WindStrength", 0f);
            mat.SetFloat("_CausticStrength", 0f);
            mat.SetFloat("_WaterLevel", -100f);
            mat.SetFloat("_Smoothness", 0.2f);
            mat.SetFloat("_Cull", (float)CullMode.Off); // formes simples vues de haut : deux faces

            var b = new MeshBuilder();
            var rng = new System.Random(11);
            // Villages des îles (maisons, moulin, phare, ponton, barques) : éléments animés rangés sous « MapProps ».
            LoomaMapProps.Clear();
            var props = new GameObject("MapProps").transform;
            var toCam = Quaternion.Euler(0f, 45f, 0f) * Vector3.back;
            var vrng = new System.Random(23);
            float R(float a, float c) => a + (float)rng.NextDouble() * (c - a);
            var order = LoomaLayout.UniverseOrder;
            Vector3 prev = Vector3.zero;
            for (int i = 0; i < order.Length; i++)
            {
                string u = order[i];
                var lay = Lay(u, 1);
                // Les îles suivent un chemin en zigzag : de gauche à droite en paysage, de bas en haut en portrait.
                var p = _mapPortrait ? _axis * (i * 5.2f) + _side * ((i % 2 == 0 ? -1f : 1f) * 1.25f)
                                     : _axis * (i * 3.6f) + _side * ((i % 2 == 0 ? 1f : -1f) * 2.2f);
                _islands[u] = p;
                bool open = LoomaProgress.IsUnlocked(u, 1);
                Color grass = lay != null ? lay.palette.grassTint : new Color(0.5f, 0.7f, 0.4f);
                Color water = lay != null ? lay.palette.waterShallow : new Color(0.3f, 0.8f, 0.8f);
                if (!open) { float g = grass.grayscale; grass = Color.Lerp(grass, new Color(g, g, g), 0.65f) * 0.85f; }
                grass.a = 0f; water.a = 0f;
                Color rock = open ? new Color(0.58f, 0.52f, 0.45f, 0f) : new Color(0.45f, 0.45f, 0.45f, 0f);
                float r = 1.55f;
                LoomaMapProps.AddFloatingRock(b, p, r, i * 7 + 3, rock); // dessous rocheux suspendu dans le ciel
                b.AddTube(p, p + Vector3.up * 0.18f, r * 1.02f, r * 0.96f, 12, grass, grass, false);
                b.AddDisc(Matrix4x4.TRS(p + Vector3.up * 0.18f, Quaternion.identity, Vector3.one), r * 0.97f, 16, 0f, 0f, grass, grass * 0.92f, 0f); // dessus herbeux
                // petit lac au centre
                b.AddDisc(Matrix4x4.TRS(p + new Vector3(0.15f, 0.21f, 0.1f), Quaternion.identity, Vector3.one), r * 0.42f, 14, 0f, 0f, water, water * 0.9f, 0f);
                if (open)
                {
                    LoomaMapProps.AddVillage(b, props, mat, p, r, 0.18f, -0.6f, i, u, toCam, vrng, sky: true);
                    // Montagne de l'univers (21/12) : sur le côté opposé au phare ou au moulin, entre les maisons et le lac.
                    float baseAng = Mathf.Atan2(-toCam.z, -toCam.x);
                    float pa = baseAng - (Mathf.PI * 0.5f + 0.5f) * (i % 2 == 0 ? 1f : -1f);
                    var pk = p + new Vector3(Mathf.Cos(pa), 0f, Mathf.Sin(pa)) * (r * 0.62f) + Vector3.up * 0.18f;
                    LoomaLandscapeKit.MapPeak(b, pk, r * 0.36f, u == "frozen_highlands" || u == "skyfall_springs" || u == "wild_jungle" ? 1.05f : 0.8f,
                                              LoomaLandscapeKit.StyleFor(u), 40 + i);
                    int trees = u == "deep_blue" || u == "coral_kingdom" ? 1 : 3;
                    Color leaf = Color.Lerp(grass, new Color(0.15f, 0.4f, 0.2f, 0f), 0.45f);
                    for (int t = 0; t < trees; t++)
                    {
                        float a = R(0f, Mathf.PI * 2f), d = R(r * 0.6f, r * 0.85f);
                        var tp = p + new Vector3(Mathf.Cos(a) * d, 0.18f, Mathf.Sin(a) * d);
                        float h = R(0.5f, 0.85f);
                        b.AddTube(tp, tp + Vector3.up * h * 0.4f, 0.05f, 0.04f, 5, new Color(0.4f, 0.28f, 0.18f, 0f), new Color(0.4f, 0.28f, 0.18f, 0f));
                        b.AddTube(tp + Vector3.up * h * 0.3f, tp + Vector3.up * h * 1.2f, h * 0.32f, 0.02f, 7, leaf * 0.85f, leaf, false);
                    }
                }
                // pont de corde et de planches vers l'île précédente
                if (i > 0) LoomaMapProps.AddRopeBridge(b, prev, p, r, 0.18f);
                // oiseaux au-dessus des îles ouvertes
                if (open && i % 2 == 0) LoomaMapProps.AddBird(props, mat, p + Vector3.up * 1.6f, 1.3f, 0.45f + i * 0.03f, i * 1.7f);
                prev = p;
            }
            AddObject("Islands", b, mat, true);

            // Mer de nuages sous la chaîne d'îles, et quelques nuages qui dérivent entre elles.
            var clouds = new MeshBuilder();
            var crng = new System.Random(5);
            float C(float a, float c) => a + (float)crng.NextDouble() * (c - a);
            float len = (order.Length - 1) * (_mapPortrait ? 5.2f : 3.6f);
            for (float t = -6f; t < len + 6f; t += 2.2f)
                for (int k = -1; k <= 1; k++)
                    LoomaMapProps.AddCloudBlob(clouds, _axis * (t + C(-0.6f, 0.6f)) + _side * (k * 3.6f + C(-0.8f, 0.8f)) + Vector3.up * C(-4.6f, -3.9f),
                                               C(1.1f, 1.8f), (int)(t * 10f) + k * 1000 + 3000);
            AddObject("CloudSea", clouds, mat, false);
            for (int k = 0; k < order.Length; k++)
            {
                var cp = _axis * (k * (_mapPortrait ? 5.2f : 3.6f) + 2.4f) + _side * ((k % 2 == 0 ? 1f : -1f) * 3.4f) + Vector3.up * C(-0.8f, 0.9f);
                LoomaMapProps.AddDriftingCloud(props, mat, cp, C(0.7f, 1.1f), _side, 700 + k * 13);
            }

            // Limites du défilement : de la première à la dernière île, sur l'axe de défilement.
            _minX = Vector3.Dot(_islands[order[0]], _axis);
            _maxX = Vector3.Dot(_islands[order[order.Length - 1]], _axis);
            if (_mapPortrait)
            {
                // Portrait : la première île s'affiche dans le bas de l'écran, la dernière dans le haut (pas de mer vide).
                float off = _cam.orthographicSize * 0.45f / Mathf.Sin(MapPitch * Mathf.Deg2Rad);
                _minX += off; _maxX = Mathf.Max(_minX, _maxX - off);
            }
            // On ouvre la carte sur l'univers le plus avancé débloqué.
            string last = order[0];
            foreach (var u in order) if (LoomaProgress.IsUnlocked(u, 1)) last = u;
            _homeX = _camX = _camXTarget = Mathf.Clamp(Vector3.Dot(_islands[last], _axis), _minX, _maxX);
            PlaceCamera();
        }

        void AddObject(string name, MeshBuilder b, Material m, bool shadows)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        void PlaceCamera()
        {
            if (_cam == null) return;
            Vector3 focus = _axis * _camX;
            _cam.transform.position = focus - _cam.transform.forward * 40f;
        }

        void Update()
        {
            if (_cam != null && ScreenPortrait != _mapPortrait) BuildMapAgain(); // le téléphone a tourné
            // Accueil : la caméra reste sur la dernière île ouverte et se balance doucement (plus de traversée de toute la chaîne).
            if (_drift) _camXTarget = Mathf.Clamp(_homeX + Mathf.Sin(Time.unscaledTime * 0.18f) * 1.2f, _minX, _maxX);
            _camX = Mathf.Lerp(_camX, _camXTarget, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            PlaceCamera();
            LoomaMapProps.Animate(Time.unscaledTime); // ailes des moulins, barques qui se balancent
        }

        // ------------------------------------------------------------------ Interface (LoomaAppUI)

        void OnGUI()
        {
            if (LoomaSplash.Active || _ui == null || LoomaTestScreen.IsOpen) return; // l'écran Test couvre le menu
            GUI.depth = 10;
            _ui.OnGUI();
        }

        // ILoomaMapHost : ce que l'interface demande à la carte

        public void FocusUniverse(string universe, float screenOffset01 = 0f)
        {
            if (_cam == null) return;
            if (string.IsNullOrEmpty(universe) || !_islands.TryGetValue(universe, out var p)) { _drift = true; _focusU = null; return; }
            _drift = false; _focusU = universe; _focusOff = screenOffset01;
            // décalage en fraction de l'étendue visible le long de l'axe de défilement
            float span = _mapPortrait ? _cam.orthographicSize * 2f / Mathf.Sin(MapPitch * Mathf.Deg2Rad) : _cam.orthographicSize * 2f * _cam.aspect;
            _camXTarget = Vector3.Dot(p, _axis) - screenOffset01 * span;
        }

        public bool IslandScreenPos(string universe, out Vector2 guiPos)
        {
            guiPos = default;
            if (_cam == null || !_islands.TryGetValue(universe, out var p)) return false;
            Vector3 sp = _cam.WorldToScreenPoint(p + Vector3.up * 0.3f);
            if (sp.z < 0f) return false;
            guiPos = new Vector2(sp.x, UnityEngine.Screen.height - sp.y);
            return true;
        }

        public void RebuildMap() => BuildMapAgain();

        void BuildMapAgain()
        {
            foreach (var n in new[] { "Sea", "CloudSea", "Islands", "Sun", "MapCamera", "MapProps" }) { var go = GameObject.Find(n); if (go != null) Destroy(go); }
            _islands.Clear();
            BuildMap();
            if (!_drift && _focusU != null) { FocusUniverse(_focusU, _focusOff); _camX = _camXTarget; PlaceCamera(); }
        }
    }
}
