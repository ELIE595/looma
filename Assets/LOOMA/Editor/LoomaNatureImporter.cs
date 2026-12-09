using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Looma.EditorTools
{
    /// <summary>
    /// Assets nature réalistes (modèles Blender + textures CC0 dans Assets/LOOMA/Art).
    /// - Réglages d'import automatiques (pas d'animation ni de matériaux importés, textures mobiles).
    /// - Menu : crée un matériau LOOMA/StylizedLit par jeu de textures et remplit la liste « nature » du niveau.
    /// </summary>
    public class LoomaNatureImporter : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/LOOMA/Art";
        const string MatDir = ArtRoot + "/Materials";

        static bool InArt(string path) => path.Replace('\\', '/').StartsWith(ArtRoot + "/");

        // Petits éléments : textures 512 suffisent sur mobile
        static bool Small(string path) => path.Contains("/Fern/") || path.Contains("/Shrub_Small/") || path.Contains("/Moss_Clump/") || path.Contains("/Shrub_Low/");

        void OnPreprocessModel()
        {
            if (!InArt(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
        }

        void OnPreprocessTexture()
        {
            if (!InArt(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            ti.mipmapEnabled = true;
            ti.maxTextureSize = Small(assetPath) ? 512 : 1024;
            if (file.EndsWith("_Normal")) ti.textureType = TextureImporterType.NormalMap;
            else if (file.EndsWith("_Rough")) ti.sRGBTexture = false;
            else ti.alphaIsTransparency = assetPath.EndsWith(".png");
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = ti.maxTextureSize, format = TextureImporterFormat.ASTC_6x6
            });
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "iPhone", overridden = true, maxTextureSize = ti.maxTextureSize, format = TextureImporterFormat.ASTC_6x6
            });
        }

        // Nom de fichier (sans SM_) -> rôle écologique
        static readonly (string prefix, LoomaNatureRole role)[] Roles =
        {
            ("Rock_Moss", LoomaNatureRole.Rock), ("Stump", LoomaNatureRole.Stump), ("Dead_Trunk", LoomaNatureRole.DeadTrunk),
            ("Root_Cluster", LoomaNatureRole.Roots), ("Fern", LoomaNatureRole.Fern), ("Shrub_Broad", LoomaNatureRole.ShrubBroad),
            ("Shrub_Small", LoomaNatureRole.ShrubSmall), ("Shrub_Low", LoomaNatureRole.ShrubLow), ("Moss_Clump", LoomaNatureRole.Moss),
            ("Tree_Oak", LoomaNatureRole.TreeOak), ("Tree_Willow", LoomaNatureRole.TreeWillow), ("Tree_Birch", LoomaNatureRole.TreeBirch),
            ("Tree_Alder", LoomaNatureRole.TreeAlder), ("Tree_Young", LoomaNatureRole.TreeYoung),
        };

        static bool IsFoliage(LoomaNatureRole r) => r == LoomaNatureRole.Fern || r == LoomaNatureRole.ShrubBroad || r == LoomaNatureRole.ShrubSmall
                                                    || r == LoomaNatureRole.ShrubLow || r == LoomaNatureRole.Moss;

        /// <summary>Construit la liste des assets nature à partir des FBX présents dans Assets/LOOMA/Art.</summary>
        public static List<LoomaNatureAsset> Collect()
        {
            var list = new List<LoomaNatureAsset>();
            if (!AssetDatabase.IsValidFolder(ArtRoot)) return list;
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(ArtRoot, "Materials");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/LOOMA/Shaders/LoomaStylizedLit.shader");

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ArtRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("_LOD1")) continue;
                string id = name.StartsWith("SM_") ? name.Substring(3) : name;
                var match = Roles.FirstOrDefault(r => id.StartsWith(r.prefix));
                if (match.prefix == null) { Debug.LogWarning("[LOOMA] Rôle inconnu pour " + path); continue; }

                var meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToArray();
                if (meshes.Length == 0) continue;
                string folder = Path.GetDirectoryName(path).Replace('\\', '/');
                string lodPath = folder + "/" + name + "_LOD1.fbx";
                var lod1 = AssetDatabase.LoadAllAssetsAtPath(lodPath).OfType<Mesh>().FirstOrDefault();

                // Texture : les rochers 01-06 et 07-13 viennent de deux jeux différents
                string texKey = Path.GetFileName(folder);
                if (match.role == LoomaNatureRole.Rock && int.TryParse(id.Split('_').Last(), out int n))
                    texKey = n <= 6 ? "Rock_Moss_Set01" : "Rock_Moss_Set02";
                string texPath = Directory.GetFiles(folder, "T_" + texKey + "_BaseMap.*").FirstOrDefault(p => !p.EndsWith(".meta"));
                var tex = texPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(texPath.Replace('\\', '/')) : null;

                var mat = GetMaterial(shader, texKey, tex, match.role, texPath != null && texPath.EndsWith(".png"));
                list.Add(new LoomaNatureAsset { id = id, role = match.role, mesh = meshes[0], lod1 = lod1, material = mat });
            }
            AssetDatabase.SaveAssets();
            return list.OrderBy(a => a.id).ToList();
        }

        static Material GetMaterial(Shader shader, string key, Texture2D tex, LoomaNatureRole role, bool alpha)
        {
            string path = MatDir + "/M_" + key + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_" + key };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            bool foliage = IsFoliage(role) || role >= LoomaNatureRole.TreeOak;
            mat.SetFloat("_WindStrength", foliage ? 0.1f : 0f);
            mat.SetFloat("_CausticStrength", role == LoomaNatureRole.Rock ? 0.5f : 0.2f);
            mat.SetFloat("_WaterLevel", LoomaTerrainShape.WaterLevel);
            mat.SetFloat("_Smoothness", foliage ? 0.3f : 0.12f);
            mat.SetFloat("_Cull", foliage ? (float)CullMode.Off : (float)CullMode.Back);
            mat.SetFloat("_AlphaClip", alpha ? 1f : 0f);
            mat.SetFloat("_Cutoff", 0.45f);
            if (alpha) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Remplit la liste « nature » du composant LoomaLevel donné.</summary>
        public static int Fill(LoomaLevel level)
        {
            if (level == null) return 0;
            level.nature = Collect();
            EditorUtility.SetDirty(level);
            return level.nature.Count;
        }

        [MenuItem("LOOMA/Assets nature : mettre à jour le niveau", priority = 10)]
        public static void FillOpenScene()
        {
            var level = Object.FindFirstObjectByType<LoomaLevel>();
            if (level == null)
            {
                if (!System.IO.File.Exists(LoomaSetup.ScenePath)) { LoomaSetup.CreateScene(); return; }
                EditorSceneManager.OpenScene(LoomaSetup.ScenePath, OpenSceneMode.Single);
                level = Object.FindFirstObjectByType<LoomaLevel>();
            }
            int n = Fill(level);
            EditorSceneManager.MarkSceneDirty(level.gameObject.scene);
            EditorSceneManager.SaveScene(level.gameObject.scene);
            Debug.Log($"[LOOMA] {n} assets nature réalistes branchés sur le niveau.");
        }

        /// <summary>Pour la ligne de commande : -executeMethod Looma.EditorTools.LoomaNatureImporter.BatchFill</summary>
        public static void BatchFill()
        {
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(LoomaSetup.ScenePath, OpenSceneMode.Single);
            FillOpenScene();
        }
    }
}
