using System;
using System.Collections;
using Unity.Android.Types;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour, ISaveable
{
    #region 参数部分
    public Transform playerPos;
    public Vector3 firstPosition;
    public Vector3 menuPosition;
    [Header("事件监听")]
    private EventBinding<SceneLoadEvent> sceneLoadEventBinding;
    private EventBinding<NewGameEvent> newGameEventBinding;
    private EventBinding<BackToMenuEvent> backToMenuEventBinding;
    [Header("事件广播")]
    // public VoidSo SceneAfterEvnet;
    // public FadeEventSO fadeEvent;
    // public SceneLoadEventSO SceneUnloadEvent;
    [Header("场景")]
    public GameSceneSO firstLoadScene;
    public GameSceneSO menuScene;
    GameSceneSO currentLoadedScene;
    GameSceneSO SceneToLoad;
    Vector3 Newplayerpos;
    bool FadeScreen;
    bool isLoading;

    private bool isNewGameLoad;

    public float fadeduration; // 等待的时间
    public bool IsInMenu => currentLoadedScene == null || currentLoadedScene.sceneType == SceneType.Menu;
    #endregion
    private void Awake()
    {
        // // Addressables.LoadSceneAsync(firstLoadScene.sceneReference,LoadSceneMode.Additive);
        // currentLoadedScene  = firstLoadScene;
        // // 异步加载场景，加载场景的代码
        // currentLoadedScene.sceneReference.LoadSceneAsync(LoadSceneMode.Additive);

    }
    private void Start()
    {
        // Initialization();    
        // SceneLoadEventSO.RaiseLoadRequestEvent(menuScene, menuPosition, true);
        EventBus<SceneLoadEvent>.Raise(new SceneLoadEvent
        {
            LocationToLoad = menuScene,
            posToGo = menuPosition,
            fadeScreen = true
        });
    }

    // void Update()
    // {
    //     if (currentLoadedScene != null && currentLoadedScene == menuScene)
    //     {
    //         Player player = playerPos.GetComponent<Player>();
    //         player.inputActions.Disable();
    //     }
    // }
    private void OnEnable()
    {
        sceneLoadEventBinding = new EventBinding<SceneLoadEvent>(OnLoadRequestEvent);
        newGameEventBinding = new EventBinding<NewGameEvent>(Initialization);
        backToMenuEventBinding = new EventBinding<BackToMenuEvent>(BackToMenu);


        EventBus<SceneLoadEvent>.Register(sceneLoadEventBinding);
        EventBus<NewGameEvent>.Register(newGameEventBinding);
        EventBus<BackToMenuEvent>.Register(backToMenuEventBinding);

        ISaveable saveable = this;
        saveable.RegisterSaveData();
    }
    private void OnDisable()
    {
        EventBus<SceneLoadEvent>.Deregister(sceneLoadEventBinding);
        EventBus<NewGameEvent>.Deregister(newGameEventBinding);
        EventBus<BackToMenuEvent>.Deregister(backToMenuEventBinding);

        ISaveable saveable = this;
        saveable.UnRegisterSaveData();
    }



    /// <summary>
    /// 初始化场景
    /// </summary>
    public void Initialization()
    {
        SceneToLoad = firstLoadScene;
        isNewGameLoad = true;
        
        EventBus<SceneLoadEvent>.Raise(new SceneLoadEvent
        {
            LocationToLoad = SceneToLoad,
            posToGo = firstPosition,
            fadeScreen = true
        });
    }
    
    // private void 
    /// <summary>
    /// 加载场景方法
    /// </summary>
    /// <param name="e"></param>
    private void OnLoadRequestEvent(SceneLoadEvent e)
    {
        if (isLoading)
            return;
        isLoading = true;
        SceneToLoad = e.LocationToLoad;
        Newplayerpos = e.posToGo;
        FadeScreen = e.fadeScreen;

        // 如果当前没有场景，那么就加载一个场景进来
        if (currentLoadedScene != null)
        {
            StartCoroutine(UnLoadPreviousScene());
        }
        else
        {
            loadNewScene();
        }
    }

    /// <summary>
    /// 卸载之前的场景
    /// </summary>
    /// <returns></returns>
    IEnumerator UnLoadPreviousScene()
    {
        if (FadeScreen)
        {
            // fadeEvent.FadeIn(fadeduration);
            EventBus<SceneFadeEvent>.Raise(new SceneFadeEvent
            {
                target = new Color(0, 0, 0, 1),
                Duration = fadeduration,
                fadeIn = true
            });
        }
        yield return new WaitForSeconds(fadeduration);
        // 广播关闭血条显示(与之前逻辑不同，这次是在卸载时处理的UI，之前是在卸载之前处理的)
        // SceneUnloadEvent.RaiseLoadRequestEvent(SceneToLoad, Newplayerpos, true);
        EventBus<SceneUnloadEvent>.Raise(new SceneUnloadEvent { });
        yield return currentLoadedScene.sceneReference.UnLoadScene();
        // 关闭人物防止下坠
        playerPos.gameObject.SetActive(false);
        loadNewScene();
    }
    /// <summary>
    /// 加载新的场景
    /// </summary>
    void loadNewScene()
    {
        var loadingOption = SceneToLoad.sceneReference.LoadSceneAsync(LoadSceneMode.Additive, true);
        loadingOption.Completed += OnloadCompleted;// 场景加载事件，加载完成之后，这是写好的方法
    }

    private void OnloadCompleted(AsyncOperationHandle<SceneInstance> obj)
    {
        currentLoadedScene = SceneToLoad;//改变当前场景（理论上）
        playerPos.position = Newplayerpos;//传送玩家
        playerPos.gameObject.SetActive(true);//玩家可视化
        // NOTICE:再次强制注册玩家
        // ISaveable saveable = playerPos.gameObject.GetComponent<Character>();
        // saveable.RegisterSaveData();
        
        if (FadeScreen)
        {
            // fadeEvent.FadeOut(fadeduration);//淡出界面
            EventBus<SceneFadeEvent>.Raise(new SceneFadeEvent
            {
                target = new Color(0, 0, 0, 0),
                Duration = fadeduration,
                fadeIn = false
            });
        }
        isLoading = false;
        
        var fromNewGame = isNewGameLoad;
        isNewGameLoad = false;
        EventBus<AfterSceneLoadEvent>.Raise(new AfterSceneLoadEvent
        {
            LoadScene = currentLoadedScene,
            isNewGame = fromNewGame
        });
    }

    public void BackToMenu()
    {
        isNewGameLoad = false;
        Time.timeScale = 1f;       // 让系统更加连贯
        EventBus<SceneLoadEvent>.Raise(new SceneLoadEvent
        {
            LocationToLoad = menuScene,
            posToGo = menuPosition,
            fadeScreen = true
        });
    }
    #region 数据保存
    public DataDefination GetSaveID()
    {
        return GetComponent<DataDefination>();
    }

    public void GetSaveData(Data data)
    {
        if (!IsInMenu)
        {
            data.SaveGameScene(currentLoadedScene);
        }
    }

    public void loadData(Data data)
    {
        if (!data.HasSavedScene())
            return;

        isNewGameLoad = false;
        GameSceneSO savedScene = data.GetSaveScene();
        if (savedScene == null)
            return;

        string playerID = Player.GetSaveIDString(playerPos);
        Vector3 posToGo = data.TryGetPosition(playerID, out var savedPos) ? savedPos : firstPosition;

        EventBus<SceneLoadEvent>.Raise(new SceneLoadEvent
        {
            LocationToLoad = savedScene,
            posToGo = posToGo,
            fadeScreen = true
        });
    }
    #endregion
}
