using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UGUI 符文发光溶解表现组件：
/// 为当前 Image 创建独立材质实例驱动 _Fade，并在显现时同步控制点缀粒子系统。
/// </summary>
public class UIRuneDissolveVisual : MonoBehaviour
{
    [Header("表现引用")]
    [SerializeField] private Image targetImage;
    [SerializeField] private ParticleSystem activatedParticles;

    [Header("溶解参数")]
    [SerializeField] private string fadePropertyName = "_Fade";
    [Min(0f)] [SerializeField] private float revealDelay = 0.15f;
    [Min(0f)] [SerializeField] private float revealDuration = 1.2f;
    [SerializeField] private Ease revealEase = Ease.Linear;
    [SerializeField] private bool playParticlesOnStart = false;
    [SerializeField] private bool hideOnAwake = true;

    private Material runtimeMaterial;
    private int fadePropertyId;
    private float currentFade = 1f;
    private Tween fadeTween;
    private bool initialized;

    private void Awake()
    {
        EnsureInitialized();
        if (hideOnAwake)
        {
            ResetImmediate();
        }
    }

    private void OnDisable()
    {
        KillFadeTween();
        if (activatedParticles != null)
        {
            activatedParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnDestroy()
    {
        KillFadeTween();
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }
    }

    /// <summary>
    /// 立即重置为隐藏状态（_Fade = 0）并停止清除粒子。
    /// </summary>
    public void ResetImmediate()
    {
        EnsureInitialized();
        KillFadeTween();
        SetFade(0f);

        if (activatedParticles != null)
        {
            activatedParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    /// <summary>
    /// 从 _Fade = 0 发光溶解显现到 1，并按配置时机播放粒子。
    /// </summary>
    public void PlayReveal(Action onComplete = null)
    {
        EnsureInitialized();
        KillFadeTween();
        SetFade(0f);

        if (playParticlesOnStart && activatedParticles != null)
        {
            activatedParticles.Play(true);
        }

        if (revealDuration <= 0f)
        {
            SetFade(1f);
            if (!playParticlesOnStart && activatedParticles != null)
            {
                activatedParticles.Play(true);
            }
            onComplete?.Invoke();
            return;
        }

        fadeTween = DOTween.To(() => currentFade, SetFade, 1f, revealDuration)
            .SetDelay(revealDelay)
            .SetEase(revealEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                fadeTween = null;
                if (!playParticlesOnStart && activatedParticles != null)
                {
                    activatedParticles.Play(true);
                }
                onComplete?.Invoke();
            });
    }

    /// <summary>
    /// 直接设置溶解进度（0 = 隐藏，1 = 完全显示）。
    /// </summary>
    public void SetFade(float value)
    {
        EnsureInitialized();
        currentFade = Mathf.Clamp01(value);

        if (targetImage == null) return;

        if (runtimeMaterial != null && runtimeMaterial.HasProperty(fadePropertyId))
        {
            runtimeMaterial.SetFloat(fadePropertyId, currentFade);
        }
        else
        {
            Color c = targetImage.color;
            c.a = currentFade;
            targetImage.color = c;
        }
    }

    [ContextMenu("Test Reveal")]
    private void ContextTestReveal()
    {
        if (!Application.isPlaying) return;
        PlayReveal();
    }

    [ContextMenu("Test Reset")]
    private void ContextTestReset()
    {
        if (!Application.isPlaying) return;
        ResetImmediate();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;

        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }

        fadePropertyId = Shader.PropertyToID(string.IsNullOrEmpty(fadePropertyName) ? "_Fade" : fadePropertyName);

        if (targetImage != null && targetImage.material != null && targetImage.material != targetImage.defaultMaterial)
        {
            runtimeMaterial = new Material(targetImage.material);
            targetImage.material = runtimeMaterial;
        }

        initialized = true;
    }

    private void KillFadeTween()
    {
        if (fadeTween != null && fadeTween.IsActive())
        {
            fadeTween.Kill();
        }
        fadeTween = null;
    }
}
