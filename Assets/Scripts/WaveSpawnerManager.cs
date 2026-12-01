using System.Collections;
using UnityEngine;

public class WaveSpawnerManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject enemyPref;
    [Header("Settings")]
    [SerializeField] private int amount;
    [SerializeField] private float delay;

    IEnumerator SpawnEnmey(int amount)
    {
        for (int i = 0; i <= amount; i++)
        {
            GameObject spawnedEnemy = Instantiate(enemyPref, new Vector3(0, 0, 0), Quaternion.identity);
            yield return new WaitForSeconds(delay);
        }
    }

    void Start()
    {
        StartCoroutine(SpawnEnmey(amount));
    }
}