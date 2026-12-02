using UnityEngine;

[CreateAssetMenu(fileName = "PlayerConfig", menuName = "Player/PlayerConfig", order = 1)]
public class PlayerConfig : ScriptableObject
{
    [Header("基本属性")]
    public float maxHealth;
    public float maxFocus;
    public float healAmount;

    [Header("移动参数")]
    public float speed;
    public float sprintSpeed;
    public float jumpForce;
    public float wallJumpForce;
    public float wallSlideSpeed;
    public float wallHorizontalBoost;

    [Header("疾跑与大跳参数")]
    public float sprintRunSpeed = 16f;
    public float sprintJumpSpeedX = 16f;
    public float sprintJumpForceY = 18f;
    public float airMaxSpeed = 7f;
    public float airAcceleration = 35f;
    public float airDeceleration = 25f;
    public float sprintLandDuration = 0.25f;
    public float sprintLandCancelTime = 0.12f;
    public float landBrakeDeceleration = 45f;

    [Header("流光闪击参数")]
    public float lightCutFocusCost = 20f;           // 专注值消耗

    [Header("攻击力Buff参数")]
    public float LightCrownFocusCost = 30f;         // 专注值消耗
    public int maxAttackBuffStack = 3;              // 最大叠加层数
    public float attackBuffMultiplier = 2.0f;       // 每层伤害倍率

    [Header("受伤参数")]
    public float hurtFreezeDuration = 0.3f;         // 受伤冻结时间

    [Header("格挡架势参数")]
    public float parryPostureDamageToEnemy = 30f;   // 完美弹反对敌人架势伤害
    public float parryPostureDamageToSelf = 10f;    // 完美弹反对自己架势伤害
    public float blockPostureDamage = 15f;          // 被格挡时受到的架势伤害
    public float parryPostureRecovery = 20f;        // 弹反恢复自身架势值
    public float postureBrokenDuration = 1.5f;      // 破防硬直持续时间
    public float hitStopDuration = 0.05f;           // 弹反Hit Stop时长

    [Header("预输入缓冲时间")]
    public float jumpBufferTime = 0.15f;
    public float attackBufferTime = 0.2f;
    public float sprintBufferTime = 0.15f;
    public float blockBufferTime = 0.15f;

    [Header("战斗音效")]
    public AudioClip[] attackSwingClips; // 挥刀/空挥音效（随机）
    public AudioClip[] attackHitClips;   // 击中敌人音效（随机）
    public AudioClip[] blockClips;       // 普通弹刀音效（随机）
    public AudioClip[] parryClips;       // 完美弹刀音效（随机）
    public AudioClip[] hurtClips;        // 受击音效（随机）
    [Range(0f, 1f)] public float combatSfxVolume = 1f;

    /// <summary>
    /// 从音效数组中随机抽取一条播放，避免连续两次抽到相同索引。
    /// </summary>
    public static AudioClip PickRandomClip(AudioClip[] clips, ref int lastIndex)
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1)
        {
            lastIndex = 0;
            return clips[0];
        }

        int index = Random.Range(0, clips.Length - 1);
        if (lastIndex >= 0 && index >= lastIndex) index++;
        lastIndex = index;
        return clips[index];
    }

}
