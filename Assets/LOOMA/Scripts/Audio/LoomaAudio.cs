using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Intégration audio uniquement : la musique et les sons sont fournis par l'équipe.
    /// Déposez les fichiers dans Assets/LOOMA/Resources/LoomaAudio/ avec ces noms (sans extension) :
    ///   ambience_stony, water_tap, water_wave, water_current, discovery, frog_croak, splash, complete
    /// Tant qu'un fichier manque, le jeu reste simplement silencieux pour ce son.
    /// La musique (thème principal, thèmes d'univers, jingles) est jouée par LoomaMusic.
    /// </summary>
    public class LoomaAudio : MonoBehaviour
    {
        public static LoomaAudio Instance { get; private set; }

        public float sfxVolume = 0.8f;

        /// <summary>Volume des sons (réglages du menu), enregistré sur l'appareil.</summary>
        public const string SfxVolumeKey = "looma_sfx_volume";
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
            set { PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value)); if (Instance != null) Instance.sfxVolume = Mathf.Clamp01(value); }
        }
        public float ambienceVolume = 0.6f;
        public float musicVolume = 0.45f;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource _oneShot, _ambience, _current;
        float _currentTarget;

        public void Init()
        {
            sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume); // réglage « Sons » du menu
            Instance = this;
            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.playOnAwake = false;

            _ambience = MakeLoop("ambience_stony", ambienceVolume);
            // musique : morceau du niveau (ou thème de son univers), en fondu enchaîné (lecteur commun à toutes les scènes)
            LoomaMusic.PlayLevel(LoomaLayout.Current);
            // Boucle du courant : seulement avec un vrai son fourni par l'équipe (l'ancien bruit provisoire est retiré).
            _current = MakeLoop("water_current", 0f);
            if (_current != null) _current.Stop();

            LoomaEvents.Tapped += OnTap;
            LoomaEvents.WaveReleased += OnWave;
            LoomaEvents.Dragged += OnDrag;
            LoomaDiscovery.Discovered += OnDiscovered;
            LoomaDiscovery.Completed += OnCompleted;
        }

        void OnDestroy()
        {
            LoomaEvents.Tapped -= OnTap;
            LoomaEvents.WaveReleased -= OnWave;
            LoomaEvents.Dragged -= OnDrag;
            LoomaDiscovery.Discovered -= OnDiscovered;
            LoomaDiscovery.Completed -= OnCompleted;
            if (Instance == this) Instance = null;
        }

        AudioSource MakeLoop(string id, float volume)
        {
            var clip = Get(id);
            if (clip == null) return null;
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume;
            src.playOnAwake = false;
            src.Play();
            return src;
        }

        /// <summary>Boucle sonore placée dans le décor (ex. « waterfall_loop »). Renvoie null si le fichier manque (silence).</summary>
        public AudioSource LoopAt(string id, Vector3 position, float volume)
        {
            var clip = Get(id);
            if (clip == null) return null;
            var go = new GameObject("Sound_" + id);
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.volume = volume * ambienceVolume;
            src.spatialBlend = 0.6f; // entendu partout, plus fort quand la caméra s'approche
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 4f;
            src.maxDistance = 45f;
            src.playOnAwake = false;
            src.Play();
            return src;
        }

        AudioClip Get(string id)
        {
            if (_clips.TryGetValue(id, out var c)) return c;
            c = Resources.Load<AudioClip>("LoomaAudio/" + id);
            _clips[id] = c;
            return c;
        }

        public static void Play(string id, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (Instance == null) return;
            var clip = Instance.Get(id);
            if (clip == null) return;
            Instance._oneShot.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            Instance._oneShot.PlayOneShot(clip, volume * Instance.sfxVolume);
        }

        void Update()
        {
            if (_current == null) return;
            _currentTarget = Mathf.MoveTowards(_currentTarget, 0f, Time.deltaTime * 0.8f);
            float v = Mathf.Lerp(_current.volume, _currentTarget * sfxVolume * 0.5f, Time.deltaTime * 6f);
            if (v < 0.005f) { if (_current.isPlaying) _current.Stop(); v = 0f; }
            else if (!_current.isPlaying) _current.Play();
            if (Mathf.Abs(v - _current.volume) > 0.01f || v == 0f) _current.volume = v; // pas de micro-réglage à chaque image (grésillement sur navigateur)
        }

        void OnTap(Vector3 p, bool onWater) { if (onWater) { Play("water_tap", 0.8f, 0.12f); LoomaHaptics.Light(); } }
        void OnWave(Vector3 p, float s, bool onWater) { if (onWater) { Play("water_wave", 0.5f + 0.5f * s); LoomaHaptics.Medium(); } }
        void OnDrag(Vector3 p, Vector3 v, bool onWater) { if (onWater) _currentTarget = Mathf.Clamp01(v.magnitude / 2.5f); }
        void OnDiscovered(SpeciesInfo s) { JingleOr("jingle_discovery", "discovery"); LoomaHaptics.Success(); }

        void OnCompleted()
        {
            // dernier niveau d'un univers : jingle « univers terminé », sinon « niveau réussi »
            bool universeDone = LoomaLayout.Current.number == LoomaProgress.LevelsPerUniverse;
            JingleOr(universeDone ? "jingle_universe_complete" : "jingle_level_complete", "complete");
            LoomaHaptics.Success();
        }

        /// <summary>Joue le jingle (la musique s'efface un instant) ; à défaut, le petit son équivalent.</summary>
        void JingleOr(string jingle, string sfx)
        {
            if (Get(jingle) != null || LoomaMusic.HasOverride(jingle)) LoomaMusic.PlayJingle(jingle);
            else Play(sfx, 1f, 0f);
        }

        /// <summary>Récompense (pièces, points) : petit son « reward ».</summary>
        public static void Reward() => Play("reward", 0.9f, 0.02f);
        /// <summary>Personnage retrouvé (quêtes) : jingle dédié.</summary>
        public static void CharacterFound() => LoomaMusic.PlayJingle("jingle_character_found");
        /// <summary>Médaille gagnée : jingle dédié.</summary>
        public static void Medal() => LoomaMusic.PlayJingle("jingle_medal");
        /// <summary>Retour / fermeture d'un écran.</summary>
        public static void UiBack() => Play("ui_back", 0.8f, 0.03f);
    }
}
