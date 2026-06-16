using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class AudioMusicManager : MonoBehaviour
{
    private static AudioMusicManager instance;

    [Header("Music")]
    [SerializeField] private AudioClip sceneMusic;
    [SerializeField] private AudioClip bossMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;
    [SerializeField] private bool playSceneMusicOnAwake = true;
    [SerializeField] private float fadeDuration = 0.8f;

    private AudioSource musicSource;
    private Coroutine fadeRoutine;

    public static void PlaySceneMusic()
    {
        if (instance != null)
        {
            instance.PlayMusic(instance.sceneMusic);
        }
    }

    public static void PlayBossMusic(AudioClip overrideBossMusic = null)
    {
        if (instance == null)
        {
            return;
        }

        AudioClip clip = overrideBossMusic != null ? overrideBossMusic : instance.bossMusic;
        if (clip != null)
        {
            instance.PlayMusic(clip);
        }
    }

    private void Awake()
    {
        instance = this;
        EnsureSource();

        if (playSceneMusicOnAwake)
        {
            PlayMusic(sceneMusic, true);
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void EnsureSource()
    {
        if (musicSource != null)
        {
            return;
        }

        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;
    }

    private void PlayMusic(AudioClip clip, bool immediate = false)
    {
        if (clip == null)
        {
            return;
        }

        EnsureSource();
        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            return;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        if (immediate || fadeDuration <= 0f || !musicSource.isPlaying)
        {
            musicSource.clip = clip;
            musicSource.volume = musicVolume;
            musicSource.Play();
            return;
        }

        fadeRoutine = StartCoroutine(FadeToMusic(clip));
    }

    private IEnumerator FadeToMusic(AudioClip nextClip)
    {
        float duration = Mathf.Max(0.01f, fadeDuration);
        float startVolume = musicSource.volume;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }

        musicSource.clip = nextClip;
        musicSource.Play();

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, musicVolume, elapsed / duration);
            yield return null;
        }

        musicSource.volume = musicVolume;
        fadeRoutine = null;
    }
}
