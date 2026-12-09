using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Champ de courant (grille 2D grossière) : courant naturel du ruisseau + courants créés
    /// par le doigt (glisser) et par les vagues. Les feuilles, nénuphars, poissons et roseaux le lisent.
    /// </summary>
    [DisallowMultipleComponent]
    public class LoomaFlow : MonoBehaviour
    {
        public static LoomaFlow Instance { get; private set; }

        public float cellSize = 0.5f;
        public float streamSpeed = 0.55f;   // courant naturel du ruisseau (m/s)
        public float poolSwirl = 0.10f;     // léger tourbillon dans le bassin
        public float decaySeconds = 2.2f;   // durée de vie des courants créés par le joueur
        public float maxSpeed = 3.5f;

        /// <summary>Obstacles posés par le décor (racines immergées) : les courants les contournent.</summary>
        public static readonly System.Collections.Generic.List<Vector4> Obstacles = new System.Collections.Generic.List<Vector4>(); // (ax, az, bx, bz)
        public static float ObstacleRadius = 0.3f;

        public static bool IsBlocked(float wx, float wz)
        {
            var p = new Vector2(wx, wz);
            foreach (var o in Obstacles)
            {
                Vector2 a = new Vector2(o.x, o.y), b = new Vector2(o.z, o.w), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                if ((a + ab * t - p).sqrMagnitude < ObstacleRadius * ObstacleRadius) return true;
            }
            return false;
        }

        /// <summary>Vitesse du courant (m/s) en un point, 0 hors de l'eau.</summary>
        public float Speed(Vector3 p) => Sample(p.x, p.z).magnitude;

        int _nx, _nz;
        Vector2[] _base, _dyn, _tmp;
        bool[] _water;
        Rect _rect;
        bool _ready;

        public void Init()
        {
            Instance = this;
            streamSpeed = LoomaLayout.Current.streamSpeed;
            _rect = LoomaTerrainShape.WaterRect;
            _nx = Mathf.CeilToInt(_rect.width / cellSize) + 1;
            _nz = Mathf.CeilToInt(_rect.height / cellSize) + 1;
            int n = _nx * _nz;
            _base = new Vector2[n];
            _dyn = new Vector2[n];
            _tmp = new Vector2[n];
            _water = new bool[n];

            Vector2 pc = LoomaTerrainShape.PoolCenter;
            for (int z = 0; z < _nz; z++)
            for (int x = 0; x < _nx; x++)
            {
                int i = z * _nx + x;
                float wx = _rect.xMin + x * cellSize, wz = _rect.yMin + z * cellSize;
                _water[i] = LoomaTerrainShape.IsWater(wx, wz, 0.02f) && (Obstacles.Count == 0 || !IsBlocked(wx, wz));
                if (!_water[i]) continue;

                float d = LoomaTerrainShape.DistanceToStream(wx, wz, out float t, out Vector2 tangent);
                float pd = LoomaTerrainShape.PoolDistance01(wx, wz);
                Vector2 v = Vector2.zero;
                if (pd > 0.85f || t < 0.95f)
                {
                    float w = Mathf.Clamp01(1f - d / 1.8f);
                    v += tangent * streamSpeed * w * Mathf.Lerp(0.8f, 1.2f, Mathf.Sin(t * 9f) * 0.5f + 0.5f);
                    v *= Mathf.Lerp(1.9f, 1f, Mathf.Clamp01(t / 0.22f)); // courant plus fort au pied de la cascade
                    v *= 1f + 0.7f * LoomaTerrainShape.Rapid(t);              // et dans les petits rapides
                }
                if (pd < 1.2f)
                {
                    Vector2 r = new Vector2(wx, wz) - pc;
                    Vector2 swirl = new Vector2(-r.y, r.x).normalized * poolSwirl * Mathf.Clamp01(pd * 1.5f);
                    v = Vector2.Lerp(v, swirl, Mathf.Clamp01((1.1f - pd) * 2f));
                }
                _base[i] = v;
            }
            _ready = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            float decay = Mathf.Exp(-dt / Mathf.Max(decaySeconds, 0.05f));
            // Décroissance + petit flou (diffusion) pour que le courant s'étale naturellement
            for (int z = 1; z < _nz - 1; z++)
            for (int x = 1; x < _nx - 1; x++)
            {
                int i = z * _nx + x;
                if (!_water[i]) { _tmp[i] = Vector2.zero; continue; }
                Vector2 s = _dyn[i] * 4f + _dyn[i - 1] + _dyn[i + 1] + _dyn[i - _nx] + _dyn[i + _nx];
                _tmp[i] = s / 8f * decay;
            }
            var t = _dyn; _dyn = _tmp; _tmp = t;
        }

        int Index(float wx, float wz, out bool valid)
        {
            int x = Mathf.RoundToInt((wx - _rect.xMin) / cellSize);
            int z = Mathf.RoundToInt((wz - _rect.yMin) / cellSize);
            valid = x > 0 && z > 0 && x < _nx - 1 && z < _nz - 1;
            return valid ? z * _nx + x : -1;
        }

        public Vector2 Sample(float wx, float wz)
        {
            if (!_ready) return Vector2.zero;
            float fx = (wx - _rect.xMin) / cellSize, fz = (wz - _rect.yMin) / cellSize;
            int x0 = Mathf.FloorToInt(fx), z0 = Mathf.FloorToInt(fz);
            if (x0 < 0 || z0 < 0 || x0 >= _nx - 1 || z0 >= _nz - 1) return Vector2.zero;
            float tx = fx - x0, tz = fz - z0;
            int i = z0 * _nx + x0;
            Vector2 a = Vector2.Lerp(_base[i] + _dyn[i], _base[i + 1] + _dyn[i + 1], tx);
            Vector2 b = Vector2.Lerp(_base[i + _nx] + _dyn[i + _nx], _base[i + _nx + 1] + _dyn[i + _nx + 1], tx);
            return Vector2.Lerp(a, b, tz);
        }

        public Vector3 Sample3(Vector3 p)
        {
            Vector2 v = Sample(p.x, p.z);
            return new Vector3(v.x, 0f, v.y);
        }

        /// <summary>Ajoute un courant dans la direction du doigt.</summary>
        public void AddCurrent(Vector3 worldPos, Vector3 velocity, float radius)
        {
            if (!_ready) return;
            var v = new Vector2(velocity.x, velocity.z);
            if (v.magnitude > maxSpeed) v = v.normalized * maxSpeed;
            Splat(worldPos, radius, (offset, w) => v * w);
        }

        /// <summary>Poussée radiale (vague) : tout s'écarte du point.</summary>
        public void AddRadial(Vector3 worldPos, float strength, float radius)
        {
            if (!_ready) return;
            Splat(worldPos, radius, (offset, w) =>
            {
                float m = offset.magnitude;
                return m > 0.001f ? offset / m * strength * w : Vector2.zero;
            });
        }

        void Splat(Vector3 worldPos, float radius, System.Func<Vector2, float, Vector2> f)
        {
            int r = Mathf.CeilToInt(radius / cellSize);
            Index(worldPos.x, worldPos.z, out _);
            int cx = Mathf.RoundToInt((worldPos.x - _rect.xMin) / cellSize);
            int cz = Mathf.RoundToInt((worldPos.z - _rect.yMin) / cellSize);
            for (int z = cz - r; z <= cz + r; z++)
            {
                if (z <= 0 || z >= _nz - 1) continue;
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x <= 0 || x >= _nx - 1) continue;
                    int i = z * _nx + x;
                    if (!_water[i]) continue;
                    var offset = new Vector2(_rect.xMin + x * cellSize - worldPos.x, _rect.yMin + z * cellSize - worldPos.z);
                    float d = offset.magnitude / radius;
                    if (d > 1f) continue;
                    float w = Mathf.Exp(-d * d * 3f);
                    _dyn[i] += f(offset, w);
                    if (_dyn[i].magnitude > maxSpeed) _dyn[i] = _dyn[i].normalized * maxSpeed;
                }
            }
        }
    }
}
