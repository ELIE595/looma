using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Chaîne d'import des personnages 3D (voir docs/PERSONNAGES_3D.md).
    ///
    ///  Assets/LOOMA/Art/Characters/Source/CHR_11_Stony.fbx   modèle riggé (Mixamo ou artiste), un par personnage
    ///  Assets/LOOMA/Art/Characters/Animations/Idle.fbx       animations Mixamo « Without Skin » : Idle, Wave, Cheer…
    ///
    /// Menu LOOMA ▸ Personnages ▸ Préparer les modèles 3D : règle l'import (rig Humanoid, boucle de l'Idle),
    /// crée un contrôleur d'animation commun (Idle ▸ Wave/Cheer ▸ Idle) et un prefab par personnage dans
    /// Resources/Characters/Models/CHR_xx.prefab. Le jeu les affiche ensuite tout seul (LoomaCharacterView).
    /// Ne remplace jamais un prefab existant marqué approuvé (étiquette « approved »).
    /// </summary>
    public class LoomaCharacterImport : AssetPostprocessor
    {
        const string SourceDir = "Assets/LOOMA/Art/Characters/Source";
        const string AnimDir = "Assets/LOOMA/Art/Characters/Animations";
        const string OutDir = "Assets/LOOMA/Resources/Characters/Models";
        const string ControllerPath = "Assets/LOOMA/Art/Characters/LOOMA_Character.controller";
        static readonly string[] OneShots = { "Wave", "Cheer", "Jump" };

        void OnPreprocessModel()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/LOOMA/Art/Characters/")) return;
            var mi = (ModelImporter)assetImporter;
            bool isAnim = assetPath.Replace('\\', '/').StartsWith(AnimDir);
            // Rig Humanoid pour les animations et les modèles riggés (Mixamo : nom contenant « rig »).
            // Un modèle sans squelette (sortie directe de l'IA) reste statique : le jeu le fait respirer.
            bool rigged = isAnim || Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().Contains("rig");
            mi.animationType = rigged ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
            if (rigged) mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.importAnimation = isAnim;
            if (isAnim)
            {
                // L'Idle boucle ; les gestes (Wave, Cheer…) se jouent une fois.
                bool loop = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().Contains("idle");
                var clips = mi.defaultClipAnimations;
                foreach (var c in clips) { c.loopTime = loop; c.lockRootPositionXZ = true; c.lockRootHeightY = true; c.keepOriginalPositionY = true; c.lockRootRotation = true; }
                mi.clipAnimations = clips;
            }
        }

        [MenuItem("LOOMA/Personnages/Préparer les modèles 3D")]
        public static void Build()
        {
            Directory.CreateDirectory(SourceDir); Directory.CreateDirectory(AnimDir); Directory.CreateDirectory(OutDir);
            AssetDatabase.Refresh();
            var controller = BuildController();
            int made = 0, kept = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { SourceDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                if (!file.StartsWith("CHR_") || file.Length < 6) continue;
                string code = file.Substring(0, 6); // CHR_11
                string outPath = OutDir + "/" + code + ".prefab";
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(outPath);
                if (existing != null && AssetDatabase.GetLabels(existing).Contains("approved")) { kept++; continue; }

                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                if (controller != null && avatar != null)
                {
                    var anim = go.GetComponentInChildren<Animator>() ?? go.AddComponent<Animator>();
                    anim.runtimeAnimatorController = controller;
                    anim.applyRootMotion = false;
                    if (anim.avatar == null) anim.avatar = avatar;
                }
                PrefabUtility.SaveAsPrefabAsset(go, outPath);
                Object.DestroyImmediate(go);
                made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[LOOMA] Personnages 3D : {made} prefab(s) prêts dans {OutDir}" + (kept > 0 ? $", {kept} approuvé(s) laissé(s) tel(s) quel(s)" : "") + (controller == null ? " (aucune animation trouvée : respiration seule)" : ""));
        }

        static AnimatorController BuildController()
        {
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { AnimDir })
                .SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__")).Select(c => (file: Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)), clip: c)))
                .ToList();
            var idle = clips.FirstOrDefault(c => c.file.ToLowerInvariant().Contains("idle")).clip;
            if (idle == null) return null;

            AssetDatabase.DeleteAsset(ControllerPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ac.layers[0].stateMachine;
            var idleState = sm.AddState("Idle"); idleState.motion = idle; sm.defaultState = idleState;
            foreach (var name in OneShots)
            {
                var clip = clips.FirstOrDefault(c => c.file.ToLowerInvariant().Contains(name.ToLowerInvariant())).clip;
                if (clip == null) continue;
                var st = sm.AddState(name); st.motion = clip;
                var back = st.AddTransition(idleState); back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.2f;
            }
            return ac;
        }
    }
}
