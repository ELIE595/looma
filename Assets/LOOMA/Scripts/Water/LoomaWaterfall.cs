using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>
    /// Petite cascade à la source du ruisseau : nappe d'eau courbée (shader LOOMA/Waterfall), disque d'écume,
    /// éclaboussures et brume légère (≤ 60 particules), ondulations continues dans l'eau au point d'impact
    /// et boucle sonore « waterfall_loop ». Toucher la cascade la fait éclabousser plus fort.
    /// </summary>
    public class LoomaWaterfall : MonoBehaviour
    {
        public float rippleInterval = 0.08f;
        public float rippleStrength = -0.045f;
        public float width = 0.85f;
        public float touchRadius = 1.5f;

        LoomaWater _water;
        LoomaFlow _flow;
        ParticleSystem _splash, _mist;
        Material _fallMat, _foamMat;
        AudioSource _sound;
        float _timer, _boost, _baseVolume;
        Vector3 _foot, _lip;
        static readonly int SpeedId = Shader.PropertyToID("_Speed");
        static readonly int FoamId = Shader.PropertyToID("_Foam");

        public void Init(Shader fallShader, Shader particleShader, LoomaWater water, LoomaFlow flow)
        {
            _water = water;
            _flow = flow;
            _lip = LoomaTerrainShape.FallLip;
            _foot = LoomaTerrainShape.FallFoot;
            if (_water != null) _water.springBubbles = false; // la cascade remplace le bouillonnement de la source

            _fallMat = new Material(fallShader) { name = "LOOMA_Waterfall" };
            _foamMat = new Material(fallShader) { name = "LOOMA_WaterfallFoam" };
            _foamMat.SetFloat("_Disc", 1f);
            _foamMat.SetColor("_BaseColor", new Color(0.55f, 0.88f, 0.88f, 0.25f));
            _foamMat.SetFloat("_Speed", 1.2f);
            _foamMat.SetFloat("_BottomFoam", 0.9f);

            BuildSheet();
            BuildFoamDisc();
            if (particleShader != null)
            {
                var pm = new Material(particleShader) { name = "LOOMA_WaterfallParticles" };
                _splash = MakeSplash(pm);
                _mist = MakeMist(pm);
            }
            _sound = LoomaAudio.Instance != null ? LoomaAudio.Instance.LoopAt("waterfall_loop", _foot + Vector3.up * 0.6f, 0.8f) : null;
            if (_sound != null) _baseVolume = _sound.volume;
            LoomaEvents.Tapped += OnTap;
        }

        void OnDestroy() => LoomaEvents.Tapped -= OnTap;

        // ------------------------------------------------------------------ Géométrie

        /// <summary>Nappe d'eau : part du rebord, s'avance un peu puis tombe (profil de chute) jusqu'à la surface.</summary>
        void BuildSheet()
        {
            Vector2 back = LoomaTerrainShape.FallBackDir;
            Vector3 fwd = new Vector3(-back.x, 0f, -back.y);   // vers le ruisseau
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            const int rows = 14, cols = 5;
            var verts = new Vector3[(rows + 1) * (cols + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[rows * cols * 6];
            float run = Vector3.Distance(new Vector3(_lip.x, 0f, _lip.z), new Vector3(_foot.x, 0f, _foot.z));
            for (int r = 0; r <= rows; r++)
            {
                float s = r / (float)rows;                      // 0 = rebord, 1 = pied
                float drop = s * s;                              // l'eau accélère en tombant
                Vector3 c = _lip + fwd * (run * Mathf.Sqrt(drop) * 0.92f + 0.05f) + Vector3.down * ((_lip.y - _foot.y + 0.05f) * drop);
                float w = Mathf.Lerp(width * 0.8f, width * 1.15f, s);
                for (int k = 0; k <= cols; k++)
                {
                    float u = k / (float)cols;
                    float bulge = Mathf.Sin(u * Mathf.PI) * 0.06f; // nappe légèrement bombée
                    int i = r * (cols + 1) + k;
                    verts[i] = transform.InverseTransformPoint(c + side * ((u - 0.5f) * w) + fwd * bulge);
                    uvs[i] = new Vector2(u, s);
                }
            }
            int t = 0;
            for (int r = 0; r < rows; r++)
            for (int k = 0; k < cols; k++)
            {
                int a = r * (cols + 1) + k, b = a + cols + 1;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
            var mesh = new Mesh { name = "LOOMA_WaterfallSheet", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Spawn("Sheet", mesh, _fallMat);
        }

        void BuildFoamDisc()
        {
            const int seg = 20;
            float radius = 0.85f;
            var verts = new Vector3[seg + 1];
            var uvs = new Vector2[seg + 1];
            var tris = new int[seg * 3];
            Vector3 c = _foot + Vector3.up * 0.025f;
            verts[0] = transform.InverseTransformPoint(c);
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float rr = radius * (1f + 0.12f * Mathf.Sin(a * 3f));
                verts[i + 1] = transform.InverseTransformPoint(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rr);
                uvs[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                tris[i * 3] = 0; tris[i * 3 + 1] = 1 + (i + 1) % seg; tris[i * 3 + 2] = 1 + i;
            }
            var mesh = new Mesh { name = "LOOMA_WaterfallFoam", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Spawn("Foam", mesh, _foamMat);
        }

        void Spawn(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // ------------------------------------------------------------------ Particules (40 + 16 au maximum)

        ParticleSystem NewSystem(string name, Material mat, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = _foot;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 2f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        ParticleSystem MakeSplash(Material mat)
        {
            var ps = NewSystem("Splash", mat, 40);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new Color(0.95f, 1f, 1f, 0.85f);
            main.gravityModifier = 1f;
            var em = ps.emission;
            em.rateOverTime = 38f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.3f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // vers le haut
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(0.85f);
            ps.Play();
            return ps;
        }

        ParticleSystem MakeMist(Material mat)
        {
            var ps = NewSystem("Mist", mat, 16);
            ps.transform.position = _foot + Vector3.up * 0.25f;
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startColor = new Color(0.92f, 0.98f, 1f, 0.16f);
            main.gravityModifier = -0.015f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission;
            em.rateOverTime = 6.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(1f);
            ps.Play();
            return ps;
        }

        static ParticleSystem.MinMaxGradient Fade(float peak)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.15f), new GradientAlphaKey(0f, 1f) });
            return new ParticleSystem.MinMaxGradient(g);
        }

        // ------------------------------------------------------------------ Vie de la cascade

        void Update()
        {
            float dt = Time.deltaTime;
            _boost = Mathf.MoveTowards(_boost, 0f, dt * 0.8f);

            // l'eau qui tombe agite la surface en continu
            _timer -= dt;
            if (_timer <= 0f && _water != null)
            {
                _timer = rippleInterval * Random.Range(0.7f, 1.3f);
                Vector2 o = Random.insideUnitCircle * 0.28f;
                _water.Disturb(_foot + new Vector3(o.x, 0f, o.y), 0.3f, rippleStrength * (1f + 1.5f * _boost));
            }

            _fallMat.SetFloat(SpeedId, 1.6f + 1.2f * _boost);
            _fallMat.SetFloat(FoamId, 0.5f + 0.4f * _boost);
            if (_sound != null) _sound.volume = _baseVolume * (1f + 0.4f * _boost);
        }

        void OnTap(Vector3 p, bool onWater)
        {
            Vector2 tp = new Vector2(p.x, p.z);
            float dFoot = Vector2.Distance(tp, new Vector2(_foot.x, _foot.z));
            float dLip = Vector2.Distance(tp, new Vector2(_lip.x, _lip.z));
            if (dFoot > touchRadius && dLip > touchRadius) return;

            _boost = 1f;
            if (_splash != null) _splash.Emit(18);
            if (_mist != null) _mist.Emit(3);
            _water?.Disturb(_foot, 0.6f, -0.2f);
            _flow?.AddRadial(_foot, 0.6f, 1.2f);
            LoomaAudio.Play("splash", 0.7f, 0.1f);
        }
    }
}
