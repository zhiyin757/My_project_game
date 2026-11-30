using UnityEngine;
using UnityEngine.Pool;

namespace BoardGame.Audio
{
    /// <summary>
    /// Pooled audio system. Plays sounds by SoundType with optional random pitch.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioConfig _audioConfig;

        private ObjectPool<AudioSource> _sourcePool;
        private bool _initialized;
        private static AudioManager _instance;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<AudioManager>();
                    if (_instance != null)
                    {
                        _instance.Initialize();
                    }
                }

                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance()
        {
            _instance = null;
        }

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogError("An AudioManager Instance already exists!", this);
                enabled = false;
                return;
            }

            _instance = this;

            if (_initialized)
            {
                return;
            }

            _sourcePool = new ObjectPool<AudioSource>(
                createFunc: OnPoolCreate,
                actionOnGet: OnPoolGet,
                actionOnRelease: OnPoolRelease,
                actionOnDestroy: OnPoolDestroy,
                defaultCapacity: 5,
                maxSize: 20
            );
            _initialized = true;
        }

        public void PlaySound(SoundType type)
        {
            if (!_initialized || _audioConfig == null)
            {
                Debug.LogWarning("AudioManager needs to be initialized and have an AudioConfig assigned.", this);
                return;
            }

            SoundEntry entry = _audioConfig.GetSound(type);
            if (entry == null) return;

            AudioSource source = _sourcePool.Get();
            source.clip = entry.clip;
            source.volume = entry.volume;
            source.pitch = entry.randomPitch ? Random.Range(entry.pitchMin, entry.pitchMax) : 1f;
            source.Play();

            StartCoroutine(ReleaseWhenDone(source, entry.clip.length / source.pitch));
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }

            if (_sourcePool != null)
            {
                _sourcePool.Clear();
                _sourcePool = null;
            }
            _initialized = false;
        }

        private System.Collections.IEnumerator ReleaseWhenDone(AudioSource source, float duration)
        {
            yield return new WaitForSeconds(duration + 0.05f);
            _sourcePool.Release(source);
        }

        #region AudioSourcePool

        private AudioSource OnPoolCreate()
        {
            GameObject obj = new GameObject("AudioSource");
            obj.transform.SetParent(transform);
            AudioSource source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
            obj.SetActive(false);
            return source;
        }

        private void OnPoolGet(AudioSource source)
        {
            source.gameObject.SetActive(true);
        }

        private void OnPoolRelease(AudioSource source)
        {
            source.Stop();
            source.clip = null;
            source.gameObject.SetActive(false);
        }

        private void OnPoolDestroy(AudioSource source)
        {
            Destroy(source.gameObject);
        }

        #endregion
    }
}
