using UnityEngine;

public class NewSavePoint : MonoBehaviour, ISaveable
{
    [Header("表现组件")]
    public SavePointDissolveVisual visual;

    [Header("玩家激活配置")]
    public Animator anim;
    public AnimationClip animClip;
    [SerializeField] private float fallbackDuration = 1.2f;
    [SerializeField] private bool smoothRollbackOnInterrupt = true;

    public Vector3 ResurrectPoint;  // 复活点位置
    private PlayerContext context;
    public bool isActivated;

    void Awake()
    {
        if (visual == null)
            visual = GetComponent<SavePointDissolveVisual>() ?? GetComponentInChildren<SavePointDissolveVisual>();

        var resurrectObj = GameObject.FindGameObjectWithTag("ResurrectPoint");
        ResurrectPoint = resurrectObj != null ? resurrectObj.transform.position : transform.position;
    }

    private void OnEnable()
    {
        ((ISaveable)this).RegisterSaveData();
    }

    private void OnDisable()
    {
        if (visual != null && visual.IsActivating)
            visual.Interrupt(false);
        if (anim != null)
            anim.SetBool("IsActivating", false);

        ((ISaveable)this).UnRegisterSaveData();
    }

    void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            var player = collision.GetComponent<Player>();
            if (player == null) return;

            context = player.context;
            if (context == null) return;

            bool isTweening = visual != null && visual.IsActivating;

            if (!isActivated && !isTweening && visual != null && context.IsHoldingActivate)
            {
                anim = collision.GetComponent<Animator>();
                if (anim != null)
                    anim.SetBool("IsActivating", true);

                float duration = animClip != null ? animClip.length * 0.9f : fallbackDuration;
                visual.PlayActivate(duration, OnActivationCompleted);
            }

            // 玩家松开按键的打断逻辑
            if (isTweening && !context.IsHoldingActivate)
            {
                CancelActivation();
            }

            context.CanRest = isActivated;
        }
    }

    void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (visual != null && visual.IsActivating)
                CancelActivation();

            if (context == null) return;
            context.CanRest = false;
        }
    }

    private void OnActivationCompleted()
    {
        if (anim != null)
            anim.SetBool("IsActivating", false);

        isActivated = true;
        if (context != null)
        {
            context.ResurrectPoint = ResurrectPoint;
            context.CanRest = true;
        }

        EventBus<SaveDataEvent>.Raise(new SaveDataEvent());
    }

    private void CancelActivation()
    {
        visual?.Interrupt(smoothRollbackOnInterrupt);
        if (anim != null)
            anim.SetBool("IsActivating", false);
        isActivated = false;
    }

    private string GetSaveKey()
    {
        var def = GetSaveID();
        if (def != null && !string.IsNullOrEmpty(def.ID))
            return def.ID;

        return $"SavePoint_{gameObject.scene.name}_{gameObject.name}_{transform.position.x:F2}_{transform.position.y:F2}";
    }

    public DataDefination GetSaveID()
    {
        return GetComponent<DataDefination>();
    }

    public void GetSaveData(Data data)
    {
        data.SetBool(GetSaveKey(), isActivated);
    }

    public void loadData(Data data)
    {
        if (data.TryGetBool(GetSaveKey(), out bool savedActivated) && savedActivated)
        {
            isActivated = true;
            visual?.SetActivatedImmediate();
        }
        else
        {
            isActivated = false;
            visual?.ResetImmediate();
        }
    }
}

