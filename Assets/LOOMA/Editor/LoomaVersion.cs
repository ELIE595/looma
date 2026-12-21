using UnityEditor;

namespace Looma.EditorTools
{
    /// <summary>
    /// Numéro de version unique de LOOMA (site web, Android, iPhone). Le changer ici, et seulement ici, avant chaque version.
    /// Les builds l'utilisent par défaut (-loomaVersion reste possible pour un essai) ; le joueur le voit dans Réglages.
    /// Le numéro interne Android / iPhone est calculé : 1.3.4 → 10304 (doit toujours monter pour les stores).
    /// </summary>
    public static class LoomaVersion
    {
        public const string Current = "1.3.4";

        public static int BuildCode(string version)
        {
            var p = version.Split('.');
            int Part(int i) => i < p.Length && int.TryParse(p[i], out int v) ? v : 0;
            return Part(0) * 10000 + Part(1) * 100 + Part(2);
        }

        /// <summary>Écrit la version dans les réglages du projet (toutes plateformes).</summary>
        public static void Apply(string version)
        {
            PlayerSettings.bundleVersion = version;
            int code = BuildCode(version);
            if (code > 0)
            {
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.iOS.buildNumber = code.ToString();
            }
        }

        [MenuItem("LOOMA/Appliquer le numéro de version", priority = 21)]
        public static void ApplyCurrent() => Apply(Current);
    }
}
