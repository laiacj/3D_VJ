using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Scene Names")]
    public string menuSceneName = "MainMenu";
    public string gameSceneName = "SampleScene";

    [Header("Music Clips (4 Phases)")]
    public AudioClip menuMusic;
    public AudioClip mainMusic;
    public AudioClip bossMusic;
    public AudioClip gameOverMusic;

    [Header("Music Settings")]
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public float fadeDuration = 1.2f;

    [Header("SFX Clips")]
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    public AudioClip uiHoverSfx;
    public AudioClip uiClickSfx;
    public AudioClip laserSfx;
    public AudioClip hitSfx;
    public AudioClip explosionSfx;
    public AudioClip powerUpSfx;
    [Range(0f, 1f)] public float powerUpVolume = 1f;
    public AudioClip barrelRollSfx;
    [Range(0f, 1f)] public float barrelRollVolume = 1f;
    public AudioClip playerDeathSfx;
    [Range(0f, 1f)] public float playerDeathVolume = 1f;
    public AudioClip bombLaunchSfx;
    [Range(0f, 1f)] public float bombLaunchVolume = 1f;
    public AudioClip victorySfx;
    [Range(0f, 1f)] public float victoryVolume = 1f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private Coroutine fadeCoroutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Create AudioSources automatically
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.volume = musicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = 1f; // Scaled per clip in PlaySFX
        sfxSource.ignoreListenerPause = true; // Permite que sigan sonando los botones en pausa

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        // Ensures music plays even if you test SampleScene directly
        PlayMusicForScene(SceneManager.GetActiveScene().name);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.name);
    }

    private void PlayMusicForScene(string sceneName)
    {
        if (sceneName == menuSceneName)
        {
            PlayMusic(menuMusic);
        }
        else if (sceneName == gameSceneName)
        {
            PlayMusic(mainMusic);
        }
    }

    // --- Music Controls ---
    public void PlayMenuMusic() => PlayMusic(menuMusic);
    public void PlayMainMusic() => PlayMusic(mainMusic);
    public void PlayBossMusic() => PlayMusic(bossMusic);
    public void PlayGameOverMusic() => PlayMusic(gameOverMusic);

    public void PlayMusic(AudioClip newClip)
    {
        if (newClip == null) return;
        if (musicSource.clip == newClip && musicSource.isPlaying) return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeAndSwitchMusic(newClip));
    }

    public void StopMusic()
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeOutOnly());
    }

    private IEnumerator FadeAndSwitchMusic(AudioClip newClip)
    {
        float halfFade = fadeDuration * 0.5f;

        if (musicSource.isPlaying && halfFade > 0f)
        {
            float startVol = musicSource.volume;
            float elapsed = 0f;
            while (elapsed < halfFade)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, elapsed / halfFade);
                yield return null;
            }
        }

        musicSource.clip = newClip;
        musicSource.volume = 0f;
        musicSource.Play();

        if (halfFade > 0f)
        {
            float elapsed = 0f;
            while (elapsed < halfFade)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(0f, musicVolume, elapsed / halfFade);
                yield return null;
            }
        }

        musicSource.volume = musicVolume;
        fadeCoroutine = null;
    }

    private IEnumerator FadeOutOnly()
    {
        if (musicSource.isPlaying && fadeDuration > 0f)
        {
            float startVol = musicSource.volume;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                musicSource.volume = Mathf.Lerp(startVol, 0f, elapsed / fadeDuration);
                yield return null;
            }
        }

        musicSource.Stop();
        musicSource.clip = null;
        fadeCoroutine = null;
    }

    // --- SFX Controls ---
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    public void PlayUIHover() => PlaySFX(uiHoverSfx, 0.7f);
    public void PlayUIClick() => PlaySFX(uiClickSfx, 1f);
    public void PlayLaser() => PlaySFX(laserSfx, 0.005f);
    public void PlayHit() => PlaySFX(hitSfx, 0.9f);
    public void PlayExplosion() => PlaySFX(explosionSfx, 0.01f);
    public void PlayPowerUp() => PlaySFX(powerUpSfx, powerUpVolume);
    public void PlayBarrelRoll() => PlaySFX(barrelRollSfx, barrelRollVolume);
    public void PlayPlayerDeath() => PlaySFX(playerDeathSfx, playerDeathVolume);
    public void PlayBombLaunch() => PlaySFX(bombLaunchSfx, bombLaunchVolume);
    public void PlayVictory() => PlaySFX(victorySfx, victoryVolume);
}