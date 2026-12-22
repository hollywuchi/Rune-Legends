using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;

public interface IEvent
{
}

#region =========场景相关=========

public struct SceneLoadEvent : IEvent
{
    public GameSceneSO LocationToLoad;
    public Vector3 posToGo;
    public bool fadeScreen;
}

public struct SceneUnloadEvent : IEvent
{
}

public struct BackToMenuEvent : IEvent
{
}

public struct AfterSceneLoadEvent : IEvent
{
    public GameSceneSO LoadScene;
    public bool isNewGame;
}

public struct SceneFadeEvent : IEvent
{
    public Color target;
    public float Duration;
    public bool fadeIn;
}

#endregion

#region =========玩家相关=========

public struct FocusChangeEvent : IEvent
{
    public bool isGetFous;
    public float changeFocusCount;
}

public struct FocusUIChangeEvent : IEvent
{
    public float currentFocus;
    public float maxFocus;
}

public struct PoseChangeEvent : IEvent
{
    public Character character;
    public float targetPosture;
    public float maxPosture;
    public float duration;
}

public struct PlayerResurrectEvent : IEvent
{
}


#endregion

#region =========音频与特效=========

public struct FxEvent : IEvent
{
    public Vector3 playerTran;
    public float dir;
    public ParticalEffectType type;
}

public struct ReliseFxEvent : IEvent
{
}

public struct ChargingPullEvent : IEvent
{
    public float pullGravity;
}

public struct SynuEvent : IEvent
{
    public float count;
}

public struct PlayBGMEvent : IEvent
{
    public AudioClip clip;
    public float volumeScale;
    public float fadeDuration;
}

public struct StopBGMEvent : IEvent
{
    public float fadeDuration;
}

public struct PlayFXEvent : IEvent
{
    public AudioClip clip;
    public float volumeScale;
    public float pitchMin;
    public float pitchMax;
}

public struct VolumeChangeEvent : IEvent
{
    public AudioVolumeType volumeType;
    public float normalizedVolume;
}

#endregion

#region =========相机震动=========

public struct BlockCameraShakeEvent : IEvent
{
    public float Force;
}

public struct HeavyAtkCameraShakeEvent : IEvent
{
    public float Force;
}

public struct EnemyPostureBrokenEvent : IEvent
{
    public Transform target;
    public Vector3 focusPosition;
}

#endregion


#region =========存档系统相关=========

public struct SaveDataEvent : IEvent
{
}

public struct LoadDataEvent : IEvent
{
}

#endregion

#region =========游戏始末相关=========

public struct NewGameEvent : IEvent
{
}

public struct GameOverEvent : IEvent
{
}

public struct PauseEvnet : IEvent
{
}

public struct DemoCompleteEvent : IEvent
{
}

#endregion

#region =========Boss相关=========

public struct BossBattleStartEvent : IEvent
{
    public Character bossCharacter;
    public PostureSystem bossPosture;
}

public struct BossBattleEndEvent : IEvent
{
}

#endregion