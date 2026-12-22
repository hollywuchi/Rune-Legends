using DG.Tweening;
using UnityEngine;

/// <summary>
/// 控制玩家 PlayerFlash ShaderGraph 的全身 HDR 爆闪与斜向流光扫过效果（基于 MaterialPropertyBlock）。
/// 可复用于蓄力完成提示、受击闪白、弹反高光等。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerFlashController : MonoBehaviour
{
    private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int ShineColorId = Shader.PropertyToID("_ShineColor");
    private static readonly int ShineProgressId = Shader.PropertyToID("_ShineProgress");
    private static readonly int ShineWidthId = Shader.PropertyToID("_ShineWidth");
    private static readonly int ShineStrengthId = Shader.PropertyToID("_ShineStrength");

    [Header("蓄力完成闪光参数")]
    [ColorUsage(true, true)]
    [SerializeField] private Color chargeFlashColor = new Color(2.8f, 2.4f, 1.2f, 1f);
    [ColorUsage(true, true)]
    [SerializeField] private Color chargeShineColor = new Color(3.6f, 3.3f, 2.1f, 1f);
    [Range(0f, 1f)]
    [SerializeField] private float flashPeakAmount = 0.85f;
    [Range(0f, 1f)]
    [SerializeField] private float holdGlowAmount = 0.18f;
    [Min(0.02f)]
    [SerializeField] private float flashBurstDuration = 0.22f;
    [Min(0.02f)]
    [SerializeField] private float shineSweepDuration = 0.26f;
    [Range(0.05f, 0.5f)]
    [SerializeField] private float shineWidth = 0.2f;

    private SpriteRenderer spriteRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Sequence flashSequence;
    private Tween shineTween;

    private float currentFlashAmount;
    private float currentShineProgress = -0.5f;
    private float currentShineStrength;
    private Color activeFlashColor;
    private Color activeShineColor;

    private void Awake()
    {
        EnsureInitialized();
        activeFlashColor = chargeFlashColor;
        activeShineColor = chargeShineColor;
        ClearFlash();
    }

    private void OnDisable()
    {
        ClearFlash();
    }

    /// <summary>
    /// 播放流光闪击蓄力完成的全身爆闪 + 斜向流光扫过效果，并在持续按住期间维持微弱金光。
    /// </summary>
    public void PlayChargeReadyFlash()
    {
        EnsureInitialized();
        KillTweens();

        activeFlashColor = chargeFlashColor;
        activeShineColor = chargeShineColor;

        // 1. 全身爆闪：快速冲到峰值后回落到蓄满微光
        currentFlashAmount = 0f;
        float riseTime = flashBurstDuration * 0.25f;
        float fallTime = flashBurstDuration * 0.75f;

        flashSequence = DOTween.Sequence().SetUpdate(false);
        flashSequence.Append(
            DOTween.To(() => currentFlashAmount, v =>
            {
                currentFlashAmount = v;
                ApplyBlock();
            }, flashPeakAmount, riseTime).SetEase(Ease.OutQuad));
        flashSequence.Append(
            DOTween.To(() => currentFlashAmount, v =>
            {
                currentFlashAmount = v;
                ApplyBlock();
            }, holdGlowAmount, fallTime).SetEase(Ease.OutCubic));

        // 2. 斜向流光扫过
        currentShineProgress = -0.35f;
        currentShineStrength = 1f;
        ApplyBlock();

        shineTween = DOTween.To(() => currentShineProgress, v =>
        {
            currentShineProgress = v;
            // 在扫过末尾平滑淡出，避免边缘硬切
            float t = Mathf.InverseLerp(-0.35f, 1.65f, v);
            currentShineStrength = t < 0.75f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.75f) / 0.25f);
            ApplyBlock();
        }, 1.65f, shineSweepDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                currentShineStrength = 0f;
                ApplyBlock();
            });
    }

    /// <summary>
    /// 通用短促全身闪光（可用于受击闪白、弹反金光等）。
    /// </summary>
    public void PlayQuickFlash(Color hdrColor, float peakAmount = 0.8f, float duration = 0.14f)
    {
        EnsureInitialized();
        KillTweens();

        activeFlashColor = hdrColor;
        currentFlashAmount = peakAmount;
        currentShineStrength = 0f;
        ApplyBlock();

        flashSequence = DOTween.Sequence().SetUpdate(false);
        flashSequence.Append(
            DOTween.To(() => currentFlashAmount, v =>
            {
                currentFlashAmount = v;
                ApplyBlock();
            }, 0f, Mathf.Max(0.02f, duration)).SetEase(Ease.OutQuad));
    }

    /// <summary>
    /// 立即清除所有闪光与扫光状态。
    /// </summary>
    public void ClearFlash()
    {
        EnsureInitialized();
        KillTweens();

        currentFlashAmount = 0f;
        currentShineProgress = -0.5f;
        currentShineStrength = 0f;
        ApplyBlock();
    }

    private void EnsureInitialized()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();
    }

    private void KillTweens()
    {
        if (flashSequence != null && flashSequence.IsActive())
            flashSequence.Kill();
        flashSequence = null;

        if (shineTween != null && shineTween.IsActive())
            shineTween.Kill();
        shineTween = null;
    }

    private void ApplyBlock()
    {
        if (spriteRenderer == null) return;

        spriteRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(FlashColorId, activeFlashColor);
        propertyBlock.SetFloat(FlashAmountId, currentFlashAmount);
        propertyBlock.SetColor(ShineColorId, activeShineColor);
        propertyBlock.SetFloat(ShineProgressId, currentShineProgress);
        propertyBlock.SetFloat(ShineWidthId, shineWidth);
        propertyBlock.SetFloat(ShineStrengthId, currentShineStrength);
        spriteRenderer.SetPropertyBlock(propertyBlock);
    }
}
