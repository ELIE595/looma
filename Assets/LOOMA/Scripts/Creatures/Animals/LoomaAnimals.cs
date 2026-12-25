using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>Un animal prêt à dessiner : corps, aile ouverte éventuelle et repères pour l'animer.</summary>
    public class LoomaAnimal
    {
        public Mesh body, wing;
        public float hip;                  // hauteur de hanche (unités de taille) : règle la longueur des pas
        public float wingY = 0.45f, wingZ; // attache de l'aile
        public bool foldedInBody;          // ailes repliées déjà sculptées : l'aile ouverte ne sert qu'en vol
        public bool bends;                 // cou long qui peut plonger vers le sol (vol = -1 - inclinaison)
        public bool flaps;                 // nage en battant (raies, méduses, tortues de mer)
        public bool glass;                 // ailes d'insecte translucides
        public bool jelly;                 // corps translucide
        public Mesh wingL => _wingL != null ? _wingL : _wingL = Mirror(wing);
        Mesh _wingL;
        public bool upright;               // sur un tronc : se tient droit face au joueur au lieu de grimper

        /// <summary>Aile gauche : la droite en miroir, triangles retournés (pas d'échelle négative à l'affichage).</summary>
        static Mesh Mirror(Mesh m)
        {
            if (m == null) return null;
            var o = Object.Instantiate(m);
            o.name = m.name + "_L";
            var p = o.vertices; var n = o.normals; var t = o.triangles;
            for (int i = 0; i < p.Length; i++) { p[i].x = -p[i].x; n[i].x = -n[i].x; }
            for (int i = 0; i < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]);
            o.vertices = p; o.normals = n; o.triangles = t;
            o.RecalculateBounds();
            return o;
        }
    }

    /// <summary>Catalogue des animaux sculptés : chaque nom de la faune (« look ») a sa propre forme.</summary>
    public static partial class LoomaAnimals
    {
        static Color H(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 0f);
        static LoomaSculptor.Knot K(float x, float y, float z, float r, Color c) => LoomaSculptor.K(x, y, z, r, c);
        static LoomaSculptor.Knot K(float x, float y, float z, float rx, float ry, Color c) => LoomaSculptor.K(x, y, z, rx, ry, c);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Step(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        static Color Mix(Color a, Color b, float t) { float al = a.a; a = Color.Lerp(a, b, t); a.a = al; return a; }

        static readonly Dictionary<string, LoomaAnimal> Cache = new Dictionary<string, LoomaAnimal>();

        /// <summary>L'animal demandé à la taille voulue, ou null si le catalogue ne le connaît pas. far = version légère, vue de loin.</summary>
        public static LoomaAnimal Get(string look, float size, bool far = false)
        {
            string key = look + (far ? "@far" : "@") + size.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            if (Cache.TryGetValue(key, out var hit) && hit.body != null) return hit;
            LoomaAnimal a;
            LoomaSculptor.Coarse = far;
            try { a = Create(look, size); }
            finally { LoomaSculptor.Coarse = false; }
            if (a == null) return null;
            if (Cache.Count > 96) Cache.Clear(); // on ne garde que les derniers niveaux visités
            Cache[key] = a;
            return a;
        }

        static LoomaAnimal Create(string look, float size)
        {
            var s = new LoomaSculptor();
            var beast = BeastFor(look);
            if (beast != null)
            {
                Build(s, beast);
                return new LoomaAnimal { body = s.ToMesh("AN_" + look, size * beast.scale, V(0f, beast.swim ? -beast.leg - beast.deep * 0.42f : 0f, 0f)), hip = beast.leg * beast.scale };
            }
            var fowl = FowlFor(look);
            if (fowl != null)
            {
                Build(s, fowl);
                float dy = fowl.swim ? -fowl.body * fowl.plump * 0.22f : 0f;
                var a = new LoomaAnimal
                {
                    body = s.ToMesh("AN_" + look, size * fowl.scale, V(0f, dy, 0f)), hip = fowl.leg * fowl.scale, foldedInBody = true, upright = fowl.perch, bends = fowl.bends,
                    wingY = (fowl.shoulderY + dy) * fowl.scale, wingZ = fowl.shoulderZ * fowl.scale,
                };
                if (fowl.span > 0f) { var w = new LoomaSculptor(); WingOf(w, fowl); a.wing = w.ToMesh("AN_" + look + "_wing", size * fowl.scale); }
                return a;
            }
            var other = CreateOther(s, look, size);
            if (other != null)
            {
                other.flaps = s.Flaps;
                other.jelly = look.EndsWith("_jelly");
                other.glass = other.wing != null && other.wing.name == "AN_Veil";
            }
            return other;
        }
    }
}
