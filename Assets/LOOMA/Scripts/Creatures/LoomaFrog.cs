using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Grenouille : posée sur un nénuphar ou une pierre, elle respire, saute parfois d'un perchoir
    /// à l'autre, plonge quand une vague arrive, nage sous l'eau puis remonte sur un autre perchoir.
    /// </summary>
    public class LoomaFrog : LoomaCreature
    {
        enum State { Sitting, Jumping, Swimming }

        public float size = 0.22f;

        readonly List<LoomaFloater> _pads = new List<LoomaFloater>();
        readonly List<Vector3> _rocks = new List<Vector3>();

        State _state;
        LoomaFloater _pad;            // perchoir actuel si nénuphar
        Vector3 _rock;                // perchoir actuel si pierre
        Vector3 _jumpFrom, _jumpTo;
        LoomaFloater _jumpPad;
        bool _jumpIntoWater;
        float _jumpT, _jumpDur, _jumpHeight;
        float _idleTimer, _swimTimer, _breath, _yaw;
        Vector3 _swimTarget;
        Transform _visual;

        public void Setup(Mesh mesh, Material mat, IEnumerable<LoomaFloater> pads, IEnumerable<Vector3> rocks)
        {
            species = SpeciesId.Frog;
            _pads.AddRange(pads);
            _rocks.AddRange(rocks);
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(size * 1.8f);
            _idleTimer = Random.Range(5f, 10f);
            if (_pads.Count > 0) _pad = _pads[0];
            else if (_rocks.Count > 0) _rock = _rocks[0];
            _state = State.Sitting;
            transform.position = PerchPos();
        }

        void OnEnable() { LoomaEvents.WaveReleased += OnWave; LoomaEvents.Tapped += OnTap; }
        void OnDisable() { LoomaEvents.WaveReleased -= OnWave; LoomaEvents.Tapped -= OnTap; }

        Vector3 PerchPos() => _pad != null ? _pad.TopPoint : _rock;

        void OnWave(Vector3 p, float strength, bool onWater)
        {
            if (_state != State.Sitting) return;
            if (Vector3.Distance(p, transform.position) < 2f + 3f * strength) DiveIntoWater();
        }

        void OnTap(Vector3 p, bool onWater)
        {
            if (_state != State.Sitting) return;
            float d = Vector3.Distance(p, transform.position);
            if (d > 0.4f && d < 0.9f) HopTo(RandomPerch(true)); // on la dérange un peu
        }

        public override void OnTouched()
        {
            base.OnTouched();
            LoomaAudio.Play("frog_croak");
            if (_state == State.Sitting) StartJump(transform.position, null, Vector3.zero, false, 0.35f, 0.25f); // petit saut sur place
        }

        void StartJump(Vector3 from, LoomaFloater pad, Vector3 rock, bool intoWater, float dur, float height)
        {
            _state = State.Jumping;
            _jumpFrom = from;
            _jumpPad = pad;
            _jumpTo = intoWater ? rock : (pad != null ? pad.TopPoint : (rock == Vector3.zero ? from : rock));
            _jumpIntoWater = intoWater;
            _jumpT = 0f;
            _jumpDur = dur;
            _jumpHeight = height;
            if (rock == Vector3.zero && pad == null && !intoWater) { _jumpPad = _pad; }
            Vector3 dir = _jumpTo - from; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) _yaw = Quaternion.LookRotation(dir).eulerAngles.y;
        }

        (LoomaFloater pad, Vector3 rock) RandomPerch(bool near)
        {
            int total = _pads.Count + _rocks.Count;
            for (int i = 0; i < 12; i++)
            {
                int k = Random.Range(0, total);
                if (k < _pads.Count)
                {
                    var pd = _pads[k];
                    if (pd == _pad) continue;
                    if (near && Vector3.Distance(pd.transform.position, transform.position) > 2.5f) continue;
                    return (pd, Vector3.zero);
                }
                var r = _rocks[k - _pads.Count];
                if (r == _rock && _pad == null) continue;
                if (near && Vector3.Distance(r, transform.position) > 2.5f) continue;
                return (null, r);
            }
            return (_pads.Count > 0 ? _pads[Random.Range(0, _pads.Count)] : null, _rocks.Count > 0 ? _rocks[0] : transform.position);
        }

        void HopTo((LoomaFloater pad, Vector3 rock) perch)
        {
            StartJump(transform.position, perch.pad, perch.rock, false, 0.6f, 0.6f);
        }

        void DiveIntoWater()
        {
            // plonge vers un point d'eau profonde proche
            Vector3 p = transform.position;
            for (int i = 0; i < 15; i++)
            {
                Vector2 o = Random.insideUnitCircle * 1.2f;
                float x = p.x + o.x, z = p.z + o.y;
                if (LoomaTerrainShape.WaterDepth(x, z) > 0.4f)
                {
                    StartJump(p, null, new Vector3(x, -0.05f, z), true, 0.45f, 0.4f);
                    LoomaAudio.Play("splash", 0.7f);
                    return;
                }
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _breath += dt * 3.2f;
            switch (_state)
            {
                case State.Sitting:
                    transform.position = PerchPos();
                    _idleTimer -= dt;
                    if (_idleTimer <= 0f)
                    {
                        _idleTimer = Random.Range(7f, 14f);
                        if (Random.value < 0.6f) HopTo(RandomPerch(true));
                        else LoomaAudio.Play("frog_croak", 0.6f);
                    }
                    _visual.localScale = new Vector3(1f, 1f + Mathf.Sin(_breath) * 0.04f, 1f);
                    break;

                case State.Jumping:
                    _jumpT += dt / _jumpDur;
                    Vector3 to = _jumpIntoWater ? _jumpTo : (_jumpPad != null ? _jumpPad.TopPoint : _jumpTo);
                    float t = Mathf.Clamp01(_jumpT);
                    Vector3 pos = Vector3.Lerp(_jumpFrom, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * _jumpHeight);
                    transform.position = pos;
                    float stretch = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
                    _visual.localScale = new Vector3(1f / Mathf.Sqrt(stretch), 1f / Mathf.Sqrt(stretch), stretch);
                    if (t >= 1f) Land();
                    break;

                case State.Swimming:
                    _swimTimer -= dt;
                    Vector3 sp = transform.position;
                    Vector3 dir = _swimTarget - sp; dir.y = 0f;
                    if (dir.magnitude > 0.05f)
                    {
                        sp += dir.normalized * Mathf.Min(0.9f * dt, dir.magnitude);
                        _yaw = Mathf.LerpAngle(_yaw, Quaternion.LookRotation(dir).eulerAngles.y, dt * 4f);
                    }
                    sp.y = Mathf.Lerp(sp.y, -0.22f, dt * 3f);
                    transform.position = sp;
                    _visual.localScale = new Vector3(1f, 0.9f, 1.1f + Mathf.Sin(_breath * 3f) * 0.1f);
                    if (_swimTimer <= 0f)
                    {
                        var perch = RandomPerch(false);
                        StartJump(sp, perch.pad, perch.rock, false, 0.7f, 0.7f);
                        LoomaWater.Instance?.Disturb(sp, 0.3f, -0.06f);
                        LoomaAudio.Play("splash", 0.5f);
                    }
                    break;
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        void Land()
        {
            if (_jumpIntoWater)
            {
                _state = State.Swimming;
                _swimTimer = Random.Range(3f, 5f);
                _pad = null;
                LoomaWater.Instance?.Disturb(transform.position, 0.35f, -0.12f);
                var perch = RandomPerch(false);
                _swimTarget = perch.pad != null ? perch.pad.transform.position : perch.rock;
                return;
            }
            _state = State.Sitting;
            if (_jumpPad != null) _pad = _jumpPad;
            else { _pad = null; _rock = _jumpTo; }
            if (_pad != null) LoomaWater.Instance?.Disturb(_pad.transform.position, 0.3f, -0.04f);
            _visual.localScale = Vector3.one;
        }
    }
}
