using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class WaveSpawnerManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject enemyPref;
    [SerializeField] private RoadPathRenderer road;
    [SerializeField] private TowerDefenseUI ui;

    [Header("Settings")]
    [SerializeField] private int amount = 5;
    [SerializeField] private int additionalEnemiesPerWave = 1;
    [SerializeField] private float delay;

    private readonly List<GameObject> spawnedEnemies = new();
    private int currentWave;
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
        if (ui != null)
        {
            ui.SetWave(0, ui.totalWaves);
            ui.SetWaveRunning(false);
        }
    }

    public void StartNextWave()
    {
        if (isSpawning || ui == null || currentWave >= ui.totalWaves) return;

        currentWave++;
        isSpawning = true;
        ui.SetWave(currentWave, ui.totalWaves);
        ui.SetWaveRunning(true);
        StartCoroutine(SpawnWave());
    }

    IEnumerator SpawnWave()
    {
        if (enemyPref == null || road == null || !enemyPref.TryGetComponent(out EnemyScript _))
        {
            Debug.LogError("WaveSpawnerManager: assign a road and an enemy prefab with an EnemyScript.");
            FinishWave();
            yield break;
        }

        yield return new WaitUntil(() => road.IsBuilt);

        int enemiesThisWave = amount + (currentWave - 1) * additionalEnemiesPerWave;

        for (int i = 0; i < enemiesThisWave; i++)
        {
            Vector3[] waypoints = road.GetCornerWorldPositions();

            if (waypoints.Length < 2)
            {
                Debug.LogError("WaveSpawnerManager: the road needs at least two corner points to spawn enemies.");
                FinishWave();
                yield break;
            }

            GameObject enemy = Instantiate(enemyPref, waypoints[0], Quaternion.identity);

            enemy.GetComponent<NextPointData>().NextPointID = 1;
            enemy.GetComponent<EnemyScript>().SetPath(waypoints);
            spawnedEnemies.Add(enemy);

            yield return new WaitForSeconds(delay);
        }

        while (spawnedEnemies.Exists(enemy => enemy != null))
        {
            spawnedEnemies.RemoveAll(enemy => enemy == null);
            yield return null;
        }

        spawnedEnemies.Clear();
        FinishWave();
    }

    void FinishWave()
    {
        isSpawning = false;

        if (ui != null)
        {
            if (currentWave >= ui.totalWaves)
            {
                ui.SetWavesComplete();
            }
            else
            {
                ui.SetWaveRunning(false);
            }
        }
    }
}
