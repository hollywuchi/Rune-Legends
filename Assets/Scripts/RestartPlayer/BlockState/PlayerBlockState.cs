using RestartPlayer.HFSM;
using UnityEngine;

/// <summary>
/// 格挡状态：按住格挡键进入，包含弹反窗口判定
/// </summary>
public class PlayerBlockState : PlayerGroundState
{
    private bool isInParryWindow;
    private bool blockHitAnimPlayed;
    private bool isAnimFinished;
    private float blockElapsed;
    private GameObject lastBlockedAttacker;
    private float lastBlockHitTime = -999f;
    private const float SameAttackerBlockCooldown = 0.12f;
    private const float MinParryWindowDuration = 0.22f;
    private const float MinBlockReleaseTime = 0.12f;
    private int lastBlockClipIndex = -1;
    private int lastParryClipIndex = -1;

    public PlayerBlockState(PlayerServices s) : base(s) { }

    public override void Enter()
    {
        base.Enter();
        s.context.IsBlocking = true;
        s.anim.SetIsBlocking(true);
        s.anim.TriggerBlock();
        
        s.motor.SetVelocityX(0f);
        s.context.isParry = false;
        // 格挡瞬间立即开启弹反窗口，消除起手延迟带来的手感割裂
        isInParryWindow = true;
        isAnimFinished = false;
        blockElapsed = 0f;

        s.context.AttackBufferTimer = 0f;
        lastBlockedAttacker = null;
        lastBlockHitTime = -999f;
        
        blockHitAnimPlayed = false;

        if (s.character != null)
            s.character.OnTryBlockDamage = HandleBlockDamage;
    }

    public override Transition LogicUpdate()
    {
        blockElapsed += Time.deltaTime;
        if (isInParryWindow && blockElapsed >= MinParryWindowDuration)
        {
            isInParryWindow = false;
        }

        var t = base.LogicUpdate();
        if (t.HasTarget) return t;

        if (s.context.isParry)
        {
            return new Transition(PlayerStateId.Parry);
        }
        // 架势破碎判定
        if (s.context.IsPostureBroken)
            return new Transition(PlayerStateId.PostureBroken);

        // 松开格挡键 -> 经过极短基础时长或动画结束后即可退出，方便快速收招/连续弹反
        if (!s.context.BlockIsHeld && (isAnimFinished || blockElapsed >= MinBlockReleaseTime))
            return new Transition(PlayerStateId.Idle);

        // 离地 -> 退出格挡
        if (!s.context.IsGrounded)
            return new Transition(PlayerStateId.Fall);



        return Transition.None;
    }

    public override void PhysicsUpdate()
    {
        s.motor.SetVelocityX(0f);
    }

    public override void Exit()
    {
        base.Exit();
        s.anim.SetIsBlocking(false);
        s.context.IsBlocking = false;
        isInParryWindow = false;

        if (s.character != null && s.character.OnTryBlockDamage == HandleBlockDamage)
            s.character.OnTryBlockDamage = null;
    }

    /// <summary>
    /// 是否在弹反窗口内
    /// </summary>
    public bool IsInParryWindow()
    {
        return isInParryWindow;
    }

    public void SetParryWindow(bool isActive)
    {
        // 若仍在保底弹反窗口内，不提前关闭，避免动画帧事件过早结束弹反判定
        if (!isActive && blockElapsed < MinParryWindowDuration)
            return;
        isInParryWindow = isActive;
    }

    public void OnBlockAnimFinished()
    {
        isAnimFinished = true;
    }

    /// <summary>
    /// 被攻击命中时调用（由 Attack.cs 触发）
    /// </summary>
    public void OnBlocked(bool isParry)
    {
        if (isParry)
        {
            s.context.isParry = isParry;
        }
        else
        {
            if (!blockHitAnimPlayed)
            {
                // s.anim.TriggerBlockHit();
                // blockHitAnimPlayed = true;
            }
        }
    }

    private bool HandleBlockDamage(DamageData data)
    {
        // 防护同一攻击者的同一帧/连续帧重复触发格挡结算
        if (data.attacker != null &&
            data.attacker == lastBlockedAttacker &&
            Time.time - lastBlockHitTime < SameAttackerBlockCooldown)
        {
            return true;
        }
        lastBlockedAttacker = data.attacker;
        lastBlockHitTime = Time.time;

        Character attackerCharacter = data.attacker != null ? data.attacker.GetComponent<Character>() : null;
        PostureSystem attackerPosture = data.attacker != null ? data.attacker.GetComponent<PostureSystem>() : null;

        Vector3 blockFxPoint = s.character.transform.position + new Vector3(s.context.FacingDirection, 2f, 0f);
        if (IsInParryWindow())
        {
            EventBus<FxEvent>.Raise(new FxEvent
            {
                dir = s.context.FacingDirection,
                playerTran = blockFxPoint,
                type = ParticalEffectType.PerfBlock
            });
            EventBus<BlockCameraShakeEvent>.Raise(new BlockCameraShakeEvent{Force = 0.5f});

            AudioClip parryClip = PlayerConfig.PickRandomClip(s.config.parryClips, ref lastParryClipIndex)
                                  ?? PlayerConfig.PickRandomClip(s.config.blockClips, ref lastBlockClipIndex);
            if (parryClip != null)
            {
                EventBus<PlayFXEvent>.Raise(new PlayFXEvent
                {
                    clip = parryClip,
                    volumeScale = s.config.combatSfxVolume,
                    pitchMin = 0.98f,
                    pitchMax = 1.02f
                });
            }
            
            // 弹反成功！
            // 对攻击者造成架势伤害
            attackerPosture?.AddPosture(s.config.parryPostureDamageToEnemy);

            // 减少目标自身架势值
            s.postureSystem?.ReducePosture(s.config.parryPostureRecovery);

            // 通知格挡状态弹反成功
            OnBlocked(true);

            // 通知攻击者被弹反
            attackerCharacter?.NotifyAttackBlocked(true, s.character.transform);
        }
        else
        {
            // 普通格挡
            // 对目标造成架势伤害

            EventBus<FxEvent>.Raise(new FxEvent
            {
                dir = s.context.FacingDirection,
                playerTran = blockFxPoint,
                type = ParticalEffectType.BlockFx
            });
            EventBus<BlockCameraShakeEvent>.Raise(new BlockCameraShakeEvent{Force = 0.2f});

            AudioClip blockClip = PlayerConfig.PickRandomClip(s.config.blockClips, ref lastBlockClipIndex);
            if (blockClip != null)
            {
                EventBus<PlayFXEvent>.Raise(new PlayFXEvent
                {
                    clip = blockClip,
                    volumeScale = s.config.combatSfxVolume,
                    pitchMin = 0.95f,
                    pitchMax = 1.05f
                });
            }
            
            s.postureSystem?.AddPosture(s.config.blockPostureDamage);

            // 通知格挡状态普通格挡
            OnBlocked(false);

            // 通知攻击者被格挡
            attackerCharacter?.NotifyAttackBlocked(false, s.character.transform);
        }

        return true;
    }
}
