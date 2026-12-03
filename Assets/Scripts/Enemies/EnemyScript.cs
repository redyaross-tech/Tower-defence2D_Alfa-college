using System;
using UnityEngine;

public class EnemyScript : MonoBehaviour
{
    public static event Action<int> EnemyKilled;

    public SOEnemyData enemyData;

    [Header("Fallbacks")]
    [Tooltip("Used when the enemy's EnemyData.Speed is 0 or missing, so enemies never stand still.")]
    public float FallbackSpeed = 3f;
    [SerializeField] private int killReward = 10;

    // Corner points of the road in world space: first = spawn, last = goal
    private Vector3[] waypoints = new Vector3[0];

    private NextPointData next;
    private float currentHealth;
    private bool isDead;

    public float Speed => enemyData != null && enemyData.Speed > 0 ? enemyData.Speed : FallbackSpeed;
    public float CurrentHealth => currentHealth;

    void Awake()
    {
        next = GetComponent<NextPointData>();
        currentHealth = enemyData != null ? enemyData.MaxHealth : 1f;
    }

    public void SetPath(Vector3[] roadPoints)
    {
        waypoints = roadPoints;
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            isDead = true;
            EnemyKilled?.Invoke(killReward);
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

        float step = Speed * Time.fixedDeltaTime;
        transform.position = Vector3.MoveTowards(transform.position, target, step);

        if (transform.position == target)
        {
            if (next.NextPointID < waypoints.Length - 1)
            {
                next.NextPointID++;
            }
            // else
            // {
            //     Destroy(gameObject);
            // }
        }
    }
}
