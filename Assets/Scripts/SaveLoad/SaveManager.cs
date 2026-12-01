using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager instance;

    [Header("存档文件设置")]
    [SerializeField] private string saveFolderName = "SaveData";
    [SerializeField] private string saveFileName = "save_data.json";
    [SerializeField] private bool enableDebugHotkeys = true;

    public List<ISaveable> saveableList = new List<ISaveable>(); // 要保存的场景中的对象

    private Data saveData;
    private bool isLoadingFromSave;
    private bool hasActiveSaveData;

    private EventBinding<SaveDataEvent> saveDataEventBinding;
    private EventBinding<LoadDataEvent> loadDataEventBinding;
    private EventBinding<NewGameEvent> newGameEventBinding;
    private EventBinding<AfterSceneLoadEvent> afterSceneLoadEventBinding;

    public string SaveFolderPath => Path.Combine(Application.persistentDataPath, saveFolderName);
    public string SaveFilePath => Path.Combine(SaveFolderPath, saveFileName);

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        saveData = new Data();
    }

    private void OnEnable()
    {
        saveDataEventBinding = new EventBinding<SaveDataEvent>(Save);
        loadDataEventBinding = new EventBinding<LoadDataEvent>(Load);
        newGameEventBinding = new EventBinding<NewGameEvent>(OnNewGame);
        afterSceneLoadEventBinding = new EventBinding<AfterSceneLoadEvent>(OnAfterSceneLoad);

        EventBus<SaveDataEvent>.Register(saveDataEventBinding);
        EventBus<LoadDataEvent>.Register(loadDataEventBinding);
        EventBus<NewGameEvent>.Register(newGameEventBinding);
        EventBus<AfterSceneLoadEvent>.Register(afterSceneLoadEventBinding);
    }

    private void OnDisable()
    {
        EventBus<SaveDataEvent>.Deregister(saveDataEventBinding);
        EventBus<LoadDataEvent>.Deregister(loadDataEventBinding);
        EventBus<NewGameEvent>.Deregister(newGameEventBinding);
        EventBus<AfterSceneLoadEvent>.Deregister(afterSceneLoadEventBinding);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        if (!enableDebugHotkeys || Keyboard.current == null)
            return;

        if (Keyboard.current.lKey.wasPressedThisFrame)
        {
            Load();
        }
        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            Save();
        }
    }

    public void RegisterSaveData(ISaveable saveable)
    {
        if (saveable != null && !saveableList.Contains(saveable))
        {
            saveableList.Add(saveable);
        }
    }

    public void UnRegisterSaveData(ISaveable saveable)
    {
        if (saveable != null)
        {
            saveableList.Remove(saveable);
        }
    }

    public bool HasSaveFile() => File.Exists(SaveFilePath);

    public void DeleteSave()
    {
        try
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
            string tmpPath = SaveFilePath + ".tmp";
            if (File.Exists(tmpPath))
            {
                File.Delete(tmpPath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] 删除存档失败: {ex.Message}");
        }

        saveData.Clear();
        isLoadingFromSave = false;
        hasActiveSaveData = false;
    }

    public void Save()
    {
        SceneLoader sceneLoader = FindRegisteredSceneLoader();
        if (sceneLoader != null && sceneLoader.IsInMenu)
        {
            Debug.LogWarning("[SaveManager] 当前位于主菜单，跳过保存以避免覆盖有效存档。");
            return;
        }

        saveData ??= new Data();

        var snapshot = new List<ISaveable>(saveableList);
        foreach (var saveable in snapshot)
        {
            if (saveable != null)
            {
                saveable.GetSaveData(saveData);
            }
        }

        saveData.savedTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        hasActiveSaveData = true;

        WriteToDisk(saveData);
    }

    public void Load()
    {
        if (!ReadFromDisk(out var loadedData) || loadedData == null)
        {
            Debug.LogWarning("[SaveManager] 未找到可用存档文件，无法读取。");
            return;
        }

        saveData = loadedData;
        hasActiveSaveData = true;
        isLoadingFromSave = true;

        SceneLoader sceneLoader = FindRegisteredSceneLoader();
        if (sceneLoader != null && saveData.HasSavedScene())
        {
            // 第一阶段：先由 SceneLoader 异步切换至存档场景，等待 AfterSceneLoadEvent 后再恢复玩家与场景内物体状态
            sceneLoader.loadData(saveData);
            return;
        }

        // 回退路径：若当前没有 SceneLoader 或无场景切换需求，直接恢复其余对象数据
        var snapshot = new List<ISaveable>(saveableList);
        foreach (var saveable in snapshot)
        {
            if (saveable != null && !(saveable is SceneLoader))
            {
                saveable.loadData(saveData);
            }
        }
        isLoadingFromSave = false;
    }

    private void OnNewGame()
    {
        saveData ??= new Data();
        saveData.Clear();
        isLoadingFromSave = false;
        hasActiveSaveData = false;
    }

    private void OnAfterSceneLoad(AfterSceneLoadEvent e)
    {
        if (e.LoadScene == null || e.LoadScene.sceneType == SceneType.Menu || !hasActiveSaveData)
            return;

        var snapshot = new List<ISaveable>(saveableList);
        foreach (var saveable in snapshot)
        {
            if (saveable == null || saveable is SceneLoader)
                continue;

            if (isLoadingFromSave || !(saveable is Player))
            {
                saveable.loadData(saveData);
            }
        }

        isLoadingFromSave = false;
    }

    private SceneLoader FindRegisteredSceneLoader()
    {
        foreach (var saveable in saveableList)
        {
            if (saveable is SceneLoader loader)
            {
                return loader;
            }
        }
        return null;
    }

    private void WriteToDisk(Data data)
    {
        try
        {
            if (!Directory.Exists(SaveFolderPath))
            {
                Directory.CreateDirectory(SaveFolderPath);
            }

            string json = JsonUtility.ToJson(data, true);
            string tempPath = SaveFilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Copy(tempPath, SaveFilePath, true);
            File.Delete(tempPath);

            Debug.Log($"[SaveManager] 存档已保存至: {SaveFilePath}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] 写入存档文件失败: {ex.Message}");
        }
    }

    private bool ReadFromDisk(out Data loadedData)
    {
        loadedData = null;

        if (!HasSaveFile())
            return false;

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            if (string.IsNullOrWhiteSpace(json))
                return false;

            loadedData = JsonUtility.FromJson<Data>(json);
            return loadedData != null;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveManager] 读取存档文件失败: {ex.Message}");
            return false;
        }
    }
}
