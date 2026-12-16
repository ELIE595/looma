using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace Looma
{
    /// <summary>
    /// Version navigateur (v1.3.3) : les 23 personnages 3D ne sont plus dans le téléchargement de départ
    /// (ils pesaient plus de la moitié du fichier de données). Ils sont publiés à côté du jeu, dans le dossier
    /// <c>characters/</c> du site (un paquet par personnage + un paquet commun), et téléchargés en arrière-plan
    /// une fois le jeu lancé. Tant qu'un modèle n'est pas arrivé, l'écran montre le portrait animé ; la 3D le
    /// remplace toute seule dès qu'elle est prête. Un personnage demandé à l'écran passe en tête de la file.
    /// Ailleurs (éditeur, Android, iPhone natif) : rien ne change, les modèles restent dans Resources.
    /// </summary>
    public class LoomaCharacterBundles : MonoBehaviour
    {
        public const string Folder = "characters";      // dossier du site, à côté de index.html
        public const string SharedBundle = "chr_shared"; // shaders et éléments communs à plusieurs personnages
        public const string IndexFile = "index.txt";     // un code par ligne (CHR_01…), écrit au build

        const float PrefetchDelay = 4f; // laisse d'abord démarrer l'accueil et la musique

        static LoomaCharacterBundles _runner;
        static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, AnimationClip[]> ClipsByCode = new Dictionary<string, AnimationClip[]>();
        static readonly HashSet<string> Failed = new HashSet<string>();
        static readonly List<string> Queue = new List<string>();
        static string _loading;
        static bool _sharedReady, _sharedFailed; // _sharedFailed : on ne réessaie pas

#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool Enabled => true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => Runner();
#else
        public static bool Enabled => false;
#endif

        static LoomaCharacterBundles Runner()
        {
            if (_runner == null)
            {
                var go = new GameObject("LoomaCharacterBundles");
                go.hideFlags = HideFlags.HideInHierarchy;
                DontDestroyOnLoad(go);
                _runner = go.AddComponent<LoomaCharacterBundles>();
            }
            return _runner;
        }

        /// <summary>Modèle téléchargé, ou null (le téléchargement est alors demandé en priorité).</summary>
        public static GameObject Get(string code)
        {
            if (!Enabled || string.IsNullOrEmpty(code)) return null;
            if (Models.TryGetValue(code, out var go)) return go;
            if (!Failed.Contains(code) && _loading != code)
            {
                Queue.Remove(code);
                Queue.Insert(0, code);
                Runner();
            }
            return null;
        }

        /// <summary>Animations rangées dans le modèle téléchargé (Idle, Wave, Cheer), ou null.</summary>
        public static AnimationClip[] Clips(string code) => ClipsByCode.TryGetValue(code, out var c) ? c : null;

        static string BaseUrl
        {
            get
            {
                string page = Application.absoluteURL ?? "";
                int q = page.IndexOfAny(new[] { '?', '#' });
                if (q >= 0) page = page.Substring(0, q);
                return page.Substring(0, page.LastIndexOf('/') + 1) + Folder + "/";
            }
        }

        // Le nom des paquets ne change pas d'une version à l'autre : la version du jeu dans l'adresse évite
        // de mélanger un ancien paquet resté en cache avec un nouveau jeu.
        static string Url(string file) => BaseUrl + file + "?v=" + UnityWebRequest.EscapeURL(Application.version);

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(PrefetchDelay);

            // Liste des personnages publiés : ils seront tous préparés à la suite, sans gêner le jeu.
            using (var req = UnityWebRequest.Get(Url(IndexFile)))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    foreach (var line in req.downloadHandler.text.Split('\n'))
                    {
                        string code = line.Trim();
                        if (code.Length > 0 && !Queue.Contains(code) && !Models.ContainsKey(code)) Queue.Add(code);
                    }
                }
                else Debug.LogWarning("[LOOMA] Personnages 3D web : liste introuvable (" + req.error + ") ; portraits seulement.");
            }

            while (true)
            {
                if (Queue.Count == 0) { yield return null; continue; }
                string code = Queue[0];
                Queue.RemoveAt(0);
                if (Models.ContainsKey(code) || Failed.Contains(code)) continue;

                if (!_sharedReady && !_sharedFailed) yield return LoadShared();

                _loading = code;
                yield return LoadOne(code);
                _loading = null;
            }
        }

        static IEnumerator LoadShared()
        {
            using (var req = UnityWebRequestAssetBundle.GetAssetBundle(Url(SharedBundle)))
            {
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success && DownloadHandlerAssetBundle.GetContent(req) != null)
                    _sharedReady = true; // reste chargé : les paquets des personnages s'y réfèrent
                else
                {
                    _sharedFailed = true;
                    // Pas bloquant : les matériaux des personnages sont de toute façon refaits avec LOOMA/CharacterLit sur le web.
                    Debug.LogWarning("[LOOMA] Personnages 3D web : paquet commun illisible (" + req.error + ").");
                }
            }
        }

        static IEnumerator LoadOne(string code)
        {
            float t0 = Time.realtimeSinceStartup;
            using (var req = UnityWebRequestAssetBundle.GetAssetBundle(Url(code.ToLowerInvariant())))
            {
                yield return req.SendWebRequest();
                var bundle = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAssetBundle.GetContent(req) : null;
                if (bundle == null)
                {
                    Failed.Add(code);
                    Debug.LogWarning($"[LOOMA] Personnage 3D web {code} : téléchargement impossible ({req.error}) ; portrait affiché.");
                    yield break;
                }

                GameObject model = null;
                foreach (var name in bundle.GetAllAssetNames())
                {
                    if (!name.EndsWith(".fbx") && !name.EndsWith(".prefab")) continue;
                    var load = bundle.LoadAssetAsync<GameObject>(name);
                    yield return load;
                    model = load.asset as GameObject;
                    if (model != null) break;
                }
                var clips = bundle.LoadAllAssetsAsync<AnimationClip>();
                yield return clips;
                var list = new List<AnimationClip>();
                foreach (var o in clips.allAssets) if (o is AnimationClip ac) list.Add(ac);

                if (model == null) { Failed.Add(code); Debug.LogWarning("[LOOMA] Personnage 3D web " + code + " : paquet sans modèle."); yield break; }
                ClipsByCode[code] = list.ToArray();
                Models[code] = model; // le paquet reste ouvert : le modèle et ses textures en dépendent
                Debug.Log($"[LOOMA] Personnage 3D web {code} prêt ({req.downloadedBytes / 1024f / 1024f:0.0} Mo, {Time.realtimeSinceStartup - t0:0.0} s).");
            }
        }
    }
}
