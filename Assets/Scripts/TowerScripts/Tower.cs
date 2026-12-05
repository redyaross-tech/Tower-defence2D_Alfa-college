using System.Collections.Generic;
using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SOTowerScript towerData;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private CircleCollider2D rangeCollider;
    [SerializeField] private Transform muzzlePoint;

    [Header("Settings")]
    [SerializeField] private float muzzleOffset = 0.75f;
    [SerializeField] private float turnSpeed = 360f;
    // [SerializeField] private float range;
    // [SerializeField] private int damage;
    // [SerializeField] private float fireRate = 1f;

    private readonly List<GameObject> enemiesInRange = new();
    private Transform baseVisual;
    private float cooldown;

    public float Range => rangeCollider.radius *
                          Mathf.Max(Mathf.Abs(rangeCollider.transform.lossyScale.x),
                                    Mathf.Abs(rangeCollider.transform.lossyScale.y));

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

        Transform baseTransform = transform.Find("Base");
        if (baseTransform != null)
        {
            baseVisual = baseTransform;
        }

        if (muzzlePoint == null)
        {
            Transform muzzleTransform = transform.Find("Muzzle");
            if (muzzleTransform != null)
            {
                muzzlePoint = muzzleTransform;
            }
        }
    }

    void Update()
    {
        GameObject target = FindTarget();
        AimAt(target);
        HandleShoot(target);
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

    void AimAt(GameObject target)
    {
        if (target == null) return;

        Vector2 direction = target.transform.position - transform.position;
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float angle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, targetAngle, turnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        if (baseVisual != null)
        {
            baseVisual.rotation = Quaternion.identity;
        }
    }

    void HandleShoot(GameObject target)
    {
        cooldown -= Time.deltaTime;
        if (cooldown > 0 || target == null) return;

        Shoot(target);
        cooldown = 1f / towerData.FireRate;
    }

    void Shoot(GameObject target)
    {
        Vector3 spawnPosition = GetMuzzlePosition();
        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        float maxProjectileRange = Range + Vector3.Distance(transform.position, spawnPosition);
        projectile.GetComponent<Projectile>().SetTarget(
            target,
            towerData.Damage,
            towerData.ProjectileSpeed,
            transform.position,
            maxProjectileRange);
    }

    Vector3 GetMuzzlePosition()
    {
        if (muzzlePoint != null) return muzzlePoint.position;

        return transform.position + transform.right * muzzleOffset;
    }
}
