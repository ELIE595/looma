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
        TreeOak, TreeWillow, TreeBirch, TreeAlder, TreeYoung,
        Branches // ajouté en fin de liste : les valeurs déjà enregistrées dans la scène ne changent pas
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
        [Tooltip("Arbres : matériau des feuilles (2e sous-maille)")] public Material leafMaterial;
        public int leafSubmesh = -1, leafSubmeshLod1 = -1;

        public Material[] MaterialsFor(Mesh m)
        {
            int leaf = m == lod1 ? leafSubmeshLod1 : leafSubmesh;
            if (leafMaterial == null || m.subMeshCount < 2 || leaf < 0) return new[] { material };
            var arr = new Material[m.subMeshCount];
            for (int i = 0; i < arr.Length; i++) arr[i] = i == leaf ? leafMaterial : material;
            return arr;
        }

        public static bool IsTree(LoomaNatureRole r) => r >= LoomaNatureRole.TreeOak && r <= LoomaNatureRole.TreeYoung;

        public static int Tris(Mesh m)
        {
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i);
            return (int)(n / 3);
        }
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

        /// <summary>Asset précis d'un rôle (par son id), sinon un au hasard.</summary>
        public LoomaNatureAsset PickId(LoomaNatureRole role, string id, System.Random rng)
        {
            if (_byRole.TryGetValue(role, out var list))
                foreach (var a in list) if (a.id == id) return a;
            return Pick(role, rng);
        }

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
            // Profil navigateur : toujours la version allégée (LOD1) quand elle existe, et ombres réservées aux grands objets.
            bool lowOnly = (small || LoomaWebProfile.Light) && a.lod1 != null;
            if (LoomaWebProfile.Light && small) shadows = false;
            Mesh mesh = lowOnly ? a.lod1 : a.mesh;
            var go = new GameObject(a.id);
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = a.MaterialsFor(mesh);
            mr.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            Instances++;
            Triangles += LoomaNatureAsset.Tris(mesh);

            if (a.lod1 != null && !lowOnly)
            {
                var lod1 = new GameObject(a.id + "_LOD1");
                lod1.transform.SetParent(go.transform, false);
                lod1.AddComponent<MeshFilter>().sharedMesh = a.lod1;
                var mr1 = lod1.AddComponent<MeshRenderer>();
                mr1.sharedMaterials = a.MaterialsFor(a.lod1);
                mr1.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                var group = go.AddComponent<LODGroup>();
                // Arbres : version allégée dès qu'ils occupent moins de la moitié de l'écran en hauteur
                float lod0 = LoomaNatureAsset.IsTree(a.role) ? 0.5f : 0.35f;
                group.SetLODs(new[] { new LOD(lod0, new Renderer[] { mr }), new LOD(0.02f, new Renderer[] { mr1 }) });
                group.RecalculateBounds();
            }
            return go;
        }
    }
}
