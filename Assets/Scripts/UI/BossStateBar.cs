using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 跨场景 Boss 状态条 UI 视图控制器：
/// 由 UImanager 统一监听 EventBus 并控制显隐（BossUI 物体默认可保持未激活状态）。
/// </summary>
public class BossStateBar : MonoBehaviour
{
    [Header("血条 UI")]
    public Image healthImage;
    public Image delayHealthImage;
    public float delaySpeed = 0.25f;

    [Header("架势条 UI")]
    public Image postureImage;

    [Header("淡入淡出")]
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 0.5f;

    private CanvasGroup canvasGroup;
    private Character currentBoss;
    private bool isHiding;

    private void Awake()
    {
        EnsureCanvasGroup();

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        if (healthImage != null) healthImage.fillAmount = 1f;
        if (delayHealthImage != null) delayHealthImage.fillAmount = 1f;
        if (postureImage != null) postureImage.fillAmount = 0f;
    }

    private void OnDisable()
    {
        isHiding = false;
        UnbindCurrentBoss();
        if (canvasGroup != null) canvasGroup.DOKill();
        if (postureImage != null) postureImage.DOKill();
    }

    private void Update()
    {
        if (healthImage != null && delayHealthImage != null && healthImage.fillAmount < delayHealthImage.fillAmount)
        {
            delayHealthImage.fillAmount = Mathf.MoveTowards(
                delayHealthImage.fillAmount,
                healthImage.fillAmount,
                Time.deltaTime * delaySpeed);
        }
    }

    private void OnDestroy()
    {
        isHiding = false;
        UnbindCurrentBoss();
        if (canvasGroup != null) canvasGroup.DOKill();
        if (postureImage != null) postureImage.DOKill();
    }

    public void Show(Character bossCharacter, PostureSystem bossPosture)
    {
        UnbindCurrentBoss();
        if (bossCharacter == null) return;

        isHiding = false;

        bool wasActive = gameObject.activeSelf;
        if (!wasActive)
        {
            gameObject.SetActive(true);
        }

        EnsureCanvasGroup();

        currentBoss = bossCharacter;
        currentBoss.OnHealthChange += HandleHealthChange;
        currentBoss.OnDeath += HandleBossDeath;

        float healthRatio = currentBoss.maxHealth > 0f
            ? Mathf.Clamp01(currentBoss.currentHealth / currentBoss.maxHealth)
            : 1f;
        if (healthImage != null) healthImage.fillAmount = healthRatio;
        if (delayHealthImage != null) delayHealthImage.fillAmount = healthRatio;

        float postureRatio = bossPosture != null && bossPosture.maxPosture > 0f
            ? Mathf.Clamp01(bossPosture.currentPosture / bossPosture.maxPosture)
            : 0f;
        if (postureImage != null)
        {
            postureImage.DOKill();
            postureImage.fillAmount = postureRatio;
        }

        canvasGroup.DOKill();
        if (fadeInDuration > 0f)
        {
            if (!wasActive)
            {
                canvasGroup.alpha = 0f;
            }
            canvasGroup.DOFade(1f, fadeInDuration);
        }
        else
        {
            canvasGroup.alpha = 1f;
        }
    }

    public void HandlePostureChange(PoseChangeEvent e)
    {
        if (!gameObject.activeInHierarchy || currentBoss == null || e.character != currentBoss || postureImage == null || e.maxPosture <= 0f)
        {
            return;
        }

        float ratio = Mathf.Clamp01(e.targetPosture / e.maxPosture);
        postureImage.DOKill();
        if (e.duration > 0f)
        {
            postureImage.DOFillAmount(ratio, e.duration);
        }
        else
        {
            postureImage.fillAmount = ratio;
        }
    }

    public void Hide(bool immediate = false)
    {
        UnbindCurrentBoss();

        if (postureImage != null) postureImage.DOKill();

        if (!gameObject.activeSelf)
        {
            isHiding = false;
            return;
        }

        EnsureCanvasGroup();

        if (immediate || fadeOutDuration <= 0f)
        {
            isHiding = false;
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
            return;
        }

        if (isHiding) return;

        isHiding = true;
        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, fadeOutDuration).OnComplete(() =>
        {
            isHiding = false;
            gameObject.SetActive(false);
        });
    }

    private void EnsureCanvasGroup()
    {
        if (canvasGroup != null) return;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void HandleHealthChange(float current, float max)
    {
        if (healthImage == null || max <= 0f) return;

        healthImage.fillAmount = Mathf.Clamp01(current / max);
        if (delayHealthImage != null && delayHealthImage.fillAmount < healthImage.fillAmount)
        {
            delayHealthImage.fillAmount = healthImage.fillAmount;
        }
    }

    private void HandleBossDeath() => Hide();

    private void UnbindCurrentBoss()
    {
        if (currentBoss == null) return;

        currentBoss.OnHealthChange -= HandleHealthChange;
        currentBoss.OnDeath -= HandleBossDeath;
        currentBoss = null;
    }
}

// TODO：修复存档系统