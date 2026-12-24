using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Poisson autonome : nage d'un point à l'autre, suit le courant, s'approche par curiosité
    /// quand on touche l'eau doucement, fuit les vagues. La truite monte parfois gober en surface.
    /// </summary>
    public class LoomaFish : LoomaCreature
    {
        static readonly List<LoomaFish> All = new List<LoomaFish>();

        public float cruiseSpeed = 0.6f;
        public float maxSpeed = 2.2f;
        public float minDepth = 0.22f;     // profondeur minimale du lit sous le poisson
        public float length = 0.25f;
        public bool canRise;               // monte gober en surface (truite)

        Transform _tail;
        Vector3 _vel, _target;
        float _retarget, _wiggle;
        float _flee; Vector3 _fleeFrom;
        float _curious; Vector3 _curiousPoint;
        float _riseTimer; bool _rising;
        float _depthBias;
        // Stony 05 : saut de la cascade
        bool _leaping; float _leapT, _hidden; Vector3 _leapFrom, _leapTo;
        static bool LeapLevel => LoomaLayout.Current != null && LoomaLayout.Current.troutLeap;

        public void Setup(SpeciesId id, Mesh body, Mesh tail, float tailPivotZ, Material mat, float len)
        {
            species = id;
            length = len;
            gameObject.AddComponent<MeshFilter>().sharedMesh = body;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var t = new GameObject("Tail");
            t.transform.SetParent(transform, false);
            t.transform.localPosition = new Vector3(0f, 0f, tailPivotZ);
            t.AddComponent<MeshFilter>().sharedMesh = tail;
            var tr = t.AddComponent<MeshRenderer>();
            tr.sharedMaterial = mat;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _tail = t.transform;

            AddTouchCollider(Mathf.Max(len * 1.6f, 0.35f) / Mathf.Max(transform.localScale.x, 0.01f));
            _riseTimer = Random.Range(6f, 16f);
            _depthBias = Random.Range(0f, 1f);
            PickTarget();
        }

        void OnEnable()
        {
            All.Add(this);
            LoomaEvents.Tapped += OnTap;
            LoomaEvents.WaveReleased += OnWave;
        }

        void OnDisable()
        {
            All.Remove(this);
            LoomaEvents.Tapped -= OnTap;
            LoomaEvents.WaveReleased -= OnWave;
        }

        void OnTap(Vector3 p, bool onWater)
        {
            if (!onWater) return;
            float d = Vector3.Distance(Flat(p), Flat(transform.position));
            if (d < 1.0f) { Flee(p, 0.8f); return; }          // trop près : sursaut
            if (d < 3.5f && _flee <= 0f) { _curious = 2.5f; _curiousPoint = p; }
        }

        void OnWave(Vector3 p, float strength, bool onWater)
        {
            if (_leaping || _hidden > 0f) return;
            if (canRise && LeapLevel && onWater && strength > 0.3f)
            {
                Vector3 foot = LoomaTerrainShape.FallFoot;
                if (Vector3.Distance(Flat(p), Flat(foot)) < 4f && Vector3.Distance(Flat(transform.position), Flat(foot)) < 5f)
                {
                    StartLeap();
                    return;
                }
            }
            float range = 2f + 4f * strength;
            if (Vector3.Distance(Flat(p), Flat(transform.position)) < range) Flee(p, 1.2f + strength);
        }

        public override void OnTouched()
        {
            base.OnTouched();
            Flee(transform.position - transform.forward, 0.7f);
        }

        void Flee(Vector3 from, float seconds)
        {
            _flee = seconds;
            _fleeFrom = from;
            _curious = 0f;
            _rising = false;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void StartLeap()
        {
            _leaping = true;
            _leapT = 0f;
            _leapFrom = transform.position;
            Vector3 lip = LoomaTerrainShape.FallLip;
            Vector2 back = LoomaTerrainShape.FallBackDir;
            _leapTo = new Vector3(lip.x + back.x * 0.35f, lip.y - 0.05f, lip.z + back.y * 0.35f);
            LoomaWater.Instance?.Disturb(_leapFrom, 0.3f, -0.1f);
            LoomaAudio.Play("splash", 0.5f, 0.1f);
        }

        void UpdateLeap(float dt)
        {
            _leapT += dt / 1.2f;
            float t = Mathf.Clamp01(_leapT);
            Vector3 pos = Vector3.Lerp(_leapFrom, _leapTo, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 0.9f;                       // bel arc au-dessus de la chute
            Vector3 dir = pos - transform.position;
            transform.position = pos;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir);
            _wiggle += dt * 30f;
            if (_tail != null) _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_wiggle) * 35f, 0f);
            if (t < 1f) return;
            _leaping = false;
            LoomaAudio.Play("splash", 0.4f, 0.1f);
            LoomaDiscovery.Discover(species);                               // la truite a remonté la cascade
            _hidden = Random.Range(4f, 7f);                                 // elle remonte vers la source, puis une autre arrive
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        void Respawn()
        {
            Rect r = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < 40; i++)
            {
                float x = Random.Range(r.xMin, r.xMax), z = Random.Range(r.yMin, r.yMax);
                if (LoomaTerrainShape.WaterDepth(x, z) > minDepth + 0.2f) { transform.position = new Vector3(x, -0.3f, z); break; }
            }
            foreach (var rd in GetComponentsInChildren<Renderer>()) rd.enabled = true;
            _vel = Vector3.zero;
            PickTarget();
        }

        void PickTarget()
        {
            Rect r = LoomaTerrainShape.WaterRect;
            Vector3 p = transform.position;
            if (canRise && LeapLevel && Random.value < 0.5f) p = LoomaTerrainShape.FallFoot; // les truites aiment le pied de la cascade
            for (int i = 0; i < 20; i++)
            {
                // de préférence pas trop loin
                float x = Mathf.Clamp(p.x + Random.Range(-4f, 4f), r.xMin, r.xMax);
                float z = Mathf.Clamp(p.z + Random.Range(-4f, 4f), r.yMin, r.yMax);
                if (LoomaTerrainShape.WaterDepth(x, z) > minDepth + 0.08f)
                {
                    _target = new Vector3(x, 0f, z);
                    _retarget = Random.Range(3f, 7f);
                    return;
                }
            }
            _target = p;
            _retarget = 1f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_hidden > 0f) { _hidden -= dt; if (_hidden <= 0f) Respawn(); return; }
            if (_leaping) { UpdateLeap(dt); return; }
            Vector3 p = transform.position;
            _retarget -= dt;
            _flee -= dt;
            _curious -= dt;

            if (_retarget <= 0f || Flat(_target - p).sqrMagnitude < 0.09f) PickTarget();

            Vector3 desired;
            float speed;
            if (_flee > 0f)
            {
                desired = Flat(p - _fleeFrom).normalized;
                speed = maxSpeed;
            }
            else if (_curious > 0f)
            {
                Vector3 to = Flat(_curiousPoint - p);
                desired = to.magnitude > 0.35f ? to.normalized : Vector3.zero;
                speed = cruiseSpeed * 1.4f;
            }
            else
            {
                desired = Flat(_target - p).normalized;
                speed = cruiseSpeed * (0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 0.3f, _depthBias * 10f));
            }

            // séparation avec les autres poissons
            Vector3 sep = Vector3.zero;
            foreach (var o in All)
            {
                if (o == this) continue;
                Vector3 d = Flat(p - o.transform.position);
                float m = d.magnitude;
                float min = (length + o.length) * 1.2f;
                if (m < min && m > 0.001f) sep += d / m * (1f - m / min);
            }

            Vector3 wanted = (desired + sep * 1.5f) * speed;
            float turn = _flee > 0f ? 6f : 2.2f;
            _vel = Vector3.Lerp(_vel, wanted, dt * turn);

            Vector3 current = LoomaFlow.Instance != null ? LoomaFlow.Instance.Sample3(p) * 0.6f : Vector3.zero;
            Vector3 next = p + (_vel + current) * dt;

            // rester dans l'eau assez profonde
            if (LoomaTerrainShape.WaterDepth(next.x, next.z) < minDepth)
            {
                Vector3 n = LoomaTerrainShape.Normal(next.x, next.z);
                _vel = Vector3.Reflect(_vel, Flat(n).normalized) * 0.5f;
                next = p;
                PickTarget();
            }

            // profondeur de nage
            float bed = LoomaTerrainShape.Height(next.x, next.z);
            // au-dessus de la fosse, la plupart restent visibles depuis la rive ; quelques-uns descendent, pour ceux qui plongent
            if (_depthBias > 0.3f) bed = Mathf.Max(bed, -1.4f);
            float targetY = Mathf.Lerp(bed + 0.12f, -0.16f, 0.35f + 0.4f * _depthBias);
            if (canRise) UpdateRise(dt, ref targetY, next);
            targetY = Mathf.Clamp(targetY, bed + 0.08f, -0.05f);
            next.y = Mathf.Lerp(p.y, targetY, dt * 2f);
            transform.position = next;

            Vector3 look = _vel + current * 0.3f;
            if (look.sqrMagnitude > 0.0004f)
            {
                look.y = Mathf.Clamp((targetY - p.y) * 2f, -0.4f, 0.4f) * look.magnitude;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), dt * 6f);
            }

            float spd = _vel.magnitude;
            _wiggle += dt * (5f + spd * 12f);
            if (_tail != null) _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_wiggle) * (14f + spd * 18f), 0f);
        }

        void UpdateRise(float dt, ref float targetY, Vector3 pos)
        {
            if (_flee > 0f) return;
            _riseTimer -= dt;
            if (!_rising && _riseTimer <= 0f) _rising = true;
            if (_rising)
            {
                targetY = -0.04f;
                if (transform.position.y > -0.1f)
                {
                    LoomaWater.Instance?.Disturb(pos, 0.22f, -0.07f);
                    _rising = false;
                    _riseTimer = Random.Range(8f, 20f);
                }
            }
        }
    }
}
