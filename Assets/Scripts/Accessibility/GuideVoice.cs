using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SanAndreasUnity.Accessibility
{
    /// <summary>
    /// The guide's voice: the master bus every other sound ducks under.
    /// Rules it enforces, because they were asked for by name:
    ///  - it is silent unless asked; nothing here speaks on its own except the one danger line,
    ///  - it never uses the phone's own text-to-speech; only recorded clips from the bank,
    ///  - a line it does not have is never faked: the caller is told, and the reader says it does not know.
    /// </summary>
    public class GuideVoice : MonoBehaviour
    {
        public static GuideVoice Instance { get; private set; }

        [Tooltip("Everything that is not the guide gets multiplied by this while the guide speaks.")]
        public float duckFactor = 0.18f;

        [Tooltip("Gap between clips of one sentence, in seconds.")]
        public float gap = 0.06f;

        const string ClipFolder = "Audio/Guide/";

        readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        readonly Dictionary<AudioSource, float> _ducked = new Dictionary<AudioSource, float>();

        AudioSource _source;
        Coroutine _routine;
        bool _speaking;

        public bool IsSpeaking { get { return _speaking; } }

        /// <summary>Raised when a requested clip is missing from the bank.</summary>
        public event Action<string> ClipMissing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GuideVoice");
            DontDestroyOnLoad(go);
            go.AddComponent<GuideVoice>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;      // the guide is never in the world; it is next to his ear
            _source.volume = 1f;
            _source.ignoreListenerPause = true;
        }

        public AudioClip Clip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            AudioClip clip;
            if (_cache.TryGetValue(id, out clip)) return clip;
            clip = Resources.Load<AudioClip>(ClipFolder + id);
            _cache[id] = clip;
            return clip;
        }

        public bool Has(string id) { return Clip(id) != null; }

        /// <summary>Speaks the ids in order. Missing ids are skipped and reported. Returns false if nothing played.</summary>
        public bool Speak(params string[] ids)
        {
            if (ids == null || ids.Length == 0) return false;
            var playable = new List<AudioClip>();
            foreach (var id in ids)
            {
                var clip = Clip(id);
                if (clip == null)
                {
                    if (ClipMissing != null) ClipMissing(id);
                    continue;
                }
                playable.Add(clip);
            }
            if (playable.Count == 0) return false;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(PlayAll(playable));
            return true;
        }

        IEnumerator PlayAll(List<AudioClip> clips)
        {
            Duck();
            _speaking = true;
            try
            {
                for (int i = 0; i < clips.Count; i++)
                {
                    _source.clip = clips[i];
                    _source.Play();
                    float until = Time.unscaledTime + clips[i].length;
                    while (Time.unscaledTime < until && _source.isPlaying)
                        yield return null;
                    if (i < clips.Count - 1)
                    {
                        float t = 0f;
                        while (t < gap) { t += Time.unscaledDeltaTime; yield return null; }
                    }
                }
            }
            finally
            {
                _speaking = false;
                _source.clip = null;
                Restore();
                _routine = null;
            }
        }

        public void Stop()
        {
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            _source.Stop();
            _speaking = false;
            Restore();
        }

        void Duck()
        {
            _ducked.Clear();
            var sources = FindObjectsOfType<AudioSource>();
            foreach (var s in sources)
            {
                if (s == null || s == _source) continue;
                _ducked[s] = s.volume;
                s.volume = s.volume * duckFactor;
            }
        }

        void Restore()
        {
            foreach (var pair in _ducked)
                if (pair.Key != null) pair.Key.volume = pair.Value;
            _ducked.Clear();
        }

        /// <summary>
        /// The one line the guide may say without being asked: a danger in front of him.
        /// Rate limited so it can never turn into chatter.
        /// </summary>
        public void DangerLine(string clipId)
        {
            if (_speaking) return;
            if (Time.unscaledTime - _lastDanger < 6f) return;
            _lastDanger = Time.unscaledTime;
            Speak(clipId);
        }
        float _lastDanger = -100f;
    }
}
