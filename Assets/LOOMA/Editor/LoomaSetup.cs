using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Looma.EditorTools
{
    /// <summary>
    /// Menu « LOOMA » de l'éditeur Unity.
    /// À la première ouverture du projet, la scène du prototype est créée et ouverte automatiquement.
    /// </summary>
    [InitializeOnLoad]
    public static class LoomaSetup
    {
        public const string ScenePath = "Assets/LOOMA/Scenes/Stony_01_TheGreenEntrance.unity";
        public const string Scene02Path = "Assets/LOOMA/Scenes/Stony_02_LittleRiver.unity";
        public const string Scene03Path = "Assets/LOOMA/Scenes/Stony_03_TheHiddenPond.unity";
        const string ShaderDir = "Assets/LOOMA/Shaders/";
        const string AutoKey = "LOOMA_AutoSetupDone";

        static LoomaSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath) || SessionState.GetBool(AutoKey, false)) return;
                SessionState.SetBool(AutoKey, true);
                Debug.Log("[LOOMA] Première ouverture : création de la scène du prototype et des réglages mobiles.");
                ApplyMobileSettings();
                CreateScene();
            };
        }

        [MenuItem("LOOMA/Créer ou recréer la scène du prototype", priority = 1)]
        public static void CreateScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateLevelScene(ScenePath, 1);
        }

        [MenuItem("LOOMA/Créer ou recréer le niveau 02 Little River", priority = 3)]
        public static void CreateScene02()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateLevelScene(Scene02Path, 2);
        }

        /// <summary>Pour la ligne de commande : crée la scène du niveau 02 et met à jour la liste des scènes du jeu.</summary>
        public static void BatchCreateScene02()
        {
            CreateLevelScene(Scene02Path, 2);
            UpdateBuildScenes();
        }

        [MenuItem("LOOMA/Créer ou recréer le niveau 03 The Hidden Pond", priority = 5)]
        public static void CreateScene03()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateLevelScene(Scene03Path, 3);
        }

        public static void BatchCreateScene03()
        {
            CreateLevelScene(Scene03Path, 3);
            UpdateBuildScenes();
        }

        [MenuItem("LOOMA/Ouvrir le niveau 03 The Hidden Pond", priority = 6)]
        public static void OpenScene03()
        {
            if (!File.Exists(Scene03Path)) { CreateScene03(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scene03Path, OpenSceneMode.Single);
        }

        [MenuItem("LOOMA/Ouvrir le niveau 02 Little River", priority = 4)]
        public static void OpenScene02()
        {
            if (!File.Exists(Scene02Path)) { CreateScene02(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Scene02Path, OpenSceneMode.Single);
        }

        /// <summary>Scènes du jeu dans l'ordre (01 puis 02) : nécessaire pour le bouton « Niveau suivant ».</summary>
        public static void UpdateBuildScenes()
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var path in new[] { ScenePath, Scene02Path, Scene03Path })
                if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static void CreateLevelScene(string path, int number)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var go = new GameObject("LOOMA_Level");
            var level = go.AddComponent<LoomaLevel>();
            level.levelNumber = number;
            level.seed = number == 1 ? 7 : number == 2 ? 23 : 41;
            level.litShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaStylizedLit.shader");
            level.waterShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaWater.shader");
            level.unlitShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaUnlitTransparent.shader");
            level.terrainShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaTerrain.shader");
            level.waterfallShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaWaterfall.shader");
            level.particleShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaSoftParticle.shader");
            if (level.litShader == null || level.waterShader == null || level.unlitShader == null)
                Debug.LogWarning("[LOOMA] Un shader n'a pas été trouvé. Vérifiez que le projet utilise bien URP (modèle « Universal 3D »).");
            LoomaNatureImporter.Fill(level);

            EditorSceneManager.SaveScene(scene, path);
            UpdateBuildScenes();
            Selection.activeGameObject = go;
            Debug.Log("[LOOMA] Scène prête : " + path + ". Appuyez sur Play (▶) pour tester.");
        }

        [MenuItem("LOOMA/Ouvrir la scène du prototype", priority = 2)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { CreateScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("LOOMA/Appliquer les réglages mobiles (Android et iPhone)", priority = 20)]
        public static void ApplyMobileSettings()
        {
            PlayerSettings.companyName = "Stony AI";
            PlayerSettings.productName = "LOOMA";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.stonyai.looma");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.stonyai.looma");
            PlayerSettings.bundleVersion = "0.1.0";

            // Paysage uniquement (diorama large)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Android : IL2CPP + ARM64 (exigé par Google Play, compatible avec tous les téléphones récents)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // iPhone
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            AssetDatabase.SaveAssets();
            Debug.Log("[LOOMA] Réglages mobiles appliqués (LOOMA, com.stonyai.looma, paysage, IL2CPP ARM64).");
        }

        [MenuItem("LOOMA/Réinitialiser la création automatique", priority = 40)]
        public static void ResetAuto() => SessionState.SetBool(AutoKey, false);
    }
}
