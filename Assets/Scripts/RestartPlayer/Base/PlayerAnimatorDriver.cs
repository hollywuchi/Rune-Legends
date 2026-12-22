using UnityEngine;

/// <summary>
/// PlayerAnimatorDriver封装了对Animator的操作，提供了更语义化的方法来控制玩家的动画。
/// 同时配合Unity的动画系统（Animator Controller）来实现状态机和动画过渡。
/// </summary>
[RequireComponent(typeof(Animator))]
public sealed class PlayerAnimatorDriver : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private void Reset()
    {
        animator = GetComponent<Animator>();
    }

    /// <summary>
    /// 获取动画片段的时长
    /// </summary>
    /// <param name="animName">动画片段名称</param>
    /// <returns></returns>
    public float GetAnimationLength(string animName)
    {
        var clips = animator.runtimeAnimatorController.animationClips;
        foreach (var clip in clips)
        {
            if (clip.name == animName)
                return clip.length;
        }
        return 0f;
    }

    public void SetInputX(float absX) => animator.SetFloat("InputX", absX);
    public void SetIsGround(bool isGround) => animator.SetBool("IsGround", isGround);
    public void SetIsWall(bool isWall) => animator.SetBool("IsWall", isWall);
    public void SetVelocityY(float yClamped) => animator.SetFloat("VecocityY", yClamped);

    public void ResetCommonTriggers()
    {
        animator.ResetTrigger("Idle");
        animator.ResetTrigger("Ing");
    }

    public void TriggerIdle() => animator.SetTrigger("Idle");
    public void TriggerIng() => animator.SetTrigger("Ing");
    public void TriggerClimb() => animator.SetTrigger("Climb");

    public void PlayToSprint() => animator.Play("ToSprint", 0, 0f);
    public void PlayBreakSJump() => animator.Play("BreakSJump", 0, 0f);
    public void PlayLand() => animator.Play("Land", 0, 0);
    public void PlayIdle() => animator.Play("Idle", 0, 0);

    // public void CrossFadeToSJump(float duration = 0.05f) => animator.CrossFade("ToSJump", duration);
    public void ToSJumpBool(bool s) => animator.SetBool("SJump", s);
    public void CrossFadeToIng(float duration = 0.05f) => animator.CrossFade("Ing", duration, 0);

    // ====== 攻击动画 ======
    public void SetAttackCombo(int comboIndex) => animator.SetInteger("AttackCombo", comboIndex);
    public void TriggerAttack() => animator.SetTrigger("Attack");
    public void SetIsAttacking(bool isAttacking) => animator.SetBool("IsAttacking", isAttacking);
    public void SetIsUpAttacking(bool isUpAttacking) => animator.SetBool("IsUpAttacking", isUpAttacking);
    public void SetIsDownAttacking(bool isDownAttacking) => animator.SetBool("IsDownAttacking", isDownAttacking);

    // ====== 屏幕震动 ======
    public void HeavyAtkCameraShake() =>
        EventBus<HeavyAtkCameraShakeEvent>.Raise(new HeavyAtkCameraShakeEvent() { Force = 2f });

    public void ToChargingCameraShake() =>
        EventBus<HeavyAtkCameraShakeEvent>.Raise(new HeavyAtkCameraShakeEvent() { Force = 1f });
    // ====== 治愈动画 ======
    public void SetIsHealing(bool isHealing) => animator.SetBool("IsHealing", isHealing);

    // ====== 霹雳一闪动画 ======
    public void SetIsCharging(bool isCharging) => animator.SetBool("IsCharging", isCharging);
    public void SetExitCharging() => animator.SetTrigger("ExitCharging");
    public void SetToCharging() => animator.SetTrigger("ToCharging");

    // ====== 攻击力Buff动画 ======
    public void SetIsLightCrown(bool LightCrown) => animator.SetBool("IsLightCrown", LightCrown);

    // ===== 受伤动画 ======
    public void TriggerHurt() => animator.SetTrigger("Hurt");

    // ===== 格挡动画 ======
    public void TriggerBlock() => animator.SetTrigger("Block");
    public void SetIsBlocking(bool isBlocking) => animator.SetBool("IsBlocking", isBlocking);
    public void SetIsBroken(bool isBroken) => animator.SetBool("IsBroken", isBroken);
    // ===== 休息动画 ======
    public void SetIsResting() => animator.SetTrigger("IsResting");
    public void SetIsSleeping() => animator.SetTrigger("IsSleeping");
    public void PlaySleeping() => animator.Play("Sleeping");
    public void PlayBreakRest() => animator.Play("BreakRest", 3, 0f);

    // ===== 死亡动画 ======
    public void PlayDeath() => animator.Play("Death", 3, 0f);
    public void TriggerResurrect() => animator.SetTrigger("Resurrect");
}
