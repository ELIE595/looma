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
    /// Gestes LOOMA (un doigt) :
    ///   toucher bref      → ondulation
    ///   appui long        → vague (plus l'appui dure, plus la vague est forte)
    ///   glisser           → courant dans la direction du doigt
    /// Deux doigts : zoom (pincer) et déplacement de la caméra. Souris : clic gauche = doigt, molette = zoom.
    /// Fonctionne avec le nouveau Input System (par défaut dans Unity 6) ou l'ancien Input Manager.
    /// </summary>
    public class LoomaGestures : MonoBehaviour
    {
        public float longPressDelay = 0.4f;
        public float fullChargeSeconds = 1.4f;

        public static bool UsedTap, UsedLong, UsedDrag, UsedCamera;

        enum State { None, Pending, Drag, Long, Multi, Blocked }

        struct PointerInfo { public int id; public Vector2 pos; }

        Camera _cam;
        LoomaCameraRig _rig;
        LoomaWater _water;
        LoomaFlow _flow;
        Transform _ring;
        Material _ringMat;

        readonly List<PointerInfo> _pointers = new List<PointerInfo>(4);
        State _state;
        Vector2 _start, _last;
        Vector2? _quickTap;
        float _t0;
        float _charge;
        Vector3 _lastWorld;
        bool _lastWorldValid, _lastOnWater;
        float _scroll;

        // Pincer / déplacer
        float _pinchDist;
        Vector2 _pinchMid;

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
            UsedTap = UsedLong = UsedDrag = UsedCamera = false;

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
#endif
        }

        void Update()
        {
            if (_cam == null) return;
            GatherPointers();
            if (LoomaSplash.Active) { _pointers.Clear(); _state = State.None; _scroll = 0f; }

            if (_scroll != 0f && _rig != null) _rig.Zoom(_scroll > 0 ? 0.9f : 1.1f);

            int count = _pointers.Count;

            if (count >= 2)
            {
                if (_state != State.Multi) BeginMulti();
                UpdateMulti();
            }
            else if (_state == State.Multi || _state == State.Blocked)
            {
                if (count == 0) _state = State.None;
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

        // ------------------------------------------------------------------ Un doigt

        void UpdateSingle(Vector2 p)
        {
            float held = Time.unscaledTime - _t0;
            bool hit = WorldPoint(p, out Vector3 world, out bool onWater);

            if (_state == State.Pending)
            {
                if ((p - _start).magnitude > DragThreshold) _state = State.Drag;
                else if (held > longPressDelay) _state = State.Long;
            }

            if (_state == State.Drag && hit)
            {
                if (_lastWorldValid)
                {
                    float dt = Mathf.Max(Time.deltaTime, 1e-3f);
                    Vector3 vel = (world - _lastWorld) / dt;
                    vel.y = 0f;
                    if (vel.magnitude > 6f) vel = vel.normalized * 6f;
                    if (onWater)
                    {
                        _flow?.AddCurrent(world, vel * 0.5f, 1.3f);
                        float speed = Mathf.Min(vel.magnitude, 3f);
                        _water?.Disturb(world, 0.25f, -0.01f * speed);
                    }
                    LoomaEvents.RaiseDrag(world, vel, onWater);
                    UsedDrag = true;
                }
                _touchPos = world;
                _touchTarget = 1f;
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
            if (state == State.Pending) DoTap(_last);
            else if (state == State.Long) DoWave();
        }

        void DoTap(Vector2 screen)
        {
            UsedTap = true;
            // 1) Un animal sous le doigt ?
            Ray ray = _cam.ScreenPointToRay(screen);
            if (Physics.SphereCast(ray, 0.3f, out RaycastHit h, 100f, ~0, QueryTriggerInteraction.Collide))
            {
                var creature = h.collider.GetComponentInParent<LoomaCreature>();
                if (creature != null) creature.OnTouched();
            }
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
            _state = State.Multi;
            _pinchDist = Vector2.Distance(_pointers[0].pos, _pointers[1].pos);
            _pinchMid = (_pointers[0].pos + _pointers[1].pos) * 0.5f;
        }

        void UpdateMulti()
        {
            float d = Vector2.Distance(_pointers[0].pos, _pointers[1].pos);
            Vector2 mid = (_pointers[0].pos + _pointers[1].pos) * 0.5f;
            if (_rig != null)
            {
                if (_pinchDist > 1f && d > 1f) _rig.Zoom(_pinchDist / d);
                _rig.PanScreen(mid - _pinchMid);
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
