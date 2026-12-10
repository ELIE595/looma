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

        /// <summary>Toutes les définitions de niveaux (JSON), dans l'ordre des univers puis des numéros.</summary>
        public static System.Collections.Generic.List<LoomaLayout> AllLevels()
        {
            var list = new System.Collections.Generic.List<LoomaLayout>();
            if (!Directory.Exists(LoomaLevelSeeds.Folder)) return list;
            foreach (var f in Directory.GetFiles(LoomaLevelSeeds.Folder, "*.json"))
            {
                var l = LoomaLayout.FromJson(File.ReadAllText(f));
                if (l != null && !string.IsNullOrEmpty(l.scene)) list.Add(l);
            }
            list.Sort((a, b) =>
            {
                int ua = System.Array.IndexOf(LoomaLayout.UniverseOrder, a.universe), ub = System.Array.IndexOf(LoomaLayout.UniverseOrder, b.universe);
                return ua != ub ? ua.CompareTo(ub) : a.number.CompareTo(b.number);
            });
            return list;
        }

        /// <summary>Chemin de la scène d'un niveau (Stony à la racine de Scenes, les autres univers dans un sous-dossier).</summary>
        public static string ScenePathFor(LoomaLayout l) =>
            l.universe == "stony" ? $"Assets/LOOMA/Scenes/{l.scene}.unity" : $"Assets/LOOMA/Scenes/{l.universe}/{l.scene}.unity";

        /// <summary>Scènes du jeu dans l'ordre des niveaux : nécessaire pour le bouton « Niveau suivant ».</summary>
        public static void UpdateBuildScenes()
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (var path in ExtraScenesBefore) if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
            foreach (var l in AllLevels())
            {
                string path = ScenePathFor(l);
                if (File.Exists(path)) list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Scènes hors niveaux placées en tête (écran d'ouverture, menu, carte du monde) quand elles existent.</summary>
        public static readonly string[] ExtraScenesBefore = { "Assets/LOOMA/Scenes/App/LOOMA_App.unity" };

        /// <summary>Crée la scène d'un niveau d'après sa définition JSON.</summary>
        public static void CreateLevelScene(LoomaLayout l) => CreateLevelScene(ScenePathFor(l), l.number, l.universe);

        /// <summary>Scène de l'application (ouverture, menu, carte du monde, carnet, réglages, crédits), première du jeu.</summary>
        public static void CreateAppScene()
        {
            string path = ExtraScenesBefore[0];
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("LOOMA_App");
            var app = go.AddComponent<LoomaApp>();
            app.litShader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderDir + "LoomaStylizedLit.shader");
            go.AddComponent<LoomaSplash>();
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[LOOMA] Scène prête : " + path);
        }

        /// <summary>Ligne de commande : crée les scènes manquantes (ou celles de -loomaLevels id1,id2 même si elles existent).</summary>
        public static void BatchCreateScenes()
        {
            var args = System.Environment.GetCommandLineArgs();
            string only = null;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-loomaLevels") only = args[i + 1];
            var ids = only != null ? new System.Collections.Generic.HashSet<string>(only.Split(',')) : null;
            if (!File.Exists(ExtraScenesBefore[0]) || System.Array.IndexOf(args, "-loomaApp") >= 0) CreateAppScene();
            foreach (var l in AllLevels())
            {
                bool want = ids != null ? ids.Contains(l.id) : !File.Exists(ScenePathFor(l));
                if (want) CreateLevelScene(l);
            }
            UpdateBuildScenes();
        }

        static void CreateLevelScene(string path, int number, string universe = "stony")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var go = new GameObject("LOOMA_Level");
            var level = go.AddComponent<LoomaLevel>();
            level.universe = universe;
            level.levelNumber = number;
            int u = Mathf.Max(0, System.Array.IndexOf(LoomaLayout.UniverseOrder, universe));
            level.seed = universe == "stony" && number <= 3 ? (number == 1 ? 7 : number == 2 ? 23 : 41) : 7 + u * 100 + number * 17;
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

            // Portrait uniquement (décision d'Elie, 10/12/2026)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android : IL2CPP + ARM64 (exigé par Google Play, compatible avec tous les téléphones récents)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // iPhone
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            AssetDatabase.SaveAssets();
            Debug.Log("[LOOMA] Réglages mobiles appliqués (LOOMA, com.stonyai.looma, portrait, IL2CPP ARM64).");
        }

        [MenuItem("LOOMA/Réinitialiser la création automatique", priority = 40)]
        public static void ResetAuto() => SessionState.SetBool(AutoKey, false);
    }
}
