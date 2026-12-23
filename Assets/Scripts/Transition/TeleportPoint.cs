using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEditor;
using UnityEngine;

public class TeleportPoint : MonoBehaviour, IInteractable
{
    public GameSceneSO SceneToGo;
    public Vector3 PositionToGo;

    public SpriteRenderer logo;

    private Player player;
    private Animator anim;
    private bool finishAnim;

    private EventBinding<AfterSceneLoadEvent> afterSceneLoadEventBinding;

    private void Awake()
    {
        anim = GetComponent<Animator>();

        // 用作展示/单向出口的传送门没有目标场景，直接隐藏按键提示
        if (SceneToGo == null && logo != null)
        {
            logo.DOKill();
            logo.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (player != null && player.inputActions.MoveSystem.WakeUp.WasPressedThisFrame() && SceneToGo != null)
        {
            player = null;
            TriggerAction();
        }

        if (finishAnim)
        {
            finishAnim = false;
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        if (SceneToGo != null) return;
        afterSceneLoadEventBinding = new EventBinding<AfterSceneLoadEvent>(CloseTeleport);
        EventBus<AfterSceneLoadEvent>.Register(afterSceneLoadEventBinding); 
    }

    private void OnDisable()
    {
        if (SceneToGo != null) return;
        EventBus<AfterSceneLoadEvent>.Deregister(afterSceneLoadEventBinding);
    }

    private void CloseTeleport()
    {
        if (anim == null) return;
        anim.SetTrigger("Close");
    }

    public void FinishAnim() => finishAnim = true;

    public void TriggerAction()
    {
        EventBus<SceneLoadEvent>.Raise(new SceneLoadEvent
        {
            LocationToLoad = SceneToGo,
            posToGo = PositionToGo,
            fadeScreen = true
        });
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (SceneToGo == null || !other.CompareTag("Player")) return;
        player = other.GetComponent<Player>();
        logo?.DOFade(1, 0.3f);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (SceneToGo == null || !other.CompareTag("Player")) return;
        if (other.GetComponent<Player>() == player)
            player = null;
        logo?.DOFade(0, 0.3f);
    }
}