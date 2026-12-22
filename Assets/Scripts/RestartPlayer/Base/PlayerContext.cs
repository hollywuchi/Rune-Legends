using UnityEngine;

/// <summary>
/// PlayerContext是一个纯数据类，存储玩家的输入、传感器状态、能力状态等信息。
/// PlayerState通过访问PlayerContext来决定何时转移状态。
/// </summary>
public sealed class PlayerContext
{
    // ====== 输入（每帧由Player.Update采样写入）======
    public Vector2 MoveInput { get; set; }

    // public bool JumpPressedThisFrame { get; set; }
    // public bool SprintPressedThisFrame { get; set; }
    public bool SprintIsHeld { get; set; }

    // ====== 图层信息 ======
    public int PlayerLayer { get; set; }
    public int EnemyLayer { get; set; }

    // ====== 传感器 ======
    public bool IsGrounded { get; set; }
    public bool IsTouchingLeftWall { get; set; }
    public bool IsTouchingRightWall { get; set; }
    public bool IsTouchingWall => IsTouchingLeftWall || IsTouchingRightWall;
    public bool IsTouchingTopLeftWall { get; set; }
    public bool IsTouchingTopRightWall { get; set; }

    public bool IsTouchingTopWall => IsTouchingTopLeftWall || IsTouchingTopRightWall;

    // ====== 朝向 ======
    public int FacingDirection { get; private set; } = 1;

    // ====== 能力与计数 ======
    public int JumpCount { get; set; } // 0=未跳，1=一段，2=二段
    public int MaxJumpCount { get; set; } = 2;
    public bool CanSprint { get; set; } = true;
    public bool IsSprintFinished { get; set; }

    // ====== 攻击系统 ======
    public int AttackComboIndex { get; set; } // 当前连招段数: 0=无, 1=第一段, 2=第二段, 3=第三段
    public int MaxComboCount { get; set; } = 3; // 最大连招段数
    public bool IsAttacking { get; set; } // 是否正在攻击
    public bool AttackAnimFinished { get; set; } // 攻击动画是否完成
    public bool CanCombo { get; set; } // 是否可以连招
    public float ComboWindowTimer { get; set; } // 连招窗口计时器
    // public int AttackBuffStack { get; set; }           // 攻击力buff层数

    // ====== 空中攻击方向 ======
    public bool IsDownAttacking { get; set; } // 是否正在下劈
    public bool IsUpAttacking { get; set; } // 是否正在上劈
    public bool DownAttackBounced { get; set; } // 下劈是否已弹跳

    // ====== 土狼时间（从状态里搬出来）======
    public float CoyoteTime { get; set; } = 0.2f;

    public float CoyoteTimer { get; set; } // >0 时允许"离地后仍可跳"

    // ====== 转身输入冷却 ======
    public float TurnTime { get; set; } = 0.1f; // 持续按着
    public float TurnTimer { get; set; }

    // ====== 空中冲刺变量 =======
    public bool IsSprintRunning { get; set; }

    // ====== 技能输入 ======
    public bool SkillPressedThisFrame { get; set; } // 刚开始按下
    public bool IsHoldingSkill { get; set; } // 持续按着
    public bool SkillPerformedThisFrame { get; set; } // 技能动作被执行

    // ====== 专注系统 ======
    public float CurrentFocus { get; set; }

    // ====== 治愈状态 ======
    public bool IsHealing { get; set; }

    // ====== 霹雳一闪状态 ======
    public bool IsLightCutCharging { get; set; } // 是否正在蓄力霹雳一闪
    public bool IsLightCutting { get; set; } // 是否正在执行霹雳一闪冲刺
    public bool LightCutPressedThisFrame { get; set; } // 刚开始按下 => 开始播放第一段动画
    public bool IsHoldingLightCut { get; set; } // 持续按着 => 维持蓄力状态，播放第二段动画
    public bool LightCutPerformedThisFrame { get; set; } // 蓄力蓄满 => 进行提示，可以松开按键

    // ====== 攻击力Buff技能 ======
    public bool LightCrownPressedThisFrame { get; set; } // 刚开始按下
    public bool IsHoldingLightCrown { get; set; } // 持续按着
    public bool LightCrownPerformedThisFrame { get; set; } // Buff动作被执行
    public bool IsBuffing { get; set; } // 是否正在施加Buff

    // ====== 受伤状态 ======
    public bool IsHurt { get; set; } // 是否正在受伤

    // ===== 激活状态 =====
    public bool ActivatePressedThisFrame { get; set; } // 刚开始按下激活键
    public bool IsHoldingActivate { get; set; } // 持续按着激活键
    public bool ActivatePerformedThisFrame { get; set; } // 激活动作被执行

    // ===== 休息状态 =====
    public bool CanRest { get; set; } // 是否可以休息
    public bool RestPressedThisFrame { get; set; } // 按下休息键
    public bool BreakRestPressedThisFrame { get; set; }
    public bool StartRestDirectlySleeping { get; set; } // 新游戏开场直接以睡眠动画进入休息状态

    // ===== 死亡状态 =====
    public bool IsDead { get; set; }
    public bool CanResurrect { get; set; }
    public Vector3 ResurrectPoint { get; set; } // 复活点位置

    // ===== 格挡系统 =====
    public bool BlockIsHeld { get; set; } // 是否按住格挡键

    // public bool BlockPressedThisFrame { get; set; } // 本帧按下格挡键
    public bool isParry { get; set; } // 是否在弹反状态

    // ===== 架势系统 =====
    public float CurrentPosture { get; set; } // 当前架势值
    public float MaxPosture { get; set; } = 100f; // 最大架势值

    public bool IsPostureBroken { get; set; } // 是否已破防

    // public float PostureBrokenTimer { get; set; }   // 破防硬直计时器
    // public float PostureRecoveryTimer { get; set; } // 架势恢复延迟计时器
    public bool IsBlocking { get; set; } // 是否正在格挡状态
    public bool IsParrying { get; set; } // 是否正在弹反状态

    public void SetFacingDirection(int dir)
    {
        FacingDirection = dir >= 0 ? 1 : -1;
    }

    /// <summary>
    /// 翻转朝向，只是数值方面
    /// </summary>
    public void FlipFacing()
    {
        FacingDirection *= -1;
    }

    /// <summary>
    /// 重置攻击状态
    /// </summary>
    public void ResetAttackState()
    {
        AttackComboIndex = 0;
        IsAttacking = false;
        AttackAnimFinished = false;
        CanCombo = false;
        ComboWindowTimer = 0f;
        IsDownAttacking = false;
        IsUpAttacking = false;
        DownAttackBounced = false;
    }

    public void Reset()
    {
        // 重置所有状态为初始值
        MoveInput = Vector2.zero;
        // JumpPressedThisFrame = false;
        // SprintPressedThisFrame = false;
        SprintIsHeld = false;

        IsGrounded = false;
        IsTouchingLeftWall = false;
        IsTouchingRightWall = false;
        IsTouchingTopLeftWall = false;
        IsTouchingTopRightWall = false;

        FacingDirection = 1;

        JumpCount = 0;

        CanSprint = true;
        IsSprintFinished = false;
        IsSprintRunning = false;

        ResetAttackState();

        CoyoteTimer = 0f;

        SkillPressedThisFrame = false;
        IsHoldingSkill = false;
        SkillPerformedThisFrame = false;

        // CurrentFocus = 0f;

        IsHealing = false;

        IsLightCutCharging = false;
        IsLightCutting = false;
        LightCutPressedThisFrame = false;
        IsHoldingLightCut = false;
        LightCutPerformedThisFrame = false;

        LightCrownPressedThisFrame = false;
        IsHoldingLightCrown = false;
        LightCrownPerformedThisFrame = false;
        IsBuffing = false;

        IsHurt = false;

        ActivatePressedThisFrame = false;
        IsHoldingActivate = false;
        ActivatePerformedThisFrame = false;

        CanRest = false;
        RestPressedThisFrame = false;
        BreakRestPressedThisFrame = false;
        StartRestDirectlySleeping = false;

        IsDead = false;
        CanResurrect = false;
    }

    // ======== 预输入与缓冲 ========

    // 所有的计时器 -- 更新
    public float JumpBufferTimer { get; set; }
    public float AttackBufferTimer { get; set; }
    public float UpAttackBufferTimer { get; set; }
    public float DownAttackBufferTimer { get; set; }
    public float SprintBufferTimer { get; set; }
    public float BlockBufferTimer { get; set; }
    
    public void TickInputBuffers(float dt)
    {
        if (JumpBufferTimer > 0) JumpBufferTimer -= dt;
        if (AttackBufferTimer > 0) AttackBufferTimer -= dt;
        if (UpAttackBufferTimer > 0) UpAttackBufferTimer -= dt;
        if (DownAttackBufferTimer > 0) DownAttackBufferTimer -= dt;
        if (SprintBufferTimer > 0) SprintBufferTimer -= dt;
        if (BlockBufferTimer > 0) BlockBufferTimer -= dt;
    }

    public bool ConsumeJump()
    {
        if (JumpBufferTimer > 0)
        {
            JumpBufferTimer = 0;
            return true;
        }

        return false;
    }

    public bool ConsumeAttack()
    {
        if (AttackBufferTimer > 0)
        {
            AttackBufferTimer = 0;
            return true;
        }

        return false;
    }

    public bool ConsumeUpAttack()
    {
        if (UpAttackBufferTimer > 0)
        {
            UpAttackBufferTimer = 0;
            return true;
        }

        return false;
    }

    public bool ConsumeDownAttack()
    {
        if (DownAttackBufferTimer > 0)
        {
            DownAttackBufferTimer = 0;
            return true;
        }

        return false;
    }

    public bool ConsumeSprint()
    {
        if (SprintBufferTimer > 0)
        {
            SprintBufferTimer = 0;
            return true;
        }

        return false;
    }

    public bool ConsumeBlock()
    {
        if (BlockBufferTimer > 0)
        {
            BlockBufferTimer = 0;
            return true;
        }

        return false;
    }

    /// <summary>
    /// 清除所有的预输入，在受伤，死亡复活状态的时候要执行
    /// </summary>
    public void ClearAllBufferTimers()
    {
        JumpBufferTimer = 0;
        AttackBufferTimer = 0;
        UpAttackBufferTimer = 0;
        DownAttackBufferTimer = 0;
        SprintBufferTimer = 0;
        BlockBufferTimer = 0;
    }
}