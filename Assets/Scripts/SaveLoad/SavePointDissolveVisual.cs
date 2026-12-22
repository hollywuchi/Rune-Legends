using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 存档点发光溶解表现组件：支持 DOTween 平滑驱动 _Fade，以及 Timeline Animation Track / Signal Receiver 控制。
/// </summary>
[ExecuteAlways]
public class SavePointDissolveVisual : MonoBehaviour
{
    private static readonly int FadeId = Shader.PropertyToID("_Fade");

    [Header("表现引用")]
    [SerializeField] private SpriteRenderer runeSprite;
    [SerializeField] private ParticleSystem activatedParticles;

    [Header("参数配置")]
    [Range(0f, 1f)]
    [SerializeField] private float fade = 0f;
    [Min(0f)]
    [SerializeField] private float defaultDuration = 1.2f;
    [Min(0f)]
    [SerializeField] private float rollbackDuration = 0.2f;
    [SerializeField] private Ease activateEase = Ease.Linear;
    [SerializeField] private bool hideOnAwake = true;

    private MaterialPropertyBlock mpb;
    private Tween fadeTween;

    public bool IsActivating { get; private set; }
    public float CurrentFade => fade;

    private void Awake()
    {
        EnsureInit();
        if (Application.isPlaying && hideOnAwake)
        {
            ResetImmediate();
        }
        else
        {
            ApplyFadeToRenderer();
        }
    }

    private void OnEnable()
    {
        ApplyFadeToRenderer();
    }

    private void OnDisable()
    {
        fadeTween?.Kill();
        fadeTween = null;
        IsActivating = false;
    }

    private void OnValidate()
    {
        fade = Mathf.Clamp01(fade);
        ApplyFadeToRenderer();
    }

    private void OnDidApplyAnimationProperties()
    {
        fade = Mathf.Clamp01(fade);
        ApplyFadeToRenderer();
    }

    /// <summary>
    /// 使用 DOTween 将 _Fade 从当前值平滑过渡到 1，完成后播放粒子并执行回调。
    /// </summary>
    public void PlayActivate(float duration, Action onComplete = null)
    {
        fadeTween?.Kill();
        fadeTween = null;

        if (duration <= 0f)
        {
            SetActivatedImmediate();
            onComplete?.Invoke();
            return;
        }

        IsActivating = true;
        fadeTween = DOTween.To(() => fade, SetFade, 1f, duration)
            .SetEase(activateEase)
            .OnComplete(() =>
            {
                IsActivating = false;
                fadeTween = null;
                PlayParticles();
                onComplete?.Invoke();
            });
    }

    /// <summary>
    /// 随时打断当前激活过渡：停止粒子并将 _Fade 退回 0。
    /// </summary>
    public void Interrupt(bool smoothRollback = true)
    {
        fadeTween?.Kill();
        fadeTween = null;
        IsActivating = false;

        if (activatedParticles != null)
            activatedParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (smoothRollback && rollbackDuration > 0f && fade > 0f)
        {
            fadeTween = DOTween.To(() => fade, SetFade, 0f, rollbackDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() => fadeTween = null);
        }
        else
        {
            SetFade(0f);
        }
    }

    /// <summary>
    /// 立即设为完全激活状态（_Fade = 1 并播放粒子），可用于读档恢复或 Timeline Signal。
    /// </summary>
    public void SetActivatedImmediate()
    {
        fadeTween?.Kill();
        fadeTween = null;
        IsActivating = false;
        SetFade(1f);
        PlayParticles();
    }

    /// <summary>
    /// 立即重置为隐藏状态（_Fade = 0 并清除粒子），可用于初始化或 Timeline Signal。
    /// </summary>
    public void ResetImmediate()
    {
        fadeTween?.Kill();
        fadeTween = null;
        IsActivating = false;
        SetFade(0f);
        if (activatedParticles != null)
            activatedParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>
    /// 直接设置溶解进度（0 = 完全隐藏，1 = 完全显示）。
    /// </summary>
    public void SetFade(float value)
    {
        fade = Mathf.Clamp01(value);
        ApplyFadeToRenderer();
    }

    /// <summary>
    /// 供 Timeline Signal Receiver 调用：按默认时长从当前值渐显到 1 并播放粒子。
    /// </summary>
    public void PlayActivateFromTimeline()
    {
        PlayActivate(defaultDuration, null);
    }

    /// <summary>
    /// 供 Timeline Signal Receiver 调用：停止粒子并按默认时长渐隐回 0。
    /// </summary>
    public void PlayDissolveFromTimeline()
    {
        fadeTween?.Kill();
        fadeTween = null;
        IsActivating = false;
        StopParticles();

        if (defaultDuration <= 0f)
        {
            SetFade(0f);
            return;
        }

        fadeTween = DOTween.To(() => fade, SetFade, 0f, defaultDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() => fadeTween = null);
    }

    /// <summary>
    /// 供 Timeline Signal Receiver 调用：播放激活粒子。
    /// </summary>
    public void PlayParticles()
    {
        if (activatedParticles != null)
            activatedParticles.Play(true);
    }

    /// <summary>
    /// 供 Timeline Signal Receiver 调用：停止发射粒子。
    /// </summary>
    public void StopParticles()
    {
        if (activatedParticles != null)
            activatedParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    [ContextMenu("Test Activate")]
    private void ContextTestActivate()
    {
        if (!Application.isPlaying)
        {
            SetFade(1f);
            return;
        }
        ResetImmediate();
        PlayActivate(defaultDuration, null);
    }

    [ContextMenu("Test Interrupt")]
    private void ContextTestInterrupt()
    {
        if (!Application.isPlaying)
        {
            SetFade(0f);
            return;
        }
        Interrupt(true);
    }

    [ContextMenu("Test Reset")]
    private void ContextTestReset()
    {
        ResetImmediate();
    }

    private void EnsureInit()
    {
        if (runeSprite == null)
            runeSprite = GetComponent<SpriteRenderer>();
        if (mpb == null)
            mpb = new MaterialPropertyBlock();
    }

    private void ApplyFadeToRenderer()
    {
        EnsureInit();
        if (runeSprite == null) return;

        runeSprite.GetPropertyBlock(mpb);
        mpb.SetFloat(FadeId, fade);
        runeSprite.SetPropertyBlock(mpb);
    }
}
