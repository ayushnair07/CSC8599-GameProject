using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Catalog")]
    [SerializeField] GameAudioCatalog catalog;

    [Header("Pool")]
    [SerializeField] int poolSize = 5;
    [SerializeField] bool dontDestroyOnLoad = true;

    AudioSource[] pool;
    int nextIndex;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);

        if (catalog == null)
            catalog = Resources.Load<GameAudioCatalog>("Audio/GameAudioCatalog");

        BuildPool();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void BuildPool()
    {
        int size = Mathf.Max(1, poolSize);
        pool = new AudioSource[size];

        for (int i = 0; i < size; i++)
        {
            var go = new GameObject($"SFX_{i}");
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            pool[i] = source;
        }
    }

    public void SetCatalog(GameAudioCatalog audioCatalog)
    {
        catalog = audioCatalog;
    }

    public static void Play(SoundId id, float volumeScale = 1f)
    {
        if (Instance != null)
            Instance.PlayInternal(id, volumeScale);
    }

    public static void PlayClip(AudioClip clip, float volumeScale = 1f)
    {
        if (Instance != null)
            Instance.PlayClipInternal(clip, volumeScale);
    }

    void PlayInternal(SoundId id, float volumeScale)
    {
        if (catalog == null || id == SoundId.None)
            return;

        AudioClip clip = catalog.GetClip(id);
        if (clip == null)
            return;

        PlayClipInternal(clip, volumeScale * catalog.masterVolume);
    }

    void PlayClipInternal(AudioClip clip, float volume)
    {
        if (clip == null || pool == null || pool.Length == 0)
            return;

        AudioSource source = NextSource();
        source.pitch = 1f;
        source.volume = Mathf.Clamp01(volume);
        source.PlayOneShot(clip);
    }

    AudioSource NextSource()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int index = (nextIndex + i) % pool.Length;
            if (!pool[index].isPlaying)
            {
                nextIndex = (index + 1) % pool.Length;
                return pool[index];
            }
        }

        AudioSource busy = pool[nextIndex];
        nextIndex = (nextIndex + 1) % pool.Length;
        return busy;
    }
}
