using System;
using UnityEngine;

namespace ShapeSort.Feedback
{
    public enum Sfx
    {
        Hover,
        Grab,
        Release,
        PlaceCorrect,
        PlaceWrong,
        Complete,
        UiClick
    }

    /// <summary>
    /// Small pooled 3D sound player. Sources are created once in Awake, so playing a sound
    /// allocates nothing at runtime.
    /// </summary>
    public class AudioFeedback : MonoBehaviour
    {
        [Serializable]
        private struct Entry
        {
            public Sfx id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] private Entry[] _clips = Array.Empty<Entry>();
        [SerializeField, Min(1)] private int _voices = 6;
        [Tooltip("Minimum seconds between two hover sounds, so sweeping over objects doesn't spam.")]
        [SerializeField, Min(0f)] private float _hoverCooldown = 0.12f;

        private AudioSource[] _pool;
        private int _next;
        private float _lastHoverTime = -1f;

        private void Awake()
        {
            _pool = new AudioSource[_voices];
            for (int i = 0; i < _voices; i++)
            {
                var go = new GameObject($"Voice {i}");
                go.transform.SetParent(transform, false);
                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.minDistance = 0.5f;
                source.maxDistance = 8f;
                source.rolloffMode = AudioRolloffMode.Linear;
                _pool[i] = source;
            }
        }

        public void Play(Sfx id, Vector3 position)
        {
            if (id == Sfx.Hover)
            {
                if (Time.time - _lastHoverTime < _hoverCooldown)
                {
                    return;
                }
                _lastHoverTime = Time.time;
            }

            if (!TryGetEntry(id, out Entry entry) || entry.clip == null)
            {
                return;
            }

            AudioSource source = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            source.transform.position = position;
            source.clip = entry.clip;
            source.volume = entry.volume <= 0f ? 1f : entry.volume;
            source.Play();
        }

        private bool TryGetEntry(Sfx id, out Entry entry)
        {
            foreach (Entry candidate in _clips)
            {
                if (candidate.id == id)
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = default;
            return false;
        }
    }
}
