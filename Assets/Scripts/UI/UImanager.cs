using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Runtime.InteropServices;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UImanager : MonoBehaviour
{
    public bool isMenu;
    public PlayerStateBar bar;
    public BossStateBar bossBar;
    [Header("事件监听")]
    private EventBinding<FocusUIChangeEvent> focusUIChangeEventBinding;
    private EventBinding<SceneLoadEvent> sceneLoadEventBinding;
    private EventBinding<LoadDataEvent> loadDataEventBinding;
    private EventBinding<AfterSceneLoadEvent> AfterLoadSceneEventBinding;
    private EventBinding<GameOverEvent> gameOverEventBinding;
    private EventBinding<BackToMenuEvent> backToMenuEventBinding;
    private EventBinding<SynuEvent> synuEventBinding;
    private EventBinding<DemoCompleteEvent> demoCompleteEventBinding;
    private EventBinding<BossBattleStartEvent> bossBattleStartEventBinding;
    private EventBinding<BossBattleEndEvent> bossBattleEndEventBinding;
    private EventBinding<PoseChangeEvent> poseChangeEventBinding;
    [Header("组件")]
    public UIAnimations UIanim;
    public GameObject PoseUI;
    public GameObject GameOverPanle;
    public GameObject RestartBut;
    public GameObject mobleTouch;
    public GameObject PauseMenu;
    public Button SettingButton;
    public Button PauseMenuSettingButton;
    public Slider AudioSlider;
    public InputManager Actions;
    public Character character;

    [Header("Demo 结算界面")]
    public GameObject DemoCompletePanel;
    public GameObject DemoCompleteBackBut;
    public UIRuneDissolveVisual DemoCompleteRune;
    [Min(0f)] public float demoCompleteFadeDuration = 0.8f;

    void Awake()
    {
        SettingButton.onClick.AddListener(TogglePausePanle);    //添加一个监听
        if (AudioSlider != null)
        {
            AudioSlider.onValueChanged.AddListener(OnAudioSliderChanged);
        }
    }

    private void OnDestroy()
    {
        if (AudioSlider != null)
        {
            AudioSlider.onValueChanged.RemoveListener(OnAudioSliderChanged);
        }
    }
    private void OnEnable()
    {
        // characterHealthEventBinding = new EventBinding<HealthChangeEvent>(HealthChange);
        focusUIChangeEventBinding = new EventBinding<FocusUIChangeEvent>(PowerChange);
        backToMenuEventBinding = new EventBinding<BackToMenuEvent>(LoadData);
        loadDataEventBinding = new EventBinding<LoadDataEvent>(LoadData);
        AfterLoadSceneEventBinding = new EventBinding<AfterSceneLoadEvent>(CheckPlatformAndMenu);
        gameOverEventBinding = new EventBinding<GameOverEvent>(GameOver);
        synuEventBinding = new EventBinding<SynuEvent>(OnSync);
        demoCompleteEventBinding = new EventBinding<DemoCompleteEvent>(OnDemoComplete);
        bossBattleStartEventBinding = new EventBinding<BossBattleStartEvent>(OnBossBattleStart);
        bossBattleEndEventBinding = new EventBinding<BossBattleEndEvent>(OnBossBattleEnd);
        poseChangeEventBinding = new EventBinding<PoseChangeEvent>(OnBossPostureChange);


        // EventBus<HealthChangeEvent>.Register(characterHealthEventBinding);
        EventBus<FocusUIChangeEvent>.Register(focusUIChangeEventBinding);
        EventBus<AfterSceneLoadEvent>.Register(AfterLoadSceneEventBinding);
        EventBus<LoadDataEvent>.Register(loadDataEventBinding);
        EventBus<GameOverEvent>.Register(gameOverEventBinding);
        EventBus<BackToMenuEvent>.Register(backToMenuEventBinding);
        EventBus<SynuEvent>.Register(synuEventBinding);
        EventBus<DemoCompleteEvent>.Register(demoCompleteEventBinding);
        EventBus<BossBattleStartEvent>.Register(bossBattleStartEventBinding);
        EventBus<BossBattleEndEvent>.Register(bossBattleEndEventBinding);
        EventBus<PoseChangeEvent>.Register(poseChangeEventBinding);

        if (character != null)
            character.OnHealthChange += HealthChange;
    }

    void Start()
    {
        Actions = GameObject.FindGameObjectWithTag("Player").GetComponent<Player>().inputActions;   //获取输入系统
        Actions.UI.Pause.performed += _ => TogglePausePanle();   //添加一个监听，按下暂停键时调用TogglePausePanle方法
    }



    private void OnDisable()
    {
        // EventBus<HealthChangeEvent>.Deregister(characterHealthEventBinding);
        EventBus<FocusUIChangeEvent>.Deregister(focusUIChangeEventBinding);
        EventBus<AfterSceneLoadEvent>.Deregister(AfterLoadSceneEventBinding);
        EventBus<LoadDataEvent>.Deregister(loadDataEventBinding);
        EventBus<GameOverEvent>.Deregister(gameOverEventBinding);
        EventBus<BackToMenuEvent>.Deregister(backToMenuEventBinding);
        EventBus<SynuEvent>.Deregister(synuEventBinding);
        EventBus<DemoCompleteEvent>.Deregister(demoCompleteEventBinding);
        EventBus<BossBattleStartEvent>.Deregister(bossBattleStartEventBinding);
        EventBus<BossBattleEndEvent>.Deregister(bossBattleEndEventBinding);
        EventBus<PoseChangeEvent>.Deregister(poseChangeEventBinding);

        if (character != null)
            character.OnHealthChange -= HealthChange;
    }

    private void OnSync(SynuEvent e)
    {
        if (AudioSlider != null)
        {
            AudioSlider.SetValueWithoutNotify(e.count);
        }
    }

    private void OnAudioSliderChanged(float value)
    {
        EventBus<VolumeChangeEvent>.Raise(new VolumeChangeEvent
        {
            volumeType = AudioVolumeType.Master,
            normalizedVolume = value
        });
    }

    public void TogglePausePanle()
    {
        if (DemoCompletePanel != null && DemoCompletePanel.activeInHierarchy)
            return;

        if (PauseMenu.activeInHierarchy)     //*activeInHierarchy判断是否为开启状态,可以做到简单的逻辑门
        {
            UIanim.PlayExitAnimation(() =>
            {
                PauseMenu.SetActive(false);
                Time.timeScale = 1;
            });    //播放退出动画，动画结束后关闭菜单
        }
        else
        {
            EventBus<PauseEvnet>.Raise(new PauseEvnet { });
            PauseMenu.SetActive(true);
            EventSystem.current.SetSelectedGameObject(PauseMenuSettingButton.gameObject);   //设置默认选中按钮
            Time.timeScale = 0;             //暂停游戏
        }
    }
    private void GameOver()
    {
        GameOverPanle.SetActive(true);
        EventSystem.current.SetSelectedGameObject(RestartBut);
    }

    private void OnDemoComplete()
    {
        if (DemoCompletePanel == null) return;

        DemoCompletePanel.SetActive(true);
        var rune = GetDemoCompleteRune();
        rune?.ResetImmediate();

        if (DemoCompletePanel.TryGetComponent<CanvasGroup>(out var cg))
        {
            cg.DOKill();
            if (demoCompleteFadeDuration > 0f)
            {
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = true;
                cg.DOFade(1f, demoCompleteFadeDuration)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        cg.interactable = true;
                        rune?.PlayReveal();
                    });
            }
            else
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
                rune?.PlayReveal();
            }
        }
        else
        {
            rune?.PlayReveal();
        }

        if (DemoCompleteBackBut != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(DemoCompleteBackBut);
        }
    }
    public void CheckPlatformAndMenu(AfterSceneLoadEvent e)
    {
        mobleTouch.SetActive(Application.isMobilePlatform);

        isMenu = e.LoadScene.sceneType == SceneType.Menu;
        bar.gameObject.SetActive(!isMenu);
        SettingButton.gameObject.SetActive(!isMenu);

        if (PoseUI != null)
        {
            if (isMenu && PoseUI.TryGetComponent<PostureLine>(out var postureLine))
                postureLine.HideImmediate();
            PoseUI.SetActive(!isMenu);
        }

        if (isMenu)
        {
            GetBossBar()?.Hide(true);
        }
    }

    private void LoadData()
    {
        GameOverPanle.SetActive(false);
        mobleTouch.SetActive(false);
        GetBossBar()?.Hide(true);

        if (PoseUI != null && PoseUI.TryGetComponent<PostureLine>(out var postureLine))
        {
            postureLine.HideImmediate();
        }

        if (DemoCompletePanel != null)
        {
            GetDemoCompleteRune()?.ResetImmediate();
            if (DemoCompletePanel.TryGetComponent<CanvasGroup>(out var cg))
            {
                cg.DOKill();
            }
            DemoCompletePanel.SetActive(false);
        }
    }

    private void OnBossBattleStart(BossBattleStartEvent e)
    {
        GetBossBar()?.Show(e.bossCharacter, e.bossPosture);
    }

    private void OnBossBattleEnd()
    {
        GetBossBar()?.Hide();
    }

    private void OnBossPostureChange(PoseChangeEvent e)
    {
        var targetBossBar = GetBossBar();
        if (targetBossBar != null && targetBossBar.gameObject.activeInHierarchy)
        {
            targetBossBar.HandlePostureChange(e);
        }
    }

    private BossStateBar GetBossBar()
    {
        if (bossBar != null) return bossBar;
        bossBar = FindObjectOfType<BossStateBar>(true);
        return bossBar;
    }

    private UIRuneDissolveVisual GetDemoCompleteRune()
    {
        if (DemoCompleteRune != null) return DemoCompleteRune;
        return DemoCompletePanel != null
            ? DemoCompletePanel.GetComponentInChildren<UIRuneDissolveVisual>(true)
            : null;
    }

    private void HealthChange(float currentHealth,float maxHealth)
    {
        var persent = currentHealth / maxHealth;
        bar.ChangeHealth(persent);
    }

    private void PowerChange(FocusUIChangeEvent e)
    {
        var persent = e.currentFocus / e.maxFocus;
        bar.ChangePower(persent);
    }

    public void OpenLink(string url)
    {
        Application.OpenURL(url);
    }

    public void BackToMenu()
    {
        EventBus<BackToMenuEvent>.Raise(new BackToMenuEvent { });
    }
}
