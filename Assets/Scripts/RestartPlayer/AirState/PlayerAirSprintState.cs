using RestartPlayer.HFSM;
using UnityEngine;

public class PlayerAirSprintState : PlayerAirState
{
    private const float DefaultAirSprintDuration = 0.25f;
    private const float GroundExitGraceTime = 0.05f;
    private const float FallTransitionVelocityY = -0.1f;

    private int _dashDir;
    private float _sprintTimer;
    private bool _hitWall;

    public PlayerAirSprintState(PlayerServices s) : base(s) { }

    public override void Enter()
    {
        base.Enter();

        _sprintTimer = 0f;
        _hitWall = false;
        s.context.IsSprintFinished = false;

        // 若进入空冲时玩家推着反方向输入，则优先朝输入方向冲刺（便于贴墙反向脱离）
        if (Mathf.Abs(s.context.MoveInput.x) > 0.1f)
        {
            int inputDir = s.context.MoveInput.x > 0f ? 1 : -1;
            if (inputDir != s.context.FacingDirection)
            {
                s.context.FlipFacing();
                s.motor.FlipFacing();
            }
        }

        _dashDir = s.context.FacingDirection;

        s.motor.CaptureOriginalGravity();
        s.motor.StopForceMove();

        // 若起手就已经贴着前方墙体，直接标记撞墙并安全退出，避免顶墙死锁
        if (IsFrontWallHit(_dashDir))
        {
            _hitWall = true;
            s.motor.SetVelocityX(0f);
            return;
        }

        s.context.CanSprint = false;
        s.motor.GravityScale = 0f;
        s.motor.DashHorizontal(_dashDir, s.config.sprintSpeed);

        // 先同步 Animator 的 VecocityY 为 0，避免同帧被 AnyState->Jump/Fall/WallSlider 打断 ToSprint
        s.anim.ResetCommonTriggers();
        s.anim.SetVelocityY(0f);
        s.anim.PlayToSprint();

        EventBus<FxEvent>.Raise(new FxEvent
        {
            playerTran = s.motor.transform.position,
            dir = _dashDir,
            type = ParticalEffectType.AirDust
        });
    }

    public override Transition LogicUpdate()
    {
        // 最高优先级：死亡 / 受伤
        if (s.context.IsDead)
            return new Transition(PlayerStateId.Death);

        if (s.context.IsHurt)
            return new Transition(PlayerStateId.Hurt);

        // 撞到前方墙体：立刻停止水平推力并退出到 Fall，杜绝贴墙卡死
        if (_hitWall || IsFrontWallHit(_dashDir))
        {
            _hitWall = true;
            PrepareFallExit(stopHorizontal: true);
            return new Transition(PlayerStateId.Fall);
        }

        // 空中冲刺期间允许按跳打断（需检查跳跃次数）
        if (s.context.JumpCount < s.context.MaxJumpCount && s.context.ConsumeJump())
            return new Transition(s.context.JumpCount == 0 ? PlayerStateId.Jump : PlayerStateId.Jump2);

        _sprintTimer += Time.deltaTime;

        // 冲刺途中落地：直接切回地面状态（短暂宽限避免起跳瞬间误判接地）
        if (_sprintTimer > GroundExitGraceTime && s.context.IsGrounded)
        {
            if (Mathf.Abs(s.context.MoveInput.x) > 0.1f)
            {
                s.motor.SetVelocityX(s.context.MoveInput.x * s.config.speed);
                s.anim.TriggerIng();
                return new Transition(PlayerStateId.Locomotion);
            }

            s.motor.SetVelocityX(0f);
            s.anim.TriggerIdle();
            return new Transition(PlayerStateId.Idle);
        }

        // 双重退出保障：动画事件回调 或 计时器超时，避免动画被打断后永久卡死
        float duration = s.config.airSprintDuration > 0.01f
            ? s.config.airSprintDuration
            : DefaultAirSprintDuration;

        if (s.context.IsSprintFinished || _sprintTimer >= duration)
        {
            PrepareFallExit(stopHorizontal: false);
            return new Transition(PlayerStateId.Fall);
        }

        return Transition.None;
    }

    public override void PhysicsUpdate()
    {
        if (_hitWall)
        {
            s.motor.SetVelocityX(0f);
            return;
        }

        if (IsFrontWallHit(_dashDir))
        {
            _hitWall = true;
            s.motor.SetVelocityX(0f);
            return;
        }

        // 物理帧持续维持水平冲刺速度且锁定 y=0，防止擦碰墙角产生微弱垂直速度打断动画
        s.motor.DashHorizontal(_dashDir, s.config.sprintSpeed);
    }

    public override void Exit()
    {
        base.Exit();
        s.context.IsSprintFinished = false;
        s.motor.RestoreOriginalGravity();
    }

    private bool IsFrontWallHit(int dir)
    {
        bool sensorHit = (dir > 0 && s.context.IsTouchingRightWall)
                      || (dir < 0 && s.context.IsTouchingLeftWall);
        return sensorHit || s.motor.IsFrontWallBlocked(dir);
    }

    private void PrepareFallExit(bool stopHorizontal)
    {
        if (stopHorizontal)
            s.motor.SetVelocityX(0f);

        // 给一个极小的负向 Y 速度并同步给 Animator，确保立刻离开 ToSprint 切入 Fall / WallSlider
        float nextY = Mathf.Min(s.motor.Velocity.y, FallTransitionVelocityY);
        s.motor.SetVelocityY(nextY);
        s.anim.SetVelocityY(Mathf.Clamp(nextY, -1f, 1f));
    }
}