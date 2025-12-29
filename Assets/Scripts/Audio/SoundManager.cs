using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip defaultMusic;
    [SerializeField] private bool playMusicOnAwake = true;



    [Header("SFX")]
    [SerializeField] private AudioSource sfxSource;

    [Header("UI")]
    [SerializeField] private AudioClip uiClick;

    [Header("Player")]
    [SerializeField] private AudioClip[] walkFootsteps;
    [SerializeField] private AudioClip[] runFootsteps;
    [SerializeField] private AudioClip jump;

    [Header("World")]
    [SerializeField] private AudioClip bookDestroy;

    private const string PrefMaster = "settings_master_vol";
    private const string PrefMusic = "settings_music_vol";
    private const string PrefSfx = "settings_sfx_vol";

    private bool uiClickInstalled;

    private float master01 = 1f;
    private float music01 = 1f;
    private float sfx01 = 1f;

    public float Master01 => master01;
    public float Music01 => music01;
    public float Sfx01 => sfx01;

    public float SfxBusVolume01 => Mathf.Clamp01(master01 * sfx01);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
        }


        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
        }

        ApplyFromPrefs();

        if (playMusicOnAwake && defaultMusic != null)
        {
            PlayMusic(defaultMusic, true);
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyFromPrefs();
    }

    public void ApplyFromPrefs()
    {
        master01 = GetPercent01(PrefMaster, 100);
        music01 = GetPercent01(PrefMusic, 80);
        sfx01 = GetPercent01(PrefSfx, 100);

        if (musicSource != null) musicSource.volume = master01 * music01;
        if (sfxSource != null) sfxSource.volume = master01 * sfx01;
    }

    public void InstallUiClickSfx(VisualElement root)
    {
        if (root == null) return;
        root.UnregisterCallback<ClickEvent>(OnAnyUiClick, TrickleDown.TrickleDown);
        root.RegisterCallback<ClickEvent>(OnAnyUiClick, TrickleDown.TrickleDown);
        uiClickInstalled = true;
    }

    private void OnAnyUiClick(ClickEvent evt)
    {
        if (!uiClickInstalled) return;

        var target = evt.target as VisualElement;
        if (target == null) return;

        var btn = target as Button ?? target.GetFirstAncestorOfType<Button>();
        if (btn == null) return;
        if (!btn.enabledSelf) return;

        PlayUiClick(1f);
    }

    public void PlayMusic(AudioClip clip, bool loop)
    {
        if (clip == null || musicSource == null) return;
        musicSource.loop = loop;
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource == null) return;
        musicSource.Stop();
    }


    public void PlayUiClick(float volumeScale = 1f)
    {
        PlaySfx(uiClick, volumeScale);
    }

    public void PlaySfx(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        float v = Mathf.Clamp01(master01 * sfx01 * Mathf.Clamp01(volumeScale));
        sfxSource.PlayOneShot(clip, v);
    }

    public void PlaySfxAt(Vector3 position, AudioClip clip, float volumeScale = 1f, float spatialBlend = 1f, float minDistance = 1f, float maxDistance = 20f)
    {
        if (clip == null) return;

        float v = Mathf.Clamp01(master01 * sfx01 * Mathf.Clamp01(volumeScale));

        var go = new GameObject("OneShotSFX");
        go.transform.position = position;

        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = Mathf.Clamp01(spatialBlend);
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.volume = v;
        src.Play();

        Destroy(go, clip.length + 0.1f);
    }


    public AudioClip[] WalkFootsteps => walkFootsteps;
    public AudioClip[] RunFootsteps => runFootsteps;
    public AudioClip Jump => jump;
    public AudioClip BookDestroy => bookDestroy;

    private static float GetPercent01(string key, int defaultPercent)
    {
        int v = PlayerPrefs.GetInt(key, defaultPercent);
        return Mathf.Clamp01(v / 100f);
    }
}
