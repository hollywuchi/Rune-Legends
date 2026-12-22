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

    private Character spawnedEnemyCharacter;
    private bool hasSpawnedEnemy;

    private CinemachineBrain camBrain;

    private void Awake()
    {
        if (portalObject != null)
            portalObject.SetActive(false);
        if (camBrain == null)
            camBrain = Camera.main?.GetComponent<CinemachineBrain>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var player = other.GetComponent<Player>();
        player.inputGate.SetLocked(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        var player = other.GetComponent<Player>();
        player.inputGate.SetLocked(false);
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
        if (hasSpawnedEnemy || enemyPrefab == null) return;
        hasSpawnedEnemy = true;

        Vector3 spawnPos = enemySpawnPoint != null ? enemySpawnPoint.position : transform.position;
        GameObject enemyObj = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);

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

        cameraTimeline.Play();
    }
}