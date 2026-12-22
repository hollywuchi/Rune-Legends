using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class Sign : MonoBehaviour, ISaveable
{
    private const string SaveKeyPrefix = "Sign_Completed_";

    // 运行时已完成集合：保证未存档前切场景来回走也不会重复触发
    private static readonly HashSet<string> completedKeys = new HashSet<string>();
    private static SignSaveBridge saveBridge;
    private static EventBinding<NewGameEvent> newGameBinding;
    private static EventBinding<BackToMenuEvent> backToMenuBinding;

    [Header("要检测的 InputSystem 行为")] public InputActionReference actionRef;

    [Header("显示设置")]
    [Min(0f)] public float fadeDuration = 0.3f;
    [Tooltip("当 Action Ref 为空（纯文本提示）时，自动显示多少秒后消失")]
    [Min(0f)] public float displayDuration = 3f;

    [Header("下一个提示")] public Sign nextSign;

    public event Action OnCompleted;

    private CanvasGroup group;
    [HideInInspector] public Collider2D triggerCol;
    private bool isComplete;
    private bool isListening;
    private bool isShowing;
    private Coroutine autoHideRoutine;
    private Coroutine activateNextRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        completedKeys.Clear();
        if (newGameBinding != null)
        {
            EventBus<NewGameEvent>.Deregister(newGameBinding);
            newGameBinding = null;
        }

        if (backToMenuBinding != null)
        {
            EventBus<BackToMenuEvent>.Deregister(backToMenuBinding);
            backToMenuBinding = null;
        }

        saveBridge = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitPersistenceBridge()
    {
        EnsureBridgeRegistered();
    }

    private static void EnsureBridgeRegistered()
    {
        if (newGameBinding == null)
        {
            newGameBinding = new EventBinding<NewGameEvent>(ClearSessionCache);
            EventBus<NewGameEvent>.Register(newGameBinding);
        }

        if (backToMenuBinding == null)
        {
            backToMenuBinding = new EventBinding<BackToMenuEvent>(ClearSessionCache);
            EventBus<BackToMenuEvent>.Register(backToMenuBinding);
        }

        if (SaveManager.instance != null)
        {
            saveBridge ??= new SignSaveBridge();
            SaveManager.instance.RegisterSaveData(saveBridge);
        }
    }

    private static void ClearSessionCache()
    {
        completedKeys.Clear();
    }

    private void Awake()
    {
        EnsureComponents();

        if (group != null)
            group.alpha = 0f;
    }

    private void EnsureComponents()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();
        if (triggerCol == null)
            triggerCol = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        EnsureBridgeRegistered();
        ((ISaveable)this).RegisterSaveData();

        if (completedKeys.Contains(GetSaveKey()))
        {
            ApplyCompletedState(immediate: true);
        }
    }

    private void OnDisable()
    {
        isShowing = false;
        StopListening();
        StopAutoHideTimer();
        StopActivateNextRoutine();
        if (group != null)
            group.DOKill();

        ((ISaveable)this).UnRegisterSaveData();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isComplete || !other.CompareTag("Player")) return;

        ShowAndListen();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (isComplete || !other.CompareTag("Player")) return;

        // 纯文本计时提示正在倒计时中，不因离开碰撞体而提前打断，等待计时结束自动消失
        if (IsPureTextPrompt() && autoHideRoutine != null) return;

        isShowing = false;
        StopListening();

        if (group != null)
        {
            group.DOKill();
            group.DOFade(0f, fadeDuration);
        }
    }

    private void ShowAndListen()
    {
        if (isComplete || isShowing) return;

        EnsureComponents();
        isShowing = true;

        if (group != null)
        {
            group.DOKill();
            group.DOFade(1f, fadeDuration);
        }

        if (IsPureTextPrompt())
        {
            StartAutoHideTimer();
        }
        else
        {
            StartListening();
        }
    }

    private void OnActionPerformed(InputAction.CallbackContext ctx)
    {
        CompleteSign();
    }

    private void CompleteSign()
    {
        if (isComplete) return;

        completedKeys.Add(GetSaveKey());
        ApplyCompletedState(immediate: false);

        if (nextSign != null && !nextSign.isComplete)
        {
            StopActivateNextRoutine();
            activateNextRoutine = StartCoroutine(CoActivateNextSign());
        }

        OnCompleted?.Invoke();
    }

    private IEnumerator CoActivateNextSign()
    {
        // 等当前提示淡出完毕再启用下一个提示，防止两个重叠文字糊在一起，也避免同一按键连带误触发
        float delay = Mathf.Max(fadeDuration, 0.05f);
        yield return new WaitForSeconds(delay);

        activateNextRoutine = null;
        if (nextSign != null && !nextSign.isComplete)
        {
            nextSign.ActivateFromPreviousSign();
        }
    }

    private void StopActivateNextRoutine()
    {
        if (activateNextRoutine != null)
        {
            StopCoroutine(activateNextRoutine);
            activateNextRoutine = null;
        }
    }

    /// <summary>
    /// 由上一个提示完成后调用：兼容“物体默认未激活”和“仅禁用 Collider2D”两种配置，
    /// 如果玩家此时已经站在本提示区域内，会直接显示并开始监听。
    /// </summary>
    public void ActivateFromPreviousSign()
    {
        if (isComplete) return;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        EnsureComponents();

        if (triggerCol != null)
            triggerCol.enabled = true;

        Physics2D.SyncTransforms();
        if (IsPlayerOverlapping())
        {
            ShowAndListen();
        }
    }

    private bool IsPlayerOverlapping()
    {
        if (triggerCol == null) return false;

        var results = new List<Collider2D>();
        var filter = new ContactFilter2D { useTriggers = true };
        int count = triggerCol.OverlapCollider(filter, results);
        for (int i = 0; i < count; i++)
        {
            if (results[i] != null && results[i].CompareTag("Player"))
                return true;
        }
        return false;
    }

    private bool IsPureTextPrompt()
    {
        return actionRef == null || actionRef.action == null;
    }

    private void StartAutoHideTimer()
    {
        if (autoHideRoutine != null) return;
        autoHideRoutine = StartCoroutine(CoAutoHideAfterDelay());
    }

    private void StopAutoHideTimer()
    {
        if (autoHideRoutine != null)
        {
            StopCoroutine(autoHideRoutine);
            autoHideRoutine = null;
        }
    }

    private IEnumerator CoAutoHideAfterDelay()
    {
        if (displayDuration > 0f)
        {
            yield return new WaitForSeconds(displayDuration);
        }

        autoHideRoutine = null;
        CompleteSign();
    }

    private void ApplyCompletedState(bool immediate)
    {
        isComplete = true;
        isShowing = false;
        StopListening();
        StopAutoHideTimer();

        if (triggerCol != null)
            triggerCol.enabled = false;

        if (group != null)
        {
            group.DOKill();
            if (immediate || fadeDuration <= 0f)
                group.alpha = 0f;
            else
                group.DOFade(0f, fadeDuration);
        }
    }

    private void ResetUncompletedState()
    {
        isComplete = false;
        isShowing = false;
        StopListening();
        StopAutoHideTimer();
        StopActivateNextRoutine();

        if (triggerCol != null)
            triggerCol.enabled = true;

        if (group != null)
        {
            group.DOKill();
            group.alpha = 0f;
        }
    }

    private void StartListening()
    {
        if (isListening || actionRef == null || actionRef.action == null) return;

        actionRef.action.Enable();
        actionRef.action.performed += OnActionPerformed;
        isListening = true;
    }

    private void StopListening()
    {
        if (!isListening || actionRef == null || actionRef.action == null) return;

        actionRef.action.performed -= OnActionPerformed;
        isListening = false;
    }

    private string GetSaveKey()
    {
        var def = GetSaveID();
        if (def != null && !string.IsNullOrEmpty(def.ID))
            return def.ID;

        return $"{gameObject.scene.name}_{gameObject.name}_{transform.position.x:F2}_{transform.position.y:F2}";
    }

    #region ISaveable 存档接口实现

    public DataDefination GetSaveID()
    {
        return GetComponent<DataDefination>();
    }

    public void GetSaveData(Data data)
    {
        if (data == null) return;
        data.SetBool(SaveKeyPrefix + GetSaveKey(), isComplete);
    }

    public void loadData(Data data)
    {
        if (data == null) return;

        string key = GetSaveKey();
        bool savedComplete = completedKeys.Contains(key) ||
                             (data.TryGetBool(SaveKeyPrefix + key, out bool val) && val);

        if (savedComplete)
        {
            completedKeys.Add(key);
            ApplyCompletedState(immediate: true);
        }
        else
        {
            ResetUncompletedState();
        }
    }

    #endregion

    /// <summary>
    /// 全局存档桥接器：确保即使玩家在其他没有 Sign 的场景存档，
    /// 之前已完成的所有 Sign 状态也会一并写入存档并在读档时恢复。
    /// </summary>
    private sealed class SignSaveBridge : ISaveable
    {
        public DataDefination GetSaveID() => null;

        public void GetSaveData(Data data)
        {
            if (data == null) return;

            foreach (string key in completedKeys)
            {
                data.SetBool(SaveKeyPrefix + key, true);
            }
        }

        public void loadData(Data data)
        {
            if (data == null || data.boolSaveData == null) return;

            foreach (var kvp in data.boolSaveData)
            {
                if (kvp.Value && kvp.Key.StartsWith(SaveKeyPrefix, StringComparison.Ordinal))
                {
                    string key = kvp.Key.Substring(SaveKeyPrefix.Length);
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        completedKeys.Add(key);
                    }
                }
            }
        }
    }
}