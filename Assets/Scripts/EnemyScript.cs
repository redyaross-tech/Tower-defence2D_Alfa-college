using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyScript : MonoBehaviour
{
    // The enemy prefab to spawn (put your enemy sprite on this prefab).
    // If this is filled in, it is ALWAYS used, whatever prefab the caller passes in.
    // [SerializeField] public GameObject BasicEnemyPrefab;
    public SOEnemyData enemyData;

    // The object with the RoadPathRenderer on it (the road the enemies walk along)
    [SerializeField] public RoadPathRenderer Road;

    [Header("Fallbacks")]
    [Tooltip("Used when the enemy's EnemyData.Speed is 0 or missing, so enemies never stand still.")]
    public float FallbackSpeed = 3f;
    [Tooltip("Enemy sprites are raised to at least this Sorting Order so they draw above the road.")]
    public int EnemySortingOrder = 10;

    // Active enemies. Not static, so a scene reload can't leave destroyed enemies in it.
    private readonly List<GameObject> Enemies = new List<GameObject>();

    // Corner points of the road in world space: first = spawn, last = goal
    private Vector3[] waypoints = new Vector3[0];

    private bool warnedSpeed;

    void FixedUpdate()
    {
        if (Enemies.Count >= 1 && waypoints.Length >= 2)
        {
            MoveEnemies();
        }
    }

    // Spawns enemies one by one at the start of the road and adds them to the list.
    // 'prefab' is only used when BasicEnemyPrefab is empty.
    // public IEnumerator SpawnEnemyCoroutine(GameObject prefab, int amount, float delay)
    // {
    //     GameObject toSpawn = BasicEnemyPrefab != null ? BasicEnemyPrefab : prefab;

    //     if (toSpawn == null)
    //     {
    //         Debug.LogError("EnemyScript: no enemy prefab. Drag one into 'Basic Enemy Prefab'.");
    //         yield break;
    //     }

    //     if (Road == null)
    //     {
    //         Debug.LogError("EnemyScript: drag the object with RoadPathRenderer into the 'Road' field.");
    //         yield break;
    //     }

    //     for (int i = 0; i < amount; i++)
    //     {
    //         yield return new WaitForSeconds(delay);

    //         // Read the points when spawning, so they always match where the road was drawn
    //         waypoints = Road.GetCornerWorldPositions();
    //         if (waypoints.Length < 2)
    //         {
    //             Debug.LogError("EnemyScript: the road needs at least 2 corner points.");
    //             yield break;
    //         }

    //         GameObject enemy = Instantiate(toSpawn, waypoints[0], Quaternion.identity);

    //         // Make sure the enemy has the components the movement needs
    //         NextPointData next = GetOrAdd<NextPointData>(enemy);
    //         GetOrAdd<EnemyData>(enemy);

    //         // Draw the enemy above the road
    //         SetSortingOrder(enemy);

    //         // Point 0 is the spawn itself, so the first target is point 1
    //         next.NextPointID = 1;
    //         Enemies.Add(enemy);
    //     }
    // }

    // Moves the enemies along the road and removes them when they reach the end
    void MoveEnemies()
    {
        // Count backwards so removing an item doesn't skip the next one
        for (int i = Enemies.Count - 1; i >= 0; i--)
        {
            GameObject enemy = Enemies[i];

            // Destroyed somewhere else (killed by a tower, scene change, ...)
            if (enemy == null)
            {
                Enemies.RemoveAt(i);
                continue;
            }

            NextPointData next = enemy.GetComponent<NextPointData>();
            // EnemyData data = enemy.GetComponent<EnemyData>();
            if (next == null || enemyData == null)
            {
                Enemies.RemoveAt(i);
                continue;
            }

            Vector3 target = waypoints[next.NextPointID];

            // Use the enemy's own Speed, or the fallback if it is 0 (e.g. a freshly added EnemyData)
            float speed = enemyData.Speed > 0 ? enemyData.Speed : FallbackSpeed;
            if (enemyData.Speed <= 0 && !warnedSpeed)
            {
                warnedSpeed = true;
                Debug.LogWarning("EnemyScript: EnemyData.Speed is 0 on '" + enemy.name +
                                "'. Using FallbackSpeed. Set Speed on your enemy prefab.");
            }

            // 10f (not 10) so a whole-number Speed isn't rounded down by integer division
            float step = speed / 10f;
            enemy.transform.position = Vector3.MoveTowards(enemy.transform.position, target, step);

            if (enemy.transform.position == target)
            {
                if (next.NextPointID < waypoints.Length - 1)
                {
                    next.NextPointID++;       // go on to the next corner
                }
                else
                {
                    Destroy(enemy);           // reached the end of the road
                    Enemies.RemoveAt(i);
                }
            }
        }
    }

    // Raises every sprite on the enemy to at least EnemySortingOrder
    void SetSortingOrder(GameObject enemy)
    {
        var renderers = enemy.GetComponentsInChildren<SpriteRenderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("EnemyScript: '" + enemy.name + "' has no Sprite Renderer. " +
                            "UI Images only draw inside a Canvas, so use a Sprite Renderer on the enemy prefab.");
            return;
        }

        foreach (var sr in renderers)
            if (sr.sortingOrder < EnemySortingOrder)
                sr.sortingOrder = EnemySortingOrder;
    }

    // Returns the component, adding it first if the prefab doesn't have it
    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }
}