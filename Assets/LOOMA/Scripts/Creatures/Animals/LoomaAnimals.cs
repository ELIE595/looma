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
        public bool upright;               // sur un tronc : se tient droit face au joueur au lieu de grimper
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

        /// <summary>L'animal demandé à la taille voulue, ou null si le catalogue ne le connaît pas.</summary>
        public static LoomaAnimal Get(string look, float size)
        {
            string key = look + "@" + size.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            if (Cache.TryGetValue(key, out var hit) && hit.body != null) return hit;
            var a = Create(look, size);
            if (a == null) return null;
            if (Cache.Count > 48) Cache.Clear(); // on ne garde que les derniers niveaux visités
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
                    body = s.ToMesh("AN_" + look, size * fowl.scale, V(0f, dy, 0f)), hip = fowl.leg * fowl.scale, foldedInBody = true, upright = fowl.perch,
                    wingY = (fowl.shoulderY + dy) * fowl.scale, wingZ = fowl.shoulderZ * fowl.scale,
                };
                if (fowl.span > 0f) { var w = new LoomaSculptor(); WingOf(w, fowl); a.wing = w.ToMesh("AN_" + look + "_wing", size * fowl.scale); }
                return a;
            }
            return CreateOther(s, look, size);
        }
    }
}
