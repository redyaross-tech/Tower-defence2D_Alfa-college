using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class WaveSpawnerManager : MonoBehaviour
{
    private const int FirstStageWaveCap = 5;

    [Header("References")]
    [SerializeField] private GameObject enemyPref;
    [Tooltip("Enemy prefab pool in order: basic, fast, tank, boss.")]
    [SerializeField] private List<GameObject> enemyPrefabs = new();
    [SerializeField] private RoadPathRenderer road;
    [SerializeField] private TowerDefenseUI ui;

    [Header("Settings")]
    [SerializeField] private int amount = 5;
    [SerializeField] private int additionalEnemiesPerWave = 1;
    [SerializeField] private float delay;
    [Tooltip("Chance to move the boss one place earlier, rolled again for each additional place.")]
    [SerializeField, Range(0f, 1f)] private float bossMoveEarlierChance = 0.3f;

    private readonly List<GameObject> spawnedEnemies = new();
    private int currentWave;
    private int totalWaves = FirstStageWaveCap;
    private bool isSpawning;

    void OnEnable()
    {
        if (ui != null)
        {
            ui.OnStartWaveClicked += StartNextWave;
        }
    }

    void OnDisable()
    {
        if (ui != null)
        {
            ui.OnStartWaveClicked -= StartNextWave;
        }
    }

    void Start()
    {
        if (road != null && road.level != null)
            totalWaves = Mathf.Max(1, road.level.totalWaves);

        if (ui != null)
        {
            ui.SetWave(0, totalWaves);
            ui.SetWaveRunning(false);
        }
    }

    public void StartNextWave()
    {
        if (isSpawning || ui == null || ui.IsGameOver || currentWave >= totalWaves) return;

        currentWave++;
        isSpawning = true;
        ui.SetWave(currentWave, totalWaves);
        ui.SetWaveRunning(true);
        StartCoroutine(SpawnWave());
    }

    IEnumerator SpawnWave()
    {
        if (!HasValidEnemyPrefab() || road == null)
        {
            Debug.LogError("WaveSpawnerManager: assign a road and enemy prefabs with an EnemyScript.");
            FinishWave();
            yield break;
        }

        yield return new WaitUntil(() => road.IsBuilt);

        int enemiesThisWave = GetEnemiesThisWave();
        List<GameObject> enemySpawnOrder = new List<GameObject>();
        for (int i = 0; i < enemiesThisWave; i++)
        {
            enemySpawnOrder.Add(GetEnemyPrefabForSpawn(i));
        }
        RandomizeEnemySpawnOrder(enemySpawnOrder);
        RandomizeBossSpawnPosition(enemySpawnOrder);

        for (int i = 0; i < enemySpawnOrder.Count; i++)
        {
            if (ui.IsGameOver)
                yield break;

            Vector3[] waypoints = road.GetCornerWorldPositions();

            if (waypoints.Length < 2)
            {
                Debug.LogError("WaveSpawnerManager: the road needs at least two corner points to spawn enemies.");
                FinishWave();
                yield break;
            }

            GameObject enemyPrefab = enemySpawnOrder[i];
            GameObject enemy = Instantiate(enemyPrefab, waypoints[0], Quaternion.identity);

            enemy.GetComponent<NextPointData>().NextPointID = 1;
            EnemyScript enemyScript = enemy.GetComponent<EnemyScript>();
            enemyScript.SetPath(waypoints);
            if (enemyPrefab == GetUsablePrefab(3))
                ui.ShowBossHealth(enemyScript);
            spawnedEnemies.Add(enemy);

            yield return new WaitForSeconds(delay);
        }

        while (!ui.IsGameOver && spawnedEnemies.Exists(enemy => enemy != null))
        {
            spawnedEnemies.RemoveAll(enemy => enemy == null);
            yield return null;
        }

        if (ui.IsGameOver)
            yield break;

        spawnedEnemies.Clear();
        FinishWave();
    }

    private void RandomizeEnemySpawnOrder(List<GameObject> enemySpawnOrder)
    {
        if (currentWave < 3 || currentWave > 5)
            return;

        int shuffleCount = enemySpawnOrder.Count;
        GameObject boss = GetUsablePrefab(3);
        bool bossIsLast = currentWave == totalWaves &&
                          shuffleCount > 0 &&
                          enemySpawnOrder[shuffleCount - 1] == boss;
        if (bossIsLast)
            shuffleCount--;

        for (int i = shuffleCount - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            GameObject enemy = enemySpawnOrder[i];
            enemySpawnOrder[i] = enemySpawnOrder[randomIndex];
            enemySpawnOrder[randomIndex] = enemy;
        }
    }

    private void RandomizeBossSpawnPosition(List<GameObject> enemySpawnOrder)
    {
        if (currentWave != totalWaves)
            return;

        GameObject boss = GetUsablePrefab(3);
        if (boss == null)
            return;

        int bossIndex = enemySpawnOrder.IndexOf(boss);
        if (bossIndex <= 0)
            return;

        float moveEarlierChance = Mathf.Clamp01(bossMoveEarlierChance);
        while (bossIndex > 0 && Random.value < moveEarlierChance)
        {
            enemySpawnOrder[bossIndex] = enemySpawnOrder[bossIndex - 1];
            enemySpawnOrder[bossIndex - 1] = boss;
            bossIndex--;
        }
    }

    void FinishWave()
    {
        isSpawning = false;

        if (ui != null)
        {
            if (currentWave >= totalWaves)
            {
                ui.SetWavesComplete();
            }
            else
            {
                ui.SetWaveRunning(false);
            }
        }
    }

    private bool HasValidEnemyPrefab()
    {
        if (enemyPrefabs != null)
        {
            foreach (GameObject prefab in enemyPrefabs)
            {
                if (prefab != null && prefab.TryGetComponent(out EnemyScript _))
                    return true;
            }
        }

        return enemyPref != null && enemyPref.TryGetComponent(out EnemyScript _);
    }

    private GameObject GetEnemyPrefabForSpawn(int spawnIndex)
    {
        GameObject basic = GetUsablePrefab(0);
        if (basic == null)
            basic = enemyPref;

        if (enemyPrefabs == null)
            return basic;

        GameObject fast = GetUsablePrefab(1);
        GameObject tank = GetUsablePrefab(2);
        GameObject boss = GetUsablePrefab(3);

        if (boss != null && currentWave == totalWaves && spawnIndex == enemiesThisWaveSpawnIndex())
            return boss;

        if (tank != null && currentWave >= 3)
        {
            int tankInterval = currentWave >= 4 ? 4 : 6;
            if (spawnIndex > 0 && (spawnIndex + 1) % tankInterval == 0)
                return tank;
        }

        if (fast != null && currentWave >= 2)
        {
            int fastInterval = currentWave >= 4 ? 3 : 4;
            if ((spawnIndex + 1) % fastInterval == 0)
                return fast;
        }

        return basic;
    }

    private GameObject GetUsablePrefab(int index)
    {
        if (enemyPrefabs == null || index < 0 || index >= enemyPrefabs.Count)
            return null;

        GameObject prefab = enemyPrefabs[index];
        return prefab != null && prefab.TryGetComponent(out EnemyScript _) ? prefab : null;
    }

    private int enemiesThisWaveSpawnIndex()
    {
        return Mathf.Max(0, GetEnemiesThisWave() - 1);
    }

    private int GetEnemiesThisWave()
    {
        int stageIncrease = Mathf.Max(0, totalWaves - FirstStageWaveCap);
        return amount + stageIncrease + (currentWave - 1) * additionalEnemiesPerWave;
    }
}
