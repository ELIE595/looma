using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>
    /// Affichage « vivant » d'un personnage dans l'interface (fiche de mission, nouveau personnage, collection).
    ///
    /// Deux rendus, choisis tout seuls :
    ///  - 3D : si un modèle existe dans Resources/Characters/Models/&lt;code&gt; (ex. CHR_11.prefab ou CHR_11.fbx),
    ///    il est rendu dans une petite scène isolée (lumière principale chaude, lumière de remplissage, contre-jour
    ///    turquoise), avec son Animator (états « Idle », « Wave », « Cheer » s'ils existent) ou, sans Animator,
    ///    une respiration douce. On peut le faire tourner au doigt ; il revient de trois quarts quand on lâche.
    ///  - 2,5D : sinon, le portrait de la planche, animé (respiration, léger balancement, ombre au sol,
    ///    contour lumineux, petit saut quand on le touche).
    /// Rien à changer dans les écrans quand les modèles 3D arrivent : il suffit de les déposer dans le dossier.
    /// </summary>
    public static class LoomaCharacterView
    {
        public const string ModelsFolder = "Characters/Models/";

        /// <summary>Calque réservé à la petite scène des personnages (aucun autre objet ne l'utilise).</summary>
        public const int StageLayer = 31;

        static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, float> Hops = new Dictionary<string, float>();

        /// <summary>Vrai si un modèle 3D existe pour ce personnage.</summary>
        public static bool Has3D(LoomaMissions.Character c) => Model(c) != null;

        static GameObject Model(LoomaMissions.Character c)
        {
            if (c == null || string.IsNullOrEmpty(c.code)) return null;
            if (!Models.TryGetValue(c.code, out var go)) Models[c.code] = go = Resources.Load<GameObject>(ModelsFolder + c.code);
            // Navigateur : les modèles arrivent à part, après le démarrage (portrait en attendant).
            if (go == null && LoomaCharacterBundles.Enabled) go = LoomaCharacterBundles.Get(c.code);
            return go;
        }

        /// <summary>
        /// Dessine le personnage dans <paramref name="r"/> (pieds en bas du cadre). <paramref name="big"/> : vue principale
        /// (3D si disponible, contour lumineux) ; sinon vignette légère. <paramref name="dim"/> : personnage pas encore retrouvé.
        /// </summary>
        public static void Draw(Rect r, LoomaMissions.Character c, Texture portrait, string key, bool big, bool dim = false, bool interactive = true)
        {
            if (c == null) return;
            var e = Event.current;
            if (interactive && !K.Blocked && e.type == EventType.MouseDown && r.Contains(e.mousePosition)) Poke(key, c);

            if (big && !dim && Model(c) != null && LoomaCharacterStage.Draw(r, c, Model(c), key, interactive)) return;
            if (portrait == null || e.type != EventType.Repaint) return;
            DrawPortrait(r, portrait, key, big, dim);
        }

        /// <summary>Fait sauter le personnage (et jouer « Wave » sur un modèle 3D).</summary>
        public static void Poke(string key, LoomaMissions.Character c = null)
        {
            Hops[key] = Time.unscaledTime;
            LoomaCharacterStage.Poke(c);
        }

        static void DrawPortrait(Rect r, Texture tex, string key, bool big, bool dim)
        {
            // Cadre « ScaleToFit », pieds posés en bas.
            float aspect = tex.width / Mathf.Max(1f, (float)tex.height);
            float h = r.height, w = h * aspect;
            if (w > r.width) { w = r.width; h = w / aspect; }
            float t = Time.unscaledTime + (key.GetHashCode() & 255) * 0.05f;

            // Saut quand on le touche : montée, petit écrasement à l'atterrissage.
            float hop = 0f, squash = 0f;
            if (Hops.TryGetValue(key, out float t0))
            {
                float k = (Time.unscaledTime - t0) / 0.5f;
                if (k >= 0f && k < 1f)
                {
                    hop = Mathf.Sin(Mathf.Min(k / 0.8f, 1f) * Mathf.PI) * 0.07f * h;
                    if (k > 0.75f) squash = Mathf.Sin((k - 0.75f) / 0.25f * Mathf.PI) * 0.035f;
                }
            }

            float breathe = 1f + 0.011f * Mathf.Sin(t * 2.2f);
            float sy = breathe - squash, sx = 1f / Mathf.Sqrt(breathe) + squash * 0.8f;
            var feet = new Vector2(r.center.x, r.yMax);

            // Ombre au sol (rétrécit pendant le saut).
            float sh = 1f - hop / Mathf.Max(1f, 0.07f * h) * 0.35f;
            float swd = w * 0.95f * sh, shh = Mathf.Max(T.U(6f), w * 0.16f) * sh;
            K.Tex(new Rect(feet.x - swd * 0.5f, feet.y - shh * 0.62f, swd, shh), LoomaUITextures.SoftDot(), new Color(0f, 0.05f, 0.04f, dim ? 0.25f : 0.42f));

            var m = GUI.matrix;
            var pivot = new Vector2(feet.x, feet.y - hop);
            GUIUtility.RotateAroundPivot(Mathf.Sin(t * 0.9f) * 1.1f, pivot);
            GUIUtility.ScaleAroundPivot(new Vector2(sx, sy), pivot);
            var pr = new Rect(feet.x - w * 0.5f, feet.y - hop - h, w, h);

            var gc = GUI.color;
            if (big && !dim)
            {
                // Halo doux autour de la silhouette (effet « figurine ») : le portrait décalé, éclairci et transparent, tout autour.
                float o = Mathf.Max(1.5f, T.U(2.2f));
                var halo = new Color(1f, 1f, 0.94f, 0.32f * gc.a);
                for (int i = 0; i < 8; i++)
                {
                    float an = i * Mathf.PI / 4f;
                    GUI.color = halo;
                    GUI.DrawTexture(new Rect(pr.x + Mathf.Cos(an) * o, pr.y + Mathf.Sin(an) * o, pr.width, pr.height), tex, ScaleMode.StretchToFill, true);
                }
            }
            GUI.color = dim ? new Color(gc.r * 0.62f, gc.g * 0.66f, gc.b * 0.70f, gc.a) : gc;
            GUI.DrawTexture(pr, tex, ScaleMode.StretchToFill, true);
            GUI.color = gc;
            GUI.matrix = m;
        }
    }

    /// <summary>
    /// Petite scène 3D isolée (loin sous le monde, calque <see cref="LoomaCharacterView.StageLayer"/>) qui rend un
    /// personnage dans une texture. Ses lumières ne s'allument que pendant son propre rendu : le décor du niveau
    /// n'est jamais touché. La caméra s'arrête dès que l'écran ne dessine plus de personnage.
    /// </summary>
    public class LoomaCharacterStage : MonoBehaviour
    {
        const float Height = 1.8f;          // taille normalisée d'un personnage (mètres)
        const float Fov = 20f;
        const float RestYaw = -18f;         // trois quarts, comme sur la planche
        public const float FeetFromBottom = 0.055f;

        static LoomaCharacterStage _i;

        Camera _cam;
        RenderTexture _rt;
        readonly List<Light> _lights = new List<Light>();
        Transform _pivot;
        GameObject _model;
        Animator _anim;
        string _code;
        float _lastDraw = -10f, _yaw = RestYaw, _dragV, _appear;
        bool _dragging;
        Light _sun; bool _sunWasOn;

        static LoomaCharacterStage I
        {
            get
            {
                if (_i != null) return _i;
                var go = new GameObject("LOOMA_CharacterStage");
                go.transform.position = new Vector3(0f, -500f, 0f);
                DontDestroyOnLoad(go);
                return _i = go.AddComponent<LoomaCharacterStage>();
            }
        }

        public static void Poke(LoomaMissions.Character c)
        {
            if (_i == null || _i._anim == null || c == null || c.code != _i._code) return;
            if (_i._graph.IsValid()) { _i.PlayOneShot(); return; }
            foreach (var s in new[] { "Wave", "Cheer", "Jump" })
                if (_i._anim.HasState(0, Animator.StringToHash(s))) { _i._anim.CrossFadeInFixedTime(s, 0.15f); return; }
        }

        /// <summary>Dessine le personnage 3D ; faux si le rendu 3D n'est pas possible (on retombe alors sur le portrait).</summary>
        public static bool Draw(Rect r, LoomaMissions.Character c, GameObject prefab, string key, bool interactive)
        {
            var s = I;
            // Une seule vue 3D à la fois : si une autre est déjà dessinée ce frame-ci, portrait.
            if (s._code != c.code && Time.frameCount - s._drawFrame <= 0) return false;
            if (s._code != c.code) s.Load(c, prefab);
            if (s._model == null) return false;
            s._lastDraw = Time.unscaledTime; s._drawFrame = Time.frameCount;
            if (!s._cam.enabled) s._cam.enabled = true;

            var e = Event.current;
            if (interactive && !K.Blocked)
            {
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) s._dragging = true;
                else if (e.type == EventType.MouseDrag && s._dragging) { s._yaw -= e.delta.x * 0.6f; s._dragV = -e.delta.x * 0.6f; }
                else if (e.type == EventType.MouseUp) s._dragging = false;
            }
            if (e.type != EventType.Repaint) return true;

            float ppp = Mathf.Max(0.01f, Mathf.Abs(GUI.matrix.lossyScale.x)); // GUIUtility.pixelsPerPoint n'existe pas en jeu : échelle de l'interface
            s.Resize(Mathf.RoundToInt(r.width * ppp), Mathf.RoundToInt(r.height * ppp));
            float a = Mathf.Clamp01(s._appear);
            // Ombre de contact (dessinée dans l'interface : nette, sans coût de calcul d'ombres)
            float sw = r.height * 0.3f, shh = r.height * 0.05f, fy = r.yMax - r.height * FeetFromBottom;
            K.Tex(new Rect(r.center.x - sw * 0.5f, fy - shh * 0.5f, sw, shh), LoomaUITextures.SoftDot(), new Color(0f, 0.05f, 0.04f, 0.45f * a));
            var gc = GUI.color; GUI.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
            GUI.DrawTexture(r, s._rt, ScaleMode.StretchToFill, true);
            GUI.color = gc;
            return true;
        }

        int _drawFrame = -1;

        void Awake()
        {
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.clear;
            _cam.cullingMask = 1 << LoomaCharacterView.StageLayer;
            _cam.fieldOfView = Fov;
            _cam.nearClipPlane = 0.1f; _cam.farClipPlane = 30f;
            _cam.allowHDR = false;       // garde la transparence du fond dans la texture
            _cam.depth = -50f;
            _cam.enabled = false;

            // Éclairage « studio » doux et chaud, contre-jour turquoise (palette LOOMA).
            AddLight("Key", new Vector3(32f, 150f, 0f), new Color(1f, 0.93f, 0.82f), 1.25f);
            AddLight("Fill", new Vector3(12f, 230f, 0f), new Color(0.75f, 0.88f, 1f), 0.45f);
            AddLight("Rim", new Vector3(18f, -10f, 0f), new Color(0.55f, 1f, 0.92f), 1.1f);

            _pivot = new GameObject("Pivot").transform;
            _pivot.SetParent(transform, false);

            RenderPipelineManager.beginCameraRendering += OnBegin;
            RenderPipelineManager.endCameraRendering += OnEnd;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBegin;
            RenderPipelineManager.endCameraRendering -= OnEnd;
            if (_graph.IsValid()) _graph.Destroy();
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        void AddLight(string name, Vector3 euler, Color col, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.color = col; l.intensity = intensity;
            l.shadows = LightShadows.None; l.cullingMask = 1 << LoomaCharacterView.StageLayer;
            l.enabled = false;
            _lights.Add(l);
        }

        // Nos lumières n'existent que pendant notre rendu ; le soleil du niveau est éteint le temps de ce rendu.
        void OnBegin(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam) return;
            _sun = RenderSettings.sun;
            _sunWasOn = _sun != null && _sun.enabled;
            if (_sunWasOn) _sun.enabled = false;
            foreach (var l in _lights) l.enabled = true;
        }

        void OnEnd(ScriptableRenderContext ctx, Camera cam)
        {
            if (cam != _cam) return;
            foreach (var l in _lights) l.enabled = false;
            if (_sunWasOn && _sun != null) _sun.enabled = true;
        }

        void Resize(int w, int h)
        {
            w = Mathf.Clamp(w, 64, 1024); h = Mathf.Clamp(h, 64, 1024);
            if (_rt != null && Mathf.Abs(_rt.width - w) < 8 && Mathf.Abs(_rt.height - h) < 8) return;
            if (_rt != null) { _cam.targetTexture = null; _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = QualitySettings.antiAliasing > 1 ? QualitySettings.antiAliasing : 4, name = "LOOMA_CharacterRT" };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = w / (float)h;
            // Cadre en hauteur : le corps entier tient, pieds à FeetFromBottom.
            float dist = (Height * 1.16f * 0.5f) / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            if (_cam.aspect < 0.45f) dist *= 0.45f / _cam.aspect; // cadre très étroit : on recule
            float half = dist * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float centerY = half - half * 2f * FeetFromBottom; // les pieds (y = 0) tombent à FeetFromBottom du bas
            _cam.transform.localPosition = new Vector3(0f, centerY, dist);
            _cam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        void Load(LoomaMissions.Character c, GameObject prefab)
        {
            if (_model != null) Destroy(_model);
            if (_graph.IsValid()) _graph.Destroy();
            _code = c.code; _anim = null; _appear = 0f; _yaw = RestYaw - 40f;
            _model = Instantiate(prefab, _pivot, false);
            _model.name = c.code;
            SetLayer(_model.transform, LoomaCharacterView.StageLayer);
            foreach (var r in _model.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            FillMissingMaterials(_model, c.code);
#if UNITY_WEBGL
            WebMaterials(_model);
#endif

            // Taille et position normalisées : 1,8 m, pieds au sol, centré.
            _pivot.localScale = Vector3.one;
            _model.transform.localPosition = Vector3.zero; _model.transform.localRotation = Quaternion.identity; _model.transform.localScale = Vector3.one;
            var b = Bounds(_model);
            if (b.size.y > 0.001f)
            {
                float s = Height / b.size.y;
                _model.transform.localScale = Vector3.one * s;
                b = Bounds(_model);
                _model.transform.position += new Vector3(_pivot.position.x - b.center.x, _pivot.position.y - b.min.y, _pivot.position.z - b.center.z);
            }
            _anim = _model.GetComponentInChildren<Animator>();
            if (_anim != null) { _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; _anim.updateMode = AnimatorUpdateMode.UnscaledTime; _anim.applyRootMotion = false; }

            // Animations rangées dans le FBX lui-même (rig Blender LOOMA : Idle, Wave, Cheer), sans contrôleur :
            // jouées par un petit graphe (Idle en boucle, un geste par-dessus quand on touche le personnage).
            if (_anim != null && _anim.runtimeAnimatorController == null)
            {
                _clips = LoomaCharacterBundles.Clips(c.code) ?? Resources.LoadAll<AnimationClip>(LoomaCharacterView.ModelsFolder + c.code);
                var idle = Find("idle");
                if (idle != null)
                {
                    _graph = PlayableGraph.Create("LOOMA_Character_" + c.code);
                    _graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
                    _mixer = AnimationMixerPlayable.Create(_graph, 2);
                    AnimationPlayableOutput.Create(_graph, "anim", _anim).SetSourcePlayable(_mixer);
                    _idle = AnimationClipPlayable.Create(_graph, idle);
                    _graph.Connect(_idle, 0, _mixer, 0);
                    _mixer.SetInputWeight(0, 1f);
                    _graph.Play();
                }
            }
        }

        AnimationClip[] _clips;
        PlayableGraph _graph;
        AnimationMixerPlayable _mixer;
        AnimationClipPlayable _idle, _shot;
        int _shotCount;

        AnimationClip Find(string word)
        {
            if (_clips == null) return null;
            foreach (var cl in _clips) if (!cl.name.StartsWith("__preview__") && cl.name.ToLowerInvariant().Contains(word)) return cl;
            return null;
        }

        /// <summary>Geste au toucher : salut, puis joie au toucher suivant, en alternance.</summary>
        void PlayOneShot()
        {
            var clip = Find(_shotCount++ % 2 == 0 ? "wave" : "cheer") ?? Find("wave") ?? Find("cheer");
            if (clip == null) return;
            if (_shot.IsValid()) { _graph.Disconnect(_mixer, 1); _shot.Destroy(); }
            _shot = AnimationClipPlayable.Create(_graph, clip);
            _graph.Connect(_shot, 0, _mixer, 1);
            _mixer.SetInputWeight(1, 0f);
        }

        void UpdateGraph(float dt)
        {
            if (!_graph.IsValid()) return;
            var ic = _idle.GetAnimationClip();
            if (ic != null && _idle.GetTime() > ic.length) _idle.SetTime(_idle.GetTime() % ic.length); // Idle en boucle
            float w = 0f;
            if (_shot.IsValid())
            {
                float len = _shot.GetAnimationClip().length, t = (float)_shot.GetTime();
                if (t >= len) { _graph.Disconnect(_mixer, 1); _shot.Destroy(); }
                else w = Mathf.Clamp01(Mathf.Min(t / 0.15f, (len - t) / 0.25f)); // fondu d'entrée et de sortie
            }
            _mixer.SetInputWeight(0, 1f - w);
            if (_shot.IsValid()) _mixer.SetInputWeight(1, w);
        }

        static readonly Dictionary<string, Material> FillMats = new Dictionary<string, Material>();

        /// <summary>
        /// Un FBX sans matériau (emplacement vide) s'affiche en rose sur toutes les plateformes : c'était le cas de Stony (CHR_11),
        /// dont la texture n'était plus reliée au modèle. On remplit l'emplacement avec LOOMA/CharacterLit et la texture
        /// Resources/Characters/Textures/&lt;code&gt; (gris clair si elle manque).
        /// </summary>
        static void FillMissingMaterials(GameObject go, string code)
        {
            Material fill = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null) continue;
                    if (fill == null && !FillMats.TryGetValue(code, out fill))
                    {
                        var sh = Resources.Load<Shader>("Shaders/LoomaCharacterLit");
                        if (sh == null) return;
                        fill = new Material(sh) { name = code + " (texture)" };
                        var tex = Resources.Load<Texture2D>("Characters/Textures/" + code);
                        if (tex != null) fill.SetTexture("_BaseMap", tex);
                        else fill.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f));
                        FillMats[code] = fill;
                    }
                    mats[i] = fill; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

#if UNITY_WEBGL
        static Shader _webShader;
        static readonly Dictionary<Material, Material> WebMats = new Dictionary<Material, Material>();

        /// <summary>
        /// Version navigateur : les matériaux URP Lit des FBX s'affichaient en rose (variantes élaguées au build WebGL).
        /// On les remplace par LOOMA/CharacterLit (Resources/Shaders), en gardant la texture et la couleur.
        /// </summary>
        static void WebMaterials(GameObject go)
        {
            if (_webShader == null)
            {
                _webShader = Resources.Load<Shader>("Shaders/LoomaCharacterLit");
                Debug.Log($"[LOOMA] Personnage 3D web : shader {(_webShader != null ? _webShader.name + (_webShader.isSupported ? " OK" : " non supporté") : "absent")}, compute {SystemInfo.supportsComputeShaders}");
            }
            if (_webShader == null || !_webShader.isSupported) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == _webShader) continue;
                    if (!WebMats.TryGetValue(src, out var m))
                    {
                        m = new Material(_webShader) { name = src.name + " (web)" };
                        Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                        if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
                        if (tex != null) m.SetTexture("_BaseMap", tex);
                        Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
                        m.SetColor("_BaseColor", col);
                        WebMats[src] = m;
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }
#endif

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (_cam.enabled && now - _lastDraw > 0.3f) _cam.enabled = false; // plus affiché : on arrête de rendre
            if (_model == null || !_cam.enabled) return;

            _appear = Mathf.MoveTowards(_appear, 1f, dt * 3f);
            if (!_dragging)
            {
                // élan puis retour doux de trois quarts, avec un léger balancement
                _dragV = Mathf.Lerp(_dragV, 0f, dt * 4f);
                _yaw += _dragV;
                float target = RestYaw + Mathf.Sin(now * 0.6f) * 6f;
                _yaw = Mathf.Lerp(_yaw, target, dt * (Mathf.Abs(_dragV) > 0.5f ? 0.5f : 2.5f));
            }
            _pivot.localRotation = Quaternion.Euler(0f, _yaw, 0f); // les modèles regardent +Z, la caméra est en +Z

            // Sans Animator : respiration (le modèle reste vivant même sans animations).
            UpdateGraph(dt);
            if (!_graph.IsValid() && (_anim == null || _anim.runtimeAnimatorController == null))
            {
                float br = 1f + 0.012f * Mathf.Sin(now * 2.2f);
                _pivot.localScale = new Vector3(1f / Mathf.Sqrt(br), br, 1f / Mathf.Sqrt(br)); // pivot aux pieds : ils restent au sol
            }
        }
    }
}
