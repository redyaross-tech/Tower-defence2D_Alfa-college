using System.Collections.Generic;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

public class Tower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SOTowerScript towerData;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private CircleCollider2D rangeCollider;
    private Transform muzzlePoint;
    [SerializeField] private AudioSource audioSource;

    [Header("Settings")]
    [SerializeField] private float muzzleOffset = 0.75f;
    [SerializeField] private float turnSpeed = 360f;
    // [SerializeField] private float range;
    // [SerializeField] private int damage;
    // [SerializeField] private float fireRate = 1f;

    private readonly List<GameObject> enemiesInRange = new();
    private Transform baseVisual;
    private float cooldown;
    private float timeSinceLastShot;

    public float Range => rangeCollider.radius *
                          Mathf.Max(Mathf.Abs(rangeCollider.transform.lossyScale.x),
                                    Mathf.Abs(rangeCollider.transform.lossyScale.y));
    public int Price => towerData.Price;
    public float LoadPercent
    {
        get
        {
            int chargeDamage = towerData.MaxChargedDamage - towerData.Damage;
            float fullChargeTime = towerData.SecondsPerCharge * chargeDamage;
            return fullChargeTime > 0f
                ? Mathf.Clamp01(timeSinceLastShot / fullChargeTime)
                : 0f;
        }
    }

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
        float deltaTime = Time.deltaTime;
        cooldown -= deltaTime;
        if (cooldown > 0 || target == null)
        {
            timeSinceLastShot += deltaTime;
            return;
        }

        Shoot(target);
        timeSinceLastShot = 0f;
        cooldown = 1f / towerData.FireRate;
    }

    void Shoot(GameObject target)
    {
        Vector3 spawnPosition = GetMuzzlePosition();
        GameObject projectile = Instantiate(projectilePrefab, spawnPosition, Quaternion.identity);
        float maxProjectileRange = Range + Vector3.Distance(transform.position, spawnPosition);
        projectile.GetComponent<Projectile>().SetTarget(
            target,
            GetDamageForShot(),
            towerData.ProjectileSpeed,
            transform.position,
            maxProjectileRange,
            towerData.ArmorPiercing);
        if (towerData.shootSound)
        {
            audioSource.PlayOneShot(towerData.shootSound);
        }
    }

    int GetDamageForShot()
    {
        if (towerData.SecondsPerCharge <= 0f || towerData.MaxChargedDamage <= towerData.Damage)
            return towerData.Damage;

        int loadedDamage = Mathf.FloorToInt(timeSinceLastShot / towerData.SecondsPerCharge);
        return Mathf.Min(towerData.Damage + loadedDamage, towerData.MaxChargedDamage);
    }

    Vector3 GetMuzzlePosition()
    {
        if (muzzlePoint != null) return muzzlePoint.position;

        return transform.position + transform.right * muzzleOffset;
    }
}
