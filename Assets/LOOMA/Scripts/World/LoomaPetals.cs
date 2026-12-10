using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Dimerss : pétales de cerisier posés sur l'eau. Ils suivent le courant naturel et ceux que le doigt dessine,
    /// ce qui rend les courants visibles. Dessinés par lots (instanciation GPU), sans collider.
    /// </summary>
    public class LoomaPetals : MonoBehaviour
    {
        public static LoomaPetals Instance { get; private set; }

        struct Petal { public Vector3 pos, vel; public float spin, angle, size, tilt; }
        Petal[] _p;
        Matrix4x4[] _m;
        Mesh _mesh;
        RenderParams _rp;
        System.Random _rnd = new System.Random(808);

        float R() => (float)_rnd.NextDouble();

        public void Init(Material mat, int count)
        {
            Instance = this;
            count = Mathf.Max(8, Mathf.RoundToInt(count * (LoomaAmbientFauna.QualityScale < 1f ? 0.6f : 1f)));
            _mesh = BuildPetal();
            _rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f) };
            _p = new Petal[count];
            _m = new Matrix4x4[count];
            for (int i = 0; i < count; i++) Spawn(ref _p[i], true);
            for (int k = 0; k < 90; k++) Step(1f / 30f);
            LoomaEvents.WaveReleased += OnWave;
        }

        void OnDestroy() { LoomaEvents.WaveReleased -= OnWave; if (Instance == this) Instance = null; }

        static Mesh BuildPetal()
        {
            var mb = new MeshBuilder();
            Color c0 = new Color(1f, 0.86f, 0.9f, 0f), c1 = new Color(0.98f, 0.66f, 0.78f, 0f);
            mb.AddDisc(Matrix4x4.Scale(new Vector3(0.75f, 1f, 1f)), 0.05f, 7, 0.6f, 0.004f, c0, c1, 0f);
            return mb.ToMesh("LOOMA_Petal");
        }

        void Spawn(ref Petal p, bool anywhere)
        {
            Rect r = LoomaTerrainShape.WaterRect;
            for (int i = 0; i < 40; i++)
            {
                float x, z;
                if (anywhere || R() < 0.5f) { x = Mathf.Lerp(r.xMin, r.xMax, R()); z = Mathf.Lerp(r.yMin, r.yMax, R()); }
                else { var s = LoomaTerrainShape.SpringPos; x = s.x + (R() - 0.5f) * 2.5f; z = s.y + (R() - 0.5f) * 2.5f; } // tombés en amont
                if (LoomaTerrainShape.WaterDepth(x, z) < 0.08f) continue;
                p.pos = new Vector3(x, LoomaTerrainShape.WaterLevel + 0.012f, z);
                p.vel = Vector3.zero;
                p.angle = R() * 360f; p.spin = (R() - 0.5f) * 40f;
                p.size = 0.8f + R() * 0.7f; p.tilt = (R() - 0.5f) * 12f;
                return;
            }
        }

        void OnWave(Vector3 c, float strength, bool onWater)
        {
            for (int i = 0; i < _p.Length; i++)
            {
                Vector3 d = _p[i].pos - c; d.y = 0f;
                float m = d.magnitude;
                if (m < 2.5f + 2f * strength && m > 0.01f) _p[i].vel += d / m * (1.2f * strength) * (1f - m / (4.5f + 2f * strength));
            }
        }

        void Step(float dt)
        {
            var flow = LoomaFlow.Instance;
            float wl = LoomaTerrainShape.WaterLevel;
            for (int i = 0; i < _p.Length; i++)
            {
                ref Petal p = ref _p[i];
                Vector3 cur = flow != null ? flow.Sample3(p.pos) : Vector3.zero;
                cur.y = 0f;
                p.vel = Vector3.Lerp(p.vel, cur, dt * 1.6f);              // les pétales prennent le courant
                p.pos += p.vel * dt;
                p.angle += (p.spin + p.vel.magnitude * 60f) * dt;
                p.pos.y = wl + 0.012f + Mathf.Sin(Time.time * 1.7f + i) * 0.004f;
                if (LoomaTerrainShape.WaterDepth(p.pos.x, p.pos.z) < 0.03f || LoomaFlow.IsBlocked(p.pos.x, p.pos.z))
                {
                    p.vel *= -0.3f;
                    if (R() < 0.02f) Spawn(ref p, false);                // échoué sur la berge : un autre tombe en amont
                }
            }
        }

        void Draw(Camera cam)
        {
            for (int i = 0; i < _p.Length; i++)
                _m[i] = Matrix4x4.TRS(_p[i].pos, Quaternion.Euler(_p[i].tilt, _p[i].angle, 0f), Vector3.one * _p[i].size * 1.6f);
            _rp.camera = cam;
            for (int start = 0; start < _p.Length; start += 1023)
                Graphics.RenderMeshInstanced(_rp, _mesh, 0, _m, Mathf.Min(1023, _p.Length - start), start);
        }

        void Update()
        {
            if (_p == null) return;
            Step(Mathf.Min(Time.deltaTime, 0.05f));
            Draw(null);
        }

        /// <summary>Pour les captures en mode édition (Update ne tourne pas).</summary>
        public void EditorFrame(Camera cam, float seconds)
        {
            if (_p == null) return;
            for (float t = 0f; t < seconds; t += 1f / 30f) Step(1f / 30f);
            Draw(cam);
        }
    }
}
