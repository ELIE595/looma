using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma
{
    /// <summary>Rôle écologique d'un asset nature : décide où et comment il est placé dans le niveau.</summary>
    public enum LoomaNatureRole
    {
        Rock, Stump, DeadTrunk, Roots, Fern, ShrubBroad, ShrubSmall, ShrubLow, Moss,
        TreeOak, TreeWillow, TreeBirch, TreeAlder, TreeYoung
    }

    /// <summary>
    /// Asset nature réaliste (modèle Blender + texture). La liste est remplie par le menu
    /// « LOOMA > Assets nature » ; quand un rôle n'a aucun asset, le décor procédural sert de secours.
    /// </summary>
    [Serializable]
    public class LoomaNatureAsset
    {
        public string id;
        public LoomaNatureRole role;
        public Mesh mesh;
        public Mesh lod1;
        public Material material;
    }

    /// <summary>Accès par rôle et placement des assets nature (un objet par instance, matériaux partagés).</summary>
    public class LoomaNatureLibrary
    {
        readonly Dictionary<LoomaNatureRole, List<LoomaNatureAsset>> _byRole = new Dictionary<LoomaNatureRole, List<LoomaNatureAsset>>();
        readonly Transform _root;
        public int Instances { get; private set; }
        public int Triangles { get; private set; }

        public LoomaNatureLibrary(IEnumerable<LoomaNatureAsset> assets, Transform parent)
        {
            if (assets != null)
                foreach (var a in assets)
                {
                    if (a == null || a.mesh == null || a.material == null) continue;
                    if (!_byRole.TryGetValue(a.role, out var list)) _byRole[a.role] = list = new List<LoomaNatureAsset>();
                    list.Add(a);
                }
            _root = new GameObject("Nature").transform;
            _root.SetParent(parent, false);
        }

        public bool Has(LoomaNatureRole role) => _byRole.ContainsKey(role);

        public LoomaNatureAsset Pick(LoomaNatureRole role, System.Random rng)
        {
            if (!_byRole.TryGetValue(role, out var list)) return null;
            return list[rng.Next(list.Count)];
        }

        /// <summary>Taille du modèle (mètres) : x/z = emprise au sol, y = hauteur.</summary>
        public static Vector3 Size(LoomaNatureAsset a) => a.mesh.bounds.size;

        /// <param name="small">Petit exemplaire : on affiche directement la version allégée (LOD1).</param>
        public GameObject Place(LoomaNatureAsset a, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows, bool small = false)
        {
            bool lowOnly = small && a.lod1 != null;
            Mesh mesh = lowOnly ? a.lod1 : a.mesh;
            var go = new GameObject(a.id);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = a.material;
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            Instances++;
            Triangles += (int)(mesh.GetIndexCount(0) / 3);

            if (a.lod1 != null && !lowOnly)
            {
                var lod1 = new GameObject(a.id + "_LOD1");
                lod1.transform.SetParent(go.transform, false);
                lod1.AddComponent<MeshFilter>().sharedMesh = a.lod1;
                var mr1 = lod1.AddComponent<MeshRenderer>();
                mr1.sharedMaterial = a.material;
                mr1.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                var group = go.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.35f, new Renderer[] { mr }), new LOD(0.04f, new Renderer[] { mr1 }) });
                group.RecalculateBounds();
            }
            return go;
        }
    }
}
