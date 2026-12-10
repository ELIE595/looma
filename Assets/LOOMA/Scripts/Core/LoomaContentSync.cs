using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;

namespace Looma
{
    /// <summary>
    /// Mises à jour en direct (espace admin → jeu, sans republier sur les stores).
    /// Au lancement, lit {serveur}/content/manifest.json, télécharge les fichiers qui ont changé dans
    /// persistentDataPath/LoomaContent (niveaux et musiques, déjà lus par LoomaLayout et LoomaMusic) et retire ceux
    /// que l'admin a remis à la version de l'application. Sans adresse de serveur, ne fait rien.
    /// Hors ligne ou serveur absent : le jeu continue avec ce qu'il a déjà, sans erreur visible.
    /// Le contenu est publié par l'espace admin dans le dossier /content/ du site GitHub Pages du jeu (branche webgl-test).
    /// Navigateur : on lit le contenu sur le même site que la page du jeu ; les musiques sont lues directement par leur adresse
    /// (pas de fichier sur disque dans un navigateur), les niveaux sont gardés dans le stockage du navigateur.
    /// </summary>
    public class LoomaContentSync : MonoBehaviour
    {
        /// <summary>Site où l'espace admin publie le contenu (dossier /content/). Vide = désactivé.</summary>
        public const string DefaultServer = "https://elie595.github.io/looma";
        public const string ServerKey = "looma_content_server";
        const string VersionKey = "looma_content_version";

        public static string Root => Path.Combine(Application.persistentDataPath, "LoomaContent");
        public static int LocalVersion => PlayerPrefs.GetInt(VersionKey, 0);
        public static string LastStatus { get; private set; } = "";
        static bool _started;

#if UNITY_WEBGL && !UNITY_EDITOR
        static readonly bool Web = true;
#else
        static readonly bool Web = false;
#endif
        static readonly Dictionary<string, string> _webAudio = new Dictionary<string, string>();

        /// <summary>Navigateur : adresse d'une musique publiée par l'espace admin (null si aucune).</summary>
        public static string WebAudioUrl(string id, out AudioType type)
        {
            type = AudioType.UNKNOWN;
            if (!_webAudio.TryGetValue(id, out var url)) return null;
            string p = url.Split('?')[0].ToLowerInvariant();
            type = p.EndsWith(".ogg") ? AudioType.OGGVORBIS : p.EndsWith(".wav") ? AudioType.WAV : AudioType.MPEG;
            return url;
        }

        public static string Server
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                // Navigateur : le contenu est à côté de la page du jeu (même site, donc aussi en test local).
                string page = Application.absoluteURL;
                if (!string.IsNullOrEmpty(page))
                {
                    int q = page.IndexOfAny(new[] { '?', '#' });
                    if (q >= 0) page = page.Substring(0, q);
                    int slash = page.LastIndexOf('/');
                    if (slash > 8) return page.Substring(0, slash);
                }
#endif
                string s = PlayerPrefs.GetString(ServerKey, DefaultServer);
                return string.IsNullOrWhiteSpace(s) ? null : s.Trim().TrimEnd('/');
            }
        }

        /// <summary>Lance la synchronisation une seule fois par session de jeu.</summary>
        public static void StartOnce()
        {
            if (_started || Server == null) return;
            _started = true;
            var go = new GameObject("LoomaContentSync");
            DontDestroyOnLoad(go);
            go.AddComponent<LoomaContentSync>();
        }

        [Serializable] class Entry { public string path; public string sha256; public int size; public int version; }
        [Serializable] class Manifest { public int version; public string updated; public Entry[] files; public string[] removed; }

        IEnumerator Start()
        {
            yield return Sync(Finish);
        }

        /// <summary>Synchronisation complète ; appelle done avec un résumé. Utilisable hors MonoBehaviour (tests).</summary>
        public static IEnumerator Sync(Action<string> done)
        {
            string server = Server;
            void Finish(string st) => done?.Invoke(st);
            if (server == null) { Finish("désactivé (aucun serveur)"); yield break; }
            Manifest m;
            // ?t= : évite une copie en cache (GitHub Pages garde les fichiers jusqu'à 10 minutes).
            using (var req = UnityWebRequest.Get(server + "/content/manifest.json?t=" + DateTime.UtcNow.Ticks))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { Finish("hors ligne : " + req.error); yield break; }
                try { m = JsonUtility.FromJson<Manifest>(req.downloadHandler.text); }
                catch (Exception e) { Finish("manifeste illisible : " + e.Message); yield break; }
            }
            if (m == null) { Finish("manifeste vide"); yield break; }
            // Navigateur : on repasse toujours la liste (les musiques s'y lisent par leur adresse, rien n'est gardé d'une visite à l'autre).
            if (!Web && m.version == LocalVersion) { Finish("à jour (version " + m.version + ")"); yield break; }

            int got = 0, failed = 0;
            _webAudio.Clear();
            foreach (var e in m.files ?? new Entry[0])
            {
                string local;
                if (!SafeLocal(e.path, out local)) { failed++; continue; }
                string fileUrl = server + "/content/" + e.path + "?v=" + (e.sha256 ?? "").Substring(0, Math.Min(12, (e.sha256 ?? "").Length));
                if (Web && e.path.StartsWith("audio/"))
                {
                    _webAudio[Path.GetFileNameWithoutExtension(e.path)] = fileUrl;
                    got++;
                    continue;
                }
                if (File.Exists(local) && Hash(local) == e.sha256) continue;
                using (var req = UnityWebRequest.Get(fileUrl))
                {
                    req.timeout = 60;
                    yield return req.SendWebRequest();
                    if (req.result != UnityWebRequest.Result.Success) { failed++; continue; }
                    byte[] data = req.downloadHandler.data;
                    if (Hash(data) != e.sha256) { failed++; continue; }  // fichier abîmé en route : on garde l'ancien
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(local));
                        string tmp = local + ".part";
                        File.WriteAllBytes(tmp, data);
                        if (File.Exists(local)) File.Delete(local);
                        File.Move(tmp, local);
                        got++;
                    }
                    catch (Exception ex) { failed++; Debug.LogWarning("[LOOMA] Contenu non enregistré : " + ex.Message); }
                }
            }
            foreach (var r in m.removed ?? new string[0])
            {
                if (SafeLocal(r, out var local) && File.Exists(local))
                    try { File.Delete(local); got++; } catch { failed++; }
            }
            // Version notée seulement si tout est arrivé : sinon on réessaie au prochain lancement.
            if (failed == 0) PlayerPrefs.SetInt(VersionKey, m.version);
            if (got > 0) LoomaMusic.ReloadCurrent(); // une musique remplacée s'entend tout de suite
            Finish($"version {m.version} : {got} fichier(s) mis à jour, {failed} échec(s)");
        }

        void Finish(string status)
        {
            LastStatus = status;
            Debug.Log("[LOOMA] Contenu en direct : " + status);
            Destroy(gameObject);
        }

        /// <summary>N'accepte que levels/xxx.json et audio/xxx.(mp3|ogg|wav) : un manifeste ne peut pas écrire ailleurs.</summary>
        static bool SafeLocal(string rel, out string local)
        {
            local = null;
            if (string.IsNullOrEmpty(rel) || rel.Contains("..") || rel.Contains("\\")) return false;
            var parts = rel.Split('/');
            if (parts.Length != 2) return false;
            string ext = Path.GetExtension(parts[1]).ToLowerInvariant();
            bool ok = (parts[0] == "levels" && ext == ".json") || (parts[0] == "audio" && (ext == ".mp3" || ext == ".ogg" || ext == ".wav"));
            foreach (char c in parts[1]) if (!(char.IsLetterOrDigit(c) || c == '_' || c == '.')) ok = false;
            if (ok) local = Path.Combine(Root, parts[0], parts[1]);
            return ok;
        }

        static string Hash(string path) { try { return Hash(File.ReadAllBytes(path)); } catch { return ""; } }

        static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(data);
                var sb = new System.Text.StringBuilder(64);
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
