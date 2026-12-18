using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma.EditorTools
{
    public static class LoomaStudioV3Preview
    {
        const string ResourcesRoot = "Assets/LOOMA/Resources/StudioStonyV3";
        const string Materials = "Assets/LOOMA/Visuals/StonyStudio_v3/Materials";
        public const string AppScene = "Assets/LOOMA/Scenes/App/LOOMA_App_StonyPreview_v3.unity";
        public const string LevelScene = "Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance_v3.unity";
        const string Character = ResourcesRoot + "/CHR_11_Stony_v3.fbx";
        const string Frog = ResourcesRoot + "/Stony_Frog_v3.fbx";

        [MenuItem("LOOMA/Studio Stony v3/Créer ou actualiser la vitrine")]
        public static void Create()
        {
            Directory.CreateDirectory(Materials);
            CreateLogo();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new IOException("Shader URP Lit introuvable.");
            var remaps = new Dictionary<string, Material>();
            foreach (string file in Directory.GetFiles(ResourcesRoot + "/Textures", "LS3_*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                string path = Materials + "/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader) { name = name };
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\','/')));
                mat.SetColor("_BaseColor", Color.white);
                bool wet = name.Contains("Eye") || name.Contains("Iris") || name.Contains("Wet") || name.Contains("Gem");
                mat.SetFloat("_Smoothness", wet ? .65f : name.Contains("Skin") ? .42f : .27f);
                mat.SetFloat("_Metallic", name.Contains("Metal") ? .55f : 0);
                EditorUtility.SetDirty(mat);
                remaps[name] = mat;
            }
            AssetDatabase.SaveAssets();
            ConfigureModel(Character, remaps, true);
            ConfigureModel(Frog, remaps, false);
            CopyScene("Assets/LOOMA/Scenes/App/LOOMA_App.unity", AppScene);
            var app = EditorSceneManager.OpenScene(AppScene, OpenSceneMode.Single);
            var appRoot = UnityEngine.Object.FindFirstObjectByType<LoomaApp>();
            if (appRoot == null) throw new IOException("Accueil LOOMA introuvable.");
            if (appRoot.GetComponent<LoomaStudioModeV3>() == null) appRoot.gameObject.AddComponent<LoomaStudioModeV3>();
            if (appRoot.GetComponent<LoomaSplashV3>() == null) appRoot.gameObject.AddComponent<LoomaSplashV3>();
            EditorSceneManager.MarkSceneDirty(app);
            if (!EditorSceneManager.SaveScene(app)) throw new IOException("Sauvegarde de l’accueil impossible.");

            CopyScene("Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance_v2.unity", LevelScene);
            var levelScene = EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
            var level = UnityEngine.Object.FindFirstObjectByType<LoomaLevel>();
            if (level == null) throw new IOException("Niveau Stony introuvable.");
            if (level.GetComponent<LoomaStonyPreviewV3>() == null) level.gameObject.AddComponent<LoomaStonyPreviewV3>();
            if (level.GetComponent<LoomaStudioModeV3>() == null) level.gameObject.AddComponent<LoomaStudioModeV3>();
            EditorSceneManager.MarkSceneDirty(levelScene);
            if (!EditorSceneManager.SaveScene(levelScene)) throw new IOException("Sauvegarde du niveau impossible.");
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (string path in new[] { AppScene, LevelScene })
                if (!scenes.Any(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[LOOMA] Studio Stony v3 prêt. Les scènes de production restent inchangées.");
        }

        static void ConfigureModel(string path, Dictionary<string, Material> remaps, bool animated)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new IOException("FBX absent " + path);
            importer.animationType = animated ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.importAnimation = animated;
            importer.importCameras = false;
            importer.importLights = false;
            if (animated)
            {
                var clips = importer.defaultClipAnimations;
                foreach (var clip in clips)
                    if (clip.name.ToLowerInvariant().Contains("idle")) clip.loopTime = true;
                if (clips.Length > 0) importer.clipAnimations = clips;
            }
            foreach (var pair in remaps)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
        }

        static void CopyScene(string source, string destination)
        {
            if (!File.Exists(destination) && !AssetDatabase.CopyAsset(source, destination))
                throw new IOException("Copie de scène impossible " + destination);
        }

        static void CreateLogo()
        {
            string path = ResourcesRoot + "/Logo_v3.png";
            if (File.Exists(path)) return;
            var original = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!original.LoadImage(File.ReadAllBytes("Assets/LOOMA/Resources/Branding/stony_ai_logo.jpg")))
                throw new IOException("Logo Stony AI illisible.");
            var pixels = original.GetPixels32();
            for (int i=0; i<pixels.Length; i++)
            {
                var p=pixels[i];
                float r=p.r/255f, g=p.g/255f, b=p.b/255f;
                float saturation = Mathf.Max(r, Mathf.Max(g,b)) - Mathf.Min(r, Mathf.Min(g,b));
                float a = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.24f,saturation));
                if (a < .01f) { pixels[i] = new Color32(0,0,0,0); continue; }
                byte Byte(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x)*255);
                pixels[i]=new Color32(Byte((r-(1-a)*.97f)/a), Byte((g-(1-a)*.97f)/a),
                    Byte((b-(1-a)*.97f)/a), Byte(a));
            }
            var output=new Texture2D(original.width, original.height, TextureFormat.RGBA32, false);
            output.SetPixels32(pixels); output.Apply();
            File.WriteAllBytes(path, output.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(original);
            UnityEngine.Object.DestroyImmediate(output);
        }

        [MenuItem("LOOMA/Studio Stony v3/Ouvrir l’accueil")]
        public static void OpenApp()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(AppScene, OpenSceneMode.Single);
        }

        [MenuItem("LOOMA/Studio Stony v3/Ouvrir Stony 01")]
        public static void OpenLevel()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(LevelScene, OpenSceneMode.Single);
        }

        public static void Validate()
        {
            var character=Resources.Load<GameObject>("StudioStonyV3/CHR_11_Stony_v3");
            var frog=Resources.Load<GameObject>("StudioStonyV3/Stony_Frog_v3");
            if (character == null || frog == null || Resources.Load<Texture2D>("StudioStonyV3/Logo_v3") == null)
                throw new IOException("Un asset Studio Stony v3 manque.");
            foreach (var model in new[] { character, frog })
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    foreach (var mat in renderer.sharedMaterials)
                        if (mat == null || !mat.name.StartsWith("LS3_") || mat.shader == null)
                            throw new IOException("Matériau non associé sur " + model.name);
            var clips=Resources.LoadAll<AnimationClip>("StudioStonyV3/CHR_11_Stony_v3");
            Debug.Log("[LOOMA] Clips Studio Stony v3 " + string.Join(", ", clips.Select(c => c.name)));
            foreach (string word in new[] { "idle", "wave", "cheer" })
                if (!clips.Any(c => c.name.ToLowerInvariant().Contains(word)))
                    throw new IOException("Animation absente " + word);
            if (!EditorBuildSettings.scenes.Any(s => s.path == LevelScene && s.enabled))
                throw new IOException("Niveau de vitrine absent des scènes de build.");
            Debug.Log("[LOOMA] Assets Studio Stony v3 vérifiés.");
        }
    }

    public sealed class LoomaStudioV3TextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/LOOMA/Resources/StudioStonyV3/")) return;
            var importer=(TextureImporter)assetImporter;
            if (assetPath.Contains("/Textures/"))
            {
                importer.maxTextureSize=128;
                importer.wrapMode=TextureWrapMode.Repeat;
                importer.mipmapEnabled=true;
                importer.textureCompression=TextureImporterCompression.Compressed;
                var android=importer.GetPlatformTextureSettings("Android");
                android.overridden=true; android.format=TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
            }
            else
            {
                importer.mipmapEnabled=false;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.maxTextureSize=2048;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
            }
        }
    }
}
