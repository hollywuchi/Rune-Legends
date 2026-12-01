using UnityEngine;

public class SavePoint : MonoBehaviour, IInteractable, ISaveable
{
    [Header("参数设置")]
    public SpriteRenderer NowSprite;
    public Sprite lightSprite;
    public Sprite darkSprite;
    public bool isDone;
    public GameObject Light;

    private void OnEnable()
    {
        SyncVisualState();
        ((ISaveable)this).RegisterSaveData();
    }

    private void OnDisable()
    {
        ((ISaveable)this).UnRegisterSaveData();
    }

    public void TriggerAction()
    {
        if (!isDone)
        {
            isDone = true;
            SyncVisualState();
            EventBus<SaveDataEvent>.Raise(new SaveDataEvent());
        }
    }

    private void SyncVisualState()
    {
        if (NowSprite != null)
            NowSprite.sprite = isDone ? lightSprite : darkSprite;

        if (Light != null)
            Light.SetActive(isDone);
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
        data.SetBool(GetSaveKey(), isDone);
    }

    public void loadData(Data data)
    {
        if (data.TryGetBool(GetSaveKey(), out bool savedDone))
        {
            isDone = savedDone;
            SyncVisualState();
        }
    }
}
