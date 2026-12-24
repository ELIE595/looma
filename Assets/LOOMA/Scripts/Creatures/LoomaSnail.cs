using UnityEngine;

namespace Looma
{
    /// <summary>Escargot : rampe lentement le long du tronc mort, rentre dans sa coquille quand on le touche.</summary>
    public class LoomaSnail : LoomaCreature
    {
        Vector3 _a, _b;
        float _radius;
        float _t = 0.3f, _dir = 1f;
        float _hide;
        Transform _body;

        public void Setup(Mesh body, Mesh shell, Material mat, Vector3 logStart, Vector3 logEnd, float logRadius, float size)
        {
            species = SpeciesId.Snail;
            _a = logStart; _b = logEnd; _radius = logRadius;
            var b = new GameObject("Body");
            b.transform.SetParent(transform, false);
            b.AddComponent<MeshFilter>().sharedMesh = body;
            b.AddComponent<MeshRenderer>().sharedMaterial = mat;
            _body = b.transform;
            var s = new GameObject("Shell");
            s.transform.SetParent(transform, false);
            s.transform.localPosition = new Vector3(0f, 0.21f, -0.03f) * size;
            s.AddComponent<MeshFilter>().sharedMesh = shell;
            s.AddComponent<MeshRenderer>().sharedMaterial = mat;
            AddTouchCollider(0.35f);
            transform.position = Vector3.Lerp(_a, _b, _t) + Vector3.up * (_radius * 0.95f); // sinon il attend la première image au milieu du bassin
        }

        public override void OnTouched()
        {
            base.OnTouched();
            _hide = 3f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _hide -= dt;
            bool hidden = _hide > 0f;
            float target = hidden ? 0.05f : 1f;
            float k = Mathf.MoveTowards(_body.localScale.z, target, dt * (hidden ? 6f : 0.8f));
            _body.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.6f, 1f, k), k);

            if (!hidden && k > 0.95f)
            {
                _t += _dir * dt * 0.012f;
                if (_t > 0.85f || _t < 0.15f) _dir = -_dir;
            }
            Vector3 axis = (_b - _a).normalized;
            Vector3 pos = Vector3.Lerp(_a, _b, _t) + Vector3.up * (_radius * 0.95f);
            transform.position = pos;
            Vector3 fwd = axis * _dir;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd, Vector3.up), dt * 2f);
        }
    }
}
