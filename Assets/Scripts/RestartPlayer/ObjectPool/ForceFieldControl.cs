using UnityEngine;

/// <summary>
/// 控制蓄力粒子的引力吸回：完全由 PlayerLightCutState 的 ChargingPullEvent 统一触发。
/// </summary>
public class ForceFieldControl : MonoBehaviour
{
    private ParticleSystemForceField forceField;
    private CircleCollider2D coll;
    private ParticleSystem parentPs;
    private bool initialLimitVelocityEnabled;
    private EventBinding<ChargingPullEvent> chargingPullBinding;

    private void Awake()
    {
        forceField = GetComponent<ParticleSystemForceField>();
        coll = GetComponent<CircleCollider2D>();
        parentPs = GetComponentInParent<ParticleSystem>();
        if (parentPs != null)
            initialLimitVelocityEnabled = parentPs.limitVelocityOverLifetime.enabled;
    }

    private void OnEnable()
    {
        if (coll != null) coll.enabled = false;
        if (forceField != null) forceField.gravity = 0f;

        if (parentPs != null)
        {
            var limitVel = parentPs.limitVelocityOverLifetime;
            limitVel.enabled = initialLimitVelocityEnabled;
        }

        chargingPullBinding = new EventBinding<ChargingPullEvent>(OnChargingPull);
        EventBus<ChargingPullEvent>.Register(chargingPullBinding);
    }

    private void OnDisable()
    {
        if (chargingPullBinding != null)
            EventBus<ChargingPullEvent>.Deregister(chargingPullBinding);

        if (coll != null) coll.enabled = false;
        if (forceField != null) forceField.gravity = 0f;
    }

    private void OnChargingPull(ChargingPullEvent e)
    {
        if (coll != null) coll.enabled = true;
        if (forceField != null) forceField.gravity = e.pullGravity > 0f ? e.pullGravity : 20f;

        if (parentPs != null)
        {
            // 吸回时临时关闭速度限制阻尼，避免悬停阻尼拖慢吸回速度
            var limitVel = parentPs.limitVelocityOverLifetime;
            limitVel.enabled = false;

            // 停止继续发射新粒子，让场上已有粒子干干净净全部吸回玩家身上
            parentPs.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
