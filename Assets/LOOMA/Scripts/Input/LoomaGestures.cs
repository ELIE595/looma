using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

namespace Looma
{
    /// <summary>
    /// Gestes LOOMA, tout se fait avec un seul doigt (v0.9.1, demande d'Elie : « comme une vraie carte ») :
    ///   glisser           → la carte suit le doigt (le point touché reste sous le doigt), élan au lâcher, bords souples ;
    ///                       en passant, le doigt fait réagir le monde : traînée d'ondulations, courant qui dévie,
    ///                       plantes qui se couchent, animaux proches qui s'écartent puis reviennent
    ///   toucher bref      → éclaboussure et ondulations sur l'eau ; un animal touché réagit
    ///   double-toucher    → recentrer la vue
    ///   appui long        → vague (plus l'appui dure, plus la vague est forte)
    /// Deux doigts (facultatif) : pincer pour zoomer. Souris : clic gauche = doigt, molette = zoom.
    /// Les touches sont lues à chaque image (Update), sans lissage qui ajouterait du retard.
    /// Fonctionne avec le nouveau Input System (par défaut dans Unity 6) ou l'ancien Input Manager.
    /// </summary>
    public class LoomaGestures : MonoBehaviour
    {
        public float longPressDelay = 0.4f;
        public float fullChargeSeconds = 1.4f;

        public static bool UsedTap, UsedLong, UsedDrag, UsedCamera, UsedWalk;

        enum State { None, Pending, Drag, Long, Multi, Blocked }

        struct PointerInfo { public int id; public Vector2 pos; }

        Camera _cam;
        LoomaCameraRig _rig;
        LoomaWater _water;
        LoomaFlow _flow;
        Transform _ring;
        Material _ringMat;

        readonly List<PointerInfo> _pointers = new List<PointerInfo>(4);
        readonly List<Vector2> _diveTouches = new List<Vector2>(4);
        State _state;
        Vector2 _start, _last;
        Vector2? _quickTap;
        float _t0;
        float _charge;
        Vector3 _lastWorld;
        bool _lastWorldValid, _lastOnWater;
        float _scroll;

        // Pincer / déplacer / tourner (deux doigts)
        float _pinchDist;
        Vector2 _pinchMid;
        float _twistAngle, _twistAccum;
        bool _twisting;

        // Souris (clic droit glissé) et clavier (Q / E, flèches gauche / droite) : tourner la plateforme
        float _mouseTurn, _keyTurn;
        bool _mouseTurning, _keyTurning;
        Vector2 _rmbLast;

        /// <summary>Rotation demandée cette image par la souris et le clavier (degrés), utilisée aussi sous l'eau.</summary>
        public static float TurnThisFrame { get; private set; }
        /// <summary>Nage au clavier sous l'eau : +1 avancer (W / Z / flèche haut), -1 reculer (S / flèche bas).</summary>
        public static float MoveAxis { get; private set; }

        /// <summary>Déplacement libre (vue immersive) : joystick et clavier, x = côté, y = avant ; puis monter (+1) ou descendre (-1).</summary>
        public static Vector2 FreeStick { get; private set; }
        public static float FreeRise { get; private set; }
        float _sideAxis, _riseAxis, _mouseTilt;

        // Carte saisie au doigt
        Vector3 _grab;            // point du monde saisi (reste sous le doigt)
        bool _grabOnWater, _grabValid;
        float _brushTimer, _trailTimer;
        float _lastTapTime = -1f;
        Vector2 _lastTapPos;

        // Plantes qui s'écartent sous le doigt
        Vector3 _touchPos;
        float _touchStrength, _touchTarget;

        // Anneau d'appui long
        float _ringFade;
        float _ringScale;

        float DragThreshold => Mathf.Max(12f, (Screen.dpi > 0 ? Screen.dpi : 160f) * 0.09f);

        public void Init(Camera cam, LoomaCameraRig rig, LoomaWater water, LoomaFlow flow, Material ringMaterial)
        {
            _cam = cam;
            _rig = rig;
            _water = water;
            _flow = flow;
            UsedTap = UsedLong = UsedDrag = UsedCamera = UsedWalk = false;

            var mb = new MeshBuilder();
            mb.AddRing(0.78f, 1f, 64, Color.white);
            var go = new GameObject("LongPressRing");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("LOOMA_Ring");
            var mr = go.AddComponent<MeshRenderer>();
            _ringMat = new Material(ringMaterial);
            mr.sharedMaterial = _ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _ring = go.transform;
            _ring.gameObject.SetActive(false);

#if ENABLE_INPUT_SYSTEM
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
#endif
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector("_LoomaTouch", Vector4.zero);
            FreeStick = Vector2.zero; FreeRise = 0f;
        }

        void GatherPointers()
        {
            _pointers.Clear();
            _scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            _quickTap = null;
            foreach (var t in ETouch.activeTouches)
            {
                var ph = t.phase;
                // Toucher court commencé et fini dans la même image (fréquent à 30 i/s) : on le garde comme un toucher.
                if (ph == UnityEngine.InputSystem.TouchPhase.Ended && t.isTap) { _quickTap = t.screenPosition; continue; }
                if (ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled) continue;
                _pointers.Add(new PointerInfo { id = t.touchId, pos = t.screenPosition });
            }
            var mouse = Mouse.current;
            if (_pointers.Count == 0 && mouse != null)
            {
                if (mouse.leftButton.isPressed) _pointers.Add(new PointerInfo { id = -1, pos = mouse.position.ReadValue() });
                else if (mouse.leftButton.wasPressedThisFrame && mouse.leftButton.wasReleasedThisFrame) _quickTap = mouse.position.ReadValue();
                float s = mouse.scroll.ReadValue().y;
                _scroll = Mathf.Abs(s) > 0.01f ? Mathf.Sign(s) : 0f;
            }
            _mouseTurn = _mouseTilt = 0f;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 mp = mouse.position.ReadValue();
                if (mouse.rightButton.wasPressedThisFrame) _rmbLast = mp;
                _mouseTurn = (mp.x - _rmbLast.x) * 0.3f; _mouseTilt = (_rmbLast.y - mp.y) * 0.25f;
                _rmbLast = mp;
            }
            var kb = Keyboard.current;
            _keyTurn = 0f;
            if (kb != null)
            {
                if (kb.qKey.isPressed || kb.leftArrowKey.isPressed) _keyTurn -= 1f;
                if (kb.eKey.isPressed || kb.rightArrowKey.isPressed) _keyTurn += 1f;
            }
            MoveAxis = kb == null ? 0f : (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            _sideAxis = kb == null ? 0f : (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            _riseAxis = kb == null ? 0f : (kb.spaceKey.isPressed || kb.rKey.isPressed ? 1f : 0f) - (kb.fKey.isPressed || kb.leftShiftKey.isPressed ? 1f : 0f);
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                _pointers.Add(new PointerInfo { id = t.fingerId, pos = t.position });
            }
            if (_pointers.Count == 0)
            {
                if (Input.GetMouseButton(0)) _pointers.Add(new PointerInfo { id = -1, pos = Input.mousePosition });
                float s = Input.mouseScrollDelta.y;
                _scroll = Mathf.Abs(s) > 0.01f ? Mathf.Sign(s) : 0f;
            }
            _mouseTurn = _mouseTilt = 0f;
            if (Input.GetMouseButton(1))
            {
                Vector2 mp = Input.mousePosition;
                if (Input.GetMouseButtonDown(1)) _rmbLast = mp;
                _mouseTurn = (mp.x - _rmbLast.x) * 0.3f; _mouseTilt = (_rmbLast.y - mp.y) * 0.25f;
                _rmbLast = mp;
            }
            _keyTurn = 0f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) _keyTurn -= 1f;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.RightArrow)) _keyTurn += 1f;
            MoveAxis = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            _sideAxis = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            _riseAxis = (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.R) ? 1f : 0f) - (Input.GetKey(KeyCode.F) || Input.GetKey(KeyCode.LeftShift) ? 1f : 0f);
#endif
            bool mouseHeld = _mouseTurn != 0f;
#if ENABLE_INPUT_SYSTEM
            mouseHeld = Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
            mouseHeld = Input.GetMouseButton(1);
#endif
            TurnThisFrame = _mouseTurn + _keyTurn * 90f * Time.unscaledDeltaTime;
            // surface : la souris et le clavier tournent la plateforme (l'élan reste au lâcher)
            if (_rig != null && !LoomaDive.Active)
            {
                float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
                if (mouseHeld || _keyTurn != 0f) { if (_rig.Immersed) _rig.Look(TurnThisFrame, _mouseTilt, dt); else _rig.RotateBy(TurnThisFrame, dt); _mouseTurning = mouseHeld; _keyTurning = _keyTurn != 0f; UsedCamera = true; }
                else if (_mouseTurning || _keyTurning) { _mouseTurning = _keyTurning = false; _rig.EndRotate(); }
            }
        }

        void Update()
        {
            if (_cam == null) return;
            GatherPointers();
            ReadMove();
            if (LoomaSplash.Active) { _pointers.Clear(); _state = State.None; _scroll = 0f; }

            // Plongée : sous l'eau, les gestes servent à regarder, nager et découvrir (voir LoomaDive)
            if (LoomaDive.Active)
            {
                if (_state == State.Drag || _state == State.Multi) _rig?.EndGrab();
                _state = State.None; _touchTarget = 0f;
                _diveTouches.Clear();
                foreach (var pt in _pointers) _diveTouches.Add(pt.pos);
                LoomaDive.Instance.HandleInput(_diveTouches, _quickTap, _scroll);
                UpdateTouchVector();
                UpdateRing();
                return;
            }

            if (_scroll != 0f && _rig != null) _rig.ZoomAt(_scroll > 0 ? 0.88f : 1.12f, CursorPos()); // zoom précis vers le curseur

            int count = _pointers.Count;

            if (count >= 2)
            {
                if (_state != State.Multi) BeginMulti();
                UpdateMulti();
            }
            else if (_state == State.Multi || _state == State.Blocked)
            {
                if (count == 0) { if (_state == State.Multi) { _rig?.EndGrab(); if (_twisting || (_rig != null && _rig.Immersed)) _rig?.EndRotate(); _twisting = false; } _state = State.None; }
            }
            else if (count == 1)
            {
                var p = _pointers[0].pos;
                if (_state == State.None)
                {
                    if (LoomaHud.IsOverUI(p)) { _state = State.Blocked; }
                    else
                    {
                        _state = State.Pending;
                        _start = _last = p;
                        _t0 = Time.unscaledTime;
                        _lastWorldValid = false;
                        _charge = 0f;
                    }
                }
                else
                {
                    UpdateSingle(p);
                }
            }
            else if (count == 0 && _state != State.None)
            {
                Release();
            }
            else if (count == 0 && _quickTap.HasValue && !LoomaHud.IsOverUI(_quickTap.Value))
            {
                // toucher perdu entre deux images : on le rejoue comme un toucher normal
                _state = State.Pending;
                _start = _last = _quickTap.Value;
                _t0 = Time.unscaledTime;
                _lastWorldValid = false;
                _charge = 0f;
                Release();
            }

            UpdateTouchVector();
            UpdateRing();
        }

        // ------------------------------------------------------------------ Déplacement libre

        /// <summary>Un doigt tient le joystick, un autre un bouton monter ou descendre, un autre encore tourne la vue : chacun est suivi à part.</summary>
        void ReadMove()
        {
            bool free = _rig != null && _rig.FreeRoam && !LoomaSplash.Active && !LoomaHud.Paused && !LoomaHud.ModalOpen;
            _touches.Clear();
            foreach (var p in _pointers) _touches.Add(new KeyValuePair<int, Vector2>(p.id, p.pos));
            LoomaMoveControls.Read(_touches, free, ref _quickTap);
            for (int i = _pointers.Count - 1; i >= 0; i--) if (LoomaMoveControls.Owns(_pointers[i].id)) _pointers.RemoveAt(i);
            if (!free) { FreeStick = Vector2.zero; FreeRise = 0f; return; }
            FreeStick = Vector2.ClampMagnitude(LoomaMoveControls.Stick + new Vector2(_sideAxis, MoveAxis), 1f);
            FreeRise = Mathf.Clamp(LoomaMoveControls.Rise + _riseAxis, -1f, 1f);
            if (FreeStick != Vector2.zero || FreeRise != 0f) UsedWalk = true;
        }

        readonly List<KeyValuePair<int, Vector2>> _touches = new List<KeyValuePair<int, Vector2>>(5);

        // ------------------------------------------------------------------ Un doigt

        void UpdateSingle(Vector2 p)
        {
            float held = Time.unscaledTime - _t0;
            bool hit = WorldPoint(p, out Vector3 world, out bool onWater);

            if (_state == State.Pending)
            {
                if ((p - _start).magnitude > DragThreshold) BeginDrag();
                else if (held > longPressDelay && !LoomaDive.CameraUnderwater) _state = State.Long;
            }

            if (_state == State.Drag)
            {
                UpdateDrag(p);
                _last = p;
                return;
            }
            else if (_state == State.Long && hit)
            {
                _charge = Mathf.Clamp01((held - longPressDelay) / fullChargeSeconds);
                if (onWater) _water?.Disturb(world, 0.35f, -0.0035f * (0.5f + _charge));
                _touchPos = world;
                _touchTarget = 0.5f + 0.5f * _charge;
                _ring.gameObject.SetActive(true);
                _ring.position = world + Vector3.up * 0.03f;
                _ringScale = 0.35f + _charge * 1.6f;
                _ringFade = 1f;
            }

            if (hit) { _lastWorld = world; _lastWorldValid = true; _lastOnWater = onWater; }
            _last = p;
        }

        void Release()
        {
            var state = _state;
            _state = State.None;
            if (state == State.Pending)
            {
                // double-toucher : recentrer la vue (le toucher garde aussi son effet sur l'eau)
                if (Time.unscaledTime - _lastTapTime < 0.32f && (_last - _lastTapPos).magnitude < DragThreshold * 3f)
                {
                    // vue immersive : on s'avance vers l'endroit touché (la boussole ramène au départ)
                    if (LoomaDive.CameraUnderwater) { LoomaDive.Instance.TouchUnderwater(_last, true); UsedWalk = true; }
                    else if (_rig != null && _rig.Immersed) { if (WorldPoint(_last, out Vector3 to, out _)) { _rig.WalkTo(to); UsedWalk = true; } }
                    else _rig?.Recenter();
                    _lastTapTime = -1f;
                }
                else { _lastTapTime = Time.unscaledTime; _lastTapPos = _last; }
                DoTap(_last);
            }
            else if (state == State.Long) DoWave();
            else if (state == State.Drag) { _rig?.EndGrab(); _rig?.EndRotate(); }
        }

        // ------------------------------------------------------------------ Glisser : la carte suit le doigt

        void BeginDrag()
        {
            _state = State.Drag;
            UsedDrag = UsedCamera = true;
            // point saisi : le sol (ou l'eau) sous le doigt au début du geste ; sinon le plan du bassin
            _grabValid = WorldPoint(_start, out _grab, out _grabOnWater);
            if (!_grabValid && _rig != null) _grabValid = _rig.GroundPoint(_start, 0f, out _grab);
            _rig?.BeginGrab();
            _brushTimer = _trailTimer = 0f;
        }

        void UpdateDrag(Vector2 p)
        {
            if (_rig == null) return;
            if (_rig.Immersed)
            {
                // vue immersive : le doigt tourne la tête ; le regard va dans le sens du geste, en haut, en bas, à gauche, à droite
                // (demandes d'Elie, 25/12/2026), à la même vitesse sur tous les écrans ; un balayage de la largeur d'un téléphone tourne d'environ 110°
                float perPixel = 1f / Mathf.Max(Screen.height, 1);
                Vector2 dp = p - _last;
                _rig.Look(dp.x * perPixel * 240f, -dp.y * perPixel * 190f, Mathf.Max(Time.unscaledDeltaTime, 1e-3f));
                return;
            }
            if (!_grabValid) return;
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
            // le point saisi doit revenir sous le doigt : on déplace la carte de l'écart, sans lissage
            if (_rig.GroundPoint(p, _grab.y, out Vector3 under)) _rig.GrabMove(_grab - under, dt);

            // Le monde réagit au passage du doigt. Le doigt « avance » sur le monde dans le sens où il glisse sur l'écran,
            // c'est-à-dire à l'opposé du mouvement de la caméra.
            Vector3 vel = -_rig.Velocity; vel.y = 0f;
            float speed = vel.magnitude;
            if (speed > 6f) vel = vel / speed * 6f;
            Vector3 dir = speed > 0.01f ? vel / speed : Vector3.zero;
            if (_grabOnWater && speed > 0.15f)
            {
                _flow?.AddCurrent(_grab, vel * 0.3f, 1.1f);                    // le courant dévie un peu
                _trailTimer -= dt;
                if (_trailTimer <= 0f)
                {
                    _trailTimer = 0.05f;
                    // traînée : de petites ondes juste derrière le doigt
                    float back = Random.Range(0.15f, 0.7f);
                    Vector3 q = _grab - dir * back + Vector3.Cross(Vector3.up, dir) * Random.Range(-0.15f, 0.15f);
                    _water?.Disturb(q, 0.22f, -0.012f * Mathf.Min(speed, 3f));
                }
            }
            LoomaEvents.RaiseDrag(_grab, vel, _grabOnWater);
            _brushTimer -= dt;
            if (_brushTimer <= 0f && speed > 0.3f)
            {
                _brushTimer = 0.25f;
                LoomaEvents.RaiseBrush(_grab, Mathf.Clamp01(speed / 4f));      // plantes et animaux proches
            }
            _touchPos = _grab;                                                  // l'herbe se couche sous le doigt
            _touchTarget = Mathf.Clamp01(0.4f + speed / 4f);
        }

        void DoTap(Vector2 screen)
        {
            UsedTap = true;
            if (LoomaDive.CameraUnderwater) { LoomaDive.Instance.TouchUnderwater(screen, false); return; }
            // 1) Un animal sous le doigt ?
            Ray ray = _cam.ScreenPointToRay(screen);
            // On regarde tout ce qui est sous le doigt (un papillon ou un nénuphar devant ne doit pas cacher l'animal),
            // et on garde l'animal le plus proche du rayon, en préférant une espèce pas encore découverte.
            LoomaCreature best = null;
            float bestScore = float.MaxValue;
            foreach (var h in Physics.SphereCastAll(ray, 0.45f, 100f, ~0, QueryTriggerInteraction.Collide))
            {
                var c = h.collider.GetComponentInParent<LoomaCreature>();
                if (c == null) continue;
                Vector3 toC = c.transform.position - ray.origin;
                float off = Vector3.Cross(ray.direction, toC).magnitude;           // écart au rayon
                float score = off + (LoomaDiscovery.IsFound(c.species) ? 1f : 0f);
                if (score < bestScore) { bestScore = score; best = c; }
            }
            if (best != null) best.OnTouched();
            if (WorldPoint(screen, out Vector3 near, out _)) DiscoverNear(near, best);
            DiscoverAlongRay(ray, best);
            // 2) L'eau ou le sol
            if (WorldPoint(screen, out Vector3 world, out bool onWater))
            {
                if (onWater)
                {
                    _water?.Disturb(world, 0.38f, -0.12f);
                    _flow?.AddRadial(world, 0.25f, 0.8f);
                }
                _touchPos = world;
                _touchStrength = 1f;
                LoomaEvents.RaiseTap(world, onWater);
            }
        }

        /// <summary>
        /// Toucher facile (v0.9.3, « les gens sont trop bloqués ») : un toucher à moins de 0,8 m d'un animal obligatoire
        /// pas encore trouvé le découvre, qu'il soit caché, petit ou en train de fuir.
        /// </summary>
        void DiscoverNear(Vector3 p, LoomaCreature already)
        {
            const float r = 0.8f;
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                if (c == already || !LoomaDiscovery.InLevel(c.species) || LoomaDiscovery.IsFound(c.species)) continue;
                Vector3 d = c.transform.position - p; d.y = 0f;
                if (d.magnitude > r) continue;
                c.OnTouched();                       // réaction (la salamandre sort de ses feuilles…)
                LoomaDiscovery.Discover(c.species);
            }
            LoomaAmbientFauna.Instance?.DiscoverNear(p, r);
        }

        /// <summary>v1.0 : l'animal obligatoire que le doigt couvre à l'écran est découvert, même en hauteur (le point au sol peut être loin).</summary>
        void DiscoverAlongRay(Ray ray, LoomaCreature already)
        {
            const float r = 0.55f;
            foreach (var c in FindObjectsByType<LoomaCreature>(FindObjectsSortMode.None))
            {
                if (c == already || !LoomaDiscovery.InLevel(c.species) || LoomaDiscovery.IsFound(c.species)) continue;
                Vector3 to = c.transform.position - ray.origin;
                if (Vector3.Dot(to, ray.direction) <= 0f || Vector3.Cross(ray.direction, to).magnitude > r) continue;
                c.OnTouched();
                LoomaDiscovery.Discover(c.species);
            }
            LoomaAmbientFauna.Instance?.DiscoverAlongRay(ray, r);
        }

        void DoWave()
        {
            UsedLong = true;
            if (!_lastWorldValid) return;
            float c = _charge;
            if (_lastOnWater)
            {
                _water?.Disturb(_lastWorld, 0.6f + 1.0f * c, -(0.18f + 0.32f * c));
                _flow?.AddRadial(_lastWorld, 0.6f + 1.4f * c, 1.5f + 2f * c);
            }
            _touchPos = _lastWorld;
            _touchStrength = 1f;
            LoomaEvents.RaiseWave(_lastWorld, c, _lastOnWater);
            _ringScale = 0.6f + c * 2.4f;
        }

        // ------------------------------------------------------------------ Deux doigts

        void BeginMulti()
        {
            if (_state == State.Long) _ringFade = 0f;
            if (_state == State.Drag) _rig?.EndGrab();
            _state = State.Multi;
            _pinchDist = Vector2.Distance(_pointers[0].pos, _pointers[1].pos);
            _pinchMid = (_pointers[0].pos + _pointers[1].pos) * 0.5f;
            _grabValid = _rig != null && _rig.GroundPoint(_pinchMid, 0f, out _grab);
            _rig?.BeginGrab();
            _twistAngle = TwistAngle();
            _twistAccum = 0f;
            _twisting = false;
        }

        static Vector2 CursorPos()
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#else
            return Input.mousePosition;
#endif
        }

        float TwistAngle()
        {
            Vector2 v = _pointers[1].pos - _pointers[0].pos;
            return Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
        }

        void UpdateMulti()
        {
            float d = Vector2.Distance(_pointers[0].pos, _pointers[1].pos);
            Vector2 mid = (_pointers[0].pos + _pointers[1].pos) * 0.5f;
            if (_rig != null)
            {
                if (_pinchDist > 1f && d > 1f) _rig.Zoom(_pinchDist / d, true);
                // Tourner les deux doigts = tourner la plateforme à 360° autour du point pincé.
                // Petite zone morte (5°) pour qu'un simple pincement ne fasse pas tourner la vue.
                float ang = TwistAngle(), da = Mathf.DeltaAngle(_twistAngle, ang);
                if (_rig.Immersed) da = -da; // à hauteur d'homme, on tourne la tête comme un volant : dans le sens des doigts
                _twistAngle = ang;
                float dtm = Mathf.Max(Time.unscaledDeltaTime, 1e-3f);
                if (!_twisting) { _twistAccum += da; if (Mathf.Abs(_twistAccum) > 5f) { _twisting = true; _rig.RotateBy(_twistAccum, dtm); } }
                else _rig.RotateBy(da, dtm);
                if (_rig.Immersed)
                {
                    // les deux doigts qui glissent ensemble tournent aussi la tête
                    Vector2 dm = mid - _pinchMid; float per = 1f / Mathf.Max(Screen.height, 1);
                    _rig.Look(dm.x * per * 180f, -dm.y * per * 140f, dtm);
                }
                else if (_grabValid && _rig.GroundPoint(mid, _grab.y, out Vector3 under)) _rig.GrabMove(_grab - under, Mathf.Max(Time.unscaledDeltaTime, 1e-3f));
            }
            _pinchDist = d;
            _pinchMid = mid;
            UsedCamera = true;
        }

        // ------------------------------------------------------------------ Outils

        bool WorldPoint(Vector2 screen, out Vector3 world, out bool onWater)
        {
            Ray ray = _cam.ScreenPointToRay(screen);
            return LoomaTerrainShape.Raycast(ray, out world, out onWater);
        }

        void UpdateTouchVector()
        {
            bool held = _state == State.Drag || _state == State.Long;
            if (!held) _touchTarget = 0f;
            float speed = held ? 8f : 3f;
            _touchStrength = Mathf.MoveTowards(_touchStrength, _touchTarget, Time.deltaTime * speed);
            Shader.SetGlobalVector("_LoomaTouch", new Vector4(_touchPos.x, _touchPos.y, _touchPos.z, _touchStrength));
        }

        void UpdateRing()
        {
            if (_ring == null || !_ring.gameObject.activeSelf) return;
            bool charging = _state == State.Long;
            if (!charging)
            {
                _ringFade = Mathf.MoveTowards(_ringFade, 0f, Time.deltaTime * 2.5f);
                _ringScale += Time.deltaTime * 3f;
                if (_ringFade <= 0f) { _ring.gameObject.SetActive(false); return; }
            }
            float pulse = charging ? 1f + Mathf.Sin(Time.time * 10f) * 0.04f : 1f;
            _ring.localScale = Vector3.one * (_ringScale * pulse);
            var c = Color.Lerp(new Color(0.85f, 1f, 0.97f), new Color(0.35f, 0.95f, 0.85f), _charge);
            c.a = 0.75f * _ringFade;
            _ringMat.SetColor("_BaseColor", c);
        }
    }
}
