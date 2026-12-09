using UnityEditor;
using UnityEngine;

namespace Looma.EditorTools
{
    /// <summary>
    /// Réglages d'import des musiques LOOMA (Resources/LoomaAudio/Music) pour mobile :
    /// lecture en continu depuis le disque (Streaming), Vorbis qualité 70 %, pas de préchargement.
    /// Les jingles courts restent en mémoire (Compressed In Memory) pour partir sans délai.
    /// </summary>
    public class LoomaAudioImport : AssetPostprocessor
    {
        const string MusicFolder = "/LoomaAudio/Music/";

        public override uint GetVersion() => 2;

        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains(MusicFolder)) return;
            Apply((AudioImporter)assetImporter, System.IO.Path.GetFileNameWithoutExtension(assetPath));
        }

        static void Apply(AudioImporter imp, string name)
        {
            bool jingle = name.StartsWith("jingle_");
            var s = imp.defaultSampleSettings;
            s.loadType = jingle ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.preloadAudioData = jingle;
            imp.defaultSampleSettings = s;
            imp.loadInBackground = !jingle;
            imp.forceToMono = false;
        }

        [MenuItem("LOOMA/Audio/Réappliquer les réglages des musiques", priority = 70)]
        public static void ReapplyAll()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/LOOMA/Resources/LoomaAudio/Music" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                Apply(imp, System.IO.Path.GetFileNameWithoutExtension(path));
                imp.SaveAndReimport();
                n++;
            }
            Debug.Log($"[LOOMA] Réglages audio appliqués à {n} musique(s).");
        }

        /// <summary>Ligne de commande : applique les réglages puis vérifie que chaque musique se charge.</summary>
        public static void BatchCheck()
        {
            ReapplyAll();
            foreach (var id in LoomaMusic.AllSlots)
            {
                var clip = Resources.Load<AudioClip>("LoomaAudio/Music/" + id);
                if (clip == null) { Debug.Log($"[LOOMA] Musique {id} : pas encore fournie (silence)."); continue; }
                var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
                var s = imp.defaultSampleSettings;
                Debug.Log($"[LOOMA] Musique {id} : {clip.length:0.0} s, {clip.frequency} Hz, {clip.channels} canaux, {s.loadType}, Vorbis {s.quality:P0}, préchargement {s.preloadAudioData}.");
            }
        }
    }
}
