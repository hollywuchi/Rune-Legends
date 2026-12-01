using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Data : ISerializationCallbackReceiver
{
    [Serializable]
    private struct StringVector3Entry
    {
        public string key;
        public Vector3 value;
    }

    [Serializable]
    private struct StringFloatEntry
    {
        public string key;
        public float value;
    }

    [Serializable]
    private struct StringBoolEntry
    {
        public string key;
        public bool value;
    }

    public string sceneToSave;
    public string savedTime;

    public Dictionary<string, Vector3> characterPosDic = new Dictionary<string, Vector3>();
    public Dictionary<string, float> characterHealth = new Dictionary<string, float>();
    public Dictionary<string, float> floatSaveData = new Dictionary<string, float>();
    public Dictionary<string, bool> boolSaveData = new Dictionary<string, bool>();

    [SerializeField] private List<StringVector3Entry> serializedPositions = new List<StringVector3Entry>();
    [SerializeField] private List<StringFloatEntry> serializedHealths = new List<StringFloatEntry>();
    [SerializeField] private List<StringFloatEntry> serializedFloats = new List<StringFloatEntry>();
    [SerializeField] private List<StringBoolEntry> serializedBools = new List<StringBoolEntry>();

    public void OnBeforeSerialize()
    {
        serializedPositions.Clear();
        if (characterPosDic != null)
        {
            foreach (var kvp in characterPosDic)
            {
                serializedPositions.Add(new StringVector3Entry { key = kvp.Key, value = kvp.Value });
            }
        }

        serializedHealths.Clear();
        if (characterHealth != null)
        {
            foreach (var kvp in characterHealth)
            {
                serializedHealths.Add(new StringFloatEntry { key = kvp.Key, value = kvp.Value });
            }
        }

        serializedFloats.Clear();
        if (floatSaveData != null)
        {
            foreach (var kvp in floatSaveData)
            {
                serializedFloats.Add(new StringFloatEntry { key = kvp.Key, value = kvp.Value });
            }
        }

        serializedBools.Clear();
        if (boolSaveData != null)
        {
            foreach (var kvp in boolSaveData)
            {
                serializedBools.Add(new StringBoolEntry { key = kvp.Key, value = kvp.Value });
            }
        }
    }

    public void OnAfterDeserialize()
    {
        characterPosDic ??= new Dictionary<string, Vector3>();
        characterPosDic.Clear();
        if (serializedPositions != null)
        {
            foreach (var entry in serializedPositions)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    characterPosDic[entry.key] = entry.value;
            }
        }

        characterHealth ??= new Dictionary<string, float>();
        characterHealth.Clear();
        if (serializedHealths != null)
        {
            foreach (var entry in serializedHealths)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    characterHealth[entry.key] = entry.value;
            }
        }

        floatSaveData ??= new Dictionary<string, float>();
        floatSaveData.Clear();
        if (serializedFloats != null)
        {
            foreach (var entry in serializedFloats)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    floatSaveData[entry.key] = entry.value;
            }
        }

        boolSaveData ??= new Dictionary<string, bool>();
        boolSaveData.Clear();
        if (serializedBools != null)
        {
            foreach (var entry in serializedBools)
            {
                if (!string.IsNullOrEmpty(entry.key))
                    boolSaveData[entry.key] = entry.value;
            }
        }
    }

    public bool HasSavedScene() => !string.IsNullOrEmpty(sceneToSave);

    public void Clear()
    {
        sceneToSave = string.Empty;
        savedTime = string.Empty;
        characterPosDic.Clear();
        characterHealth.Clear();
        floatSaveData.Clear();
        boolSaveData.Clear();
        serializedPositions.Clear();
        serializedHealths.Clear();
        serializedFloats.Clear();
        serializedBools.Clear();
    }

    public void SetPosition(string key, Vector3 pos)
    {
        if (!string.IsNullOrEmpty(key))
            characterPosDic[key] = pos;
    }

    public bool TryGetPosition(string key, out Vector3 pos)
    {
        if (!string.IsNullOrEmpty(key) && characterPosDic.TryGetValue(key, out pos))
            return true;
        pos = default;
        return false;
    }

    public void SetHealth(string key, float health)
    {
        if (!string.IsNullOrEmpty(key))
            characterHealth[key] = health;
    }

    public bool TryGetHealth(string key, out float health)
    {
        if (!string.IsNullOrEmpty(key) && characterHealth.TryGetValue(key, out health))
            return true;
        health = 0f;
        return false;
    }

    public void SetFloat(string key, float value)
    {
        if (!string.IsNullOrEmpty(key))
            floatSaveData[key] = value;
    }

    public bool TryGetFloat(string key, out float value)
    {
        if (!string.IsNullOrEmpty(key) && floatSaveData.TryGetValue(key, out value))
            return true;
        value = 0f;
        return false;
    }

    public void SetBool(string key, bool value)
    {
        if (!string.IsNullOrEmpty(key))
            boolSaveData[key] = value;
    }

    public bool TryGetBool(string key, out bool value)
    {
        if (!string.IsNullOrEmpty(key) && boolSaveData.TryGetValue(key, out value))
            return true;
        value = false;
        return false;
    }

    #region 工厂模式 产生的转化JSON方法
    public void SaveGameScene(GameSceneSO gameSceneSO)
    {
        if (gameSceneSO == null)
            return;

        sceneToSave = JsonUtility.ToJson(gameSceneSO);  //可以将任何object类型的文件（class,scriptobject）转化为json
    }

    public GameSceneSO GetSaveScene()
    {
        if (string.IsNullOrEmpty(sceneToSave))
            return null;

        var newScene = ScriptableObject.CreateInstance<GameSceneSO>();
        JsonUtility.FromJsonOverwrite(sceneToSave, newScene);
        return newScene;
    }
    #endregion
}
