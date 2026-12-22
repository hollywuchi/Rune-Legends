using UnityEngine;

/// <summary>
/// 将原始输入加工为“最终输入”。支持短时间冻结（比如 WallJump 出招锁定）
/// </summary>
public sealed class PlayerInputGate
{
    private float _freezeTimer;
    private bool _isLocked;

    public bool IsLocked => _isLocked;
    public bool IsFrozen => _isLocked || _freezeTimer > 0f;

    /// <summary>
    /// 持续锁定/解锁玩家输入（例如过场演出期间），与短时计时冻结相互独立
    /// </summary>
    public void SetLocked(bool locked)
    {
        _isLocked = locked;
    }

    /// <summary>
    /// 冻结输入 duration 秒。可重复调用，取更长的时间
    /// </summary>
    public void Freeze(float duration)
    {
        _freezeTimer = Mathf.Max(0, duration);
    }

    public void Tick(float dt)
    {
        if (_freezeTimer <= 0f) return;
        _freezeTimer -= dt;
        if (_freezeTimer < 0f) _freezeTimer = 0f;
    }

    /// <summary>
    /// 处理移动输入：冻结时输出 0
    /// </summary>
    public Vector2 FilterMove(Vector2 rawMove)
    {
        return IsFrozen ? Vector2.zero : rawMove;
    }

    /// <summary>
    /// 处理按钮类输入：冻结时直接吞掉
    /// </summary>
    public bool FilterButton(bool rawPressed)
    {
        return IsFrozen ? false : rawPressed;
    }
}