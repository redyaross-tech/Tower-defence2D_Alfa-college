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

    [Header("Settings")]
    [SerializeField] private int amount;
    [SerializeField] private float delay;
    [SerializeField] private int enemySortingOrder = 10;

    private readonly List<GameObject> spawnedEnemies = new();

    void Start()
    {
        StartCoroutine(SpawnEnemy(amount));
    }

    IEnumerator SpawnEnemy(int amount)
    {
        if (enemyPref == null || road == null) yield break;

        if (!enemyPref.TryGetComponent(out EnemyScript _)) yield break;

        yield return new WaitUntil(() => road.IsBuilt);

        for (int i = 0; i < amount; i++)
        {
            Vector3[] waypoints = road.GetCornerWorldPositions();

            if (waypoints.Length < 2) yield break;

            GameObject enemy = Instantiate(enemyPref, waypoints[0], Quaternion.identity);

            enemy.GetComponent<NextPointData>().NextPointID = 1;

            enemy.GetComponent<EnemyScript>().SetPath(waypoints);

            spawnedEnemies.Add(enemy);

            yield return new WaitForSeconds(delay);
        }
    }
}
