using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Martin-pêcheur : perché au bout d'une branche au-dessus de l'eau, il hoche la tête et guette.
    /// Quand on touche l'eau près de lui (ou de temps en temps tout seul), il plonge comme une flèche,
    /// éclabousse, puis remonte sur un perchoir. Le toucher le fait découvrir.
    /// </summary>
    public class LoomaKingfisher : LoomaCreature
    {
        enum State { Perched, Diving, Under, Returning }

        public float size = 0.22f;
        public float reactRadius = 3.2f;

        readonly List<Vector3> _perches = new List<Vector3>();
        State _state;
        int _perch;
        Vector3 _from, _to, _divePoint;
        float _t, _dur, _idle, _bob, _yaw;
        Transform _visual;

        public void Setup(Mesh mesh, Material mat, IEnumerable<Vector3> perches, int startPerch)
        {
            species = SpeciesId.Kingfisher;
            _perches.AddRange(perches);
            _perch = Mathf.Clamp(startPerch, 0, Mathf.Max(0, _perches.Count - 1));
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = v.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(size * 2.6f);
            transform.position = _perches.Count > 0 ? _perches[_perch] : Vector3.up;
            FaceWater();
            _idle = Random.Range(10f, 18f);
            _state = State.Perched;
        }

        void OnEnable() => LoomaEvents.Tapped += OnTap;
        void OnDisable() => LoomaEvents.Tapped -= OnTap;

        void OnTap(Vector3 p, bool onWater)
        {
            if (!onWater || _state != State.Perched) return;
            if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z)) < reactRadius)
                Dive(new Vector3(p.x, LoomaTerrainShape.WaterLevel, p.z));
        }

        public override void OnTouched()
        {
            base.OnTouched();
            LoomaAudio.Play("kingfisher_call", 0.8f, 0.08f);
            _bob = 1f; // petit hochement surpris
        }

        void FaceWater()
        {
            // regarde vers le milieu du cours d'eau le plus proche
            LoomaTerrainShape.DistanceToStream(transform.position.x, transform.position.z, out float t, out _);
            Vector2 c = LoomaTerrainShape.StreamPoint(t, out _);
            Vector3 d = new Vector3(c.x - transform.position.x, 0f, c.y - transform.position.z);
            if (d.sqrMagnitude > 0.01f) _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        void Dive(Vector3 point)
        {
            _state = State.Diving;
            _from = transform.position;
            _divePoint = point;
            _to = point + Vector3.down * 0.25f;
            _t = 0f;
            _dur = Mathf.Clamp(Vector3.Distance(_from, _to) / 5.5f, 0.28f, 0.6f);
            Vector3 d = _to - _from;
            _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (_state)
            {
                case State.Perched:
                {
                    _idle -= dt;
                    _bob = Mathf.MoveTowards(_bob, 0f, dt * 2f);
                    float nod = Mathf.Sin(Time.time * 2.3f + GetInstanceID()) * 4f + _bob * 18f * Mathf.Sin(Time.time * 20f);
                    _visual.localRotation = Quaternion.Euler(nod, 0f, 0f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _yaw, 0f), dt * 4f);
                    if (_idle <= 0f)
                    {
                        _idle = Random.Range(12f, 22f);
                        // plongeon spontané dans l'eau proche
                        for (int i = 0; i < 12; i++)
                        {
                            Vector2 o = Random.insideUnitCircle * 2.2f;
                            float x = transform.position.x + o.x, z = transform.position.z + o.y;
                            if (LoomaTerrainShape.WaterDepth(x, z) > 0.3f) { Dive(new Vector3(x, 0f, z)); break; }
                        }
                    }
                    break;
                }
                case State.Diving:
                {
                    _t += dt / _dur;
                    float k = _t * _t; // accélère en tombant
                    Vector3 p = Vector3.Lerp(_from, _to, k) + Vector3.up * Mathf.Sin(_t * Mathf.PI) * 0.25f;
                    transform.position = p;
                    transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    _visual.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 70f, _t), 0f, 0f); // bec vers l'eau
                    if (_t >= 1f)
                    {
                        _state = State.Under;
                        _t = 0f;
                        LoomaWater.Instance?.Disturb(_divePoint, 0.35f, -0.16f);
                        LoomaAudio.Play("splash", 0.55f, 0.12f);
                    }
                    break;
                }
                case State.Under:
                    _t += dt;
                    if (_t >= 0.25f)
                    {
                        _state = State.Returning;
                        _from = transform.position;
                        if (_perches.Count > 1 && Random.value < 0.35f) _perch = (_perch + 1 + Random.Range(0, _perches.Count - 1)) % _perches.Count;
                        _to = _perches.Count > 0 ? _perches[_perch] : _from + Vector3.up;
                        _t = 0f;
                        _dur = Mathf.Clamp(Vector3.Distance(_from, _to) / 3.5f, 0.5f, 1.4f);
                        LoomaWater.Instance?.Disturb(_divePoint, 0.25f, 0.08f);
                        Vector3 d = _to - _from;
                        _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    }
                    break;
                case State.Returning:
                {
                    _t += dt / _dur;
                    float k = 1f - (1f - _t) * (1f - _t);
                    Vector3 p = Vector3.Lerp(_from, _to, k) + Vector3.up * Mathf.Sin(_t * Mathf.PI) * 0.6f;
                    transform.position = p;
                    transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    // battements d'ailes suggérés par un roulis rapide
                    _visual.localRotation = Quaternion.Euler(-10f, 0f, Mathf.Sin(Time.time * 40f) * 12f);
                    if (_t >= 1f)
                    {
                        transform.position = _to;
                        _state = State.Perched;
                        FaceWater();
                    }
                    break;
                }
            }
        }
    }
}
