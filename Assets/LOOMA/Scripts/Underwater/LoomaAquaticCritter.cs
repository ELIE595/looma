using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Petit animal de l'écosystème sous l'eau (provisoire). Visible de la surface à travers l'eau, et de près en plongée.
    /// Chaque comportement montre un trait réel de l'espèce :
    ///   Swimmer  : nage en pleine eau, vient voir quand on touche doucement, file quand on touche trop près ;
    ///   Bottom   : marche ou se pose sur le fond, recule vite quand on s'approche (écrevisse, chabot, crabe) ;
    ///   Breather : vit au fond mais remonte respirer à la surface (dytique, triton, axolotl) : petite onde visible d'en haut ;
    ///   Jelly    : dérive en pulsant ; Hover : reste dressé près des plantes (hippocampe) ;
    ///   Sessile  : fixé au fond (bénitier, étoile de mer) : se ferme ou se tasse quand on le touche.
    /// </summary>
    public class LoomaAquaticCritter : LoomaCreature
    {
        public enum Kind { Swimmer, Bottom, Breather, Jelly, Hover, Sessile }

        public static readonly List<LoomaAquaticCritter> All = new List<LoomaAquaticCritter>();

        public Kind kind;
        public float size = 0.25f;
        public float speed = 0.35f;
        public float homeRadius = 2.2f;

        Vector3 _home, _target, _vel;
        float _retarget, _pause, _flee, _curious, _phase, _breathTimer, _closed;
        Vector3 _fleeFrom, _curiousPoint;
        bool _breathing;
        Transform _tail, _shellTop;
        Vector3 _baseScale;

        LoomaWater Water => LoomaWater.Instance;
        float Surface(Vector3 p) => Water != null ? Water.SurfaceY(p.x, p.z) : LoomaTerrainShape.WaterLevel;
        static float Bed(Vector3 p) => LoomaTerrainShape.Height(p.x, p.z);

        public void Setup(SpeciesId id, Kind k, Mesh body, Material mat, float len, Vector3 home, Mesh tail = null, float tailPivotZ = 0f, Mesh shellTop = null)
        {
            species = id;
            kind = k;
            size = len;
            _home = home;
            transform.position = home;
            gameObject.AddComponent<MeshFilter>().sharedMesh = body;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (tail != null) _tail = Child("Tail", tail, mat, new Vector3(0f, 0f, tailPivotZ));
            if (shellTop != null) _shellTop = Child("Shell", shellTop, mat, new Vector3(0f, 0.02f * len, -0.3f * len));
            _baseScale = transform.localScale;
            // zone de toucher généreuse : les enfants touchent large sur téléphone
            AddTouchCollider(Mathf.Max(len * 1.4f, 0.28f) / Mathf.Max(transform.localScale.x, 0.01f));
            _phase = Random.value * 10f;
            _breathTimer = Random.Range(8f, 18f);
            speed = k == Kind.Swimmer ? Random.Range(0.3f, 0.5f) : k == Kind.Bottom ? Random.Range(0.08f, 0.16f) : Random.Range(0.12f, 0.22f);
            PickTarget();
        }

        Transform Child(string name, Mesh mesh, Material mat, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void OnEnable() { All.Add(this); LoomaEvents.Tapped += OnTap; LoomaEvents.WaveReleased += OnWave; }
        void OnDisable() { All.Remove(this); LoomaEvents.Tapped -= OnTap; LoomaEvents.WaveReleased -= OnWave; }

        void OnTap(Vector3 p, bool onWater)
        {
            if (!onWater && !LoomaDive.CameraUnderwater) return;
            float d = Vector3.Distance(p, transform.position);
            if (d < 0.6f) Startle(p);
            else if (d < 2.6f && (kind == Kind.Swimmer || kind == Kind.Hover) && _flee <= 0f) { _curious = 2.5f; _curiousPoint = p; }
        }

        void OnWave(Vector3 p, float strength, bool onWater)
        {
            if (onWater && Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(transform.position.x, 0f, transform.position.z)) < 1.5f + 2.5f * strength) Startle(p);
        }

        void Startle(Vector3 from)
        {
            _flee = kind == Kind.Sessile ? 2.5f : 1.1f;
            _fleeFrom = from;
            _curious = 0f;
            _pause = 0f;
            if (kind == Kind.Sessile) _closed = 1f;
        }

        public override void OnTouched()
        {
            LoomaDiscovery.DiscoverBonus(species);
            LoomaDive.Instance?.Bubbles(transform.position + Vector3.up * size * 0.3f, 4);
            Startle(transform.position + Random.insideUnitSphere * 0.3f);
        }

        /// <summary>Point d'eau au hasard autour de la maison, à une hauteur qui convient à l'espèce.</summary>
        void PickTarget()
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 o = Random.insideUnitCircle * homeRadius;
                var q = new Vector3(_home.x + o.x, 0f, _home.z + o.y);
                float depth = LoomaTerrainShape.WaterDepth(q.x, q.z);
                if (depth < (kind == Kind.Swimmer ? 0.3f : 0.2f)) continue;
                float bed = Bed(q), surf = Surface(q);
                switch (kind)
                {
                    case Kind.Bottom: case Kind.Breather: case Kind.Sessile: q.y = bed; break;
                    case Kind.Hover: q.y = Mathf.Lerp(bed, surf, 0.25f); break;
                    default: q.y = Mathf.Lerp(bed + size * 0.6f, surf - size * 0.6f, Random.Range(0.15f, 0.85f)); break;
                }
                _target = q;
                _retarget = Random.Range(3f, 7f);
                return;
            }
            _target = _home;
            _retarget = 2f;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            _phase += dt;
            _flee -= dt; _curious -= dt; _retarget -= dt;
            Vector3 pos = transform.position;

            if (kind == Kind.Sessile) { UpdateSessile(dt); return; }

            if (kind == Kind.Breather) UpdateBreath(dt, pos);
            if (!_breathing)
            {
                if (_retarget <= 0f || (_target - pos).sqrMagnitude < 0.02f)
                {
                    if (kind == Kind.Bottom && _pause <= 0f && Random.value < 0.5f) _pause = Random.Range(1.5f, 4f);
                    PickTarget();
                }
            }
            _pause -= dt;

            Vector3 goal = _target;
            float sp = speed;
            if (_flee > 0f)
            {
                Vector3 away = pos - _fleeFrom; away.y *= 0.3f;
                if (away.sqrMagnitude < 1e-4f) away = transform.forward;
                // l'écrevisse file à reculons d'un coup de queue
                goal = pos + away.normalized * 1.2f;
                sp = speed * (kind == Kind.Bottom ? 6f : 3.5f);
            }
            else if (_curious > 0f && kind != Kind.Bottom)
            {
                goal = _curiousPoint + (pos - _curiousPoint).normalized * 0.35f;
                sp = speed * 1.4f;
            }
            else if (_pause > 0f && !_breathing) sp = 0f;

            Vector3 want = goal - pos;
            if (kind == Kind.Jelly) want = new Vector3(want.x, want.y * 0.4f + Mathf.Sin(_phase * 0.7f) * 0.2f, want.z);
            Vector3 desired = want.sqrMagnitude > 1e-4f ? want.normalized * sp : Vector3.zero;
            float acc = kind == Kind.Jelly ? 0.6f : 2.5f;
            _vel = Vector3.MoveTowards(_vel, desired, acc * dt);
            if (kind != Kind.Bottom && kind != Kind.Breather) // le courant emporte aussi les nageurs
            {
                var flow = LoomaFlow.Instance;
                if (flow != null) { Vector2 f = flow.Sample(pos.x, pos.z); _vel += new Vector3(f.x, 0f, f.y) * 0.25f * dt; }
            }
            pos += _vel * dt;
            pos = KeepInWater(pos);
            transform.position = pos;
            Orient(dt);
        }

        Vector3 KeepInWater(Vector3 p)
        {
            float bed = Bed(p), surf = Surface(p);
            if (surf - bed < 0.12f) { p = Vector3.Lerp(p, _home, 0.2f); bed = Bed(p); surf = Surface(p); _retarget = 0f; }
            bool onBed = kind == Kind.Bottom || kind == Kind.Sessile || (kind == Kind.Breather && !_breathing);
            float top = surf - (_breathing ? size * 0.15f : size * 0.4f);
            if (onBed) p.y = Mathf.Lerp(p.y, bed, 0.5f);
            p.y = Mathf.Clamp(p.y, bed + (onBed ? 0f : size * 0.25f), Mathf.Max(bed, top));
            return p;
        }

        void Orient(float dt)
        {
            Vector3 v = _vel;
            if (kind == Kind.Bottom || kind == Kind.Breather) v.y = 0f;
            if (kind == Kind.Jelly)
            {
                float pulse = 1f + 0.12f * Mathf.Sin(_phase * (_flee > 0f ? 9f : 3f));
                transform.localScale = new Vector3(_baseScale.x * pulse, _baseScale.y / pulse, _baseScale.z * pulse);
                return;
            }
            if (kind == Kind.Hover)
            {
                // hippocampe : reste dressé, pivote lentement vers sa cible
                Vector3 f = new Vector3(v.x, 0f, v.z);
                if (f.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(f) * Quaternion.Euler(-75f, 0f, 0f), dt * 2f);
                transform.position += Vector3.up * Mathf.Sin(_phase * 1.3f) * 0.02f * dt;
                return;
            }
            bool backwards = _flee > 0f && kind == Kind.Bottom;
            if (backwards) v = -v;
            if (v.sqrMagnitude > 1e-4f)
            {
                var rot = Quaternion.LookRotation(v.normalized);
                if (kind == Kind.Bottom || kind == Kind.Breather)
                {
                    // aligné sur la pente du fond
                    var n = LoomaTerrainShape.Normal(transform.position.x, transform.position.z);
                    rot = Quaternion.FromToRotation(Vector3.up, n) * rot;
                }
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, dt * 5f);
            }
            if (_tail != null)
            {
                float k = Mathf.Clamp01(_vel.magnitude / Mathf.Max(speed, 0.01f));
                _tail.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase * (6f + 10f * k)) * (12f + 18f * k), 0f);
            }
        }

        void UpdateBreath(float dt, Vector3 pos)
        {
            _breathTimer -= dt;
            if (!_breathing && _breathTimer <= 0f)
            {
                _breathing = true;
                _target = new Vector3(pos.x, Surface(pos), pos.z);
                _breathTimer = 1.6f; // temps passé à la surface
            }
            if (_breathing)
            {
                _target.y = Surface(pos);
                if (pos.y > _target.y - size * 0.5f)
                {
                    if (_breathTimer > 1.55f)
                    {
                        // il prend l'air : petite onde visible de la surface, bulle d'air
                        Water?.Disturb(pos, 0.18f, -0.03f);
                        LoomaDive.Instance?.Bubbles(pos, 2);
                    }
                    if (_breathTimer <= 0f)
                    {
                        _breathing = false;
                        _breathTimer = Random.Range(14f, 26f);
                        PickTarget();
                    }
                }
                else _breathTimer = Mathf.Max(_breathTimer, 1.6f);
            }
        }

        void UpdateSessile(float dt)
        {
            _closed = Mathf.MoveTowards(_closed, _flee > 0f ? 1f : 0f, dt * (_flee > 0f ? 6f : 0.6f));
            if (_shellTop != null)
            {
                float open = Mathf.Lerp(28f, 2f, _closed) + Mathf.Sin(_phase * 0.8f) * 4f * (1f - _closed);
                _shellTop.localRotation = Quaternion.Euler(-open, 0f, 0f);
            }
            else
            {
                float squash = 1f - 0.3f * _closed + 0.03f * Mathf.Sin(_phase * 1.1f);
                transform.localScale = new Vector3(_baseScale.x * (1f + 0.1f * _closed), _baseScale.y * squash, _baseScale.z * (1f + 0.1f * _closed));
            }
        }
    }
}
