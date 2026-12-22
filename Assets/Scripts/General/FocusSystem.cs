using System;
using UnityEngine;
using UnityEngine.InputSystem.Utilities;


public class FocusSystem : MonoBehaviour
{
    public PlayerConfig config;
    
    [Header("当前专注值")]
    public float currentFocus;
    private float maxFocus;

    [Header("攻击buff层数")]
    public int attackBuffStack;
    public float attackBuffMultiplier = 2f;

    private EventBinding<FocusChangeEvent> focusChangeEventBinding;
    
    private void Awake()
    {
        if (config != null)
        {
            maxFocus = config.maxFocus;
            if (config.attackBuffMultiplier > 0f)
                attackBuffMultiplier = config.attackBuffMultiplier;
        }
    }

    /// <summary>
    /// 计算叠加战意符文（攻击 Buff）后的最终伤害，避免未配置倍率时将伤害归零。
    /// </summary>
    public int GetBuffedDamage(int baseDamage)
    {
        if (attackBuffStack <= 0)
            return baseDamage;

        float perStackMultiplier = (config != null && config.attackBuffMultiplier > 0f)
            ? config.attackBuffMultiplier
            : (attackBuffMultiplier > 0f ? attackBuffMultiplier : 2f);

        return Mathf.Max(baseDamage, Mathf.RoundToInt(baseDamage * attackBuffStack * perStackMultiplier));
    }

    private void OnEnable()
    {
        focusChangeEventBinding = new EventBinding<FocusChangeEvent>(FocusChange);

        EventBus<FocusChangeEvent>.Register(focusChangeEventBinding);
    }

    private void OnDisable()
    {
        EventBus<FocusChangeEvent>.Deregister(focusChangeEventBinding);
    }
    
    /// <summary>
    /// 专注值增减方法
    /// </summary>
    /// <param name="e"></param>
    private void FocusChange(FocusChangeEvent e)
    {
        if (e.isGetFous)
        {
            if(currentFocus >= maxFocus) return;
            currentFocus = Mathf.Min(currentFocus + e.changeFocusCount,maxFocus);
        }
        else
        {
            if(currentFocus < 0) return;
            currentFocus = Mathf.Max(0, currentFocus - e.changeFocusCount);
        }
        
        // 修改完当前值之后顺手同步UI
        EventBus<FocusUIChangeEvent>.Raise(new FocusUIChangeEvent()
            { currentFocus = currentFocus, maxFocus = maxFocus });
    }

    /// <summary>
    /// 直接设置专注值并同步UI（用于读档恢复）
    /// </summary>
    public void SetFocus(float focus)
    {
        if (config != null && maxFocus <= 0f)
        {
            maxFocus = config.maxFocus;
        }

        currentFocus = maxFocus > 0f ? Mathf.Clamp(focus, 0f, maxFocus) : Mathf.Max(0f, focus);
        EventBus<FocusUIChangeEvent>.Raise(new FocusUIChangeEvent()
            { currentFocus = currentFocus, maxFocus = maxFocus });
    }
}