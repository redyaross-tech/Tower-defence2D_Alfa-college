using System.Collections.Generic;
using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CircleCollider2D rangeCollider;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Settings")]
    [SerializeField] private float range;
    [SerializeField] private string targetedTag = "Enemy";
    [SerializeField] private int damage = 1;
    [SerializeField] private float fireRate = 1f;

    private readonly List<GameObject> enemiesInRange = new();
    private float cooldown;

    void OnValidate()
    {
        if (rangeCollider != null)
        {
            rangeCollider.radius = range;
        }
    }

    void Awake()
    {
        rangeCollider.radius = range;
    }

    void Update()
    {
        HandleShoot();
    }

    public void OnEnemyEnter(Collider2D other)
    {
        if (!other.CompareTag(targetedTag)) return;

        enemiesInRange.Add(other.gameObject);
    }

    public void OnEnemyExit(Collider2D other)
    {
        if (!other.CompareTag(targetedTag)) return;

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
        cooldown = 1f / fireRate;
    }

    void Shoot(GameObject target)
    {
        GameObject projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        projectile.GetComponent<Projectile>().SetTarget(target, damage);
    }
}
