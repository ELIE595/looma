using System.Collections.Generic;
using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Intégration audio uniquement : la musique et les sons sont fournis par l'équipe.
    /// Déposez les fichiers dans Assets/LOOMA/Resources/LoomaAudio/ avec ces noms (sans extension) :
    ///   ambience_stony, music_stony, water_tap, water_wave, water_current, discovery, frog_croak, splash, complete
    /// Tant qu'un fichier manque, le jeu reste simplement silencieux pour ce son.
    /// </summary>
    public class LoomaAudio : MonoBehaviour
    {
        public static LoomaAudio Instance { get; private set; }

        public float sfxVolume = 0.8f;
        public float ambienceVolume = 0.6f;
        public float musicVolume = 0.45f;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource _oneShot, _ambience, _music, _current;
        float _currentTarget;

        public void Init()
        {
            Instance = this;
            _oneShot = gameObject.AddComponent<AudioSource>();
            _oneShot.playOnAwake = false;

            _ambience = MakeLoop("ambience_stony", ambienceVolume);
            _music = MakeLoop("music_stony", musicVolume);
            _current = MakeLoop("water_current", 0f);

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
            _current.volume = Mathf.Lerp(_current.volume, _currentTarget * sfxVolume, Time.deltaTime * 6f);
        }

        void OnTap(Vector3 p, bool onWater) { if (onWater) Play("water_tap", 0.8f, 0.12f); }
        void OnWave(Vector3 p, float s, bool onWater) { if (onWater) Play("water_wave", 0.5f + 0.5f * s); }
        void OnDrag(Vector3 p, Vector3 v, bool onWater) { if (onWater) _currentTarget = Mathf.Clamp01(v.magnitude / 2.5f); }
        void OnDiscovered(SpeciesInfo s) => Play("discovery", 0.9f, 0f);
        void OnCompleted() => Play("complete", 1f, 0f);
    }
}
