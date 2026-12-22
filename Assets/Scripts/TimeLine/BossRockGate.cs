using DG.Tweening;
using UnityEngine;

/// <summary>
/// Boss 战拦路石控制器：
/// 出现时从上方砸落到阻挡位置并触发震屏；消失时先关闭碰撞体再播放发光溶解效果。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BossRockGate : MonoBehaviour
{
    [Header("砸落出现")]
    public Vector3 dropOffset = new Vector3(0f, 5f, 0f);
    [Min(0f)] public float dropDuration = 0.35f;
    public Ease dropEase = Ease.InQuad;
    [Min(0f)] public float cameraShakeForce = 2f;

    [Header("溶解消失")]
    public string fadePropertyName = "_Fade";
    [Min(0f)] public float dissolveDuration = 1.0f;
    public Ease dissolveEase = Ease.InOutSine;
    public bool hideOnAwake = true;

    private SpriteRenderer spriteRenderer;
    private Collider2D[] colliders;
    private MaterialPropertyBlock propertyBlock;
    private int fadePropertyId;
    private Vector3 closedPosition;
    private float currentFade = 1f;
    private Tween activeTween;
    private bool initialized;
    private bool isShown;

    private void Awake()
    {
        EnsureInitialized();
        if (hideOnAwake && !isShown)
        {
            Hide(true);
        }
    }

    private void OnDestroy()
    {
        KillActiveTween();
    }

    /// <summary>
    /// 砸落出现并开启阻挡碰撞。
    /// </summary>
    public void Show()
    {
        EnsureInitialized();
        isShown = true;
        KillActiveTween();

        gameObject.SetActive(true);
        SetFade(1f);
        SetCollidersEnabled(true);

        if (dropDuration <= 0f)
        {
            transform.position = closedPosition;
            TriggerLandingShake();
            return;
        }

        transform.position = closedPosition + dropOffset;
        activeTween = transform.DOMove(closedPosition, dropDuration)
            .SetEase(dropEase)
            .OnComplete(() =>
            {
                activeTween = null;
                TriggerLandingShake();
            });
    }

    /// <summary>
    /// 关闭碰撞体并溶解消失（immediate 为 true 时立即隐藏并复位）。
    /// </summary>
    public void Hide(bool immediate = false)
    {
        EnsureInitialized();
        isShown = false;
        KillActiveTween();

        SetCollidersEnabled(false);

        if (immediate || !gameObject.activeInHierarchy || dissolveDuration <= 0f)
        {
            SetFade(0f);
            transform.position = closedPosition;
            gameObject.SetActive(false);
            return;
        }

        activeTween = DOTween.To(() => currentFade, SetFade, 0f, dissolveDuration)
            .SetEase(dissolveEase)
            .OnComplete(() =>
            {
                activeTween = null;
                transform.position = closedPosition;
                gameObject.SetActive(false);
            });
    }

    [ContextMenu("Test Show")]
    private void ContextTestShow()
    {
        if (!Application.isPlaying) return;
        Show();
    }

    [ContextMenu("Test Hide")]
    private void ContextTestHide()
    {
        if (!Application.isPlaying) return;
        Hide(false);
    }

    private void EnsureInitialized()
    {
        if (initialized) return;

        closedPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        colliders = GetComponents<Collider2D>();
        fadePropertyId = Shader.PropertyToID(string.IsNullOrEmpty(fadePropertyName) ? "_Fade" : fadePropertyName);
        propertyBlock = new MaterialPropertyBlock();
        initialized = true;
    }

    private void SetFade(float value)
    {
        currentFade = Mathf.Clamp01(value);
        if (spriteRenderer == null) return;

        if (spriteRenderer.sharedMaterial != null && spriteRenderer.sharedMaterial.HasProperty(fadePropertyId))
        {
            spriteRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(fadePropertyId, currentFade);
            spriteRenderer.SetPropertyBlock(propertyBlock);
        }
        else
        {
            Color color = spriteRenderer.color;
            color.a = currentFade;
            spriteRenderer.color = color;
        }
    }

    private void SetCollidersEnabled(bool enabled)
    {
        if (colliders == null) return;

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = enabled;
            }
        }
    }

    private void TriggerLandingShake()
    {
        if (cameraShakeForce > 0f)
        {
            EventBus<HeavyAtkCameraShakeEvent>.Raise(new HeavyAtkCameraShakeEvent { Force = cameraShakeForce });
        }
    }

    private void KillActiveTween()
    {
        if (activeTween != null && activeTween.IsActive())
        {
            activeTween.Kill();
        }
        activeTween = null;
    }
}
