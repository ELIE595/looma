using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Looma.EditorTools
{
    [InitializeOnLoad]
    public static class LoomaStonyV2Preview
    {
        const string Scene = "Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance_v2.unity";
        const string Folder = "Assets/LOOMA/Visuals/Stony01_v2";
        const string ProfilePath = Folder + "/Stony01VisualProfile_v2.asset";
        const string VolumePath = Folder + "/Stony01Volume_v2.asset";
        const string LutPath = Folder + "/Stony01Grade_v2.png";
        const string PlantPath = Folder + "/Stony01Plants_v2.mat";
        const string SmokeKey = "LOOMA.Stony01.v2.smoke";
        static double _smokeStart;
        static int _smokePhase;

        static LoomaStonyV2Preview()
        {
            EditorApplication.playModeStateChanged += SmokeState;
            Application.logMessageReceived += SmokeLog;
        }

        public static void CaptureAndSmoke()
        {
            if (!Application.isBatchMode) throw new IOException("Le test automatique doit être lancé en mode batch.");
            Batch();
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            SessionState.SetBool(SmokeKey, true);
            SessionState.SetInt(SmokeKey + ".errors", 0);
            EditorApplication.isPlaying = true;
        }

        public static void ValidateAssets()
        {
            var profile = AssetDatabase.LoadAssetAtPath<LoomaStonyVisualProfileV2>(ProfilePath);
            if (profile == null || profile.terrain == null || profile.foliage == null || profile.water == null ||
                profile.sky == null || profile.grading == null || profile.plantMaterial == null ||
                !profile.plantMaterial.enableInstancing)
                throw new IOException("Profil ou shaders Stony 01 v2 incomplets.");
            if (!profile.grading.TryGet<ColorLookup>(out var lut) || lut.texture.value == null)
                throw new IOException("LUT Stony 01 v2 absente.");
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var visual = Object.FindFirstObjectByType<LoomaStonyVisualsV2>();
            if (visual == null || visual.profile != profile) throw new IOException("Profil de scène v2 incorrect.");
            Debug.Log("[LOOMA] Références des assets Stony 01 v2 vérifiées.");
        }

        static void SmokeLog(string message, string stack, LogType type)
        {
            if (!SessionState.GetBool(SmokeKey, false) || (type != LogType.Error && type != LogType.Exception)) return;
            // Le moteur de recherche de l'éditeur peut échouer pendant son indexation au démarrage.
            if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
            {
                SessionState.SetInt(SmokeKey + ".editorErrors", SessionState.GetInt(SmokeKey + ".editorErrors", 0) + 1);
                return;
            }
            SessionState.SetInt(SmokeKey + ".errors", SessionState.GetInt(SmokeKey + ".errors", 0) + 1);
        }

        static void SmokeState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(SmokeKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _smokeStart = EditorApplication.timeSinceStartup; _smokePhase = 0;
                EditorApplication.update += SmokeUpdate;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update -= SmokeUpdate;
                int errors = SessionState.GetInt(SmokeKey + ".errors", 0);
                int editorErrors = SessionState.GetInt(SmokeKey + ".editorErrors", 0);
                SessionState.SetBool(SmokeKey, false);
                Debug.Log($"[LOOMA] Test Play Stony 01 terminé, {errors} erreur(s) de jeu, {editorErrors} erreur(s) d'indexation Unity.");
                EditorApplication.Exit(errors == 0 ? 0 : 1);
            }
        }

        static void SmokeUpdate()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - _smokeStart < 2 + _smokePhase * 2) return;
            var visual = Object.FindFirstObjectByType<LoomaStonyVisualsV2>();
            if (visual == null || !visual.IsApplied)
            {
                SessionState.SetInt(SmokeKey + ".errors", 1);
                Debug.LogError("[LOOMA] Test Play : profil visuel absent.");
                EditorApplication.isPlaying = false;
                return;
            }
            var q = (LoomaStonyVisualsV2.Quality)(_smokePhase + 1);
            visual.SetQuality(q);
            if (visual.CurrentTier != _smokePhase || (SystemInfo.supportsInstancing && visual.InstancedPlantBatches == 0))
            {
                Debug.LogError("[LOOMA] Niveau de qualité ou instanciation incorrect.");
                EditorApplication.isPlaying = false;
                return;
            }
            Debug.Log($"[LOOMA] Test Play {q}, niveau {visual.CurrentTier}, lots de plantes instanciés {visual.InstancedPlantBatches}.");
            if (q == LoomaStonyVisualsV2.Quality.Haut) CapturePlay(visual);
            if (++_smokePhase >= 3) EditorApplication.isPlaying = false;
        }

        static void CapturePlay(LoomaStonyVisualsV2 visual)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rig = cam.GetComponent<LoomaCameraRig>();
            var rt = new RenderTexture(540, 1168, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var oldTarget = cam.targetTexture;
            float oldAspect = cam.aspect;
            cam.targetTexture = rt; cam.aspect = 540f / 1168f;
            if (rig != null) rig.Resume();
            // Soumet les mêmes lots que pendant la boucle de rendu du jeu.
            typeof(LoomaStonyVisualsV2).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(visual, null);
            string path = Path.Combine(Path.GetTempPath(), "stony01_v2_runtime_check.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Save(cam, rt, path);
            cam.targetTexture = oldTarget; cam.aspect = oldAspect;
            if (rig != null) rig.Resume();
            Object.DestroyImmediate(rt);
        }

        [MenuItem("LOOMA/Stony 01/Ouvrir la vitrine visuelle v2", priority = 35)]
        public static void Open()
        {
            if (!File.Exists(Scene)) { Debug.LogError("La scène de vitrine v2 est absente."); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        }

        // Création non destructive. Aucun fichier existant n'est remplacé.
        public static void Create()
        {
            if (File.Exists(Scene) || File.Exists(ProfilePath) || File.Exists(VolumePath) || File.Exists(LutPath) || File.Exists(PlantPath))
                throw new IOException("Un fichier Stony 01 v2 existe déjà. Création interrompue.");
            if (!AssetDatabase.IsValidFolder("Assets/LOOMA/Visuals"))
                AssetDatabase.CreateFolder("Assets/LOOMA", "Visuals");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/LOOMA/Visuals", "Stony01_v2");
            CreateLut();
            var volume = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(volume, VolumePath);
            var bloom = volume.Add<Bloom>(true);
            bloom.intensity.Override(0.16f); bloom.threshold.Override(1.15f); bloom.scatter.Override(0.58f);
            var tone = volume.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var color = volume.Add<ColorAdjustments>(true);
            color.saturation.Override(4f); color.contrast.Override(7f); color.postExposure.Override(0f);
            var vignette = volume.Add<Vignette>(true);
            vignette.intensity.Override(0.10f); vignette.smoothness.Override(0.52f);
            var lut = volume.Add<ColorLookup>(true);
            lut.texture.Override(AssetDatabase.LoadAssetAtPath<Texture2D>(LutPath));
            lut.contribution.Override(0.42f);
            foreach (var item in volume.components) AssetDatabase.AddObjectToAsset(item, volume);
            EditorUtility.SetDirty(volume);

            var profile = ScriptableObject.CreateInstance<LoomaStonyVisualProfileV2>();
            profile.terrain = Shader.Find("LOOMA/TerrainStonyV2");
            profile.foliage = Shader.Find("LOOMA/FoliageStonyV2");
            profile.water = Shader.Find("LOOMA/WaterStonyV2");
            profile.sky = Shader.Find("LOOMA/SkyStonyV2");
            if (profile.terrain == null || profile.foliage == null || profile.water == null || profile.sky == null)
                throw new IOException("Un shader de Stony 01 v2 est introuvable.");
            profile.grading = volume;
            profile.plantMaterial = CreatePlantMaterial(profile.foliage);
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            if (!AssetDatabase.CopyAsset(LoomaSetup.ScenePath, Scene)) throw new IOException("Copie de scène impossible.");
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var level = Object.FindFirstObjectByType<LoomaLevel>();
            if (level == null) throw new IOException("LoomaLevel introuvable.");
            level.gameObject.AddComponent<LoomaStonyVisualsV2>().profile = profile;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Sauvegarde de scène impossible.");
            AssetDatabase.SaveAssets();
            Debug.Log("[LOOMA] Vitrine Stony 01 v2 créée.");
        }

        static Material CreatePlantMaterial(Shader shader)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(PlantPath);
            if (existing != null) return existing;
            var mat = new Material(shader) { name = "Stony01Plants_v2", enableInstancing = true };
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_WindStrength", 0.12f);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.SetFloat("_Cull", 0);
            AssetDatabase.CreateAsset(mat, PlantPath);
            return mat;
        }


        static void CreateLut()
        {
            const int size = 32;
            var tex = new Texture2D(size * size, size, TextureFormat.RGB24, false, true);
            var pixels = new Color32[size * size * size];
            byte Byte(float x) => (byte)Mathf.RoundToInt(Mathf.Clamp01(x) * 255f);
            for (int b = 0; b < size; b++)
            for (int g = 0; g < size; g++)
            for (int r = 0; r < size; r++)
            {
                float x = r / 31f, y = g / 31f, z = b / 31f;
                float l = x * 0.30f + y * 0.59f + z * 0.11f;
                float warm = (l - 0.38f) * 0.025f;
                pixels[g * size * size + b * size + r] = new Color32(
                    Byte(x + warm), Byte(y + warm * 0.35f), Byte(z - warm * 0.65f), 255);
            }
            tex.SetPixels32(pixels); tex.Apply();
            File.WriteAllBytes(LutPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(LutPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(LutPath);
            importer.sRGBTexture = false; importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // Exécution en ligne de commande avec -executeMethod Looma.EditorTools.LoomaStonyV2Preview.Batch
        // -loomaOutDir <dossier>. Le décor est construit comme en jeu, avec une graine commune.
        public static void Batch()
        {
            string dir = Path.Combine(Path.GetTempPath(), "LOOMA_Stony01_v2_Captures");
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-loomaOutDir") dir = args[i + 1];
            Directory.CreateDirectory(dir);
            Capture(LoomaSetup.ScenePath, dir, "avant");
            Capture(Scene, dir, "apres");
        }

        static void Capture(string path, string dir, string suffix)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var source = Object.FindFirstObjectByType<LoomaLevel>();
            if (source == null) throw new IOException("LoomaLevel absent de " + path);
            var visual = source.GetComponent<LoomaStonyVisualsV2>();
            bool isV2 = visual != null;
            if (isV2 && visual.profile == null) throw new IOException("Profil v2 absent de la scène.");
            string json = EditorJsonUtility.ToJson(source);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Random.InitState(7);
            var go = new GameObject("LOOMA_Level");
            var level = go.AddComponent<LoomaLevel>();
            EditorJsonUtility.FromJsonOverwrite(json, level);
            typeof(LoomaLevel).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(level, null);
            if (isV2)
            {
                var v = go.AddComponent<LoomaStonyVisualsV2>();
                v.profile = AssetDatabase.LoadAssetAtPath<LoomaStonyVisualProfileV2>(ProfilePath);
                v.quality = LoomaStonyVisualsV2.Quality.Haut;
                v.Apply();
                if (!v.IsApplied) throw new IOException($"Profil v2 non appliqué, univers {level.universe}, niveau {level.levelNumber}, caméra {go.GetComponentInChildren<Camera>()}, profil {v.profile}.");
                Debug.Log("[LOOMA] Profil visuel v2 appliqué à la capture.");
            }
            var cam = Camera.main;
            if (cam == null) throw new IOException("Caméra absente.");
            var rig = cam.GetComponent<LoomaCameraRig>();
            var rt = new RenderTexture(540, 1168, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.aspect = 540f / 1168f; rig.Resume();
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(2f, true, true);
            LoomaAmbientFauna.Instance?.EditorFrame(cam, 0.5f);
            LoomaPetals.Instance?.EditorFrame(cam, 0.5f);
            Save(cam, rt, Path.Combine(dir, "stony01_v2_" + suffix + "_portrait.png"));
            rig.Zoom(0.65f, true); rig.Resume();
            LoomaAmbientFauna.Instance?.EditorFrame(cam, 0.5f);
            LoomaPetals.Instance?.EditorFrame(cam, 0.5f);
            Save(cam, rt, Path.Combine(dir, "stony01_v2_" + suffix + "_detail.png"));
            long tris = 0; int meshes = 0;
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || filter.name.EndsWith("_LOD1")) continue;
                meshes++;
                for (int s = 0; s < filter.sharedMesh.subMeshCount; s++) tris += filter.sharedMesh.GetIndexCount(s) / 3;
            }
            Debug.Log($"[LOOMA] Capture {suffix} terminée, {meshes} maillages actifs, {tris} triangles au maximum des LOD.");
            cam.targetTexture = null; Object.DestroyImmediate(rt);
        }

        static void Save(Camera cam, RenderTexture rt, string path)
        {
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[LOOMA] Image enregistrée " + path);
        }
    }
}
