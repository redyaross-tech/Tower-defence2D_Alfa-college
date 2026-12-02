using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
using System.Collections;

public class EnemyScript : MonoBehaviour
{
    [SerializeField] public GameObject BasicEnemyPrefab;
    [SerializeField] public GameObject SpawnPoint;
    [SerializeField] public GameObject EndPoint;

    //Список активных врагов
    static private List<GameObject> Enemies = new List<GameObject>();
    //Список ключевых точек
    private List<GameObject> KeyPoints = new List<GameObject>();

    void Start()
    {
        GetKeyPoints();
        //InvokeRepeating("SpawnEnemy", 0f, GlobalSettings.EnemySpawnRate);
    }

    void FixedUpdate()
    {
        if (Enemies.Count >= 1 && waypoints.Length >= 2)
        if (Enemies.Count >= 1)
        {
            MoveEnemies();
        }
    }

    //Создание врага и добавление его в список
    public IEnumerator SpawnEnemyCoroutine(GameObject prefab, int amount, float delay)
    {
        GameObject toSpawn = BasicEnemyPrefab != null ? BasicEnemyPrefab : prefab;

        if (toSpawn == null)
        {
            Debug.LogError("EnemyScript: no enemy prefab. Drag one into 'Basic Enemy Prefab'.");
            yield break;
        }

        if (Road == null)
        {
            Debug.LogError("EnemyScript: drag the object with RoadPathRenderer into the 'Road' field.");
            yield break;
        }

        for (int i = 0; i < amount; i++)
        {
            yield return new WaitForSeconds(delay);

            // Read the points when spawning, so they always match where the road was drawn
            waypoints = Road.GetCornerWorldPositions();
            if (waypoints.Length < 2)
            {
                Debug.LogError("EnemyScript: the road needs at least 2 corner points.");
                yield break;
            }

            GameObject enemy = Instantiate(toSpawn, waypoints[0], Quaternion.identity);

            // Make sure the enemy has the components the movement needs
            NextPointData next = GetOrAdd<NextPointData>(enemy);
            GetOrAdd<EnemyData>(enemy);

            // Draw the enemy above the road
            SetSortingOrder(enemy);

            // Point 0 is the spawn itself, so the first target is point 1
            next.NextPointID = 1;
            Enemies.Add(enemy);
        for (int i = 0; i <= amount; i++)
        {
            yield return new WaitForSeconds(delay);
            GameObject Enemy = Instantiate(prefab, SpawnPoint.transform.position, Quaternion.identity);
            //ID следующей ключевой точки
            Enemy.GetComponent<NextPointData>().NextPointID = 0;
            Enemies.Add(Enemy);
        }
    }

    //Нахождение всех ключевых точек на карте
    void GetKeyPoints()
    {
        KeyPoints.AddRange(GameObject.FindGameObjectsWithTag("KeyPoint"));
        KeyPoints = KeyPoints.OrderBy(k => k.GetComponent<KeyPointID>().KeyPointId).ToList();
    }

    //Обновление позиции врагов и удаление их из списка при достижении конечной точки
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
            EnemyData data = enemy.GetComponent<EnemyData>();
            if (next == null || data == null)
            {
                Enemies.RemoveAt(i);
                continue;
            }

            Vector3 target = waypoints[next.NextPointID];

            // Use the enemy's own Speed, or the fallback if it is 0 (e.g. a freshly added EnemyData)
            float speed = data.Speed > 0 ? data.Speed : FallbackSpeed;
            if (data.Speed <= 0 && !warnedSpeed)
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
        if (Enemies.Count >= 1)
        {
            //Обработка всех врагов
            //Отсчёт в обратном порядке так как обычный приводит к ошибке отсутствуещего элемента в списке
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                // Remove enemies killed by towers
                if (Enemies[i] == null) { Enemies.RemoveAt(i); continue; }
                GameObject enemy = Enemies[i];
                enemy.transform.position = Vector3.MoveTowards(enemy.transform.position, KeyPoints[enemy.GetComponent<NextPointData>().NextPointID].transform.position, enemy.GetComponent<EnemyData>().Speed / 10);
                if (enemy.transform.position == KeyPoints[enemy.GetComponent<NextPointData>().NextPointID].transform.position && enemy.GetComponent<NextPointData>().NextPointID < KeyPoints.Count - 1)
                {
                    enemy.GetComponent<NextPointData>().NextPointID++;
                }
                else
                if (enemy.transform.position == EndPoint.transform.position)
                {
                    Destroy(enemy);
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
