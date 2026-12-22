using RestartPlayer.HFSM;
using UnityEngine;

// using UnityEngine.UIElements;

/// <summary>
/// 霹雳一闪技能状态
/// 按住技能键蓄力，松开后向前冲刺并造成伤害
/// 消耗专注值
/// </summary>
public class PlayerLightCutState : PlayerState
{
    private bool isAnimFinished;
    private float chargeTimer;
    private bool fxSpawned;
    private bool pullTriggered;
    private bool chargeReady;

    public PlayerLightCutState(PlayerServices s) : base(s)
    {
    }

    public override void Enter()
    {
        base.Enter();
        isAnimFinished = false;
        chargeTimer = 0f;
        fxSpawned = false;
        pullTriggered = false;
        chargeReady = false;
        s.flashController?.ClearFlash();

        // 检查专注值是否足够
        if (s.context.CurrentFocus < s.config.lightCutFocusCost)
        {
            isAnimFinished = true;
            return;
        }

        s.context.IsLightCutCharging = true;
        s.context.LightCutPerformedThisFrame = false;

        // 停止移动
        s.motor.SetVelocityX(0);

        s.anim.SetToCharging();
        s.anim.SetIsCharging(true);
    }

    public override Transition LogicUpdate()
    {
        // 受伤状态检查（优先级最高）
        if (s.context.IsHurt)
        {
            return new Transition(PlayerStateId.Hurt);
        }

        // 动画完成，返回
        if (isAnimFinished)
        {
            return new Transition(PlayerStateId.Idle);
        }

        // 蓄力阶段：由状态机以 PlayerConfig 为唯一时间源驱动粒子吸回与蓄力完成闪光
        if (s.context.IsLightCutCharging && !s.context.IsLightCutting)
        {
            chargeTimer += Time.deltaTime;

            float totalDuration = Mathf.Max(0.1f, s.config.lightCutChargeDuration);
            float pullStartTime = Mathf.Clamp(s.config.lightCutPullStartTime, 0f, totalDuration);

            // 仅在蓄力粒子已生成后触发吸回，避免帧事件晚于 pullStartTime 导致漏接事件
            if (!pullTriggered && fxSpawned && chargeTimer >= pullStartTime)
            {
                pullTriggered = true;
                EventBus<ChargingPullEvent>.Raise(new ChargingPullEvent
                {
                    pullGravity = s.config.lightCutPullGravity
                });
            }

            if (!chargeReady && chargeTimer >= totalDuration)
            {
                chargeReady = true;
                s.context.LightCutPerformedThisFrame = true;
                s.flashController?.PlayChargeReadyFlash();
            }

            // 松开按键：已蓄满则释放冲刺，未蓄满则取消蓄力返回待机
            if (!s.context.IsHoldingLightCut)
            {
                if (chargeReady)
                {
                    ReleaseLightCut();
                    s.context.IsLightCutting = true;
                }
                else
                {
                    return new Transition(PlayerStateId.Idle);
                }
            }
        }

        // 离地则中断
        if (!s.context.IsGrounded && !isAnimFinished)
        {
            return new Transition(PlayerStateId.Fall);
        }

        return Transition.None;
    }

    public override void PhysicsUpdate()
    {
        // 蓄力期间保持静止
        if (!s.context.IsLightCutting)
        {
            s.motor.SetVelocityX(0);
        }
    }

    public override void Exit()
    {
        base.Exit();
        if (s.context.IsLightCutCharging)
        {
            s.anim.SetExitCharging();
            EventBus<ReliseFxEvent>.Raise(new ReliseFxEvent());
        }
        s.flashController?.ClearFlash();
        s.context.IsLightCutCharging = false;
        s.context.LightCutPerformedThisFrame = false;
        s.context.IsLightCutting = false;
        s.context.IsHoldingLightCut = false;
        chargeTimer = 0f;
        fxSpawned = false;
        pullTriggered = false;
        chargeReady = false;
        s.motor.IgnorePlayerCollision(s.context.EnemyLayer, false);
    }

    /// <summary>
    /// 释放霹雳一闪
    /// </summary>
    private void ReleaseLightCut()
    {
        s.anim.SetIsCharging(false);
        s.flashController?.ClearFlash();
        EventBus<ReliseFxEvent>.Raise(new ReliseFxEvent());

        s.context.IsLightCutCharging = false;
        s.context.LightCutPerformedThisFrame = false;
        s.motor.IgnorePlayerCollision(s.context.EnemyLayer, true); // 冲刺期间无敌

        // 消耗专注值
        EventBus<FocusChangeEvent>.Raise(new FocusChangeEvent
            { isGetFous = false, changeFocusCount = s.config.lightCutFocusCost });
    }

    public void OnChargingFxSpawned()
    {
        fxSpawned = true;
    }

    public void OnLightCutAnimFinished()
    {
        isAnimFinished = true;
        s.context.IsLightCutting = false;
    }

    public void LightCutMove(float cutForce)
    {
        s.motor.LightCutDash(s.context.FacingDirection, cutForce);
    }
}
