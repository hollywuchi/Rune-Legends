using DG.Tweening;
using UnityEngine;

/// <summary>
/// PlayerMotor2D封装了对Rigidbody2D的操作，提供了更语义化的方法来控制玩家的运动。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerMotor2D : MonoBehaviour
{
    [SerializeField] private Rigidbody2D rb;

    private BoxCollider2D _boxCollider;
    private ContactFilter2D _wallContactFilter;
    private readonly RaycastHit2D[] _wallCastHits = new RaycastHit2D[4];
    private float _defaultGravity = 1f;
    private float _originalGravity = 1f;
    private Tween _forceMoveTween;

    public bool IsForceMoving { get; private set; }

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        _boxCollider = GetComponent<BoxCollider2D>();

        var physicsCheck = GetComponent<PhysicsCheck>();
        LayerMask wallLayer = (physicsCheck != null && physicsCheck.checkLayer.value != 0)
            ? physicsCheck.checkLayer
            : LayerMask.GetMask("Ground");

        _wallContactFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = wallLayer,
            useTriggers = false
        };

        if (rb != null)
        {
            _defaultGravity = rb.gravityScale > 0f ? rb.gravityScale : 1f;
            _originalGravity = _defaultGravity;
        }
    }

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnDisable()
    {
        StopForceMove();
    }

    public Vector2 Velocity => rb.velocity;

    public float GravityScale
    {
        get => rb.gravityScale;
        set => rb.gravityScale = value;
    }

    public void CaptureOriginalGravity()
    {
        if (rb == null) return;
        if (rb.gravityScale > 0f)
            _originalGravity = rb.gravityScale;
        else if (_originalGravity <= 0f)
            _originalGravity = _defaultGravity;
    }

    public void RestoreOriginalGravity()
    {
        if (rb == null) return;
        rb.gravityScale = _originalGravity > 0f ? _originalGravity : _defaultGravity;
    }

    /// <summary>
    /// 使用角色碰撞盒沿水平方向做短距盒型检测，识别任意高度（含矮墙）的前方实体墙阻挡。
    /// </summary>
    public bool IsFrontWallBlocked(int dir, float probeDistance = 0.08f)
    {
        if (dir == 0 || _boxCollider == null) return false;

        Bounds bounds = _boxCollider.bounds;
        Vector2 castSize = new Vector2(bounds.size.x * 0.9f, bounds.size.y * 0.8f);
        Vector2 direction = dir > 0 ? Vector2.right : Vector2.left;

        int hitCount = Physics2D.BoxCast(
            bounds.center,
            castSize,
            0f,
            direction,
            _wallContactFilter,
            _wallCastHits,
            probeDistance
        );

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = _wallCastHits[i];
            if (hit.collider == null || hit.collider == _boxCollider) continue;
            if (hit.distance <= 0.001f || hit.normal.x * dir < -0.5f)
                return true;
        }

        return false;
    }

    /// <summary>
    /// 检测上墙后瞬移落脚点（与 Player.Teleport_AfterClimb 偏移一致）是否有足够空间容纳角色，避免误判墙顶把玩家卡进墙内。
    /// </summary>
    public bool HasClimbLandingSpace(int facingDir, float horizontalOffset = 1.372f, float verticalOffset = 2.67f)
    {
        if (facingDir == 0 || _boxCollider == null) return true;

        Bounds bounds = _boxCollider.bounds;
        Vector2 targetCenter = (Vector2)bounds.center + new Vector2(facingDir * horizontalOffset, verticalOffset + 0.1f);
        Vector2 checkSize = new Vector2(bounds.size.x * 0.8f, bounds.size.y * 0.8f);

        Collider2D hit = Physics2D.OverlapBox(targetCenter, checkSize, 0f, _wallContactFilter.layerMask);
        return hit == null;
    }

    public void SetVelocity(Vector2 v) => rb.velocity = v;

    public void SetVelocityX(float x)  =>rb.velocity = new Vector2(x, rb.velocity.y);

    public void MoveVelocityX(float targetX, float maxDelta) =>
        rb.velocity = new Vector2(Mathf.MoveTowards(rb.velocity.x, targetX, maxDelta), rb.velocity.y);

    public void SetVelocityY(float y)  => rb.velocity = new Vector2(rb.velocity.x, y);

    public void Jump(float jumpForce)  => rb.velocity = new Vector2(rb.velocity.x, jumpForce);

    public void WallJump(float jumpForce, int facingDir, float horizontalBoost) =>
        rb.AddForce(new Vector2(facingDir * horizontalBoost, jumpForce), ForceMode2D.Impulse);

    public void DashHorizontal(int facingDir, float dashSpeed) => rb.velocity = new Vector2(facingDir * dashSpeed, 0f);

    public void StopForceMove()
    {
        if (_forceMoveTween != null && _forceMoveTween.IsActive())
            _forceMoveTween.Kill();

        _forceMoveTween = null;
        IsForceMoving = false;
    }

    public void ForceMoveDistance(int facingDir, float distance, float duration = 0.2f, Ease ease = Ease.OutQuad)
    {
        if (rb == null || Mathf.Approximately(distance, 0f)) return;

        duration = Mathf.Max(0.05f, duration);
        float startSpeed = (3f * distance / duration) * facingDir;
        ForceMoveVelocity(startSpeed, duration, ease);
    }

    public void ForceMoveVelocity(float startSpeed, float duration, Ease ease = Ease.OutQuad)
    {
        if (rb == null) return;

        StopForceMove();
        duration = Mathf.Max(0.05f, duration);
        IsForceMoving = true;

        float currentSpeed = startSpeed;
        rb.velocity = new Vector2(currentSpeed, rb.velocity.y);

        _forceMoveTween = DOTween.To(() => currentSpeed, x =>
            {
                currentSpeed = x;
                if (rb != null)
                    rb.velocity = new Vector2(x, rb.velocity.y);
            }, 0f, duration)
            .SetEase(ease)
            .SetUpdate(UpdateType.Fixed)
            .OnComplete(() =>
            {
                IsForceMoving = false;
                _forceMoveTween = null;
            })
            .OnKill(() =>
            {
                IsForceMoving = false;
                _forceMoveTween = null;
            });
    }

    public void LightCutDash(int facingDir, float cutForce) =>
        rb.AddForce(new Vector3(facingDir * cutForce, 0f), ForceMode2D.Impulse);

    /// <summary>
    /// 忽略玩家和目标层的碰撞
    /// </summary>
    /// <param name="layer"></param>
    /// <param name="ignore"></param>
    public void IgnorePlayerCollision(int layer, bool ignore) =>
        Physics2D.IgnoreLayerCollision(gameObject.layer, layer, ignore);
    /// <summary>
    /// 翻转玩家朝向,物理层面
    /// </summary>
    public void FlipFacing() => rb.transform.Rotate(0, 180f, 0);

    public void Teleport(Vector2 position) => rb.position = position;

    public void SwtichInterpolate(bool enable)
    {
        rb.interpolation = enable switch
        {
            true => RigidbodyInterpolation2D.Interpolate,
            false => RigidbodyInterpolation2D.None,
        };
    }
}