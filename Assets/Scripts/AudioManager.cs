using System.Collections;
using UnityEngine;

/// <summary>
/// Centralized persistent audio manager handling ambient loops, sound effects,
/// and music playback with GameManager state integration for Endless Maze.
/// </summary>
public class AudioManager : MonoBehaviour
{
    /// <summary>
    /// Gets the singleton instance of the AudioManager.
    /// </summary>
    public static AudioManager Instance { get; private set; }

    [Header("Ambient")]
    [Tooltip("Ambient soundscape loops randomly selected during gameplay.")]
    [SerializeField] private AudioClip[] ambientLoops;

    [Tooltip("Playback volume for ambient loops.")]
    [SerializeField] [Range(0f, 1f)] private float ambientVolume = 0.3f;

    [Header("Sound Effects")]
    [Tooltip("Sound effect played when collecting a coin.")]
    [SerializeField] private AudioClip coinPickupSfx;

    [Tooltip("Sound effect played when the player takes damage.")]
    [SerializeField] private AudioClip playerHurtSfx;

    [Tooltip("Sound effect played when the player dies.")]
    [SerializeField] private AudioClip playerDeathSfx;

    [Tooltip("Sound effect played when toggling the flashlight.")]
    [SerializeField] private AudioClip flashlightToggleSfx;

    [Tooltip("Sound effect played on UI button clicks.")]
    [SerializeField] private AudioClip buttonClickSfx;

    [Tooltip("Sound effect played when purchasing an upgrade in the shop.")]
    [SerializeField] private AudioClip upgradePurchaseSfx;

    [Tooltip("Master multiplier for sound effect playback.")]
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;

    [Header("Music")]
    [Tooltip("Music track played in the main menu and shop.")]
    [SerializeField] private AudioClip menuMusic;

    [Tooltip("Music track played during active maze gameplay.")]
    [SerializeField] private AudioClip gameplayMusic;

    [Tooltip("Playback volume for background music.")]
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.5f;

    private AudioSource _ambientSource;
    private AudioSource _sfxSource;
    private AudioSource _musicSource;
    private Coroutine _musicFadeCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _ambientSource = CreateChildAudioSource("AmbientSource", loop: true, volume: ambientVolume);
        _sfxSource = CreateChildAudioSource("SFXSource", loop: false, volume: 1f);
        _musicSource = CreateChildAudioSource("MusicSource", loop: true, volume: musicVolume);
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            HandleGameStateChanged();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this && GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }
    }

    /// <summary>
    /// Plays a 2D one-shot sound effect scaled by the SFX volume setting.
    /// </summary>
    /// <param name="clip">The audio clip to play.</param>
    /// <param name="volumeMultiplier">Optional per-call volume multiplier.</param>
    public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null || _sfxSource == null)
        {
            return;
        }

        _sfxSource.PlayOneShot(clip, sfxVolume * Mathf.Max(0f, volumeMultiplier));
    }

    /// <summary>
    /// Plays a 3D positioned one-shot sound effect at the specified world coordinates.
    /// </summary>
    /// <param name="clip">The audio clip to play.</param>
    /// <param name="position">World position at which to play the sound.</param>
    /// <param name="volumeMultiplier">Optional per-call volume multiplier.</param>
    public void PlaySFXAtPoint(AudioClip clip, Vector3 position, float volumeMultiplier = 1f)
    {
        if (clip == null)
        {
            return;
        }

        AudioSource.PlayClipAtPoint(clip, position, sfxVolume * Mathf.Max(0f, volumeMultiplier));
    }

    /// <summary>
    /// Plays the configured coin pickup sound effect.
    /// </summary>
    public void PlayCoinPickup() => PlaySFX(coinPickupSfx);

    /// <summary>
    /// Plays the configured player hurt sound effect.
    /// </summary>
    public void PlayPlayerHurt() => PlaySFX(playerHurtSfx);

    /// <summary>
    /// Plays the configured player death sound effect.
    /// </summary>
    public void PlayPlayerDeath() => PlaySFX(playerDeathSfx);

    /// <summary>
    /// Plays the configured flashlight toggle sound effect.
    /// </summary>
    public void PlayFlashlightToggle() => PlaySFX(flashlightToggleSfx);

    /// <summary>
    /// Plays the configured UI button click sound effect.
    /// </summary>
    public void PlayButtonClick() => PlaySFX(buttonClickSfx);

    /// <summary>
    /// Plays the configured upgrade purchase sound effect.
    /// </summary>
    public void PlayUpgradePurchase() => PlaySFX(upgradePurchaseSfx);

    /// <summary>
    /// Selects a random clip from <see cref="ambientLoops"/> and starts looping playback.
    /// </summary>
    public void StartAmbient()
    {
        if (ambientLoops == null || ambientLoops.Length == 0 || _ambientSource == null)
        {
            return;
        }

        AudioClip selectedClip = ambientLoops[Random.Range(0, ambientLoops.Length)];
        if (selectedClip == null)
        {
            return;
        }

        _ambientSource.clip = selectedClip;
        _ambientSource.loop = true;
        _ambientSource.volume = ambientVolume;
        _ambientSource.Play();
    }

    /// <summary>
    /// Stops ambient loop playback if currently playing.
    /// </summary>
    public void StopAmbient()
    {
        if (_ambientSource != null && _ambientSource.isPlaying)
        {
            _ambientSource.Stop();
        }
    }

    /// <summary>
    /// Plays the given music clip on loop unless it is already actively playing.
    /// </summary>
    /// <param name="clip">The music clip to play.</param>
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || _musicSource == null)
        {
            return;
        }

        if (_musicSource.clip == clip && _musicSource.isPlaying)
        {
            return;
        }

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }

        _musicSource.clip = clip;
        _musicSource.loop = true;
        _musicSource.volume = musicVolume;
        _musicSource.Play();
    }

    /// <summary>
    /// Stops background music playback.
    /// </summary>
    public void StopMusic()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
            _musicFadeCoroutine = null;
        }

        if (_musicSource != null && _musicSource.isPlaying)
        {
            _musicSource.Stop();
        }
    }

    /// <summary>
    /// Smoothly fades the music AudioSource volume to the target level over the given duration.
    /// </summary>
    /// <param name="targetVolume">Target volume in the range [0, 1].</param>
    /// <param name="duration">Fade duration in seconds.</param>
    public void FadeMusic(float targetVolume, float duration)
    {
        if (_musicSource == null)
        {
            return;
        }

        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
        }

        _musicFadeCoroutine = StartCoroutine(FadeMusicRoutine(Mathf.Clamp01(targetVolume), duration));
    }

    /// <summary>
    /// Sets the global master audio listener volume.
    /// </summary>
    /// <param name="v">Volume in the range [0, 1].</param>
    public void SetMasterVolume(float v)
    {
        AudioListener.volume = Mathf.Clamp01(v);
    }

    /// <summary>
    /// Sets the sound effects volume multiplier.
    /// </summary>
    /// <param name="v">Volume in the range [0, 1].</param>
    public void SetSFXVolume(float v)
    {
        sfxVolume = Mathf.Clamp01(v);
    }

    /// <summary>
    /// Sets the music volume and immediately updates the music AudioSource.
    /// </summary>
    /// <param name="v">Volume in the range [0, 1].</param>
    public void SetMusicVolume(float v)
    {
        musicVolume = Mathf.Clamp01(v);
        if (_musicSource != null)
        {
            _musicSource.volume = musicVolume;
        }
    }

    private AudioSource CreateChildAudioSource(string childName, bool loop, float volume)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(transform);
        child.transform.localPosition = Vector3.zero;

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.volume = volume;
        source.spatialBlend = 0f;
        return source;
    }

    private IEnumerator FadeMusicRoutine(float targetVolume, float duration)
    {
        if (duration <= 0f)
        {
            _musicSource.volume = targetVolume;
            _musicFadeCoroutine = null;
            yield break;
        }

        float startVolume = _musicSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            _musicSource.volume = Mathf.Lerp(startVolume, targetVolume, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        _musicSource.volume = targetVolume;
        _musicFadeCoroutine = null;
    }

    private void HandleGameStateChanged()
    {
        if (GameManager.Instance == null) return;
        GameState newState = GameManager.Instance.CurrentState;
        switch (newState)
        {
            case GameState.Playing:
                PlayMusic(gameplayMusic);
                if (_ambientSource == null || !_ambientSource.isPlaying)
                {
                    StartAmbient();
                }
                break;

            case GameState.MainMenu:
            case GameState.Shop:
                PlayMusic(menuMusic);
                StopAmbient();
                break;
        }
    }
}
