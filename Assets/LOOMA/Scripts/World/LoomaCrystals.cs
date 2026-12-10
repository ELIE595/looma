using System;
using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Stony 06 « Crystal Cave » : grappes de cristaux lumineux autour du bassin et sous l'eau.
    /// Toucher une grappe l'allume (son cristallin). Quand trois grappes brillent, le poisson de cristal apparaît.
    /// Formes provisoires, faites par le code.
    /// </summary>
    public class LoomaCrystals : MonoBehaviour
    {
        public const int NeededForFish = 3;
        public static int LitCount { get; private set; }
        public static event Action Changed;

        class Cluster { public Vector3 pos; public Material mat; public bool lit; public float pulse; public Transform tr; }
        readonly List<Cluster> _clusters = new List<Cluster>();

        static readonly Color[] Tints =
        {
            new Color(0.45f, 0.95f, 1f), new Color(0.7f, 0.55f, 1f), new Color(0.55f, 1f, 0.85f), new Color(0.95f, 0.6f, 1f),
        };
        static readonly Color[] AmberTints = // Amberfen : pierres d'ambre (provisoire)
        {
            new Color(1f, 0.7f, 0.2f), new Color(1f, 0.55f, 0.15f), new Color(1f, 0.82f, 0.4f), new Color(0.95f, 0.5f, 0.2f),
        };
        static readonly Color[] IceTints = // Frozen Highlands : cristaux de glace (provisoire)
        {
            new Color(0.75f, 0.92f, 1f), new Color(0.6f, 0.85f, 1f), new Color(0.88f, 0.97f, 1f), new Color(0.65f, 0.8f, 0.95f),
        };
        static readonly Color Dim = new Color(0.32f, 0.36f, 0.46f, 0.78f), Lit = new Color(1f, 1f, 1f, 0.95f);

        public void Init(Material unlit, int count, int seed = 606)
        {
            LitCount = 0;
            var rnd = new System.Random(seed);
            string uni = LoomaLayout.Current != null ? LoomaLayout.Current.universe : "";
            Color[] tints = uni == "amberfen" ? AmberTints : uni == "frozen_highlands" ? IceTints : Tints;
            float R() => (float)rnd.NextDouble();
            Rect r = LoomaTerrainShape.WaterRect;
            int placed = 0, tries = 0;
            while (placed < count && tries++ < 4000)
            {
                float x = Mathf.Lerp(r.xMin - 1.5f, r.xMax + 1.5f, R()), z = Mathf.Lerp(r.yMin - 1.5f, r.yMax + 1.5f, R());
                if (!LoomaTerrainShape.InsideIsland(x, z, 1.2f)) continue;
                float d = LoomaTerrainShape.WaterDepth(x, z);
                bool underwater = placed % 3 == 2;
                if (underwater ? (d < 0.15f || d > 0.7f) : (d > -0.05f || d < -0.9f)) continue;
                bool far = true;
                foreach (var c in _clusters) if ((c.pos - new Vector3(x, 0f, z)).sqrMagnitude < 4f) { far = false; break; }
                if (!far) continue;
                float y = LoomaTerrainShape.Height(x, z);
                Build(unlit, new Vector3(x, y - 0.05f, z), tints[placed % tints.Length], rnd);
                placed++;
            }
            LoomaEvents.Tapped += OnTap;
        }

        void OnDestroy() { LoomaEvents.Tapped -= OnTap; LitCount = 0; }

        void Build(Material unlit, Vector3 pos, Color tint, System.Random rnd)
        {
            float R() => (float)rnd.NextDouble();
            var mb = new MeshBuilder();
            int n = 3 + rnd.Next(4);
            for (int i = 0; i < n; i++)
            {
                float a = R() * Mathf.PI * 2f, lean = 0.15f + R() * 0.45f;
                float h = 0.35f + R() * 0.75f, w = 0.06f + R() * 0.07f;
                Vector3 b = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (i == 0 ? 0f : 0.1f + R() * 0.12f);
                Vector3 up = (Vector3.up + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (i == 0 ? 0.05f : lean)).normalized;
                Color c0 = Color.Lerp(tint, Color.white, 0.15f), c1 = Color.Lerp(tint, Color.white, 0.75f);
                c0.a = 1f; c1.a = 1f;
                mb.AddTube(b, b + up * h * 0.82f, w, w * 0.9f, 6, c0, c1);
                mb.AddTube(b + up * h * 0.82f, b + up * h, w * 0.9f, 0.002f, 6, c1, c1, true); // pointe
            }
            var go = new GameObject("Crystal");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, R() * 360f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("LOOMA_Crystal");
            var mr = go.AddComponent<MeshRenderer>();
            var m = new Material(unlit) { name = "LOOMA_Crystal" };
            m.SetColor("_BaseColor", Dim);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _clusters.Add(new Cluster { pos = pos, mat = m, tr = go.transform });
        }

        void OnTap(Vector3 p, bool onWater)
        {
            foreach (var c in _clusters)
            {
                if (c.lit) continue;
                Vector3 d = c.pos - p; d.y = 0f;
                if (d.magnitude > 1.0f) continue;
                c.lit = true;
                c.pulse = 1f;
                LitCount++;
                LoomaAudio.Play(LitCount >= NeededForFish ? "crystal_fish" : "crystal_chime", 0.7f, 0.12f);
                Changed?.Invoke();
                break;
            }
        }

        void Update()
        {
            float t = Time.time;
            foreach (var c in _clusters)
            {
                Color target = c.lit ? Lit : Dim;
                float shimmer = c.lit ? 0.06f * Mathf.Sin(t * 2.3f + c.pos.x) : 0f;
                c.pulse = Mathf.MoveTowards(c.pulse, 0f, Time.deltaTime * 1.5f);
                c.mat.SetColor("_BaseColor", target * (1f + shimmer) + new Color(0.3f, 0.3f, 0.3f, 0f) * c.pulse);
                c.tr.localScale = Vector3.one * (1f + 0.12f * c.pulse);
            }
        }
    }
}
