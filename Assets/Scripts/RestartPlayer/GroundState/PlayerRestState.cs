using RestartPlayer.HFSM;
using UnityEngine;

public class PlayerRestState : PlayerGroundState
{
    private const float SleepDelaySeconds = 3f;

    private float restIdleTimer;
    private bool hasTriggeredSleep;

    public PlayerRestState(PlayerServices s) : base(s) { }

    public override void Enter()
    {
        base.Enter();

        restIdleTimer = 0f;
        s.motor.SetVelocity(Vector2.zero);
        s.anim.ResetCommonTriggers();
        s.anim.PlayIdle();

        if (s.context.StartRestDirectlySleeping)
        {
            s.context.StartRestDirectlySleeping = false;
            hasTriggeredSleep = true;
            s.anim.PlaySleeping();
            return;
        }

        hasTriggeredSleep = false;
        s.character.currentHealth = s.character.maxHealth;
        // s.character.currentFocus = s.config.maxFocus;
        // s.context.CurrentFocus = s.config.maxFocus;
        // s.character.OnHealthChange?.Invoke(s.character);
        EventBus<FocusChangeEvent>.Raise(new FocusChangeEvent {isGetFous = true,changeFocusCount = 999});
        // EventBus<HealthChangeEvent>.Raise(new HealthChangeEvent{character = s.character});
        s.character.RestartHealth();

        // 在休息点恢复状态后自动触发存档
        EventBus<SaveDataEvent>.Raise(new SaveDataEvent());

        s.anim.SetIsResting();
    }

    public override Transition LogicUpdate()
    {
        if (s.context.BreakRestPressedThisFrame && restIdleTimer > 1f)
        {
            return new Transition(PlayerStateId.Idle);
        }

        restIdleTimer += Time.deltaTime;
        if (!hasTriggeredSleep && restIdleTimer >= SleepDelaySeconds)
        {
            hasTriggeredSleep = true;
            s.anim.SetIsSleeping();
        }

        return Transition.None;
    }

    public override void Exit()
    {
        restIdleTimer = 0f;
        hasTriggeredSleep = false;
        s.anim.PlayIdle();
        s.anim.PlayBreakRest();
        s.inputGate.Freeze(s.anim.GetAnimationLength("BreakRest"));
        base.Exit();
    }

    // private bool HasAnyInput()
    // {
    //     return Mathf.Abs(s.context.MoveInput.x) > 0.1f
    //            // || Mathf.Abs(s.ctx.MoveInput.y) > 0.1f
    //            // || s.context.JumpPressedThisFrame
    //            // || s.context.SprintPressedThisFrame
    //            // || s.context.AttackPressedThisFrame
    //            // || s.context.SkillPressedThisFrame
    //            // || s.context.LightCutPressedThisFrame
    //            // || s.context.LightCrownPressedThisFrame;
    //            || s.context.ConsumeJump()
    //            || s.context.ConsumeSprint()
    //            || s.context.ConsumeAttack()
    //            || s.context.ConsumeBlock()
    //            || s.context.ConsumeDownAttack()
    //            || s.context.ConsumeUpAttack();
    // }
}
