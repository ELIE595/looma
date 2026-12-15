using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Looma
{
    /// <summary>
    /// Musique de LOOMA : un seul lecteur qui survit aux changements de scène et passe d'un morceau à l'autre par
    /// fondu enchaîné doux. Thème principal (ouverture, menu, carte, crédits), un thème par univers (niveaux), et des
    /// jingles courts qui baissent la musique le temps de jouer.
    /// Fichiers : Resources/LoomaAudio/Music/&lt;emplacement&gt;. Un fichier du même nom déposé par l'espace admin dans
    /// persistentDataPath/LoomaContent/audio/ (mp3, ogg ou wav) le remplace. Fichier absent = silence, sans erreur.
    /// </summary>
    public class LoomaMusic : MonoBehaviour
    {
        public const string MainTheme = "music_main_theme";
        /// <summary>Musique de l'accueil (menu et carte) : « Le chemin de la repentance » (Esaï Smiss feat. Elie Stone).
        /// Absente = repli sur le thème principal.</summary>
        public const string HomeTheme = "music_chemin_de_la_repentance";
        /// <summary>Choix d'Elie (15/12/2026) : « Le chemin de la repentance » est la seule musique du jeu (ouverture, accueil,
        /// tous les niveaux). Toute demande de musique (music_…) joue ce morceau, qui continue sans coupure d'une scène à l'autre.
        /// Les jingles ne changent pas. Mettre à false pour revenir aux thèmes par univers.</summary>
        public static bool SingleSong = true;
        public static readonly string[] UniverseThemes =
        {
            "music_stony", "music_dimerss", "music_wild_jungle", "music_coral_kingdom", "music_frozen_highlands",
            "music_mangrove_world", "music_amberfen", "music_moonlit_lake", "music_deep_blue",
            "music_forgotten_waters", "music_skyfall_springs",
        };
        public static readonly string[] Jingles = { "jingle_discovery", "jingle_level_complete", "jingle_universe_complete", "jingle_character_found", "jingle_medal" };

        /// <summary>Morceaux provisoires (à remplacer) : repérés ici et dans le manifeste ; l'espace admin pourra les remplacer.</summary>
        public static readonly string[] Provisional =
        {
            "music_frozen_highlands", "music_mangrove_world", "music_amberfen", "music_deep_blue", "music_skyfall_springs",
            "music_extra_provisoire_1", "music_extra_provisoire_2",
            "jingle_discovery", "jingle_level_complete", "jingle_universe_complete", "jingle_character_found", "jingle_medal",
        };

        public static bool HasOverride(string id) => FindOverride(id, out _) != null;

        public static System.Collections.Generic.IEnumerable<string> AllSlots
        {
            get
            {
                yield return MainTheme;
                yield return HomeTheme;
                foreach (var t in UniverseThemes) yield return t;
                foreach (var j in Jingles) yield return j;
                yield return "music_extra_provisoire_1";
                yield return "music_extra_provisoire_2";
            }
        }

        public const string VolumeKey = "looma_music_volume";
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.6f);
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); if (_instance != null) _instance.ApplyVolume(); }
        }

        public static string AudioOverrideFolder => Path.Combine(Application.persistentDataPath, "LoomaContent", "audio");

        static LoomaMusic _instance;
        public static LoomaMusic Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("LOOMA_Music");
                    if (Application.isPlaying) DontDestroyOnLoad(go);
                    _instance = go.AddComponent<LoomaMusic>();
                    _instance.Setup();
                }
                return _instance;
            }
        }

        AudioSource _a, _b, _jingle;
        string _currentId;
        float _duck = 1f, _duckTarget = 1f;
        Coroutine _fade;

        void Setup()
        {
            _a = MakeSource(); _b = MakeSource();
            _jingle = gameObject.AddComponent<AudioSource>();
            _jingle.playOnAwake = false;
        }

        AudioSource MakeSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.volume = 0f;
            s.priority = 0;
            return s;
        }

        /// <summary>Thème de l'univers (ex. « stony » → music_stony).</summary>
        public static void PlayUniverse(string universe) => Play("music_" + (string.IsNullOrEmpty(universe) ? "stony" : universe));
        public static void PlayMainTheme() => Play(MainTheme);
        /// <summary>Accueil (menu, carte du monde).</summary>
        public static void PlayHome() => Play(HomeTheme);

        /// <summary>Musique d'un niveau : son morceau propre (champ « music » du JSON) s'il en a un, sinon le thème de l'univers.</summary>
        public static void PlayLevel(LoomaLayout layout)
        {
            if (layout == null) { PlayUniverse(null); return; }
            if (!string.IsNullOrEmpty(layout.music)) Play(layout.music);
            else PlayUniverse(layout.universe);
        }

        /// <summary>Après une mise à jour de l'espace admin : recharge le morceau en cours (sans effet s'il n'a pas changé de fichier).</summary>
        public static void ReloadCurrent()
        {
            if (!Application.isPlaying || _instance == null || string.IsNullOrEmpty(_instance._currentId)) return;
            if (!HasOverride(_instance._currentId) && LoomaContentSync.WebAudioUrl(_instance._currentId, out _) == null) return;
            string id = _instance._currentId;
            _instance._currentId = null; // force le rechargement
            Play(id, 1.5f);
        }

        /// <summary>Passe au morceau demandé par fondu enchaîné (rien si c'est déjà lui).</summary>
        public static void Play(string id, float fadeSeconds = 2.5f)
        {
            if (!Application.isPlaying) return; // captures et outils de l'éditeur : pas de musique
            if (SingleSong && id != null && id.StartsWith("music_")) id = HomeTheme;
            Instance.StartCoroutine(Instance.PlayRoutine(id, fadeSeconds));
        }

        public static void PlayJingle(string id)
        {
            if (!Application.isPlaying) return;
            var inst = Instance;
            inst.StartCoroutine(inst.JingleRoutine(id));
        }

        IEnumerator PlayRoutine(string id, float fade)
        {
            if (id == _currentId) yield break;
            _currentId = id;
            AudioClip clip = null;
            yield return LoadClip(id, c => clip = c);
            // Morceau absent (ex. version web allégée) : on garde le thème principal plutôt que le silence.
            if (clip == null && id != MainTheme) yield return LoadClip(MainTheme, c => clip = c);
            if (_currentId != id) yield break; // un autre morceau a été demandé entre-temps
            if (clip == null && SingleSong) { _currentId = null; yield break; } // échec de chargement : on réessaiera (Update)
            if (clip != null && _a.clip == clip && _a.isPlaying) yield break; // déjà en cours (repli sur le même thème)
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(Crossfade(clip, fade));
        }

        IEnumerator Crossfade(AudioClip clip, float fade)
        {
            // _a joue l'ancien morceau, _b reçoit le nouveau, puis on échange les rôles
            var from = _a; var to = _b;
            to.clip = clip;
            to.volume = 0f;
            if (clip != null) to.Play();
            float startFrom = from.volume;
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
            {
                float k = t / fade;
                from.volume = startFrom * (1f - k);
                to.volume = Target * k;
                yield return null;
            }
            from.Stop();
            from.clip = null;
            to.volume = Target;
            _a = to; _b = from;
            _fade = null;
        }

        IEnumerator JingleRoutine(string id)
        {
            AudioClip clip = null;
            yield return LoadClip(id, c => clip = c);
            if (clip == null) yield break;
            _duckTarget = 0.25f;
            _jingle.volume = Mathf.Clamp01(Volume * 1.4f);
            _jingle.PlayOneShot(clip);
            yield return new WaitForSecondsRealtime(clip.length);
            _duckTarget = 1f;
        }

        float Target => Volume * _duck;

        void ApplyVolume()
        {
            if (_fade == null && _a != null) _a.volume = Target;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Navigateur : le son n'est autorisé qu'après un premier toucher ; on relance alors la musique si elle s'est arrêtée.
        void OnGUI()
        {
            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.TouchDown) && _fade == null && _a != null && _a.clip != null && !_a.isPlaying)
            { _a.volume = Target; _a.Play(); }
        }
#endif

        float _retryAt;

        void Update()
        {
            // Musique continue partout : si le morceau n'a pas pu être chargé (réseau) ou s'est arrêté, on le relance.
            if (SingleSong && _fade == null && Time.unscaledTime > _retryAt)
            {
                _retryAt = Time.unscaledTime + 3f;
                if (string.IsNullOrEmpty(_currentId)) Play(HomeTheme, 1.5f);
                else if (_a != null && _a.clip != null && !_a.isPlaying) { _a.volume = Target; _a.Play(); }
            }
            if (Mathf.Approximately(_duck, _duckTarget)) return;
            _duck = Mathf.MoveTowards(_duck, _duckTarget, Time.unscaledDeltaTime * 2f);
            ApplyVolume();
        }

        /// <summary>Charge un morceau : d'abord une mise à jour de l'espace admin, sinon celui livré avec le jeu.</summary>
        static IEnumerator LoadClip(string id, System.Action<AudioClip> done)
        {
            string over = FindOverride(id, out AudioType type);
            string url = over != null ? "file://" + over : LoomaContentSync.WebAudioUrl(id, out type);
            if (url != null)
            {
                using (var req = UnityWebRequestMultimedia.GetAudioClip(url, type))
                {
                    ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) { done(DownloadHandlerAudioClip.GetContent(req)); yield break; }
                    Debug.LogWarning("[LOOMA] Musique mise à jour illisible, retour au fichier du jeu : " + id);
                }
            }
            var rr = Resources.LoadAsync<AudioClip>("LoomaAudio/Music/" + id);
            yield return rr;
            var clip = rr.asset as AudioClip;
            if (clip == null)
            {
                rr = Resources.LoadAsync<AudioClip>("LoomaAudio/" + id); // ancien emplacement
                yield return rr;
                clip = rr.asset as AudioClip;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            // Version navigateur : les musiques ne sont pas dans le téléchargement de départ (chargement plus rapide) ;
            // elles sont publiées à côté du jeu (dossier music/ du site) et lues seulement quand on en a besoin.
            if (clip == null)
            {
                string page = Application.absoluteURL ?? "";
                int q = page.IndexOfAny(new[] { '?', '#' });
                if (q >= 0) page = page.Substring(0, q);
                string webUrl = page.Substring(0, page.LastIndexOf('/') + 1) + "music/" + id + ".mp3";
                using (var req = UnityWebRequestMultimedia.GetAudioClip(webUrl, AudioType.MPEG))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) clip = DownloadHandlerAudioClip.GetContent(req);
                }
            }
#endif
            done(clip); // null = pas encore fourni : silence
        }

        static string FindOverride(string id, out AudioType type)
        {
            type = AudioType.UNKNOWN;
            try
            {
                foreach (var (ext, t) in new[] { (".ogg", AudioType.OGGVORBIS), (".mp3", AudioType.MPEG), (".wav", AudioType.WAV) })
                {
                    string p = Path.Combine(AudioOverrideFolder, id + ext);
                    if (File.Exists(p)) { type = t; return p; }
                }
            }
            catch { /* dossier inaccessible : on garde le fichier du jeu */ }
            return null;
        }
    }
}
