using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    internal static AudioManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _musicEnabled = PlayerPrefs.GetInt(PrefKeyMusic, 1) == 1;
        _sfxEnabled   = PlayerPrefs.GetInt(PrefKeysfx,   1) == 1;
        _musicVolume  = PlayerPrefs.GetFloat(PrefKeyMusicVol, 0.5f);
        _sfxVolume    = PlayerPrefs.GetFloat(PrefKeySfxVol,   1.0f);

        ApplyMusicVolume();
        ApplySfxVolume();
    }

    private const string PrefKeyMusic    = "audio_music_enabled";
    private const string PrefKeysfx      = "audio_sfx_enabled";
    private const string PrefKeyMusicVol = "audio_music_volume";
    private const string PrefKeySfxVol   = "audio_sfx_volume";

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgMusicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource wheelSegmentSource;
    [SerializeField] private AudioSource reserveSource;
    [SerializeField] private AudioSource reelSpinSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip clipGameMainBg;
    [SerializeField] private AudioClip clipBetPlusMinus;
    [SerializeField] private AudioClip clipMaxBetReached;
    [SerializeField] private AudioClip clipPrimaryActionButton;
    [SerializeField] private AudioClip clipGeneralButtonClick;
    [SerializeField] private AudioClip clipPopupOpenClose;
    [SerializeField] private AudioClip clipAutoplayPanelOpen;
    [SerializeField] private AudioClip clipWinLinePhase1Start;
    [SerializeField] private AudioClip clipReelStop;

    [Header("BLB Universal Sounds")]
    [Tooltip("Plays when the bottom Spin button starts a paid spin or the bonus wheel.")]
    [SerializeField] private AudioClip clipBlbManualSpinButton;

    [Header("BLB Gameplay Sounds")]
    [SerializeField] private AudioClip clipBlbReelSpinning;
    [SerializeField] private AudioClip clipBlbBullReelStop;
    [SerializeField] private AudioClip clipBlbBullWin;
    [SerializeField] private AudioClip clipBlbWheelEntrance;
    [Tooltip("Loops after the wheel entrance sound and plays through the win popup fade.")]
    [SerializeField] private AudioClip clipBlbWheelMusic;
    [SerializeField] private AudioClip clipBlbWheelHotspotTap;
    [SerializeField] private AudioClip clipBlbWheelRolling;
    [SerializeField] private AudioClip clipBlbWheelStop;
    [SerializeField] private AudioClip clipBlbWheelWinPopup;

    private bool _musicEnabled = true;
    private bool _sfxEnabled   = true;
    private float _musicVolume = 0.5f;
    private float _sfxVolume   = 1.0f;

    internal bool MusicEnabled => _musicEnabled;
    internal bool SfxEnabled   => _sfxEnabled;
    internal float MusicVolume => _musicVolume;
    internal float SfxVolume   => _sfxVolume;

    internal void SetMusicEnabled(bool on)
    {
        _musicEnabled = on;
        PlayerPrefs.SetInt(PrefKeyMusic, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxEnabled(bool on)
    {
        _sfxEnabled = on;
        PlayerPrefs.SetInt(PrefKeysfx, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    internal void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeyMusicVol, _musicVolume);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeySfxVol, _sfxVolume);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    private void ApplyMusicVolume()
    {
        if (bgMusicSource == null) return;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
    }

    private void ApplySfxVolume()
    {
        float v = _sfxEnabled ? _sfxVolume : 0f;
        if (uiSource           != null) uiSource.volume           = v;
        if (wheelSegmentSource != null) wheelSegmentSource.volume = v;
        if (reserveSource      != null) reserveSource.volume      = v;
        if (reelSpinSource     != null) reelSpinSource.volume     = v;
    }

    /// <summary>
    /// Uses UI source (AudioSource 2). If busy/playing, falls back to reserve source (AudioSource 4).
    /// </summary>
    private void PlayUISound(AudioClip clip)
    {
        if (!_sfxEnabled || clip == null) return;

        if (uiSource != null && !uiSource.isPlaying)
        {
            uiSource.PlayOneShot(clip);
        }
        else if (reserveSource != null)
        {
            reserveSource.PlayOneShot(clip);
        }
        else if (uiSource != null)
        {
            uiSource.PlayOneShot(clip);
        }
    }

    private void PlayLoop(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;
        source.clip   = clip;
        source.loop   = true;
        source.volume = _musicEnabled ? _musicVolume : 0f;
        source.Play();
    }

    private void StopSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.loop = false;
    }

    // Game Main BG
    internal void PlayBgMusic()
    {
        if (bgMusicSource == null || clipGameMainBg == null) return;
        if (bgMusicSource.isPlaying && bgMusicSource.clip == clipGameMainBg) return;

        bgMusicSource.clip   = clipGameMainBg;
        bgMusicSource.loop   = true;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
        bgMusicSource.Play();
    }

    internal void StopBgMusic()
    {
        StopSource(bgMusicSource);
    }

    // Bet Plus / Bet Minus (one for both)
    internal void PlayBetPlusMinus()
    {
        PlayUISound(clipBetPlusMinus);
    }

    internal void PlayBetPlus()  => PlayBetPlusMinus();
    internal void PlayBetMinus() => PlayBetPlusMinus();

    // Max Bet Reached
    internal void PlayMaxBetReached()
    {
        PlayUISound(clipMaxBetReached);
    }

    // Manual Stop and Autoplay Stop use the same cue.
    internal void PlayPrimaryActionButton()
    {
        PlayUISound(clipPrimaryActionButton != null ? clipPrimaryActionButton : clipGeneralButtonClick);
    }

    internal void PlaySpinStop()     => PlayPrimaryActionButton();
    internal void PlayAutoplayStop() => PlayPrimaryActionButton();

    internal void PlayBlbManualSpinButton()
    {
        PlayUISound(clipBlbManualSpinButton);
    }

    // General Button Click
    internal void PlayButton()
    {
        PlayUISound(clipGeneralButtonClick);
    }

    internal void PlayGeneralButtonClick() => PlayButton();

    // Popup Open Close Sound
    internal void PlayPopupOpenClose()
    {
        PlayUISound(clipPopupOpenClose != null ? clipPopupOpenClose : clipGeneralButtonClick);
    }

    internal void PlayPopupClose() => PlayPopupOpenClose();
    internal void PlayPopupOpen()  => PlayPopupOpenClose();

    // Autoplay Panel Open Sound
    internal void PlayAutoplayPanelOpen()
    {
        PlayUISound(clipAutoplayPanelOpen != null ? clipAutoplayPanelOpen : clipPopupOpenClose);
    }

    // Win Line Phase 1 Start
    internal void PlayWinLinePhase1Start(bool hasBlbBull = false)
    {
        PlayUISound(hasBlbBull ? clipBlbBullWin : clipWinLinePhase1Start);
    }

    internal void PlayBlbReelSpinning()
    {
        if (!_sfxEnabled || reelSpinSource == null || clipBlbReelSpinning == null) return;

        reelSpinSource.clip = clipBlbReelSpinning;
        reelSpinSource.loop = true;
        reelSpinSource.Play();
    }

    internal void StopBlbReelSpinning()
    {
        if (reelSpinSource == null || reelSpinSource.clip == null) return;

        StopSource(reelSpinSource);
        reelSpinSource.clip = null;
    }

    // Slot Reel Column Stop Sound
    internal void PlayReelStop(bool hasBlbBull = false)
    {
        AudioClip clip = hasBlbBull ? clipBlbBullReelStop : clipReelStop;
        if (!_sfxEnabled || clip == null) return;

        if (wheelSegmentSource != null)
            wheelSegmentSource.PlayOneShot(clip);
        else
            PlayUISound(clip);
    }

    #region BLB Bonus Wheel Sounds

    private Coroutine blbWheelMusicStart;

    internal void PlayBlbWheelEntrance()
    {
        PlayUISound(clipBlbWheelEntrance);
        if (bgMusicSource == null || clipBlbWheelMusic == null) return;

        CancelBlbWheelMusicStart();
        blbWheelMusicStart = StartCoroutine(PlayBlbWheelMusicAfterEntrance());
    }

    private IEnumerator PlayBlbWheelMusicAfterEntrance()
    {
        // Let the entrance cue finish without delaying the wheel controls.
        float entranceSeconds = clipBlbWheelEntrance != null ? clipBlbWheelEntrance.length : 0f;
        yield return new WaitForSecondsRealtime(entranceSeconds);

        blbWheelMusicStart = null;
        PlayLoop(bgMusicSource, clipBlbWheelMusic);
    }

    internal void StopBlbWheelMusic()
    {
        CancelBlbWheelMusicStart();
        if (bgMusicSource == null || clipBlbWheelMusic == null || bgMusicSource.clip != clipBlbWheelMusic) return;

        StopBgMusic();
        PlayBgMusic();
    }

    private void CancelBlbWheelMusicStart()
    {
        if (blbWheelMusicStart == null) return;

        StopCoroutine(blbWheelMusicStart);
        blbWheelMusicStart = null;
    }

    internal void PlayBlbWheelHotspotTap() => PlayUISound(clipBlbWheelHotspotTap);
    internal void PlayBlbWheelStop() => PlayUISound(clipBlbWheelStop);
    internal void PlayBlbWheelWinPopup() => PlayUISound(clipBlbWheelWinPopup);

    internal void PlayBlbWheelRolling()
    {
        if (!_sfxEnabled || wheelSegmentSource == null || clipBlbWheelRolling == null) return;

        // BLB uses this source for a continuous roll during the wheel spin.
        wheelSegmentSource.clip = clipBlbWheelRolling;
        wheelSegmentSource.loop = false;
        wheelSegmentSource.Play();
    }

    internal void StopBlbWheelRolling()
    {
        if (wheelSegmentSource == null || clipBlbWheelRolling == null ||
            wheelSegmentSource.clip != clipBlbWheelRolling) return;

        StopSource(wheelSegmentSource);
        wheelSegmentSource.clip = null;
    }

    #endregion

    private bool isForceMuted = false;

    internal void SetMuteAll(bool forceMute)
    {
        if (forceMute == isForceMuted) return;
        isForceMuted = forceMute;

        AudioListener.volume = forceMute ? 0f : 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetMuteAll(!hasFocus);
    }

    private void OnApplicationPause(bool isPaused)
    {
        SetMuteAll(isPaused);
    }
}
