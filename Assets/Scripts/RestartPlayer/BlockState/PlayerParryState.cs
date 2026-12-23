using RestartPlayer.HFSM;
using UnityEngine;

/// <summary>
/// 弹反成功状态：短暂的反馈状态，播放弹反特效后快速退出
/// </summary>
public class PlayerParryState : PlayerState
{
    private float parryTimer;
    private const float ParryDuration = 0.18f;      // 弹反状态持续时间（短促利落）
    private const float ParryInvincibleTime = 0.24f; // 弹反成功期间无敌，防 Boss 连招/残留判定打断
    private const float ChainParryReadyTime = 0.05f; // 弹反后极短时间即可无缝衔接下一次弹反
    private const float CounterAttackReadyTime = 0.08f; // 弹反后可快速反击

    public PlayerParryState(PlayerServices s) : base(s) { }

    public override void Enter()
    {
        base.Enter();
        s.context.IsParrying = true;
        s.context.isParry = false;

        // 弹反成功给予短暂无敌帧，防止 Boss 连续多段攻击在硬直期间直接命中
        s.character?.SetInvincibleTime(ParryInvincibleTime);
        s.flashController?.PlayQuickFlash(new Color(2.6f, 2.2f, 1.0f, 1f), 0.65f, 0.12f);

        // Hit Stop（时间冻结）
        s.motor.StartCoroutine(HitStop());

        parryTimer = 0f;

        // 仅极短冻结输入，避免锁死玩家无法应对 Boss 连续招式
        s.inputGate.Freeze(ChainParryReadyTime);
    }

    public override Transition LogicUpdate()
    {
        parryTimer += Time.deltaTime;

        // 允许立刻衔接下一次格挡/弹反（应对 Boss 连招）
        if (parryTimer >= ChainParryReadyTime && s.context.ConsumeBlock())
        {
            return new Transition(PlayerStateId.Block);
        }

        // 允许弹反后快速出刀反击
        if (parryTimer >= CounterAttackReadyTime && s.context.ConsumeAttack())
        {
            return new Transition(PlayerStateId.AttackCombo1);
        }

        if (parryTimer >= ParryDuration)
        {
            // 松开格挡键 -> 回到Idle
            if (!s.context.BlockIsHeld)
                return new Transition(PlayerStateId.Idle);
            // 继续按住 -> 回到格挡状态
            return new Transition(PlayerStateId.Block);
        }

        return Transition.None;
    }

    public override void Exit()
    {
        base.Exit();
        s.context.IsParrying = false;
    }

    /// <summary>
    /// Hit Stop 效果：短暂冻结时间
    /// </summary>
    private System.Collections.IEnumerator HitStop()
    {
        if (CameraControl.IsPostureBreakSlowMoActive)
            yield break;

        float originalTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(s.config.hitStopDuration);
        if (!CameraControl.IsPostureBreakSlowMoActive && Mathf.Approximately(Time.timeScale, 0f))
            Time.timeScale = originalTimeScale;
    }
}
