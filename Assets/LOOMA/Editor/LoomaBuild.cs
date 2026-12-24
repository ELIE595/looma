using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Looma;

namespace Looma.EditorTools
{
    /// <summary>
    /// Versions de test pour téléphone, avec l'écran « Test » (choix de n'importe quel niveau, fps, remise à zéro).
    /// Ligne de commande : -executeMethod Looma.EditorTools.LoomaBuild.WebGL (ou .Android) -loomaOut chemin [-loomaVersion X.Y.Z, sinon LoomaVersion.Current]
    /// </summary>
    public static class LoomaBuild
    {
        const string TestDefine = "LOOMA_TEST";

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }

        static void Common(string version)
        {
            LoomaVersion.Apply(version);
            PlayerSettings.companyName = "Stony AI";
            PlayerSettings.productName = "LOOMA";
            PlayerSettings.SplashScreen.show = false; // l'ouverture est celle de Stony AI (LoomaSplash)
        }

        static string[] Scenes() => EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();

        static void Report(BuildReport r, string what)
        {
            var s = r.summary;
            Debug.Log($"[LOOMA] Build {what} : {s.result}, {s.totalSize / (1024f * 1024f):F1} Mo, {s.totalErrors} erreur(s), {s.totalWarnings} avertissement(s), {s.totalTime.TotalMinutes:F1} min → {s.outputPath}");
            if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        [MenuItem("LOOMA/Version test/Construire pour iPhone (navigateur Safari, WebGL)", priority = 60)]
        public static void WebGL()
        {
            string version = Arg("-loomaVersion", LoomaVersion.Current);
            string outDir = Arg("-loomaOut", Path.GetFullPath("Builds/WebGL_test"));
            Common(version);
            // v0.8.3 : pas de compression Unity. GitHub Pages compresse lui-même à l'envoi (en-tête Content-Encoding), et
            // l'iPhone n'a plus à décompresser 35 Mo en JavaScript (cause des chargements très lents ou interrompus).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;             // 2e ouverture : le jeu est déjà dans le navigateur
            PlayerSettings.WebGL.template = "PROJECT:LOOMA";
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = true;       // nouveau nom à chaque version : jamais de mélange avec une ancienne copie en cache
            PlayerSettings.WebGL.showDiagnostics = false;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.Default;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 512;         // Safari iOS ferme les onglets trop gourmands
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SplashScreen.show = false;            // l'ouverture Stony AI Production suffit (2,7 Mo de moins)
            PlayerSettings.SplashScreen.showUnityLogo = false;   // v1.3.3 : le logo Unity (2,7 Mo) restait quand même dans le build
            CapWebTextures();
            SlimCharacterModels();
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            // 1.3.8 : le navigateur compile tout le .wasm avant de lancer le jeu (long sur iPhone), donc on le veut petit. Code optimisé
            // pour la taille, et WebAssembly 2023 (exceptions natives) : demande Safari 16.4 ou plus (iPhone 8 et suivants à jour).
            PlayerSettings.WebGL.wasm2023 = true;
#if UNITY_WEBGL
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSize;
#endif
            PlayerSettings.defaultWebScreenWidth = 1280; PlayerSettings.defaultWebScreenHeight = 720;
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC; // textures comprimées lisibles par l'iPhone
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { TestDefine },
            };
            // v1.3 : pas de déformation « GPU (Batched) » dans le navigateur (shaders de calcul absents en WebGL :
            // les personnages 3D animés s'affichaient en silhouette rose). Le réglage du projet est remis après le build.
            var deformation = PlayerSettings.meshDeformation;
            PlayerSettings.meshDeformation = MeshDeformation.CPU;
            // v1.3.3 : les personnages 3D (plus de la moitié du téléchargement) sortent du build ; ils sont publiés
            // à part dans <sortie>/characters/ et téléchargés en arrière-plan par le jeu (LoomaCharacterBundles).
            bool moved = HoldCharacterModels();
            // Les musiques (52 Mo) sont lues depuis le dossier music/ du site (LoomaMusic) : hors du téléchargement de départ.
            bool musicMoved = false;
            BuildReport report;
            try { musicMoved = HoldMusic(); report = BuildPipeline.BuildPlayer(opts); }
            finally { PlayerSettings.meshDeformation = deformation; if (musicMoved) RestoreMusic(); if (moved) RestoreCharacterModels(); }
            if (report.summary.result == BuildResult.Succeeded) BuildCharacterBundles(Path.Combine(outDir, LoomaCharacterBundles.Folder));
            Report(report, "WebGL (iPhone / navigateur)");
        }

        // ---------- Personnages 3D de la version navigateur ----------

        const string ModelsDir = "Assets/LOOMA/Resources/Characters/Models";
        const string HoldRoot = "Assets/LOOMA/WebHold";
        const string HoldDir = HoldRoot + "/CharacterModels";

        /// <summary>Met les modèles hors de Resources le temps du build (déplacement simple : mêmes GUID, pas de réimport).</summary>
        static bool HoldCharacterModels()
        {
            if (!AssetDatabase.IsValidFolder(ModelsDir)) return false;
            if (AssetDatabase.IsValidFolder(HoldDir)) throw new Exception("[LOOMA] " + HoldDir + " existe déjà (build précédent interrompu ?) : remettez son contenu dans " + ModelsDir + " avant de recommencer.");
            EnsureHoldRoot(HoldRoot);
            string err = AssetDatabase.MoveAsset(ModelsDir, HoldDir);
            if (!string.IsNullOrEmpty(err)) throw new Exception("[LOOMA] Impossible de mettre de côté les personnages 3D : " + err);
            Debug.Log("[LOOMA] Personnages 3D mis de côté pour le build web : " + HoldDir);
            return true;
        }

        const string MusicDir = "Assets/LOOMA/Resources/LoomaAudio/Music";
        const string MusicHoldRoot = "Assets/LOOMA/WebHoldMusic";
        const string MusicHoldDir = MusicHoldRoot + "/Music";

        /// <summary>Met les musiques hors de Resources le temps du build web (même principe que les personnages).</summary>
        static bool HoldMusic()
        {
            if (!AssetDatabase.IsValidFolder(MusicDir)) return false;
            if (AssetDatabase.IsValidFolder(MusicHoldDir)) throw new Exception("[LOOMA] " + MusicHoldDir + " existe déjà (build précédent interrompu ?) : remettez son contenu dans " + MusicDir + " avant de recommencer.");
            EnsureHoldRoot(MusicHoldRoot);
            string err = AssetDatabase.MoveAsset(MusicDir, MusicHoldDir);
            if (!string.IsNullOrEmpty(err)) throw new Exception("[LOOMA] Impossible de mettre de côté les musiques : " + err);
            Debug.Log("[LOOMA] Musiques mises de côté pour le build web (lues depuis music/ du site) : " + MusicHoldDir);
            return true;
        }

        /// <summary>
        /// Dossier d'attente connu de la base d'assets. Un dossier vide resté d'un build précédent pouvait exister sur le disque
        /// sans être importé : MoveAsset échouait alors (« Destination parent directory does not exist »).
        /// </summary>
        static void EnsureHoldRoot(string root)
        {
            Directory.CreateDirectory(root);
            AssetDatabase.ImportAsset(root, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!AssetDatabase.IsValidFolder(root)) throw new Exception("[LOOMA] Dossier d'attente impossible à créer : " + root);
        }

        static void RemoveHoldRoot(string root)
        {
            AssetDatabase.DeleteAsset(root);
            if (Directory.Exists(root) && !Directory.EnumerateFileSystemEntries(root).Any()) Directory.Delete(root);
            if (File.Exists(root + ".meta") && !Directory.Exists(root)) File.Delete(root + ".meta");
            AssetDatabase.Refresh();
        }

        static void RestoreMusic()
        {
            string err = AssetDatabase.MoveAsset(MusicHoldDir, MusicDir);
            if (!string.IsNullOrEmpty(err)) { Debug.LogError("[LOOMA] À FAIRE À LA MAIN : remettre " + MusicHoldDir + " dans " + MusicDir + " (" + err + ")"); return; }
            RemoveHoldRoot(MusicHoldRoot);
            Debug.Log("[LOOMA] Musiques remises dans Resources.");
        }

        static void RestoreCharacterModels()
        {
            string err = AssetDatabase.MoveAsset(HoldDir, ModelsDir);
            if (!string.IsNullOrEmpty(err)) { Debug.LogError("[LOOMA] À FAIRE À LA MAIN : remettre " + HoldDir + " dans " + ModelsDir + " (" + err + ")"); return; }
            RemoveHoldRoot(HoldRoot);
            Debug.Log("[LOOMA] Personnages 3D remis dans Resources.");
        }

        /// <summary>
        /// Un paquet par personnage (chr_01…) + un paquet commun (chr_shared : tout ce qui sert à plusieurs personnages,
        /// les shaders surtout, pour ne pas les répéter 23 fois). Paquets non compressés : GitHub Pages les compresse à l'envoi.
        /// </summary>
        static void BuildCharacterBundles(string dir)
        {
            var models = AssetDatabase.FindAssets("t:Model", new[] { ModelsDir })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith("CHR_"))
                .OrderBy(p => p).ToList();
            if (models.Count == 0) { Debug.LogWarning("[LOOMA] Aucun personnage 3D à publier."); return; }

            // Dépendances utilisées par au moins deux personnages → paquet commun.
            var uses = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var m in models)
                foreach (var d in AssetDatabase.GetDependencies(m, true))
                    if (d != m && !d.EndsWith(".cs")) uses[d] = uses.TryGetValue(d, out int n) ? n + 1 : 1;
            var shared = uses.Where(kv => kv.Value > 1).Select(kv => kv.Key).ToArray();

            var builds = new System.Collections.Generic.List<AssetBundleBuild>();
            if (shared.Length > 0) builds.Add(new AssetBundleBuild { assetBundleName = LoomaCharacterBundles.SharedBundle, assetNames = shared });
            foreach (var m in models)
                builds.Add(new AssetBundleBuild { assetBundleName = Path.GetFileNameWithoutExtension(m).Substring(0, 6).ToLowerInvariant(), assetNames = new[] { m } });

            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var manifest = BuildPipeline.BuildAssetBundles(dir, builds.ToArray(),
                BuildAssetBundleOptions.UncompressedAssetBundle | BuildAssetBundleOptions.StrictMode, BuildTarget.WebGL);
            if (manifest == null) { Debug.LogError("[LOOMA] Échec des paquets des personnages 3D (le jeu web montrera les portraits)."); if (Application.isBatchMode) EditorApplication.Exit(1); return; }

            // Fichiers inutiles sur le site (manifestes texte et paquet « characters » du dossier).
            foreach (var f in Directory.GetFiles(dir, "*.manifest")) File.Delete(f);
            string folderBundle = Path.Combine(dir, Path.GetFileName(dir));
            if (File.Exists(folderBundle)) File.Delete(folderBundle);

            File.WriteAllLines(Path.Combine(dir, LoomaCharacterBundles.IndexFile), models.Select(m => Path.GetFileNameWithoutExtension(m).Substring(0, 6)));
            long total = Directory.GetFiles(dir).Sum(f => new FileInfo(f).Length);
            Debug.Log($"[LOOMA] Personnages 3D web : {models.Count} paquets + commun ({shared.Length} éléments), {total / 1048576f:F1} Mo → {dir}");
        }

        /// <summary>
        /// Modèles des personnages plus légers (toutes plateformes) : pas de tangentes (aucun shader des personnages
        /// n'en a besoin) et maillage compressé (moyen). Ne touche qu'aux réglages d'import, jamais au fichier du modèle.
        /// </summary>
        [MenuItem("LOOMA/Personnages/Alléger les modèles 3D (téléchargement)", priority = 62)]
        public static void SlimCharacterModels()
        {
            if (!AssetDatabase.IsValidFolder(ModelsDir)) return;
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) continue;
                if (mi.importTangents == ModelImporterTangents.None && mi.meshCompression == ModelImporterMeshCompression.Medium) continue;
                mi.importTangents = ModelImporterTangents.None;
                mi.meshCompression = ModelImporterMeshCompression.Medium;
                mi.SaveAndReimport();
                changed++;
            }
            Debug.Log("[LOOMA] Personnages 3D allégés : " + changed);
        }

        /// <summary>
        /// Version navigateur seulement : plafonne les textures (réglage WebGL des .meta ; Android et iPhone natifs gardent la pleine taille).
        /// 512 px en général, 1024 px pour les portraits des personnages (affichés en grand et animés sur la fiche de mission
        /// et l'écran « Nouveau personnage » : à 256 px ils étaient flous) et pour le logo Stony AI de l'ouverture.
        /// </summary>
        static void CapWebTextures()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                int cap = path.Contains("/Branding/") || path.Contains("/Portraits/") ? 1024 : 512;
                var s = ti.GetPlatformTextureSettings("WebGL");
                int max = Mathf.Min(ti.maxTextureSize, cap);
                if (s.overridden && (path.Contains("/Portraits/") ? s.maxTextureSize == max : s.maxTextureSize <= max)) continue; // portraits : l'ancien plafond à 256 est relevé
                s.overridden = true;
                s.maxTextureSize = max;
                if (s.format == TextureImporterFormat.Automatic) s.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(s);
                ti.SaveAndReimport();
                changed++;
            }
            Debug.Log("[LOOMA] Textures plafonnées pour le navigateur : " + changed);
        }

        [MenuItem("LOOMA/Version test/Construire l'APK Android", priority = 61)]
        public static void Android()
        {
            string version = Arg("-loomaVersion", LoomaVersion.Current);
            string outPath = Arg("-loomaOut", Path.GetFullPath($"Builds/LOOMA_test_v{version}.apk"));
            Common(version);
            SlimCharacterModels();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            var opts = new BuildPlayerOptions
            {
                scenes = Scenes(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { TestDefine },
            };
            Report(BuildPipeline.BuildPlayer(opts), "Android (APK)");
        }
    }
}
