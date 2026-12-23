using System;
using UnityEngine;

public class Attack : MonoBehaviour
{
   private FocusSystem focusSystem;
   private Collider2D coll;
   private Player ownerPlayer;
   private EnemyMotor ownerMotor;
   private PostureSystem ownerPosture;
   
   [Header("攻击参数")]
   public int Damage = 1;
   public int postureDamage;

   [Header("击退参数")]
   public float knockbackForce = 5f;

   [Header("震屏参数")] 
   public bool shakeOnHit;
   public float shakeForce;
   private bool hasShakenThisSwing;
   [Header("专注获取")] 
   public float focusGain;         // 获得专注值

   [Header("命中音效")]
   public AudioClip[] hitClips;
   [Range(0f, 1f)] public float hitSfxVolume = 1f;
   private bool hasPlayedHitSfxThisSwing;
   private int lastHitClipIndex = -1;

   private void Awake()
   {
      focusSystem = GetComponentInParent<FocusSystem>();
      coll = GetComponent<Collider2D>();
      ownerPlayer = GetComponentInParent<Player>();
      ownerMotor = GetComponentInParent<EnemyMotor>();
      ownerPosture = GetComponentInParent<PostureSystem>();
   }

   private void OnEnable()
   {
      hasShakenThisSwing = false;
      hasPlayedHitSfxThisSwing = false;
   }

   private void OnTriggerEnter2D(Collider2D other)
   {
      // 敌人已被格挡/弹反或处于破防状态时，忽略当前招式残留的攻击判定
      if (ownerMotor != null && (ownerMotor.IsBlocked || (ownerPosture != null && ownerPosture.isBroken)))
         return;

      var character = other.GetComponent<Character>();
      if(character == null) return;

      int finalDamage = focusSystem != null
         ? focusSystem.GetBuffedDamage(Damage)
         : Damage;

      Vector3 center = coll != null ? coll.bounds.center : transform.position;
      
      Vector2 knockBackDir = (other.transform.position - transform.position).normalized;

      DamageData data = new DamageData()
      {
         damage = finalDamage, 
         postureDamage = postureDamage,
         knockBackDir = knockBackDir,
         knockBackForce = knockbackForce,
         hitPoint = other.ClosestPoint(center),
         attacker = transform.root.gameObject,
      };
      
      bool didHit = character.TakeDamage(data);
      if (didHit && !hasPlayedHitSfxThisSwing)
      {
         AudioClip[] clips = (hitClips != null && hitClips.Length > 0)
            ? hitClips
            : ownerPlayer?.config?.attackHitClips;
         AudioClip hitClip = PlayerConfig.PickRandomClip(clips, ref lastHitClipIndex);
         if (hitClip != null)
         {
            float volume = (hitClips != null && hitClips.Length > 0)
               ? hitSfxVolume
               : (ownerPlayer?.config != null ? ownerPlayer.config.combatSfxVolume : hitSfxVolume);
            EventBus<PlayFXEvent>.Raise(new PlayFXEvent
            {
               clip = hitClip,
               volumeScale = volume,
               pitchMin = 0.95f,
               pitchMax = 1.05f
            });
            hasPlayedHitSfxThisSwing = true;
         }
      }
      // 同步获取的专注值
      if(focusGain != 0)
         EventBus<FocusChangeEvent>.Raise(new FocusChangeEvent() {changeFocusCount = focusGain,isGetFous = true});
      if (shakeOnHit && !hasShakenThisSwing)
      {
         hasShakenThisSwing = true;
         EventBus<HeavyAtkCameraShakeEvent>.Raise(new HeavyAtkCameraShakeEvent{Force = shakeForce});
      }
   }
}
