using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Icon = Looma.LoomaUITextures.Icon;
using K = Looma.LoomaUIKit;
using T = Looma.LoomaTheme;

namespace Looma
{
    /// <summary>
    /// Plongée (demande d'Elie, 14/12/2026 : « il faut que les gens zooment dans l'eau et voient l'écosystème à l'intérieur »).
    ///
    /// Entrer : zoomer encore quand la caméra est déjà au plus près, au-dessus de l'eau (pincer ou molette), ou toucher « Plonger ».
    /// La caméra traverse la surface (éclaboussure, ondes) et passe sous l'eau : brume turquoise, rayons de soleil,
    /// particules en suspension, bulles, herbiers, poissons du niveau et faune cachée du fond.
    ///
    /// Sous l'eau : glisser = regarder autour ; toucher le fond = nager jusque-là ; toucher un animal = le découvrir ;
    /// pincer / molette = s'approcher ou reculer ; écarter encore ou « Remonter » = retour à la surface.
    ///
    /// En vue immersive (24/12/2026), il n'y a plus de mode à part : on entre dans l'eau en marchant, en descendant ou avec le
    /// bouton, et on nage avec les mêmes commandes qu'à l'air libre. Cette classe n'apporte alors que l'ambiance, l'aide et les animaux.
    /// </summary>
    [DefaultExecutionOrder(50)] // après la caméra : on compare sa position du moment à la surface de l'eau
    public class LoomaDive : MonoBehaviour
    {
        public static LoomaDive Instance { get; private set; }
        enum Phase { Surface, Diving, Underwater, Surfacing }

        /// <summary>Vrai dès que la caméra quitte la vue de surface (transitions comprises) : les gestes de surface sont suspendus.</summary>
        public static bool Active => Instance != null && Instance._phase != Phase.Surface;
        /// <summary>Vrai quand la caméra est sous la surface.</summary>
        public static bool CameraUnderwater => Instance != null && Instance._under;
        /// <summary>Zones des boutons de plongée (pixels IMGUI) : les gestes y sont ignorés.</summary>
        public static readonly List<Rect> UiRects = new List<Rect>();
        /// <summary>Vrai quand on est sous l'eau et libre de bouger (pas pendant la traversée de la surface).</summary>
        public static bool CanSteer => Instance != null && Instance._phase == Phase.Underwater;
        /// <summary>Orientation sous l'eau par rapport à l'orientation de départ du niveau (boussole).</summary>
        public float Heading => _rig != null ? Mathf.DeltaAngle(_rig.HomeYaw, _yaw) : 0f;

        Camera _cam; LoomaCameraRig _rig; LoomaWater _water;
        Phase _phase; bool _under;
        float _t;
        const float DiveTime = 1.3f, SurfaceTime = 1.05f;
        Vector3 _fromPos; Quaternion _fromRot; float _fromFov;
        Vector3 _toPos; Quaternion _toRot; float _toFov;

        // caméra sous l'eau : orbite autour d'un point d'intérêt près du fond
        Vector3 _focus, _focusGoal, _camPos;
        float _yaw, _pitch = 14f, _dist = 1.5f, _yawVel, _pitchVel;
        float? _yawGoal;                 // rotation animée (boutons, boussole, flèche)
        Transform _follow; float _followT; // on suit un animal touché quelques secondes
        Vector3 _shaftsAt;
        const float SwimSpeed = 1.1f, HoldToSwim = 0.28f, FollowTime = 6f;
        const float MinDist = 0.45f, MaxDist = 2.8f, UnderFov = 60f;

        // entrée par le zoom
        float _push, _offerTimer; bool _offer; Vector3 _offerPoint;
        int _dives;

        // ambiance
        Color _uwColor, _savedFog, _savedBg; float _savedStart, _savedEnd, _savedNear; FogMode _savedMode; bool _savedFogOn; CameraClearFlags _savedFlags; float _savedFar;
        Volume _volume; float _look;
        GameObject _motes, _shafts; Mesh _shaftMesh; Material _shaftMat; float _shaftHeight = 1f;
        Texture2D _grad;
        Transform _lifeRoot;
        readonly List<SpeciesId> _species = new List<SpeciesId>();
        List<Vector3> _oxygen = new List<Vector3>();
        float _oxyTimer, _hintTimer, _allFoundTimer;
        bool _allFound;
#if !UNITY_WEBGL
        AudioLowPassFilter _lowpass;
#endif

        // bulles
        class Bubble { public Transform t; public float speed, wob, size; public Vector3 drift; }
        readonly List<Bubble> _live = new List<Bubble>();
        readonly Stack<Transform> _pool = new Stack<Transform>();
        Mesh _bubbleMesh; Material _bubbleMat;

        // gestes sous l'eau
        enum In { None, Pending, Orbit, Swim, Pinch, Blocked }
        In _in = In.None;
        Vector2 _start, _last; float _t0, _pinch, _twist; Vector2 _mid;

        // flèche vers l'animal caché le plus proche
        LoomaAquaticCritter _guide; float _guideTimer; Rect _guideRect; bool _guideShown;

        // ------------------------------------------------------------------ Mise en place

        public void Init(Camera cam, LoomaCameraRig rig, LoomaWater water, LoomaMaterials mats, Shader particleShader, IList<Vector3> lilyAnchors, int seed)
        {
            Instance = this;
            _cam = cam; _rig = rig; _water = water;
            LoomaDiscovery.ClearBonus();
            bool light = LoomaWebProfile.Light;
            string universe = LoomaLayout.Current.universe;
            var theme = LoomaUnderwaterFlora.ThemeFor(universe);

            _lifeRoot = new GameObject("Underwater").transform;
            _lifeRoot.SetParent(transform.parent != null ? transform.parent : transform, false);

            // bulles
            _bubbleMesh = LoomaUnderwaterMeshes.BuildBubble();
            _bubbleMat = new Material(mats.Unlit) { name = "LOOMA_Bubble" };
            _bubbleMat.SetColor("_BaseColor", new Color(0.92f, 1f, 1f, 0.55f));

            _oxygen = LoomaUnderwaterFlora.Build(_lifeRoot, mats.Foliage, mats.Props, theme, seed, lilyAnchors, light);
            LoomaWaterBed.Build(_lifeRoot, mats, universe, seed, light, _oxygen); // sol et paysage englouti propres à l'univers
            _species.AddRange(LoomaUnderwaterLife.Spawn(_lifeRoot, universe, mats.Creatures, mats.Unlit, seed));

            // couleur de l'eau vue de l'intérieur : d'après la palette du niveau (grotte et lac de nuit plus sombres)
            var pal = LoomaLayout.Current.palette;
            _uwColor = Color.Lerp(pal.waterDeep, pal.waterShallow, 0.28f);
            if (theme == AquaTheme.Cave) _uwColor = Color.Lerp(_uwColor, new Color(0.02f, 0.10f, 0.14f), 0.45f);
            if (universe == "amberfen") _uwColor = Color.Lerp(_uwColor * 1.4f, new Color(0.72f, 0.42f, 0.14f), 0.4f); // eau de tourbe dorée, pas boueuse
            _uwColor.a = 1f;

            // particules en suspension (seulement sous l'eau)
            var rng = new System.Random(seed * 17 + 3);
            var motesMat = new Material(mats.Unlit) { name = "LOOMA_Motes" };
            motesMat.SetColor("_BaseColor", theme == AquaTheme.Cave ? new Color(0.6f, 1f, 0.95f, 0.9f) : new Color(1f, 1f, 0.95f, 0.7f));
            _motes = new GameObject("Motes");
            _motes.transform.SetParent(_lifeRoot, false);
            _motes.AddComponent<MeshFilter>().sharedMesh = LoomaUnderwaterMeshes.BuildMotes(light ? 160 : 280, rng, out _);
            var mr = _motes.AddComponent<MeshRenderer>();
            mr.sharedMaterial = motesMat;
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            _motes.SetActive(false);

            // rayons de soleil qui traversent l'eau
            if (particleShader != null && theme != AquaTheme.Cave) BuildShafts(particleShader, light ? 5 : 8);

            // étalonnage sous l'eau (mélangé au post-traitement du niveau)
            var vgo = new GameObject("UnderwaterFX");
            vgo.transform.SetParent(_lifeRoot, false);
            _volume = vgo.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 20f;
            _volume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ca = profile.Add<ColorAdjustments>(true);
            ca.colorFilter.Override(Color.Lerp(Color.white, new Color(_uwColor.r * 1.6f, _uwColor.g * 1.35f, _uwColor.b * 1.35f), 0.25f));
            ca.postExposure.Override(0.25f);
            ca.saturation.Override(18f);
            ca.contrast.Override(20f);
            if (!light)
            {
                var vg = profile.Add<Vignette>(true);
                vg.intensity.Override(0.38f);
                vg.smoothness.Override(0.6f);
                vg.color.Override(new Color(0.01f, 0.12f, 0.16f));
            }
            _volume.sharedProfile = profile;

            _grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f; // 0 = bas, 1 = haut
                var top = new Color(0.85f, 1f, 0.97f, 0.16f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, v)));
                var bottom = new Color(0.0f, 0.10f, 0.14f, 0.26f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0f, v)));
                _grad.SetPixel(0, y, top.a > bottom.a ? top : bottom);
            }
            _grad.Apply();

#if !UNITY_WEBGL
            // son étouffé sous l'eau (filtre non disponible dans le navigateur)
            _lowpass = cam.gameObject.AddComponent<AudioLowPassFilter>();
            _lowpass.cutoffFrequency = 900f;
            _lowpass.enabled = false;
#endif
            LoomaCameraRig.ZoomPushedIn += OnZoomPushed;
            // boutons de rotation à 360° et boussole (surface et sous l'eau)
            gameObject.AddComponent<LoomaCameraControls>().Init(rig);
            gameObject.AddComponent<LoomaMoveControls>().Init(rig); // joystick, monter et descendre
        }

        void OnDestroy()
        {
            LoomaCameraRig.ZoomPushedIn -= OnZoomPushed;
            if (_under) RestoreLook();
            UiRects.Clear();
            if (Instance == this) Instance = null;
        }

        void BuildShafts(Shader particleShader, int count)
        {
            _shaftMat = new Material(particleShader) { name = "LOOMA_UnderwaterShaft" };
            _shaftMat.SetColor("_BaseColor", new Color(0.9f, 1f, 0.92f, 0.10f));
            _shaftMat.SetFloat("_Softness", 1.8f);
            _shaftMat.renderQueue = (int)RenderQueue.Transparent + 5;
            _shaftMesh = new Mesh { name = "LOOMA_UnderwaterShaft" };
            _shaftMesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f),
                new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f), new Vector3(0f, 1f, 0.5f), new Vector3(0f, 1f, -0.5f),
            };
            var uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _shaftMesh.uv = new[] { uv[0], uv[1], uv[2], uv[3], uv[0], uv[1], uv[2], uv[3] };
            var white = Color.white;
            _shaftMesh.colors = new[] { white, white, white, white, white, white, white, white };
            _shaftMesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 4, 6, 5, 4, 7, 6 };
            _shaftMesh.RecalculateBounds();
            _shafts = new GameObject("UnderwaterShafts");
            _shafts.transform.SetParent(_lifeRoot, false);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Shaft");
                go.transform.SetParent(_shafts.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _shaftMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _shaftMat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            _shafts.SetActive(false);
        }

        /// <summary>Place les rayons autour du point de plongée (la lumière entre par la surface, réfractée, presque verticale).</summary>
        void PlaceShafts(Vector3 around)
        {
            if (_shafts == null) return;
            Vector3 sun = RenderSettings.sun != null ? RenderSettings.sun.transform.forward : new Vector3(0.4f, -0.8f, 0.4f);
            var refracted = new Vector3(sun.x * 0.45f, sun.y, sun.z * 0.45f).normalized; // réfraction : plus vertical sous l'eau
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up, -refracted);
            foreach (Transform s in _shafts.transform)
            {
                Vector3 p = around;
                for (int k = 0; k < 10; k++)
                {
                    Vector2 o = Random.insideUnitCircle * 2.6f;
                    p = new Vector3(around.x + o.x, 0f, around.z + o.y);
                    if (LoomaTerrainShape.WaterDepth(p.x, p.z) > 0.3f) break;
                }
                float bed = LoomaTerrainShape.Height(p.x, p.z), surf = SurfaceY(p);
                _shaftHeight = Mathf.Max(0.3f, surf - bed);
                s.position = new Vector3(p.x, bed, p.z);
                s.rotation = tilt * Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
                s.localScale = new Vector3(Random.Range(0.25f, 0.6f), _shaftHeight / Mathf.Max(-refracted.y, 0.5f), Random.Range(0.25f, 0.6f));
            }
        }

        float SurfaceY(Vector3 p) => _water != null ? _water.SurfaceY(p.x, p.z) : LoomaTerrainShape.WaterLevel;

        // ------------------------------------------------------------------ Entrée par le zoom

        void OnZoomPushed(float amount)
        {
            if (_phase != Phase.Surface || LoomaSplash.Active || LoomaHud.ModalOpen) return;
            _push += amount;
            if (_push > 0.32f)
            {
                _push = 0f;
                if (FindDivePoint(out var p)) BeginDive(p);
            }
        }

        /// <summary>Point d'eau profonde sous le centre de l'écran (ou le plus proche dans un rayon de 3 m).</summary>
        bool FreeRoam => _phase == Phase.Surface && _rig != null && _rig.FreeRoam;

        /// <summary>Déplacement libre : l'eau la plus profonde à portée (8 m autour de l'endroit regardé).</summary>
        bool FindFreeDive(out Vector3 point)
        {
            point = default;
            float best = 0f;
            Vector3 from = _rig.target;
            for (int i = 0; i < 64; i++)
            {
                float r = 8f * Mathf.Sqrt(i / 64f), a = i * 2.39996f, x = from.x + Mathf.Cos(a) * r, z = from.z + Mathf.Sin(a) * r;
                float depth = LoomaImmersion.WaterDepthAt(x, z), score = depth - r * 0.12f;
                if (depth < 0.8f || score <= best) continue;
                best = score; point = new Vector3(x, 0f, z);
            }
            return best > 0f;
        }

        /// <summary>Arrivée de la plongée : place de l'œil et direction du regard, face au grand élément.</summary>
        public bool DiveView(out Vector3 eye, out float yaw, out float pitch)
        {
            yaw = pitch = 0f;
            if (!FacingHeart(out eye)) return false;
            Vector3 to = LoomaWaterBed.Heart + Vector3.up * (LoomaWaterBed.HeartHeight * 0.55f) - eye;
            yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>Endroit dégagé d'où l'on voit le grand élément du fond en entier, du côté où se trouve le joueur.</summary>
        bool FacingHeart(out Vector3 eye)
        {
            eye = default;
            Vector3 heart = LoomaWaterBed.Heart, from = _rig.Free.Position;
            if (LoomaWaterBed.HeartHeight <= 0f || new Vector2(heart.x - from.x, heart.z - from.z).magnitude > 16f) return false;
            float best = float.PositiveInfinity;
            for (int i = 0; i < 72; i++)
            {
                float a = i % 24 / 24f * Mathf.PI * 2f, r = 3.4f - i / 24 * 0.55f, x = heart.x + Mathf.Cos(a) * r, z = heart.z + Mathf.Sin(a) * r;
                float depth = LoomaImmersion.WaterDepthAt(x, z);
                if (depth < 1.1f) continue;
                var p = new Vector3(x, -depth + Mathf.Max(0.5f, depth * 0.5f), z);
                if (p.y < LoomaFreeMove.Low(x, z)) continue; // trop près d'une paroi
                float room = _rig.Free.Room(p);
                if (room < 0.55f) continue;
                float score = new Vector2(x - from.x, z - from.z).magnitude * 0.35f - r * 0.8f - Mathf.Min(depth, 2.2f) - Mathf.Min(room, 1.2f);
                if (score < best) { best = score; eye = p; }
            }
            return best < float.PositiveInfinity;
        }

        /// <summary>Bouton « Plonger » en déplacement libre : on descend tout seul vers le fond, sans quitter les commandes.</summary>
        public bool DiveFree()
        {
            if (!FreeRoam || !FindFreeDive(out var p)) return false;
            if (DiveView(out Vector3 eye, out float lookYaw, out float lookPitch)) { _rig.Free.Glide(eye); _rig.LookAt(lookYaw, lookPitch); }
            else
            {
                float bed = LoomaImmersion.VistaHeight(p.x, p.z);
                _rig.Free.Glide(new Vector3(p.x, Mathf.Lerp(bed, LoomaTerrainShape.WaterLevel, 0.55f), p.z));
                Vector3 d = p - _cam.transform.position; d.y = 0f;
                _rig.LookAt(d.magnitude > 1f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : _cam.transform.eulerAngles.y, 12f);
            }
            _dives++;
            _hintTimer = _dives <= 2 ? 9f : 0f;
            LoomaAudio.Play("ui_click", 0.6f, 0.03f);
            return true;
        }

        /// <summary>Bouton « Remonter » en déplacement libre.</summary>
        public void SurfaceFree()
        {
            Vector3 p = _rig.Free.Position;
            _rig.Free.Glide(new Vector3(p.x, LoomaTerrainShape.WaterLevel + 1.3f, p.z));
            _rig.LookAt(_cam.transform.eulerAngles.y, 6f);
        }

        static readonly int SwimId = Shader.PropertyToID("_LoomaSwim");

        /// <summary>Déplacement libre : traversée de la surface, couleur selon la profondeur, rayons et flèche d'aide.</summary>
        void FreeFrame()
        {
            Vector3 c = _cam.transform.position;
            float depth = LoomaImmersion.WaterDepthAt(c.x, c.z), below = SurfaceY(c) - c.y;
            if (!_under && depth > 0.1f && below > 0.02f)
            {
                EnterLook(c);
                _focus = c; PlaceShafts(c); _shaftsAt = c;
            }
            else if (_under && (below < -0.02f || depth <= 0f)) ExitLook(c);
            Shader.SetGlobalVector(SwimId, new Vector4(c.x, c.y, c.z, _under ? 1f : 0f));
            if (!_under) { _chase = null; return; }
            Chase(Time.deltaTime);
            _t = 1f;
            _focus = c + _cam.transform.forward * 1.5f;
            if ((_focus - _shaftsAt).sqrMagnitude > 9f) { PlaceShafts(_focus); _shaftsAt = _focus; }
            // plus on descend, plus la lumière baisse et bleuit
            Color deep = Color.Lerp(_uwColor * 1.08f, new Color(_uwColor.r * 0.35f, _uwColor.g * 0.5f, _uwColor.b * 0.62f), Mathf.Clamp01(below / 4.5f));
            deep.a = 1f;
            RenderSettings.fogColor = deep; _cam.backgroundColor = deep;
            Steer(Time.unscaledDeltaTime);
        }

        /// <summary>Capture hors du mode Play : ambiance qui correspond à la place de la caméra.</summary>
        public void EditorFrame()
        {
            FreeFrame();
            _look = _under ? 1f : 0f;
            if (_volume != null) _volume.weight = _look;
        }

        /// <summary>Toucher sous l'eau en déplacement libre : un animal se découvre ; double-toucher = y nager.</summary>
        public void TouchUnderwater(Vector2 screen, bool swim) => Tap(screen, swim);

        bool FindDivePoint(out Vector3 point)
        {
            point = default;
            if (_cam == null) return false;
            Ray ray = _cam.ScreenPointToRay(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            Vector3 hit;
            if (_rig.Immersed) hit = _rig.target; // caméra basse : le centre de l'écran vise l'horizon, pas l'eau
            else if (!LoomaTerrainShape.Raycast(ray, out hit, out _)) { if (!_rig.GroundPoint(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), 0f, out hit)) return false; }
            float best = -1f;
            for (int i = 0; i < 48; i++)
            {
                Vector2 o = i == 0 ? Vector2.zero : Random.insideUnitCircle * 3f;
                float x = hit.x + o.x, z = hit.z + o.y;
                float depth = LoomaTerrainShape.WaterDepth(x, z);
                if (depth < 0.32f) continue;
                float score = Mathf.Min(depth, 0.9f) - o.magnitude * 0.12f;
                if (score > best) { best = score; point = new Vector3(x, 0f, z); }
            }
            return best > -1f;
        }

        void BeginDive(Vector3 p)
        {
            _phase = Phase.Diving;
            _dives++;
            _t = 0f;
            _in = In.Blocked;
            _rig.Suspended = true;
            _fromPos = _cam.transform.position; _fromRot = _cam.transform.rotation; _fromFov = _cam.fieldOfView;
            float bed = LoomaTerrainShape.Height(p.x, p.z), surf = SurfaceY(p);
            _focus = _focusGoal = new Vector3(p.x, Mathf.Lerp(bed, surf, 0.35f), p.z);
            _yaw = _cam.transform.eulerAngles.y; _pitch = 12f; _dist = 1.05f; _yawVel = _pitchVel = 0f;
            _yawGoal = null; _follow = null; _followT = 0f;
            // on arrive face à l'animal aquatique le plus proche (sinon l'écran ne montre que le fond)
            LoomaAquaticCritter near = null; float nd = 4.5f;
            foreach (var c in LoomaAquaticCritter.All)
            {
                if (c == null || !c.isActiveAndEnabled) continue;
                Vector3 d = c.transform.position - p; d.y = 0f;
                if (d.magnitude < nd) { nd = d.magnitude; near = c; }
            }
            if (near != null && nd > 0.05f)
            {
                Vector3 d = near.transform.position - p; d.y = 0f;
                _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                Vector3 f = p + d * Mathf.Clamp01((nd - 0.35f) / nd); // le point d'intérêt avance jusqu'à l'animal (~0,35 m)
                if (LoomaTerrainShape.WaterDepth(f.x, f.z) > 0.25f)
                {
                    float fb = LoomaTerrainShape.Height(f.x, f.z), fs = SurfaceY(f);
                    _focus = _focusGoal = new Vector3(f.x, Mathf.Lerp(fb, fs, 0.35f), f.z);
                }
            }
            UnderPose(_focus, _yaw, _pitch, _dist, out _toPos);
            _camPos = _toPos;
            _toRot = Quaternion.LookRotation(_focus - _toPos);
            _toFov = UnderFov;
            PlaceShafts(_focus); _shaftsAt = _focus;
            _hintTimer = _dives <= 2 ? 6f : 0f;
            LoomaAudio.Play("ui_click", 0.6f, 0.03f);
        }

        public void Surface()
        {
            if (_phase != Phase.Underwater) return;
            _phase = Phase.Surfacing;
            _t = 0f;
            _in = In.Blocked;
            _fromPos = _cam.transform.position; _fromRot = _cam.transform.rotation; _fromFov = _cam.fieldOfView;
            // on ressort au-dessus de l'endroit exploré, encore assez près pour voir la vie du bassin
            var tgt = new Vector3(Mathf.Clamp(_focus.x, _rig.panMin.x, _rig.panMax.x), _rig.target.y, Mathf.Clamp(_focus.z, _rig.panMin.y, _rig.panMax.y));
            _rig.target = tgt;
            _rig.distance = Mathf.Lerp(_rig.minDistance, _rig.maxDistance, 0.18f);
            _rig.RestPose(out _toPos, out _toRot, out _toFov);
        }

        // ------------------------------------------------------------------ Image par image

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateBubbles(Time.deltaTime);
            if (_volume != null)
            {
                _look = Mathf.MoveTowards(_look, _under ? 1f : 0f, dt * 3f);
                _volume.weight = _look;
            }
            if (_motes != null && _motes.activeSelf)
                _motes.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 0.21f) * 0.05f, Mathf.Sin(Time.time * 0.33f) * 0.04f, Mathf.Cos(Time.time * 0.17f) * 0.05f);

            if (_phase == Phase.Surface)
            {
                _push = Mathf.MoveTowards(_push, 0f, dt * 0.5f);
                _offerTimer -= dt;
                if (_offerTimer <= 0f)
                {
                    _offerTimer = 0.25f;
                    _offer = _rig != null && (FreeRoam ? !_under && FindFreeDive(out _offerPoint) : _rig.Zoom01 < 0.55f && FindDivePoint(out _offerPoint));
                }
            }
            if (_phase == Phase.Underwater || (_phase == Phase.Surface && _under))
            {
                // bulles d'oxygène des herbiers proches (photosynthèse)
                _oxyTimer -= Time.deltaTime;
                if (_oxyTimer <= 0f && _oxygen.Count > 0)
                {
                    _oxyTimer = Random.Range(0.35f, 0.9f);
                    var o = _oxygen[Random.Range(0, _oxygen.Count)];
                    if ((o - _focus).sqrMagnitude < 16f) Bubbles(o, 1);
                }
                _hintTimer -= dt;
                _allFoundTimer -= dt;
            }
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            if (_phase == Phase.Surface)
            {
                if (FreeRoam) FreeFrame();
                else if (_under) ExitLook(_cam.transform.position); // la vue immersive a été quittée depuis l'eau
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (_phase == Phase.Diving || _phase == Phase.Surfacing)
            {
                _t += dt / (_phase == Phase.Diving ? DiveTime : SurfaceTime);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_t));
                // trajet légèrement courbé : on plonge « en piqué » puis on se redresse
                Vector3 mid = Vector3.Lerp(_fromPos, _toPos, 0.5f) + Vector3.up * (_phase == Phase.Diving ? 0.6f : -0.2f);
                Vector3 pos = Vector3.Lerp(Vector3.Lerp(_fromPos, mid, e), Vector3.Lerp(mid, _toPos, e), e);
                _cam.transform.SetPositionAndRotation(pos, Quaternion.Slerp(_fromRot, _toRot, e));
                _cam.fieldOfView = Mathf.Lerp(_fromFov, _toFov, e);
                CheckSurfaceCrossing(pos);
                if (_t >= 1f)
                {
                    if (_phase == Phase.Diving) { _phase = Phase.Underwater; _camPos = _toPos; }
                    else { _phase = Phase.Surface; if (_under) ExitLook(pos); _rig.Resume(); _push = 0f; }
                }
                return;
            }

            // sous l'eau : orbite douce, nage libre
            Steer(dt);
            float k = 1f - Mathf.Exp(-dt * (_in == In.Swim || _follow != null ? 4f : 2.2f));
            _focus = Vector3.Lerp(_focus, _focusGoal, k);
            float fb = LoomaTerrainShape.Height(_focus.x, _focus.z), fs = SurfaceY(_focus);
            _focus.y = Mathf.Clamp(_focus.y, fb + 0.12f, Mathf.Max(fb + 0.12f, fs - 0.12f));
            if (_in != In.Orbit && _in != In.Pinch)
            {
                if (_yawGoal.HasValue)
                {
                    _yaw = Mathf.Lerp(_yaw, _yawGoal.Value, 1f - Mathf.Exp(-dt * 6f));
                    if (Mathf.Abs(_yawGoal.Value - _yaw) < 0.05f) { _yaw = _yawGoal.Value; _yawGoal = null; }
                }
                else _yaw += _yawVel * dt;
                _pitch = Mathf.Clamp(_pitch + _pitchVel * dt, -25f, 60f);
                _yawVel *= Mathf.Exp(-dt * 4f); _pitchVel *= Mathf.Exp(-dt * 4f);
            }
            if ((_focus - _shaftsAt).sqrMagnitude > 9f) { PlaceShafts(_focus); _shaftsAt = _focus; } // les rayons de soleil suivent le nageur
            UnderPose(_focus, _yaw, _pitch, _dist, out Vector3 want);
            _camPos = Vector3.Lerp(_camPos, want, 1f - Mathf.Exp(-dt * 6f));
            Vector3 cp = _camPos + Vector3.up * Mathf.Sin(Time.time * 0.8f) * 0.008f; // on flotte
            _cam.transform.SetPositionAndRotation(cp, Quaternion.Slerp(_cam.transform.rotation, Quaternion.LookRotation(_focus - cp), 1f - Mathf.Exp(-dt * 8f)));
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, UnderFov, k);
            CheckSurfaceCrossing(cp);
        }

        /// <summary>Position de la caméra autour du point d'intérêt, toujours dans l'eau (on se rapproche si un bord gêne).</summary>
        void UnderPose(Vector3 focus, float yaw, float pitch, float dist, out Vector3 pos)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            pos = focus;
            float d = dist;
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = focus - rot * Vector3.forward * d;
                if (SurfaceY(p) - LoomaTerrainShape.Height(p.x, p.z) > 0.26f) { pos = p; break; }
                d *= 0.8f;
            }
            float b = LoomaTerrainShape.Height(pos.x, pos.z), s = SurfaceY(pos);
            // v1.1 : 16 cm sous la surface au minimum, sinon le plan proche de la caméra coupe la surface (bande floue en haut de l'écran près des berges)
            pos.y = Mathf.Clamp(pos.y, b + 0.06f, Mathf.Max(b + 0.06f, s - 0.16f));
        }

        void CheckSurfaceCrossing(Vector3 camPos)
        {
            float surf = SurfaceY(camPos);
            if (!_under && camPos.y < surf - 0.02f)
            {
                if (LoomaImmersion.Instance != null)
                {
                    // la vue immersive s'efface au moment où l'on passe sous l'eau : la descente reste d'un seul tenant
                    Transform c = _cam.transform; Vector3 pos = c.position; Quaternion rot = c.rotation; float fov = _cam.fieldOfView;
                    LoomaImmersion.Instance.LeaveNow();
                    c.SetPositionAndRotation(pos, rot); _cam.fieldOfView = fov;
                }
                EnterLook(camPos);
            }
            else if (_under && camPos.y > surf + 0.02f) ExitLook(camPos);
        }

        // ------------------------------------------------------------------ Ambiance sous l'eau

        void EnterLook(Vector3 at)
        {
            _under = true;
            _savedFogOn = RenderSettings.fog; _savedFog = RenderSettings.fogColor; _savedMode = RenderSettings.fogMode;
            _savedStart = RenderSettings.fogStartDistance; _savedEnd = RenderSettings.fogEndDistance;
            _savedBg = _cam.backgroundColor; _savedNear = _cam.nearClipPlane;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = _uwColor;
            // en déplacement libre, on voit plus loin : le fond doit se découvrir, pas sortir de la brume au dernier moment
            bool free = FreeRoam;
            RenderSettings.fogStartDistance = free ? 1.4f : 0.1f; // l'eau est claire de près : relief et couleurs du fond restent nets
            RenderSettings.fogEndDistance = free ? LoomaWebProfile.Light ? 13f : 15f : LoomaWebProfile.Light ? 5f : 6.5f;
            _savedFlags = _cam.clearFlags; _savedFar = _cam.farClipPlane;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.farClipPlane = RenderSettings.fogEndDistance + 4f; // au-delà, tout est noyé : inutile de dessiner la vallée
            _cam.backgroundColor = _uwColor;
            _cam.nearClipPlane = free ? 0.3f : 0.25f; // une tige ou une feuille collée à l'objectif masquerait la moitié de l'écran (MinDist = 0,45 m reste visible)
            if (_motes != null) _motes.SetActive(true);
            if (_shafts != null) _shafts.SetActive(true);
#if !UNITY_WEBGL
            if (_lowpass != null) _lowpass.enabled = true;
#endif
            // on traverse la surface : éclaboussure, ondes, gerbe de bulles
            _water?.Disturb(new Vector3(at.x, 0f, at.z), 0.6f, -0.16f);
            LoomaAudio.Play("splash", 0.9f, 0.05f);
            Bubbles(at + _cam.transform.forward * 1.3f + Vector3.down * 0.25f, 6);
        }

        void ExitLook(Vector3 at)
        {
            RestoreLook();
            _water?.Disturb(new Vector3(at.x, 0f, at.z), 0.4f, -0.08f);
            LoomaAudio.Play("splash", 0.55f, 0.08f);
        }

        void RestoreLook()
        {
            Shader.SetGlobalVector(SwimId, Vector4.zero);
            _under = false;
            RenderSettings.fog = _savedFogOn;
            RenderSettings.fogMode = _savedMode;
            RenderSettings.fogColor = _savedFog;
            RenderSettings.fogStartDistance = _savedStart;
            RenderSettings.fogEndDistance = _savedEnd;
            if (_cam != null) { _cam.clearFlags = _savedFlags; _cam.farClipPlane = _savedFar; _cam.backgroundColor = _savedBg; _cam.nearClipPlane = _savedNear > 0f ? _savedNear : 0.1f; }
            if (_motes != null) _motes.SetActive(false);
            if (_shafts != null) _shafts.SetActive(false);
#if !UNITY_WEBGL
            if (_lowpass != null) _lowpass.enabled = false;
#endif
        }

        // ------------------------------------------------------------------ Bulles

        /// <summary>Lâche quelques bulles qui montent et font une petite onde en crevant la surface.</summary>
        public void Bubbles(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_live.Count >= 40) return;
                Transform t = _pool.Count > 0 ? _pool.Pop() : NewBubble();
                t.gameObject.SetActive(true);
                var b = new Bubble { t = t, speed = Random.Range(0.22f, 0.45f), wob = Random.value * 6f, size = Random.Range(0.006f, 0.016f), drift = Random.insideUnitSphere * 0.05f };
                t.position = at + Random.insideUnitSphere * 0.06f;
                t.localScale = Vector3.one * b.size;
                _live.Add(b);
            }
        }

        Transform NewBubble()
        {
            var go = new GameObject("Bubble");
            go.transform.SetParent(_lifeRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = _bubbleMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _bubbleMat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        void UpdateBubbles(float dt)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var b = _live[i];
                b.wob += dt * 5f;
                Vector3 p = b.t.position + (Vector3.up * b.speed + new Vector3(Mathf.Sin(b.wob), 0f, Mathf.Cos(b.wob * 0.8f)) * 0.04f + b.drift) * dt;
                b.size = Mathf.Min(b.size + dt * 0.002f, 0.022f); // la bulle grossit en montant (moins de pression)
                // une bulle collée à l'objectif deviendrait un grand disque flou : elle s'efface tout près de la caméra
                float near = _cam != null ? Mathf.Clamp01(((p - _cam.transform.position).magnitude - 0.35f) / 0.5f) : 1f;
                b.t.localScale = Vector3.one * (b.size * near);
                float surf = SurfaceY(p);
                if (p.y >= surf - 0.01f)
                {
                    _water?.Disturb(new Vector3(p.x, 0f, p.z), 0.1f, -0.012f);
                    b.t.gameObject.SetActive(false);
                    _pool.Push(b.t);
                    _live.RemoveAt(i);
                    continue;
                }
                b.t.position = p;
            }
        }

        // ------------------------------------------------------------------ Gestes sous l'eau (appelé par LoomaGestures)

        public void HandleInput(List<Vector2> pointers, Vector2? quickTap, float scroll)
        {
            if (_phase != Phase.Underwater || LoomaHud.Paused || LoomaHud.ModalOpen)
            {
                if (pointers.Count == 0) _in = In.None; else _in = In.Blocked;
                return;
            }
            if (scroll > 0f) _dist = Mathf.Max(MinDist, _dist * 0.85f);
            else if (scroll < 0f) { if (_dist >= MaxDist - 0.01f) { Surface(); return; } _dist = Mathf.Min(MaxDist, _dist * 1.18f); }

            // souris (clic droit glissé) et clavier : tourner ; W / Z / flèche haut : avancer, S / flèche bas : reculer
            float turn = LoomaGestures.TurnThisFrame;
            if (turn != 0f) { _yawGoal = null; _yaw += turn; _yawVel = 0f; }
            float move = LoomaGestures.MoveAxis;
            if (move != 0f) { _follow = null; SwimAlong(Quaternion.Euler(Mathf.Clamp(_pitch, -10f, 35f) * 0.5f, _yaw, 0f) * Vector3.forward * move, Time.unscaledDeltaTime); }

            int n = pointers.Count;
            if (n >= 2)
            {
                // deux doigts : pincer = avancer / reculer, tourner = pivoter à 360°, glisser = se déplacer
                Vector2 a = pointers[0], b = pointers[1];
                float d = Vector2.Distance(a, b);
                Vector2 mid = (a + b) * 0.5f;
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                if (_in != In.Pinch) { _in = In.Pinch; _pinch = d; _twist = ang; _mid = mid; _yawGoal = null; _yawVel = _pitchVel = 0f; _follow = null; return; }
                if (_pinch > 1f && d > 1f)
                {
                    float nd = _dist * _pinch / d;
                    if (nd > MaxDist * 1.25f) { Surface(); return; }     // on écarte encore : retour à la surface
                    _dist = Mathf.Clamp(nd, MinDist, MaxDist * 1.25f);
                }
                float da = Mathf.DeltaAngle(_twist, ang);
                if (Mathf.Abs(da) < 20f) _yaw += da;
                Vector2 dm = mid - _mid;
                if (dm.sqrMagnitude > 0.5f)
                {
                    float scale = _dist * 1.6f / Mathf.Max(Screen.height, 1);
                    Vector3 right = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right, fwd = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                    MoveFocus(-(right * dm.x + fwd * dm.y) * scale);
                }
                _pinch = d; _twist = ang; _mid = mid;
                return;
            }
            if (n == 1)
            {
                var p = pointers[0];
                if (_in == In.None)
                {
                    if (LoomaHud.IsOverUI(p)) { _in = In.Blocked; return; }
                    _in = In.Pending; _start = _last = p; _t0 = Time.unscaledTime;
                    _yawVel = _pitchVel = 0f;
                    return;
                }
                float slop = Mathf.Max(12f, (Screen.dpi > 0 ? Screen.dpi : 160f) * 0.09f);
                if (_in == In.Pending && (p - _start).magnitude > slop) { _in = In.Orbit; _yawGoal = null; }
                else if (_in == In.Pending && Time.unscaledTime - _t0 > HoldToSwim) { _in = In.Swim; _follow = null; _yawGoal = null; LoomaAudio.Play("ui_click", 0.35f, 0.05f); }
                if (_in == In.Orbit)
                {
                    float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
                    Vector2 d = p - _last;
                    float dy = d.x / Mathf.Max(Screen.width, 1) * 220f, dp = -d.y / Mathf.Max(Screen.height, 1) * 120f;
                    _yaw += dy; _pitch = Mathf.Clamp(_pitch + dp, -25f, 60f);
                    _yawVel = Mathf.Lerp(_yawVel, dy / dt, 0.5f); _pitchVel = Mathf.Lerp(_pitchVel, dp / dt, 0.5f);
                }
                else if (_in == In.Swim)
                {
                    // doigt posé = on nage vers ce point ; le doigt peut glisser pour changer de cap
                    float dt = Time.unscaledDeltaTime;
                    Vector3 dir = _cam.ScreenPointToRay(p).direction;
                    SwimAlong(dir, dt);
                    // le regard se tourne doucement vers le doigt (comme un poisson qui vire)
                    float off = (p.x / Mathf.Max(Screen.width, 1) - 0.5f) * 2f;
                    _yaw += off * 70f * dt;
                    float offY = (p.y / Mathf.Max(Screen.height, 1) - 0.5f) * 2f;
                    _pitch = Mathf.Clamp(_pitch - offY * 30f * dt, -25f, 60f);
                    if (Random.value < dt * 3f) Bubbles(_cam.transform.position + _cam.transform.forward * 0.35f - Vector3.up * 0.1f, 1);
                }
                _last = p;
                return;
            }
            // aucun doigt
            if (_in == In.Pending) Tap(_last);
            else if (_in == In.None && quickTap.HasValue && !LoomaHud.IsOverUI(quickTap.Value)) Tap(quickTap.Value);
            if (_in == In.Pinch && _dist > MaxDist) _dist = MaxDist;
            _in = In.None;
        }

        /// <summary>Rotation animée sous l'eau (boutons de rotation).</summary>
        public void TurnStep(float deg)
        {
            if (_phase != Phase.Underwater) return;
            _yawVel = 0f;
            _yawGoal = (_yawGoal ?? _yaw) + deg;
        }

        /// <summary>Retour à l'orientation de départ (boussole).</summary>
        public void TurnHome()
        {
            if (_phase != Phase.Underwater || _rig == null) return;
            _yawVel = 0f;
            _yawGoal = _rig.HomeYaw + Mathf.Round((_yaw - _rig.HomeYaw) / 360f) * 360f;
        }

        /// <summary>Nager dans une direction (monde) : le point d'intérêt avance, en restant dans l'eau.</summary>
        void SwimAlong(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            dir.y *= 0.6f; // on monte et on descend plus doucement qu'on avance
            Vector3 step = dir * SwimSpeed * dt;
            // le but reste un peu devant le point d'intérêt : mouvement continu, sans à-coups
            Vector3 g = _focusGoal + step;
            Vector3 lead = g - _focus;
            if (lead.magnitude > 0.6f) g = _focus + lead.normalized * 0.6f;
            MoveFocus(g - _focusGoal);
        }

        /// <summary>Déplace le but du point d'intérêt, en glissant le long des berges (jamais hors de l'eau).</summary>
        void MoveFocus(Vector3 delta)
        {
            if (delta.sqrMagnitude < 1e-8f) return;
            Vector3 g = _focusGoal + delta;
            if (!Swimmable(g))
            {
                // on essaie de glisser le long du bord
                Vector3 gx = _focusGoal + new Vector3(delta.x, delta.y, 0f), gz = _focusGoal + new Vector3(0f, delta.y, delta.z);
                if (Swimmable(gx)) g = gx; else if (Swimmable(gz)) g = gz; else g = _focusGoal + new Vector3(0f, delta.y, 0f);
            }
            float bed = LoomaTerrainShape.Height(g.x, g.z), surf = SurfaceY(g);
            g.y = Mathf.Clamp(g.y, bed + 0.12f, Mathf.Max(bed + 0.12f, surf - 0.12f));
            _focusGoal = g;
        }

        bool Swimmable(Vector3 p)
        {
            if (_rig != null && (p.x < _rig.panMin.x - 2f || p.x > _rig.panMax.x + 2f || p.z < _rig.panMin.y - 2f || p.z > _rig.panMax.y + 2f)) return false;
            return LoomaTerrainShape.WaterDepth(p.x, p.z) > 0.22f;
        }

        /// <summary>Suivi d'un animal touché, et recherche du prochain animal caché (flèche au bord de l'écran).</summary>
        void Steer(float dt)
        {
            if (_follow != null)
            {
                _followT -= dt;
                if (_followT <= 0f || !_follow.gameObject.activeInHierarchy) _follow = null;
                else
                {
                    Vector3 fp = _follow.position;
                    if (Swimmable(fp) && fp.y < SurfaceY(fp)) MoveFocus(Vector3.Lerp(_focusGoal, fp, 1f - Mathf.Exp(-dt * 3f)) - _focusGoal);
                }
            }
            _guideTimer -= dt;
            if (_guideTimer <= 0f)
            {
                _guideTimer = 0.5f;
                _guide = null; float best = 14f;
                foreach (var c in LoomaAquaticCritter.All)
                {
                    if (c == null || !c.isActiveAndEnabled || IsKnown(c.species)) continue;
                    float dd = Vector3.Distance(c.transform.position, _focus);
                    if (dd < best) { best = dd; _guide = c; }
                }
            }
        }

        static bool IsKnown(SpeciesId id) => LoomaDiscovery.IsFound(id) || LoomaDiscovery.IsRareFound(id) || LoomaDiscovery.IsBonusFound(id);

        LoomaAquaticCritter _chase; // animal montré par la flèche : la vue l'accompagne pour laisser le temps de le toucher
        float _chaseT;

        void Chase(float dt)
        {
            if (_chase == null) return;
            _chaseT -= dt;
            if (_chaseT <= 0f || !_chase.isActiveAndEnabled || IsKnown(_chase.species) || _rig.Rotating
                || LoomaGestures.FreeStick.sqrMagnitude > 0.01f || Mathf.Abs(LoomaGestures.FreeRise) > 0.01f) { _chase = null; return; }
            Vector3 g = _chase.transform.position, from = _rig.Free.Position, to = g - from;
            _rig.Free.Glide(to.magnitude > 1.1f ? g - to.normalized * 0.9f + Vector3.up * 0.2f : from);
            if (to.sqrMagnitude > 0.04f) _rig.LookAt(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
        }

        /// <summary>Toucher la flèche : on se tourne vers l'animal caché et on nage vers lui.</summary>
        void GoToGuide()
        {
            if (_guide == null) return;
            if (FreeRoam)
            {
                _chase = _guide; _chaseT = 12f;
                Chase(0f);
                LoomaAudio.Play("ui_click", 0.6f, 0.03f);
                return;
            }
            Vector3 d = _guide.transform.position - _focus; d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) _yawGoal = _yaw + Mathf.DeltaAngle(_yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            _follow = _guide.transform; _followT = 3.5f;
            LoomaAudio.Play("ui_click", 0.6f, 0.03f);
        }

        void Tap(Vector2 screen, bool swim = true)
        {
            Ray ray = _cam.ScreenPointToRay(screen);
            // 1) un animal près du rayon (toucher généreux : les animaux bougent et sont petits)
            LoomaCreature best = null; float bestScore = float.MaxValue;
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                if (FreeRoam && _under && c.transform.position.y > SurfaceY(c.transform.position) + 0.05f) continue; // hors de l'eau : libellule, oiseau
                Vector3 v = c.transform.position - ray.origin;
                float along = Vector3.Dot(v, ray.direction);
                if (along < 0.05f || along > 7f) continue;
                float perp = (v - ray.direction * along).magnitude;
                float tol = FreeRoam ? 0.2f + 0.06f * along : 0.16f + 0.03f * along; // en nage libre on touche de plus loin
                if (perp > tol) continue;
                float score = perp / tol + along * 0.05f - (FreeRoam && c is LoomaAquaticCritter ? 0.4f : 0f);
                if (score < bestScore) { bestScore = score; best = c; }
            }
            if (best != null)
            {
                best.OnTouched();
                Bubbles(best.transform.position, 3);
                if (best is LoomaAquaticCritter) { _follow = best.transform; _followT = FollowTime; } // on l'accompagne un moment
                return;
            }
            // 2) le fond : on nage jusque-là
            for (float d = 0.05f; d < 9f; d += 0.05f)
            {
                Vector3 q = ray.origin + ray.direction * d;
                float bed = FreeRoam ? LoomaImmersion.VistaHeight(q.x, q.z) : LoomaTerrainShape.Height(q.x, q.z), surf = SurfaceY(q);
                if (q.y > surf) break; // le rayon sort par la surface
                if (q.y <= bed)
                {
                    Bubbles(q + Vector3.up * 0.03f, 3);
                    LoomaEvents.RaiseTap(q, true); // les poissons curieux viennent voir
                    if (FreeRoam) { if (swim) _rig.Free.Glide(q - ray.direction * Mathf.Min(1f, d * 0.4f) + Vector3.up * 0.25f); return; }
                    _follow = null;
                    if (LoomaTerrainShape.WaterDepth(q.x, q.z) > 0.22f)
                    {
                        Vector3 back = q - ray.direction * Mathf.Min(0.6f, d * 0.4f);
                        _focusGoal = new Vector3(back.x, Mathf.Lerp(bed, surf, 0.35f), back.z);
                    }
                    return; // le son du toucher vient de LoomaAudio (événement Tapped)
                }
            }
            Bubbles(ray.origin + ray.direction * 0.8f, 2);
        }

        // ------------------------------------------------------------------ Interface

        int FoundCount()
        {
            int n = 0;
            foreach (var id in _species) if (LoomaDiscovery.IsFound(id) || LoomaDiscovery.IsRareFound(id) || LoomaDiscovery.IsBonusFound(id)) n++;
            return n;
        }

        void OnGUI()
        {
            UiRects.Clear();
            if (LoomaSplash.Active || _cam == null) return;
            GUI.depth = 8; // derrière le HUD du niveau
            T.UpdateScale();
            var safe = T.Safe;

            if (_look > 0.01f && _grad != null)
            {
                var c0 = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, _look);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _grad, ScaleMode.StretchToFill, true);
                GUI.color = c0;
            }
            if (LoomaHud.ModalOpen) return;

            float bw = T.U(168f), bh = T.U(52f);
            var br = new Rect(safe.x + T.U(14f), safe.yMax - T.U(168f), bw, bh);
            bool freeUnder = _phase == Phase.Surface && _under && FreeRoam;
            if (_phase == Phase.Surface && _rig.FreeRoam) br = new Rect(safe.x + T.U(158f), safe.yMax - T.U(76f), T.U(136f), T.U(46f)); // à droite du joystick
            if (_phase == Phase.Surface && _offer && !freeUnder && !(FreeRoam && _rig.Free.Gliding))
            {
                UiRects.Add(K.Grow(br, T.U(6f)));
                if (K.GlassButton(br, Txt("dive"), Icon.Drop, true, _dives == 0, "dive_btn")) { if (FreeRoam) DiveFree(); else BeginDive(_offerPoint); }
            }
            else if (_phase == Phase.Underwater || freeUnder)
            {
                UiRects.Add(K.Grow(br, T.U(6f)));
                if (K.GlassButton(br, Txt("surface"), Icon.Back, true, false, "surface_btn")) { if (freeUnder) SurfaceFree(); else Surface(); }

                if (_species.Count > 0)
                {
                    int found = FoundCount();
                    if (found >= _species.Count && !_allFound)
                    {
                        _allFound = true; _allFoundTimer = 4f;
                        LoomaProgress.AddShards(20);
                        LoomaAudio.Reward();
                    }
                    string label = string.Format(Txt("count"), found, _species.Count);
                    float pw = K.TextWidth(label, T.SizeBody, K.Weight.Bold) + T.U(64f), ph = T.U(40f);
                    var pr = new Rect(safe.center.x - pw * 0.5f, safe.y + T.U(186f), pw, ph); // sous le compteur du HUD et sous la fiche de découverte
                    K.Pill(pr, Icon.Drop, T.Secondary, label);
                }
                DrawGuide(safe);
                string msg = _allFoundTimer > 0f ? Txt("all_found") : _hintTimer > 0f ? Txt(freeUnder ? "hint_free" : "hint") : null;
                if (msg != null)
                {
                    float a = Mathf.Clamp01(Mathf.Max(_allFoundTimer, _hintTimer));
                    float w = Mathf.Min(safe.width - T.U(28f), T.U(360f)), mid = safe.center.x;
                    if (freeUnder) { w = Mathf.Min(w, safe.width - T.U(108f)); mid = safe.x + T.U(14f) + w * 0.5f; } // à gauche des portraits
                    float h = K.TextHeight(msg, T.SizeBody, K.Weight.SemiBold, w - T.U(28f)) + T.U(20f);
                    var mr = new Rect(mid - w * 0.5f, br.y - h - T.U(freeUnder ? 100f : 14f), w, h);
                    var c = GUI.color; GUI.color = new Color(c.r, c.g, c.b, a);
                    K.Panel(mr, K.Surface.Glass, T.Radius, true);
                    K.Text(K.Inset(mr, 10f), msg, T.SizeBody, K.Weight.SemiBold, T.Text, TextAnchor.MiddleCenter, false, true);
                    GUI.color = c;
                }
            }
        }

        /// <summary>Flèche au bord de l'écran vers l'animal caché le plus proche quand il est hors champ ; la toucher y emmène.</summary>
        void DrawGuide(Rect safe)
        {
            _guideShown = false;
            if (_guide == null || _cam == null || _t < 1f) return;
            Vector3 sp = _cam.WorldToScreenPoint(_guide.transform.position);
            var c0 = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var g = new Vector2(sp.x, Screen.height - sp.y);
            bool onScreen = sp.z > 0f && safe.Contains(g);
            float a = K.Smooth("uw_guide_a", onScreen ? 0f : 1f, 5f);
            if (a < 0.02f) return;
            Vector2 dir = g - c0;
            if (sp.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            // position sur un ovale à l'intérieur de la zone sûre, loin des boutons du haut et du bas
            float rx = safe.width * 0.5f - T.U(44f), ry = safe.height * 0.5f - T.U(150f);
            if (FreeRoam) { rx -= T.U(84f); ry = Mathf.Min(ry, safe.height * 0.5f - T.U(256f)); } // entre le compteur, les flèches et l'aide
            Vector2 c = safe.center;
            float tt = 1f / Mathf.Sqrt(dir.x * dir.x / Mathf.Max(rx * rx, 1f) + dir.y * dir.y / Mathf.Max(ry * ry, 1f));
            Vector2 at = c + dir * tt;
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            float sz = T.U(50f);
            _guideRect = new Rect(at.x - sz * 0.5f, at.y - sz * 0.5f, sz, sz);
            UiRects.Add(K.Grow(_guideRect, T.U(8f)));
            _guideShown = true;
            var col = GUI.color; GUI.color = new Color(col.r, col.g, col.b, col.a * a);
            if (K.ButtonLogic(_guideRect, "uw_guide", out float pr)) GoToGuide();
            var r = K.Scale(_guideRect, pulse * (1f - 0.08f * pr));
            K.Glow(r, T.A(T.Accent, 0.35f), sz * 0.5f / T.K, 12f);
            K.Panel(r, K.Surface.Glass, sz * 0.5f / T.K, false);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, r.center);
            K.IconAt(K.Inset(r, 13f), Icon.Next, T.Accent);
            GUI.matrix = m;
            K.IconAt(new Rect(r.xMax - T.U(16f), r.y - T.U(2f), T.U(16f), T.U(16f)), Icon.Sparkle, T.Sun);
            GUI.color = col;
        }

        // ------------------------------------------------------------------ Textes (FR, EN, ES)

        static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "dive", new[] { "Plonger", "Dive", "Bucear" } },
            { "surface", new[] { "Remonter", "Surface", "Subir" } },
            { "count", new[] { "Animaux cachés {0}/{1}", "Hidden animals {0}/{1}", "Animales ocultos {0}/{1}" } },
            { "hint", new[] {
                "Glisse pour regarder autour, garde le doigt posé pour nager, tourne deux doigts pour pivoter. Touche les animaux pour les découvrir.",
                "Slide to look around, hold your finger down to swim, twist two fingers to turn. Tap animals to discover them.",
                "Desliza para mirar, mantén el dedo para nadar, gira dos dedos para rotar. Toca los animales para descubrirlos." } },
            { "hint_free", new[] {
                "Le rond te fait nager là où tu regardes. Glisse un doigt pour regarder, même vers la surface. Touche les animaux pour les découvrir.",
                "The circle makes you swim where you look. Slide a finger to look around, even up at the surface. Tap animals to discover them.",
                "El círculo te hace nadar hacia donde miras. Desliza un dedo para mirar, incluso hacia la superficie. Toca los animales para descubrirlos." } },
            { "all_found", new[] {
                "Bravo ! Tu as trouvé toute la vie cachée sous l'eau. +20 Éclats",
                "Well done! You found all the life hidden underwater. +20 Shards",
                "¡Bravo! Encontraste toda la vida escondida bajo el agua. +20 Destellos" } },
        };

        static string Txt(string key) => Texts.TryGetValue(key, out var a) ? a[(int)LoomaLoc.Current] : key;
    }
}
