using UnityEngine;

/// <summary>
/// 挂载在场景或预制体上的音频定义组件，用于配置并触发 BGM 或音效事件。
/// </summary>
public class AudioDefination : MonoBehaviour
{
    public AudioClip audioClip;
    public bool PlayOnEnable;
    public AudioChannelType audioType = AudioChannelType.FX;
    [Range(0f, 1f)] public float volumeScale = 1f;
    public bool randomizePitch;
    [Range(0.5f, 1.5f)] public float pitchMin = 0.95f;
    [Range(0.5f, 1.5f)] public float pitchMax = 1.05f;

    private void OnEnable()
    {
        if (PlayOnEnable)
        {
            PlayAudioClip();
        }
    }

    /// <summary>
    /// 根据音频通道类型向 EventBus 广播播放事件。
    /// </summary>
    public void PlayAudioClip()
    {
        if (audioClip == null)
        {
            return;
        }

        if (audioType == AudioChannelType.BGM)
        {
            EventBus<PlayBGMEvent>.Raise(new PlayBGMEvent
            {
                clip = audioClip,
                volumeScale = volumeScale,
                fadeDuration = -1f
            });
        }
        else
        {
            EventBus<PlayFXEvent>.Raise(new PlayFXEvent
            {
                clip = audioClip,
                volumeScale = volumeScale,
                pitchMin = randomizePitch ? pitchMin : 1f,
                pitchMax = randomizePitch ? pitchMax : 1f
            });
        }
    }
}
