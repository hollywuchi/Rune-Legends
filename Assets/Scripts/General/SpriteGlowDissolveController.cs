using System.Collections;
using UnityEngine;

/// <summary>
/// 控制 SpriteGlowDissolve 材质的发光溶解渐显/渐隐进度，并同步启停点缀粒子。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteGlowDissolveController : MonoBehaviour
{
    private static readonly int FadePropertyId = Shader.PropertyToID("_Fade");

    [Header("溶解参数")]
    [Min(0f)]
    [SerializeField] private float duration = 1.2f;
    [SerializeField] private AnimationCurve easeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private bool hideOnStart = true;

    [Header("粒子点缀（可选）")]
    [SerializeField] private ParticleSystem accentParticles;

    private SpriteRenderer spriteRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Coroutine transitionCoroutine;
    private float currentFade = 1f;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void Start()
    {
        if (hideOnStart)
        {
            SetFade(0f);
        }
    }

    private void OnDisable()
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }
    }

    /// <summary>
    /// 从当前状态发光渐显到完全显示。
    /// </summary>
    public void PlayReveal()
    {
        StartTransition(1f);
    }

    /// <summary>
    /// 从当前状态发光溶解到完全隐藏。
    /// </summary>
    public void PlayDissolve()
    {
        StartTransition(0f);
    }

    /// <summary>
    /// 直接设置溶解进度（0 = 完全隐藏，1 = 完全显示）。
    /// </summary>
    public void SetFade(float value)
    {
        EnsureInitialized();
        currentFade = Mathf.Clamp01(value);
        spriteRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetFloat(FadePropertyId, currentFade);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }

    [ContextMenu("Test Reveal")]
    private void ContextTestReveal()
    {
        if (!Application.isPlaying)
        {
            SetFade(1f);
            return;
        }
        SetFade(0f);
        PlayReveal();
    }

    [ContextMenu("Test Dissolve")]
    private void ContextTestDissolve()
    {
        if (!Application.isPlaying)
        {
            SetFade(0f);
            return;
        }
        SetFade(1f);
        PlayDissolve();
    }

    private void EnsureInitialized()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();
    }

    private void StartTransition(float targetFade)
    {
        EnsureInitialized();
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        if (duration <= 0f)
        {
            SetFade(targetFade);
            return;
        }

        transitionCoroutine = StartCoroutine(TransitionRoutine(currentFade, targetFade));
    }

    private IEnumerator TransitionRoutine(float fromFade, float toFade)
    {
        if (accentParticles != null)
            accentParticles.Play(true);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            float curved = easeCurve != null ? easeCurve.Evaluate(normalized) : normalized;
            SetFade(Mathf.LerpUnclamped(fromFade, toFade, curved));
            yield return null;
        }

        SetFade(toFade);

        if (accentParticles != null)
            accentParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        transitionCoroutine = null;
    }
}
