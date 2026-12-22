using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 全局音乐与音效管理器，负责 BGM过渡 播放、SFX 叠加播放及 Mixer 音量持久化控制。
/// </summary>
public class AudioManager : MonoBehaviour
{
    private const string MasterParam = "MasterVolume";
    private const string BgmParam = "BGMVolume";
    private const string FxParam = "FXVolume";

    private const string MasterPrefKey = "Audio_MasterVolume";
    private const string BgmPrefKey = "Audio_BGMVolume";
    private const string FxPrefKey = "Audio_FXVolume";

    public static AudioManager Instance { get; private set; }

    [Header("组件")]
    public AudioSource BGMsourse;
    public AudioSource FXSourse;
    public AudioMixer audioMixer;

    [Header("配置")]
    public float defaultBgmFadeDuration = 0.5f;
    public int fxPoolSize = 6;

    private readonly List<AudioSource> fxPool = new List<AudioSource>();
    private int fxPoolIndex;
    private Coroutine bgmFadeCoroutine;

    private float masterVolume = 1f;
    private float bgmVolume = 1f;
    private float fxVolume = 1f;

    private EventBinding<PlayBGMEvent> playBgmBinding;
    private EventBinding<StopBGMEvent> stopBgmBinding;
    private EventBinding<PlayFXEvent> playFxBinding;
    private EventBinding<AfterSceneLoadEvent> afterSceneLoadBinding;
    private EventBinding<VolumeChangeEvent> volumeChangeBinding;
    private EventBinding<PauseEvnet> pauseBinding;
    private EventBinding<PlayerResurrectEvent> playerResurrectBinding;
    

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeFxPool();
    }

    private void Start()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterPrefKey, 1f));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmPrefKey, 1f));
        fxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(FxPrefKey, 1f));

        ApplyVolume(AudioVolumeType.Master, masterVolume);
        ApplyVolume(AudioVolumeType.BGM, bgmVolume);
        ApplyVolume(AudioVolumeType.FX, fxVolume);
    }

    private void OnEnable()
    {
        playBgmBinding = new EventBinding<PlayBGMEvent>(OnBGMEvent);
        stopBgmBinding = new EventBinding<StopBGMEvent>(OnStopBGMEvent);
        playFxBinding = new EventBinding<PlayFXEvent>(OnFXEvent);
        afterSceneLoadBinding = new EventBinding<AfterSceneLoadEvent>(OnPlayBGM);
        volumeChangeBinding = new EventBinding<VolumeChangeEvent>(OnVolumeEvent);
        pauseBinding = new EventBinding<PauseEvnet>(OnPause);
        playerResurrectBinding = new EventBinding<PlayerResurrectEvent>(OnPlayerResurrect);

        EventBus<PlayBGMEvent>.Register(playBgmBinding);
        EventBus<StopBGMEvent>.Register(stopBgmBinding);
        EventBus<PlayFXEvent>.Register(playFxBinding);
        EventBus<AfterSceneLoadEvent>.Register(afterSceneLoadBinding);
        EventBus<VolumeChangeEvent>.Register(volumeChangeBinding);
        EventBus<PauseEvnet>.Register(pauseBinding);
        EventBus<PlayerResurrectEvent>.Register(playerResurrectBinding);
    }

    private void OnDisable()
    {
        EventBus<PlayBGMEvent>.Deregister(playBgmBinding);
        EventBus<StopBGMEvent>.Deregister(stopBgmBinding);
        EventBus<PlayFXEvent>.Deregister(playFxBinding);
        EventBus<AfterSceneLoadEvent>.Deregister(afterSceneLoadBinding);
        EventBus<VolumeChangeEvent>.Deregister(volumeChangeBinding);
        EventBus<PauseEvnet>.Deregister(pauseBinding);
        EventBus<PlayerResurrectEvent>.Deregister(playerResurrectBinding);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// 播放背景音乐；若与当前正在播放的 BGM 相同，仅平滑过渡到目标音量而不重头播放。
    /// </summary>
    public void PlayBGM(AudioClip clip, float volumeScale = 1f, float fadeDuration = -1f)
    {
        if (clip == null || BGMsourse == null)
        {
            return;
        }

        float targetVolume = Mathf.Clamp01(volumeScale);
        float duration = fadeDuration < 0f ? defaultBgmFadeDuration : fadeDuration;

        if (bgmFadeCoroutine != null)
        {
            StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = null;
        }

        if (BGMsourse.clip == clip && BGMsourse.isPlaying)
        {
            if (duration <= 0f)
            {
                BGMsourse.volume = targetVolume;
            }
            else
            {
                bgmFadeCoroutine = StartCoroutine(FadeBgmVolumeRoutine(targetVolume, duration));
            }
            return;
        }

        if (duration <= 0f)
        {
            BGMsourse.clip = clip;
            BGMsourse.volume = targetVolume;
            BGMsourse.Play();
            return;
        }

        bgmFadeCoroutine = StartCoroutine(CrossFadeBgmRoutine(clip, targetVolume, duration));
    }

    /// <summary>
    /// 停止当前背景音乐并支持平滑淡出。
    /// </summary>
    public void StopBGM(float fadeDuration = -1f)
    {
        if (BGMsourse == null || !BGMsourse.isPlaying)
        {
            return;
        }

        float duration = fadeDuration < 0f ? defaultBgmFadeDuration : fadeDuration;

        if (bgmFadeCoroutine != null)
        {
            StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = null;
        }

        if (duration <= 0f)
        {
            BGMsourse.Stop();
            BGMsourse.clip = null;
            return;
        }

        bgmFadeCoroutine = StartCoroutine(StopBgmRoutine(duration));
    }

    /// <summary>
    /// 播放音效（支持叠加不打断及可选随机音高）。
    /// </summary>
    public void PlayFX(AudioClip clip, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        if (clip == null || FXSourse == null)
        {
            return;
        }

        float vol = Mathf.Clamp01(volumeScale);
        bool skipPitchRandom = pitchMin <= 0f || pitchMax <= 0f ||
                               (Mathf.Approximately(pitchMin, 1f) && Mathf.Approximately(pitchMax, 1f));

        if (skipPitchRandom || fxPool.Count == 0)
        {
            FXSourse.PlayOneShot(clip, vol);
            return;
        }

        float minP = Mathf.Min(pitchMin, pitchMax);
        float maxP = Mathf.Max(pitchMin, pitchMax);
        AudioSource source = GetPooledFxSource();
        source.pitch = Random.Range(minP, maxP);
        source.PlayOneShot(clip, vol);
    }

    /// <summary>
    /// 设置指定通道的归一化音量（0~1），立即应用至 Mixer 并持久化保存。
    /// </summary>
    public void SetVolume(AudioVolumeType type, float normalizedVolume)
    {
        float clamped = Mathf.Clamp01(normalizedVolume);
        switch (type)
        {
            case AudioVolumeType.Master:
                masterVolume = clamped;
                PlayerPrefs.SetFloat(MasterPrefKey, clamped);
                break;
            case AudioVolumeType.BGM:
                bgmVolume = clamped;
                PlayerPrefs.SetFloat(BgmPrefKey, clamped);
                break;
            case AudioVolumeType.FX:
                fxVolume = clamped;
                PlayerPrefs.SetFloat(FxPrefKey, clamped);
                break;
        }

        ApplyVolume(type, clamped);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 获取指定通道当前的归一化音量（0~1）。
    /// </summary>
    public float GetVolume(AudioVolumeType type)
    {
        return type switch
        {
            AudioVolumeType.Master => masterVolume,
            AudioVolumeType.BGM => bgmVolume,
            AudioVolumeType.FX => fxVolume,
            _ => masterVolume
        };
    }

    private void InitializeFxPool()
    {
        if (FXSourse == null || fxPoolSize <= 0)
        {
            return;
        }

        for (int i = 0; i < fxPoolSize; i++)
        {
            var child = new GameObject($"FXPoolSource_{i}");
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = FXSourse.outputAudioMixerGroup;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = FXSourse.spatialBlend;
            fxPool.Add(source);
        }
    }

    private AudioSource GetPooledFxSource()
    {
        for (int i = 0; i < fxPool.Count; i++)
        {
            if (!fxPool[i].isPlaying)
            {
                return fxPool[i];
            }
        }

        AudioSource fallback = fxPool[fxPoolIndex];
        fxPoolIndex = (fxPoolIndex + 1) % fxPool.Count;
        return fallback;
    }

    private void ApplyVolume(AudioVolumeType type, float normalizedVolume)
    {
        if (audioMixer == null)
        {
            return;
        }

        string paramName = type switch
        {
            AudioVolumeType.Master => MasterParam,
            AudioVolumeType.BGM => BgmParam,
            AudioVolumeType.FX => FxParam,
            _ => MasterParam
        };

        float decibel = normalizedVolume <= 0.0001f
            ? -80f
            : Mathf.Log10(Mathf.Clamp01(normalizedVolume)) * 20f;
        audioMixer.SetFloat(paramName, decibel);
    }

    private IEnumerator CrossFadeBgmRoutine(AudioClip nextClip, float targetVolume, float duration)
    {
        if (BGMsourse.isPlaying && BGMsourse.volume > 0.001f)
        {
            float halfDuration = duration * 0.5f;
            float startVol = BGMsourse.volume;
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                BGMsourse.volume = Mathf.Lerp(startVol, 0f, elapsed / halfDuration);
                yield return null;
            }
            BGMsourse.volume = 0f;
            yield return FadeInClipRoutine(nextClip, targetVolume, halfDuration);
        }
        else
        {
            yield return FadeInClipRoutine(nextClip, targetVolume, duration);
        }

        bgmFadeCoroutine = null;
    }

    private IEnumerator FadeInClipRoutine(AudioClip nextClip, float targetVolume, float duration)
    {
        BGMsourse.clip = nextClip;
        BGMsourse.volume = 0f;
        BGMsourse.Play();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            BGMsourse.volume = Mathf.Lerp(0f, targetVolume, elapsed / duration);
            yield return null;
        }

        BGMsourse.volume = targetVolume;
        bgmFadeCoroutine = null;
    }

    private IEnumerator FadeBgmVolumeRoutine(float targetVolume, float duration)
    {
        float startVol = BGMsourse.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            BGMsourse.volume = Mathf.Lerp(startVol, targetVolume, elapsed / duration);
            yield return null;
        }

        BGMsourse.volume = targetVolume;
        bgmFadeCoroutine = null;
    }

    private IEnumerator StopBgmRoutine(float duration)
    {
        float startVol = BGMsourse.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            BGMsourse.volume = Mathf.Lerp(startVol, 0f, elapsed / duration);
            yield return null;
        }

        BGMsourse.volume = 0f;
        BGMsourse.Stop();
        BGMsourse.clip = null;
        bgmFadeCoroutine = null;
    }

    private void OnPause(PauseEvnet e)
    {
        EventBus<SynuEvent>.Raise(new SynuEvent { count = masterVolume });
    }

    private void OnVolumeEvent(VolumeChangeEvent e)
    {
        SetVolume(e.volumeType, e.normalizedVolume);
    }

    /// <summary>
    /// 恢复播放当前场景默认 BGM（查找名为 "BGM" 物体上的 AudioDefination）。
    /// </summary>
    public void RestoreSceneBGM(float fadeDuration = -1f)
    {
        var bgmObj = GameObject.Find("BGM");
        if (bgmObj != null && bgmObj.TryGetComponent<AudioDefination>(out var def) && def.audioClip != null)
        {
            PlayBGM(def.audioClip, def.volumeScale, fadeDuration);
        }
    }

    private void OnPlayBGM(AfterSceneLoadEvent e)
    {
        RestoreSceneBGM();
    }

    private void OnPlayerResurrect()
    {
        RestoreSceneBGM();
    }

    private void OnBGMEvent(PlayBGMEvent e)
    {
        PlayBGM(e.clip, e.volumeScale, e.fadeDuration);
    }

    private void OnStopBGMEvent(StopBGMEvent e)
    {
        StopBGM(e.fadeDuration);
    }

    private void OnFXEvent(PlayFXEvent e)
    {
        PlayFX(e.clip, e.volumeScale, e.pitchMin, e.pitchMax);
    }
}
