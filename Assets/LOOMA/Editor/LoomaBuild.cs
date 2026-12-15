using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Versions de test pour téléphone, avec l'écran « Test » (choix de n'importe quel niveau, fps, remise à zéro).
    /// Ligne de commande : -executeMethod Looma.EditorTools.LoomaBuild.WebGL (ou .Android) -loomaOut chemin -loomaVersion 0.1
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
            PlayerSettings.bundleVersion = version;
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
            string version = Arg("-loomaVersion", "0.1");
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
            CapWebTextures();
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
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
            try { Report(BuildPipeline.BuildPlayer(opts), "WebGL (iPhone / navigateur)"); }
            finally { PlayerSettings.meshDeformation = deformation; }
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
            string version = Arg("-loomaVersion", "0.1");
            string outPath = Arg("-loomaOut", Path.GetFullPath($"Builds/LOOMA_test_v{version}.apk"));
            Common(version);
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
