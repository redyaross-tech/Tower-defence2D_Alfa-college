using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 15f;

    private GameObject target;
    private Collider2D targetCollider;
    private float damage;
    private bool armorPiercing;
    private Vector3 towerPosition;
    private float maxRange;

    public void SetTarget(
        GameObject newTarget,
        float newDamage,
        float newSpeed,
        Vector3 newTowerPosition,
        float newMaxRange,
        bool newArmorPiercing)
    {
        target = newTarget;
        targetCollider = newTarget != null ? newTarget.GetComponent<Collider2D>() : null;
        damage = newDamage;
        armorPiercing = newArmorPiercing;
        speed = newSpeed;
        towerPosition = newTowerPosition;
        maxRange = newMaxRange;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        if (IsOutOfRange())
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            target.transform.position,
            speed * Time.deltaTime);

        if (HasHitTarget())
        {
            target.GetComponent<EnemyScript>()?.TakeDamage(damage, armorPiercing);
            Destroy(gameObject);
            return;
        }

        if (IsOutOfRange())
        {
            Destroy(gameObject);
        }
    }

    private bool HasHitTarget()
    {
        if (targetCollider != null)
            return targetCollider.OverlapPoint(transform.position);

        return (transform.position - target.transform.position).sqrMagnitude <= 0.0025f;
    }

    private bool IsOutOfRange()
    {
        return (transform.position - towerPosition).sqrMagnitude > maxRange * maxRange;
    }
}