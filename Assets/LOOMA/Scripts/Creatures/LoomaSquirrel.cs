using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Écureuil roux : trotte par petits bonds sur la rive, s'assoit pour grignoter une noisette, la queue relevée.
    /// Si on touche près de lui, il file au pied de l'arbre le plus proche et grimpe ; il redescend un peu plus tard.
    /// </summary>
    public class LoomaSquirrel : LoomaCreature
    {
        enum State { Sitting, Hopping, Fleeing, Climbing, Hiding, Descending }

        public float size = 0.42f;

        readonly List<Vector3> _trees = new List<Vector3>();
        State _state;
        Vector3 _from, _to, _tree;
        float _t, _timer, _yaw;
        Transform _visual;

        public void Setup(Mesh mesh, Material mat, IEnumerable<Vector3> trees)
        {
            species = SpeciesId.Squirrel;
            _trees.AddRange(trees);
            var v = new GameObject("Visual");
            v.transform.SetParent(transform, false);
            v.AddComponent<MeshFilter>().sharedMesh = mesh;
            v.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _visual = v.transform;
            AddTouchCollider(size * 1.2f);
            transform.position = BankPoint(new Vector3(LoomaTerrainShape.PoolCenter.x, 0f, LoomaTerrainShape.PoolCenter.y), 9f);
            _state = State.Sitting;
            _timer = Random.Range(2f, 4f);
        }

        void OnEnable() => LoomaEvents.Tapped += OnTap;
        void OnDisable() => LoomaEvents.Tapped -= OnTap;

        void OnTap(Vector3 p, bool onWater)
        {
            if (_state != State.Sitting && _state != State.Hopping) return;
            float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
            if (d < 1.5f && d > 0.35f) Flee();
        }

        public override void OnTouched()
        {
            base.OnTouched();
            LoomaAudio.Play("squirrel_chatter", 0.6f, 0.1f);
            if (_state == State.Sitting) _timer = Mathf.Max(_timer, 2f);
        }

        /// <summary>Point de rive sèche (proche de l'eau) autour de « near ».</summary>
        static Vector3 BankPoint(Vector3 near, float radius)
        {
            for (int i = 0; i < 120; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                float x = near.x + o.x, z = near.z + o.y;
                float h = LoomaTerrainShape.Height(x, z);
                float pd = LoomaTerrainShape.PoolDistance01(x, z);
                if (h > 0.08f && h < 0.9f && pd > 1.15f && pd < 1.9f) return new Vector3(x, h, z);
            }
            return new Vector3(near.x, Mathf.Max(0.1f, LoomaTerrainShape.Height(near.x, near.z)), near.z);
        }

        void Flee()
        {
            _tree = Vector3.zero;
            float best = 1e9f;
            foreach (var t in _trees)
            {
                float d = (t - transform.position).sqrMagnitude;
                if (d < best && d < 64f) { best = d; _tree = t; }
            }
            if (_tree == Vector3.zero) { StartHop(BankPoint(transform.position, 3f), 2.6f); _state = State.Fleeing; return; }
            StartHop(_tree + (transform.position - _tree).normalized * 0.25f, 3.2f);
            _state = State.Fleeing;
            LoomaAudio.Play("squirrel_chatter", 0.8f, 0.1f);
        }

        float _speed;
        void StartHop(Vector3 to, float speed)
        {
            _from = transform.position;
            _to = to;
            _to.y = LoomaTerrainShape.Height(to.x, to.z);
            _t = 0f;
            _speed = speed;
            Vector3 d = _to - _from;
            if (new Vector2(d.x, d.z).sqrMagnitude > 0.001f) _yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            switch (_state)
            {
                case State.Sitting:
                    _timer -= dt;
                    // grignote : petits mouvements rapides de la tête
                    _visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 18f) * 3f, Mathf.Sin(Time.time * 0.8f) * 20f, 0f);
                    if (_timer <= 0f) { StartHop(BankPoint(transform.position, 2.2f), 1.6f); _state = State.Hopping; }
                    break;
                case State.Hopping:
                case State.Fleeing:
                {
                    float dist = Mathf.Max(0.2f, Vector3.Distance(_from, _to));
                    _t += dt * _speed / dist;
                    float k = Mathf.Clamp01(_t);
                    Vector3 p = Vector3.Lerp(_from, _to, k);
                    p.y = LoomaTerrainShape.Height(p.x, p.z) + Mathf.Abs(Mathf.Sin(k * dist * 5f)) * 0.12f; // petits bonds
                    transform.position = p;
                    transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    _visual.localRotation = Quaternion.Euler(25f, 0f, 0f);
                    if (_t >= 1f)
                    {
                        if (_state == State.Fleeing && _tree != Vector3.zero) { _state = State.Climbing; _t = 0f; _from = transform.position; }
                        else { _state = State.Sitting; _timer = Random.Range(3f, 7f); _visual.localRotation = Quaternion.identity; }
                    }
                    break;
                }
                case State.Climbing:
                case State.Descending:
                {
                    bool up = _state == State.Climbing;
                    _t += dt / (up ? 1.1f : 1.8f);
                    float k = Mathf.SmoothStep(0f, 1f, _t);
                    float y = Mathf.Lerp(_from.y, _from.y + 2.6f, up ? k : 1f - k);
                    transform.position = new Vector3(_from.x, y, _from.z);
                    Vector3 toTree = _tree - _from;
                    float face = Mathf.Atan2(toTree.x, toTree.z) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(up ? -80f : 80f, up ? face : face + 180f, 0f); // la tête vers le haut, puis vers le bas
                    _visual.localRotation = Quaternion.identity;
                    if (_t >= 1f)
                    {
                        if (up) { _state = State.Hiding; _timer = Random.Range(5f, 8f); }
                        else { _state = State.Sitting; _timer = Random.Range(2f, 4f); transform.rotation = Quaternion.Euler(0f, face + 180f, 0f); _yaw = face + 180f; }
                    }
                    break;
                }
                case State.Hiding:
                    _timer -= dt;
                    if (_timer <= 0f) { _state = State.Descending; _t = 0f; }
                    break;
            }
        }
    }
}
