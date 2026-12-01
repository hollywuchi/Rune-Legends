using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Menu : MonoBehaviour
{
    public GameObject NewGameButton;
    public Button startButton;
    public Button continueButton;

    private void OnEnable()
    {
        // 默认选中第一个按钮
        EventSystem.current.SetSelectedGameObject(NewGameButton);
        startButton.onClick.AddListener(StartNewGame);

        if (continueButton != null)
        {
            continueButton.interactable = SaveManager.instance != null && SaveManager.instance.HasSaveFile();
            continueButton.onClick.AddListener(ContinueGame);
        }
    }
    void OnDisable()
    {
        startButton.onClick.RemoveAllListeners();
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
        }
    }
    private void StartNewGame()
    {
        EventBus<NewGameEvent>.Raise(new NewGameEvent { });
    }

    public void ContinueGame()
    {
        if (SaveManager.instance != null && SaveManager.instance.HasSaveFile())
        {
            EventBus<LoadDataEvent>.Raise(new LoadDataEvent { });
        }
    }


    public void ExitGame()
    {
        Debug.Log("退出游戏");
        Application.Quit();
    }
}
