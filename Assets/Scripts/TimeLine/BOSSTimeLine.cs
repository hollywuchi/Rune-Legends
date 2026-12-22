using System.Collections;
using Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

public class BOSSTimeLine : MonoBehaviour
{
    public PlayableDirector director;

    public GameObject rock;

    public Character bossChar;
    public PostureSystem bossPosture;

    public BehaviorTreeRunner beRunner;
    private CinemachineBrain cameraBrain;

    public AudioClip bossBGM;

    [Header("Demo 结算")]
    public AudioClip endingBGM;
    [Min(0f)] public float endingBgmFadeDuration = 1.5f;
    [Min(0f)] public float demoCompleteDelay = 2.0f;

    private EventBinding<GameOverEvent> gameOverEventBinding;
    private EventBinding<PlayerResurrectEvent> playerResurrectBinding;

    private Player lockedPlayer;
    private BossRockGate rockGate;
    private Coroutine demoCompleteCoroutine;
    private bool isInBattle;
    private bool isBossDefeated;

    private Vector3 bossInitialPos;
    private Quaternion bossInitialRot;
    private Vector3 bossInitialScale;
    private bool hasCachedBossTransform;

    private void Awake()
    {
        if (cameraBrain == null)
            cameraBrain = Camera.main?.GetComponent<CinemachineBrain>();

        rockGate = GetRockGate();
        if (rock != null && rock.activeSelf)
            rockGate?.Hide(true);

        var bossTrans = bossChar != null ? bossChar.transform : (beRunner != null ? beRunner.transform : null);
        if (bossTrans != null)
        {
            bossInitialPos = bossTrans.position;
            bossInitialRot = bossTrans.rotation;
            bossInitialScale = bossTrans.localScale;
            hasCachedBossTransform = true;
        }
    }

    private void OnEnable()
    {
        gameOverEventBinding = new EventBinding<GameOverEvent>(BossAfterGameOver);
        playerResurrectBinding = new EventBinding<PlayerResurrectEvent>(ResetBossAfterResurrect);

        EventBus<GameOverEvent>.Register(gameOverEventBinding);
        EventBus<PlayerResurrectEvent>.Register(playerResurrectBinding);

        if (bossChar != null)
            bossChar.OnDeath += OnBossDeath;
    }

    private void OnDisable()
    {
        EventBus<GameOverEvent>.Deregister(gameOverEventBinding);
        EventBus<PlayerResurrectEvent>.Deregister(playerResurrectBinding);

        if (bossChar != null)
            bossChar.OnDeath -= OnBossDeath;

        if (demoCompleteCoroutine != null)
        {
            StopCoroutine(demoCompleteCoroutine);
            demoCompleteCoroutine = null;
        }

        UnlockPlayerInput();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || isInBattle || isBossDefeated) return;

        isInBattle = true;

        var player = other.GetComponent<Player>() ?? other.GetComponentInParent<Player>();
        LockPlayerInput(player);

        GetMianCam();
        if (director != null)
        {
            director.gameObject.SetActive(true);
            director.time = 0;
            director.Play();
        }
        ShowRock();
    }

    private void GetMianCam()
    {
        if (director == null) return;

        foreach (var output in director.playableAsset.outputs)
        {
            if (output.sourceObject is CinemachineTrack)
            {
                director.SetGenericBinding(output.sourceObject, cameraBrain);
            }
        }
    }


    public void ShackCam()
    {
        EventBus<HeavyAtkCameraShakeEvent>.Raise(new HeavyAtkCameraShakeEvent { Force = 2 });
    }

    public void ShowUI()
    {
        if (bossChar == null) return;

        EventBus<BossBattleStartEvent>.Raise(new BossBattleStartEvent
        {
            bossCharacter = bossChar,
            bossPosture = bossPosture
        });
    }

    public void FinishInto()
    {
        UnlockPlayerInput();

        if (beRunner == null) return;
        beRunner.isInto = true;
    }

    public void PlayBossBGM()
    {
        EventBus<PlayBGMEvent>.Raise(new PlayBGMEvent
        {
            clip = bossBGM,
            volumeScale = 1,
            fadeDuration = 0.8f
        });
    }

    public void StopCurrentBGM()
    {
        EventBus<StopBGMEvent>.Raise(new StopBGMEvent { fadeDuration = 0.8f });
    }

    private void BossAfterGameOver()
    {
        UnlockPlayerInput();

        EventBus<BossBattleEndEvent>.Raise(new BossBattleEndEvent { });

        if (beRunner != null)
            beRunner.isInto = false;

        if (bossChar != null && bossChar.TryGetComponent<EnemyMotor>(out var motor))
            motor.Stop();
    }

    public void ShowRock() => GetRockGate()?.Show();

    private void ResetBossAfterResurrect()
    {
        if (isBossDefeated || bossChar == null || bossChar.currentHealth <= 0f) return;

        isInBattle = false;
        GetRockGate()?.Hide(true);

        if (director != null)
        {
            director.Stop();
            director.time = 0;
            director.gameObject.SetActive(false);
        }

        bossChar.RestartHealth();
        bossPosture?.ResetPosture();
        beRunner?.ResetTree(false);

        if (bossChar.TryGetComponent<EnemyMotor>(out var motor))
            motor.ResetState();

        if (hasCachedBossTransform)
        {
            bossChar.transform.position = bossInitialPos;
            bossChar.transform.rotation = bossInitialRot;
            bossChar.transform.localScale = bossInitialScale;
        }

        if (bossChar.TryGetComponent<Animator>(out var anim))
        {
            anim.Rebind();
            anim.Update(0f);
        }
    }

    private void LockPlayerInput(Player player)
    {
        if (player == null) return;

        lockedPlayer = player;
        lockedPlayer.inputGate?.SetLocked(true);

        if (lockedPlayer.motor != null)
        {
            lockedPlayer.motor.StopForceMove();
            lockedPlayer.motor.SetVelocity(Vector2.zero);
        }
    }

    private void UnlockPlayerInput()
    {
        if (lockedPlayer == null) return;

        lockedPlayer.inputGate?.SetLocked(false);
        lockedPlayer = null;
    }

    private void OnBossDeath()
    {
        isBossDefeated = true;
        isInBattle = false;
        UnlockPlayerInput();
        GetRockGate()?.Hide(false);
        EventBus<BossBattleEndEvent>.Raise(new BossBattleEndEvent { });

        if (endingBGM != null)
        {
            EventBus<PlayBGMEvent>.Raise(new PlayBGMEvent
            {
                clip = endingBGM,
                volumeScale = 1f,
                fadeDuration = endingBgmFadeDuration
            });
        }
        else
        {
            EventBus<StopBGMEvent>.Raise(new StopBGMEvent { fadeDuration = endingBgmFadeDuration });
        }

        if (demoCompleteCoroutine != null)
        {
            StopCoroutine(demoCompleteCoroutine);
        }
        demoCompleteCoroutine = StartCoroutine(DemoCompleteRoutine());
    }

    private IEnumerator DemoCompleteRoutine()
    {
        if (demoCompleteDelay > 0f)
        {
            yield return new WaitForSeconds(demoCompleteDelay);
        }

        demoCompleteCoroutine = null;
        EventBus<DemoCompleteEvent>.Raise(new DemoCompleteEvent());
    }

    private BossRockGate GetRockGate()
    {
        if (rockGate != null) return rockGate;
        if (rock == null) return null;

        rockGate = rock.GetComponent<BossRockGate>();
        if (rockGate == null)
        {
            rockGate = rock.AddComponent<BossRockGate>();
        }
        return rockGate;
    }
}