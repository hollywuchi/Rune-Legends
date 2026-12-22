using System.Collections;
using UnityEngine;
using Cinemachine;

public class CameraControl : MonoBehaviour
{
    public static bool IsPostureBreakSlowMoActive { get; private set; }

    private CinemachineConfiner2D confiner2D;
    private CinemachineVirtualCamera vcam;

    // 获取脉冲源
    public CinemachineImpulseSource blockImpulseSource;
    public CinemachineImpulseSource heavyAtkImpulseSource;

    [Header("破防特写与慢动作")]
    [Tooltip("特写时的正交镜头尺寸（默认镜头一般为9，越小越近）")]
    public float closeUpOrthoSize = 6.2f;
    [Tooltip("破防瞬间的短暂顿帧时长（秒，不受时间缩放影响）")]
    public float breakHitStopDuration = 0.04f;
    [Tooltip("镜头拉近时长（秒，不受时间缩放影响）")]
    public float zoomInDuration = 0.14f;
    [Tooltip("特写与慢动作保持时长（秒，不受时间缩放影响）")]
    public float holdDuration = 0.45f;
    [Tooltip("镜头拉回与时间恢复时长（秒，不受时间缩放影响）")]
    public float zoomOutDuration = 0.28f;
    [Range(0.05f, 1f)]
    [Tooltip("慢动作时间缩放倍率")]
    public float slowMotionTimeScale = 0.18f;
    [Range(0f, 1f)]
    [Tooltip("镜头焦点偏向敌人的权重（0=玩家，1=敌人）")]
    public float enemyFocusWeight = 0.75f;
    [Tooltip("破防瞬间的镜头震动力度")]
    public float postureBreakShakeForce = 0.45f;

    private EventBinding<BlockCameraShakeEvent> blockCameraEventBinding;
    private EventBinding<HeavyAtkCameraShakeEvent> heavyAtkCameraShakeEventBinding;
    private EventBinding<AfterSceneLoadEvent> afterSceneLoadEventBinding;
    private EventBinding<EnemyPostureBrokenEvent> enemyPostureBrokenEventBinding;
    private EventBinding<SceneUnloadEvent> sceneUnloadEventBinding;
    private EventBinding<BackToMenuEvent> backToMenuEventBinding;

    private Coroutine postureBreakCoroutine;
    private Transform focusProxy;
    private Transform baseFollow;
    private float baseOrthoSize;
    private float defaultFixedDeltaTime;
    private CinemachineBrain cachedBrain;
    private bool baseBrainIgnoreTimeScale;
    private bool isCloseUpActive;

    private void Awake()
    {
        confiner2D = GetComponent<CinemachineConfiner2D>();
        vcam = GetComponent<CinemachineVirtualCamera>();
        defaultFixedDeltaTime = Time.fixedDeltaTime > 0f ? Time.fixedDeltaTime : 0.02f;

        if (vcam != null)
        {
            baseFollow = vcam.m_Follow;
            baseOrthoSize = vcam.m_Lens.OrthographicSize;
        }

        if (confiner2D != null) OnFindBound();
    }

    private void OnEnable()
    {
        blockCameraEventBinding = new EventBinding<BlockCameraShakeEvent>(OnBlockShake);
        afterSceneLoadEventBinding = new EventBinding<AfterSceneLoadEvent>(OnFindBound);
        heavyAtkCameraShakeEventBinding = new EventBinding<HeavyAtkCameraShakeEvent>(OnHeavyAtkShake);
        enemyPostureBrokenEventBinding = new EventBinding<EnemyPostureBrokenEvent>(OnEnemyPostureBroken);
        sceneUnloadEventBinding = new EventBinding<SceneUnloadEvent>(CancelPostureBreakEffect);
        backToMenuEventBinding = new EventBinding<BackToMenuEvent>(CancelPostureBreakEffect);

        EventBus<BlockCameraShakeEvent>.Register(blockCameraEventBinding);
        EventBus<AfterSceneLoadEvent>.Register(afterSceneLoadEventBinding);
        EventBus<HeavyAtkCameraShakeEvent>.Register(heavyAtkCameraShakeEventBinding);
        EventBus<EnemyPostureBrokenEvent>.Register(enemyPostureBrokenEventBinding);
        EventBus<SceneUnloadEvent>.Register(sceneUnloadEventBinding);
        EventBus<BackToMenuEvent>.Register(backToMenuEventBinding);
    }

    private void OnDisable()
    {
        CancelPostureBreakEffect();

        EventBus<BlockCameraShakeEvent>.Deregister(blockCameraEventBinding);
        EventBus<AfterSceneLoadEvent>.Deregister(afterSceneLoadEventBinding);
        EventBus<HeavyAtkCameraShakeEvent>.Deregister(heavyAtkCameraShakeEventBinding);
        EventBus<EnemyPostureBrokenEvent>.Deregister(enemyPostureBrokenEventBinding);
        EventBus<SceneUnloadEvent>.Deregister(sceneUnloadEventBinding);
        EventBus<BackToMenuEvent>.Deregister(backToMenuEventBinding);
    }

    private void OnDestroy()
    {
        if (focusProxy != null)
            Destroy(focusProxy.gameObject);
    }

    private void OnFindBound()
    {
        FindCameraBounds();
    }

    /// <summary>
    /// 实现震动效果（官方函数）
    /// </summary>
    private void OnBlockShake(BlockCameraShakeEvent e) => blockImpulseSource.GenerateImpulse(e.Force);
    private void OnHeavyAtkShake(HeavyAtkCameraShakeEvent e) => heavyAtkImpulseSource.GenerateImpulse(e.Force);

    private void OnEnemyPostureBroken(EnemyPostureBrokenEvent e)
    {
        if (vcam == null)
            vcam = GetComponent<CinemachineVirtualCamera>();
        if (vcam == null) return;

        if (!isCloseUpActive)
        {
            baseFollow = vcam.m_Follow;
            baseOrthoSize = vcam.m_Lens.OrthographicSize;
            cachedBrain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (cachedBrain != null)
                baseBrainIgnoreTimeScale = cachedBrain.m_IgnoreTimeScale;
        }
        else if (postureBreakCoroutine != null)
        {
            StopCoroutine(postureBreakCoroutine);
            postureBreakCoroutine = null;
        }

        if (heavyAtkImpulseSource != null && postureBreakShakeForce > 0f)
            heavyAtkImpulseSource.GenerateImpulse(postureBreakShakeForce);

        postureBreakCoroutine = StartCoroutine(PostureBreakCloseUpRoutine(e.target, e.focusPosition));
    }

    private IEnumerator PostureBreakCloseUpRoutine(Transform enemyTarget, Vector3 initialFocusPos)
    {
        isCloseUpActive = true;
        IsPostureBreakSlowMoActive = true;

        EnsureFocusProxy();

        if (cachedBrain != null)
            cachedBrain.m_IgnoreTimeScale = true;

        Vector3 startFocusPos = vcam.m_Follow != null ? vcam.m_Follow.position : initialFocusPos;
        focusProxy.position = new Vector3(startFocusPos.x, startFocusPos.y, 0f);
        vcam.m_Follow = focusProxy;

        float startOrtho = vcam.m_Lens.OrthographicSize;
        float targetOrtho = Mathf.Min(baseOrthoSize, closeUpOrthoSize);
        Collider2D enemyCollider = enemyTarget != null ? enemyTarget.GetComponent<Collider2D>() : null;
        Vector3 lastEnemyPos = initialFocusPos;

        // 1. 破防瞬间短暂顿帧，增强打击感
        if (breakHitStopDuration > 0f)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(breakHitStopDuration);
        }

        // 2. 进入慢动作并快速拉近特写
        ApplyTimeScale(slowMotionTimeScale);
        float zoomInTime = Mathf.Max(0.01f, zoomInDuration);
        float elapsed = 0f;

        while (elapsed < zoomInTime)
        {
            if (IsExternallyPaused())
            {
                yield return null;
                continue;
            }

            ApplyTimeScale(slowMotionTimeScale);
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / zoomInTime);
            float eased = 1f - Mathf.Pow(1f - t, 3f); // OutCubic

            Vector3 desiredFocus = ComputeFocusPoint(enemyTarget, enemyCollider, ref lastEnemyPos);
            focusProxy.position = Vector3.Lerp(startFocusPos, desiredFocus, eased);
            vcam.m_Lens.OrthographicSize = Mathf.Lerp(startOrtho, targetOrtho, eased);

            yield return null;
        }

        // 3. 保持特写与慢动作，持续微调焦点跟随敌人
        float holdElapsed = 0f;
        while (holdElapsed < holdDuration)
        {
            if (IsExternallyPaused())
            {
                yield return null;
                continue;
            }

            ApplyTimeScale(slowMotionTimeScale);
            holdElapsed += Time.unscaledDeltaTime;

            Vector3 desiredFocus = ComputeFocusPoint(enemyTarget, enemyCollider, ref lastEnemyPos);
            focusProxy.position = Vector3.Lerp(focusProxy.position, desiredFocus, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
            vcam.m_Lens.OrthographicSize = targetOrtho;

            yield return null;
        }

        // 4. 平滑拉回镜头并恢复时间流速
        Vector3 releaseFocusStart = focusProxy.position;
        float zoomOutTime = Mathf.Max(0.01f, zoomOutDuration);
        float outElapsed = 0f;

        while (outElapsed < zoomOutTime)
        {
            if (IsExternallyPaused())
            {
                yield return null;
                continue;
            }

            outElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(outElapsed / zoomOutTime);
            float eased = t * t * (3f - 2f * t); // SmoothStep

            Vector3 returnPos = baseFollow != null ? baseFollow.position : releaseFocusStart;
            focusProxy.position = Vector3.Lerp(releaseFocusStart, returnPos, eased);
            vcam.m_Lens.OrthographicSize = Mathf.Lerp(targetOrtho, baseOrthoSize, eased);

            float currentScale = Mathf.Lerp(slowMotionTimeScale, 1f, eased);
            ApplyTimeScale(currentScale);

            yield return null;
        }

        RestoreCameraAndTime(restoreTimeScale: !IsExternallyPaused());
        postureBreakCoroutine = null;
    }

    private Vector3 ComputeFocusPoint(Transform enemyTarget, Collider2D enemyCollider, ref Vector3 lastEnemyPos)
    {
        if (enemyTarget != null)
        {
            lastEnemyPos = enemyCollider != null ? enemyCollider.bounds.center : enemyTarget.position + Vector3.up;
        }

        Vector3 targetPoint = lastEnemyPos;
        if (baseFollow != null)
            targetPoint = Vector3.Lerp(baseFollow.position, lastEnemyPos, enemyFocusWeight);

        targetPoint.z = 0f;
        return targetPoint;
    }

    private void EnsureFocusProxy()
    {
        if (focusProxy != null) return;

        var proxyObj = new GameObject("CameraCloseUpFocusProxy");
        proxyObj.hideFlags = HideFlags.HideAndDontSave;
        if (transform.parent != null)
            proxyObj.transform.SetParent(transform.parent, false);
        focusProxy = proxyObj.transform;
    }

    private void ApplyTimeScale(float scale)
    {
        Time.timeScale = scale;
        Time.fixedDeltaTime = Mathf.Max(0.002f, defaultFixedDeltaTime * scale);
    }

    private static bool IsExternallyPaused()
    {
        return Mathf.Approximately(Time.timeScale, 0f);
    }

    private void CancelPostureBreakEffect()
    {
        if (postureBreakCoroutine != null)
        {
            StopCoroutine(postureBreakCoroutine);
            postureBreakCoroutine = null;
        }

        if (isCloseUpActive)
            RestoreCameraAndTime(restoreTimeScale: !IsExternallyPaused());
    }

    private void RestoreCameraAndTime(bool restoreTimeScale)
    {
        if (vcam != null)
        {
            if (baseFollow != null)
                vcam.m_Follow = baseFollow;
            if (baseOrthoSize > 0f)
                vcam.m_Lens.OrthographicSize = baseOrthoSize;
        }

        if (cachedBrain != null)
            cachedBrain.m_IgnoreTimeScale = baseBrainIgnoreTimeScale;

        if (restoreTimeScale)
            Time.timeScale = 1f;

        Time.fixedDeltaTime = defaultFixedDeltaTime;
        isCloseUpActive = false;
        IsPostureBreakSlowMoActive = false;
    }

    /// <summary>
    /// 找到这个场景中的边界碰撞体
    /// </summary>
    private void FindCameraBounds()
    {
        var obj = GameObject.FindGameObjectWithTag("Bounds");
        if (obj == null) return;

        confiner2D.m_BoundingShape2D = obj.GetComponent<Collider2D>();

        // 在新加载出一个场景的边界的时候，要先清除上一个边界的形状缓存，才能应用下一个边界
        confiner2D.InvalidateCache();
    }
}