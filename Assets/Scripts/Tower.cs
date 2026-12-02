using System.Collections.Generic;
using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SOTowerScript towerData;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private CircleCollider2D rangeCollider;

    [Header("Settings")]
    // [SerializeField] private float range;
    // [SerializeField] private int damage;
    // [SerializeField] private float fireRate = 1f;

    private readonly List<GameObject> enemiesInRange = new();
    private float cooldown;

    void OnValidate()
    {
        if (rangeCollider != null)
        {
            rangeCollider.radius = towerData.Range;
        }
    }

    void Awake()
    {
        rangeCollider.radius = towerData.Range;
    }

    void Update()
    {
        HandleShoot();
    }

    public void OnEnemyEnter(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;

        enemiesInRange.Add(other.gameObject);
    }

    public void OnEnemyExit(Collider2D other)
    {
        if (!other.CompareTag("Enemy")) return;

        enemiesInRange.Remove(other.gameObject);
    }

    GameObject FindTarget()
    {
        enemiesInRange.RemoveAll(enemy => enemy == null);

        if (enemiesInRange.Count == 0) return null;
        return enemiesInRange[0];
    }

    void HandleShoot()
    {
        cooldown -= Time.deltaTime;
        if (cooldown > 0) return;

        GameObject target = FindTarget();
        if (target == null) return;

        Shoot(target);
        cooldown = 1f / towerData.FireRate;
    }

    void Shoot(GameObject target)
    {
        GameObject projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        projectile.GetComponent<Projectile>().SetTarget(target, towerData.Damage);
    }
}
