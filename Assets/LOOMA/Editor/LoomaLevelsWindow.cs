using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>Fenêtre « LOOMA > Niveaux… » : liste de tous les niveaux, pour les ouvrir ou créer leur scène.</summary>
    public class LoomaLevelsWindow : EditorWindow
    {
        Vector2 _scroll;

        [MenuItem("LOOMA/Réinitialiser la progression (sauvegarde du joueur)", priority = 1)]
        static void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog("LOOMA", "Effacer la progression sauvegardée (niveaux réussis, étoiles, découvertes, Éclats) sur ce PC ?", "Effacer", "Annuler")) return;
            Looma.LoomaProgress.ResetAll();
            Debug.Log("[LOOMA] Progression réinitialisée.");
        }

        [MenuItem("LOOMA/Niveaux… (ouvrir ou créer un niveau)", priority = 0)]
        public static void Open() => GetWindow<LoomaLevelsWindow>("LOOMA — Niveaux");

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Ouvrir : charge la scène du niveau (puis Play ▶). Créer : fabrique la scène à partir de son fichier de données.", MessageType.Info);
            if (EditorApplication.isPlaying) EditorGUILayout.HelpBox("Arrêtez le mode Play avant d'ouvrir un autre niveau.", MessageType.Warning);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            string universe = null;
            foreach (var l in LoomaSetup.AllLevels())
            {
                if (l.universe != universe)
                {
                    universe = l.universe;
                    EditorGUILayout.Space(6);
                    EditorGUILayout.LabelField(l.universeName != null && !string.IsNullOrEmpty(l.universeName.fr) ? l.universeName.fr : l.universe, EditorStyles.boldLabel);
                }
                string path = LoomaSetup.ScenePathFor(l);
                bool exists = File.Exists(path);
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(l.title != null && !string.IsNullOrEmpty(l.title.fr) ? l.title.fr : l.id);
                    GUI.enabled = !EditorApplication.isPlaying;
                    if (exists && GUILayout.Button("Ouvrir", GUILayout.Width(80)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    if (GUILayout.Button(exists ? "Recréer" : "Créer", GUILayout.Width(80)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        LoomaSetup.CreateLevelScene(l);
                    GUI.enabled = true;
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
