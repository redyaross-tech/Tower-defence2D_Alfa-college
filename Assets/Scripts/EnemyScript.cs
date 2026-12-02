using UnityEngine;

public class EnemyScript : MonoBehaviour
{
    public SOEnemyData enemyData;

    [Header("Fallbacks")]
    [Tooltip("Used when the enemy's EnemyData.Speed is 0 or missing, so enemies never stand still.")]
    public float FallbackSpeed = 3f;
    // Corner points of the road in world space: first = spawn, last = goal
    private Vector3[] waypoints = new Vector3[0];

    private NextPointData next;
    public float CurrentHealth { get; private set; }
    public float Speed => enemyData != null && enemyData.Speed > 0 ? enemyData.Speed : FallbackSpeed;

    void Awake()
    {
        next = GetComponent<NextPointData>();
        CurrentHealth = enemyData != null ? enemyData.Health : 1f;
    }

    public void SetPath(Vector3[] roadPoints)
    {
        waypoints = roadPoints;
    }

    public void TakeDamage(float amount)
    {
        CurrentHealth -= amount;
        if (CurrentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }

    void FixedUpdate()
    {
        if (waypoints.Length >= 2)
        {
            Move();
        }
    }

    void Move()
    {
        Vector3 target = waypoints[next.NextPointID];

<<<<<<< HEAD
        float step = Speed * Time.fixedDeltaTime;
        transform.position = Vector3.MoveTowards(transform.position, target, step);
=======
        // float step = Speed * Time.fixedDeltaTime;
        // transform.position = Vector3.MoveTowards(transform.position, target, step);
>>>>>>> Tom-UI

        if (transform.position == target)
        {
            if (next.NextPointID < waypoints.Length - 1)
            {
                next.NextPointID++;
            }
<<<<<<< HEAD
            // else
            // {
            //     Destroy(gameObject);
            // }
=======
            else
            {
                Destroy(gameObject);
            }
>>>>>>> Tom-UI
        }
    }
}
