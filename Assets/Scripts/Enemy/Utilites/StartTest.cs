using System;
using Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

public class StartTest : MonoBehaviour
{
    [Header("最后一个提示")] public Sign lastSign;

    [Header("敌人生成")] public GameObject enemyPrefab;
    public Transform enemySpawnPoint;

    [Header("击败后出现的传送门")] public GameObject portalObject;

    [Header("镜头动画")] public PlayableDirector cameraTimeline;

    [Header("触发设置")]
    [Tooltip("玩家走进该区域后直接开启战斗（无需强制按格挡键）")]
    public bool triggerOnPlayerEnter = true;

    private Character spawnedEnemyCharacter;
    private bool hasSpawnedEnemy;
    private BoxCollider2D triggerBox;

    private CinemachineBrain camBrain;

    private void Awake()
    {
        triggerBox = GetComponent<BoxCollider2D>();
        if (portalObject != null)
            portalObject.SetActive(false);
        if (camBrain == null)
            camBrain = Camera.main?.GetComponent<CinemachineBrain>();
    }

    private void Update()
    {
        if (hasSpawnedEnemy || !triggerOnPlayerEnter || triggerBox == null) return;

        Vector2 center = (Vector2)transform.TransformPoint(triggerBox.offset);
        Vector2 size = Vector2.Scale(triggerBox.size, new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)));
        var hit = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, LayerMask.GetMask("Player"));
        if (hit != null && hit.CompareTag("Player"))
        {
            StartBattle();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (triggerOnPlayerEnter)
        {
            StartBattle();
        }
    }

    private void OnEnable()
    {
        if (lastSign != null)
            lastSign.OnCompleted += OnLastSignCompleted;
        if (cameraTimeline != null)
            GetCineCam();
    }

    private void OnDisable()
    {
        if (lastSign != null)
            lastSign.OnCompleted -= OnLastSignCompleted;

        if (spawnedEnemyCharacter != null)
            spawnedEnemyCharacter.OnDeath -= OnEnemyDefeated;
    }

    private void GetCineCam()
    {
        if (cameraTimeline == null) return;

        foreach (var output in cameraTimeline.playableAsset.outputs)
        {
            if (output.sourceObject is CinemachineTrack)
            {
                cameraTimeline.SetGenericBinding(output.sourceObject, camBrain);
            }
        }
    }

    private void OnLastSignCompleted()
    {
        StartBattle();
    }

    private void StartBattle()
    {
        if (hasSpawnedEnemy || enemyPrefab == null) return;
        hasSpawnedEnemy = true;

        Vector3 spawnPos = enemySpawnPoint != null ? enemySpawnPoint.position : transform.position;
        GameObject enemyObj = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);

        if (cameraTimeline != null)
            cameraTimeline.Play();

        spawnedEnemyCharacter = enemyObj.GetComponentInChildren<Character>();
        if (spawnedEnemyCharacter != null)
        {
            spawnedEnemyCharacter.OnDeath += OnEnemyDefeated;
        }
    }

    private void OnEnemyDefeated()
    {
        if (spawnedEnemyCharacter != null)
            spawnedEnemyCharacter.OnDeath -= OnEnemyDefeated;

        if (portalObject != null)
            portalObject.SetActive(true);

        if (cameraTimeline != null)
            cameraTimeline.Play();
    }
}