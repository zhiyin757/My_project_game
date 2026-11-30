using System;
using System.Collections.Generic;
using UnityEngine;

namespace BoardGame.Audio
{
    /// <summary>
    /// ScriptableObject mapping SoundType to AudioClip with volume and pitch settings.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "BoardGame/Audio Config")]
    public class AudioConfig : ScriptableObject
    {
        [SerializeField] private List<SoundEntry> sounds;

        private Dictionary<SoundType, SoundEntry> _lookup;

        public SoundEntry GetSound(SoundType type)
        {
            BuildLookup();
            _lookup.TryGetValue(type, out var entry);
            return entry;
        }

        private void BuildLookup()
        {
            if (_lookup != null) return;

            _lookup = new Dictionary<SoundType, SoundEntry>();
            foreach (var entry in sounds)
            {
                if (entry.clip != null)
                    _lookup[entry.type] = entry;
            }
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }

    [Serializable]
    public class SoundEntry
    {
        public SoundType type;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        public bool randomPitch;
        [Range(0.8f, 1.2f)] public float pitchMin = 0.95f;
        [Range(0.8f, 1.2f)] public float pitchMax = 1.05f;
    }
}